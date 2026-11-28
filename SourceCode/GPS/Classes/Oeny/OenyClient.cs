using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace AgOpenGPS.Classes.Oeny
{
    // Collects Hungarian cadastral parcels around a point from the public OENY (oeny.hu) HRSZ search API.
    // The old WFS endpoint is disabled on the server, and the API has no area query, only "parcel at point".
    // So the parcels are walked: the parcel under the start point is fetched, then probe points are
    // placed just outside every parcel border to fetch the neighbours, until the probes leave the search radius.
    // Finally any uncovered gap inside the radius is detected on a grid and its middle is queried as well.
    public class OenyClient
    {
        private const string ParcelAtUrl = "https://www.oeny.hu/hk-api/parcels/at";
        private const string RefererUrl = "https://www.oeny.hu/oeny/hrsz-kereso/";

        // How far outside a parcel border a probe point is placed (m).
        private const double ProbeOffsetM = 5.0;
        // Spacing of the probe points along a parcel border (m). Most probes land in an already known
        // parcel and are dropped without a request, so a dense spacing costs little.
        private const double ProbeStepM = 5.0;
        // A probe this close to a probe that found no parcel is dropped (avoids hammering gaps / the country border).
        private const double MissSkipRadiusM = 15.0;
        // Safety limits so a large search radius cannot run away.
        private const int MaxParcels = 400;
        private const int MaxRequests = 1500;
        private const int MaxConsecutiveErrors = 5;
        // Gap check after the walk: grid resolution (finer for small radii), ignored tiny slivers,
        // and how much area around an empty answer is treated as "nothing there".
        private const double GapGridMinStepM = 1.0;
        private const int GapGridMaxCells = 400; // per side
        private const double GapMinAreaM2 = 4.0;
        private const double GapEmptyMarkRadiusM = 5.0;
        private const int MaxGapRounds = 10;
        private const int MaxGapQueries = 150;
        // Corners of neighbouring parcels closer than this are moved onto one shared point.
        private const double SharedVertexSnapM = 0.15;
        // The API answers bursts with HTTP 429 + "Retry-After: 60" (seen after roughly 150-300 quick requests).
        // Requests are spaced out a little, and a 429 is waited out and the same probe retried.
        private static readonly TimeSpan MinRequestInterval = TimeSpan.FromMilliseconds(150);
        private const int MaxRateLimitRetries = 3;
        private const int MaxRetryAfterSeconds = 120;

        private DateTime _lastRequestUtc = DateTime.MinValue;

        private static readonly HttpClient _client = CreateClient();

        // Thrown when the API keeps answering 429 after waiting; stops the whole walk instead of skipping a probe.
        public class RateLimitException : HttpRequestException
        {
            public RateLimitException(string message) : base(message) { }
        }

        private class Polygon
        {
            public List<(double E, double N)> Outer;
            public List<List<(double E, double N)>> Holes = new List<List<(double E, double N)>>();
            public double MinE = double.MaxValue, MinN = double.MaxValue, MaxE = double.MinValue, MaxN = double.MinValue;
        }

        private class FoundParcel
        {
            public OenyShapefileReader.RawParcel Raw;
            public List<Polygon> Polygons = new List<Polygon>();
        }

        private static HttpClient CreateClient()
        {
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            client.DefaultRequestHeaders.Referrer = new Uri(RefererUrl);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (AgOpenGPS)");
            client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
            return client;
        }

        // center and radius are EOV (EPSG:23700) meters. The parcel under the center and all of its direct
        // neighbours are always returned; further parcels only while the probe point is within the radius.
        // After the walk, uncovered gaps inside the radius are detected and their middle is queried too.
        // progress reports the number of parcels found so far, and the seconds to wait when the API is rate limiting (else 0).
        // parcelFound is called with each new parcel as soon as it arrives (for live drawing). Its rings are final except for
        // the shared-corner snapping done at the very end, so the returned list is the one to keep.
        public async Task<List<OenyShapefileReader.RawParcel>> GetParcelsAroundAsync(
            double centerEasting, double centerNorthing, double radiusM,
            IProgress<(int Parcels, int WaitSeconds)> progress = null, CancellationToken cancellationToken = default,
            Action<OenyShapefileReader.RawParcel> parcelFound = null)
        {
            var found = new List<FoundParcel>();
            var foundKeys = new HashSet<string>();
            // Walk probes that found no parcel; nearby walk probes are dropped.
            var misses = new List<(double E, double N)>();
            // Every point known to hold no new parcel (misses + gap targets that returned a known parcel).
            // The gap check treats the area around them as covered, so the same gap is not targeted again.
            var emptyMarks = new List<(double E, double N)>();
            // Probes with a flag: true = belongs to the start parcel, so it ignores the radius.
            var queue = new Queue<((double E, double N) Pt, bool FromStart)>();

            Action<int> reportWait = seconds => progress?.Report((found.Count, seconds));

            FoundParcel start = await FetchAtAsync(centerEasting, centerNorthing, reportWait, cancellationToken);
            if (start == null) return new List<OenyShapefileReader.RawParcel>();

            found.Add(start);
            parcelFound?.Invoke(start.Raw);
            foundKeys.Add(start.Raw.KshKod + "|" + start.Raw.Hrsz);
            progress?.Report((found.Count, 0));
            EnqueueProbes(start, queue, true);

            int requests = 1;
            int consecutiveErrors = 0;
            int gapQueries = 0;
            double radiusSq = radiusM * radiusM;

            bool HasBudget() => found.Count < MaxParcels && requests < MaxRequests;

            // Queries one point; returns the parcel if it is new (already added to found), else null.
            async Task<FoundParcel> ProbeAsync((double E, double N) pt, bool isGapTarget)
            {
                FoundParcel parcel;
                requests++;
                try
                {
                    parcel = await FetchAtAsync(pt.E, pt.N, reportWait, cancellationToken);
                    consecutiveErrors = 0;
                }
                catch (Exception ex) when (!(ex is RateLimitException) &&
                                           (!(ex is OperationCanceledException) || !cancellationToken.IsCancellationRequested))
                {
                    // Network hiccup or timeout on one probe: skip it, but give up if the server is gone.
                    if (++consecutiveErrors >= MaxConsecutiveErrors) throw;
                    parcel = null;
                }

                if (parcel == null)
                {
                    misses.Add(pt);
                    emptyMarks.Add(pt);
                    return null;
                }

                // A probe right on a border can return a parcel we already have.
                if (!foundKeys.Add(parcel.Raw.KshKod + "|" + parcel.Raw.Hrsz))
                {
                    if (isGapTarget) emptyMarks.Add(pt);
                    return null;
                }

                found.Add(parcel);
                parcelFound?.Invoke(parcel.Raw);
                progress?.Report((found.Count, 0));
                return parcel;
            }

            for (int round = 0; ; round++)
            {
                // 1) Neighbour walk: probes just outside every known border.
                while (queue.Count > 0 && HasBudget())
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var (pt, fromStart) = queue.Dequeue();

                    if (!fromStart)
                    {
                        double dE = pt.E - centerEasting, dN = pt.N - centerNorthing;
                        if (dE * dE + dN * dN > radiusSq) continue;
                    }

                    if (IsInsideAny(found, pt) || IsNearMiss(misses, pt)) continue;

                    FoundParcel parcel = await ProbeAsync(pt, false);
                    if (parcel != null) EnqueueProbes(parcel, queue, false);
                }

                // 2) Gap check: aim at the middle of every uncovered area inside the radius.
                if (!HasBudget() || round >= MaxGapRounds || gapQueries >= MaxGapQueries) break;

                List<(double E, double N)> targets = FindGapTargets(found, emptyMarks, centerEasting, centerNorthing, radiusM);
                if (targets.Count == 0) break;

                foreach (var target in targets)
                {
                    if (!HasBudget() || gapQueries >= MaxGapQueries) break;
                    cancellationToken.ThrowIfCancellationRequested();

                    // An earlier target of this round may already have filled this gap.
                    if (IsInsideAny(found, target)) continue;

                    gapQueries++;
                    FoundParcel parcel = await ProbeAsync(target, true);
                    if (parcel != null) EnqueueProbes(parcel, queue, false);
                }
            }

            var result = new List<OenyShapefileReader.RawParcel>(found.Count);
            var allRings = new List<List<(double E, double N)>>();
            foreach (var f in found)
            {
                result.Add(f.Raw);
                allRings.AddRange(f.Raw.Rings);
            }

            // Each parcel was shrunk back from its own buffer, so shared corners differ by a few cm; make them identical.
            BufferedOutline.SnapSharedVertices(allRings, SharedVertexSnapM);
            return result;
        }

        // Rasterizes the search circle, marks cells covered by known parcels (or known to be empty), and returns
        // one target point per connected uncovered area: the uncovered cell nearest to the area's centroid,
        // so the target is always inside the gap, even for L- or ring-shaped gaps. Largest gaps first.
        private static List<(double E, double N)> FindGapTargets(List<FoundParcel> found, List<(double E, double N)> emptyMarks,
            double centerE, double centerN, double radiusM)
        {
            double step = Math.Max(GapGridMinStepM, 2.0 * radiusM / GapGridMaxCells);
            int n = (int)Math.Ceiling(2.0 * radiusM / step) + 1;
            double originE = centerE - radiusM, originN = centerN - radiusM;
            var covered = new bool[n * n];

            // Outside the circle counts as covered (not our business).
            double radiusSq = radiusM * radiusM;
            for (int j = 0; j < n; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    double dE = originE + i * step - centerE, dN = originN + j * step - centerN;
                    if (dE * dE + dN * dN > radiusSq) covered[j * n + i] = true;
                }
            }

            foreach (var parcel in found)
            {
                foreach (var polygon in parcel.Polygons)
                {
                    int i0 = Math.Max(0, (int)Math.Floor((polygon.MinE - originE) / step));
                    int i1 = Math.Min(n - 1, (int)Math.Ceiling((polygon.MaxE - originE) / step));
                    int j0 = Math.Max(0, (int)Math.Floor((polygon.MinN - originN) / step));
                    int j1 = Math.Min(n - 1, (int)Math.Ceiling((polygon.MaxN - originN) / step));
                    for (int j = j0; j <= j1; j++)
                    {
                        for (int i = i0; i <= i1; i++)
                        {
                            int k = j * n + i;
                            if (covered[k]) continue;
                            if (IsInsidePolygon(polygon, (originE + i * step, originN + j * step))) covered[k] = true;
                        }
                    }
                }
            }

            double markRadius = Math.Max(GapEmptyMarkRadiusM, 2 * step);
            int markCells = (int)Math.Ceiling(markRadius / step);
            foreach (var m in emptyMarks)
            {
                int ci = (int)Math.Round((m.E - originE) / step), cj = (int)Math.Round((m.N - originN) / step);
                for (int j = Math.Max(0, cj - markCells); j <= Math.Min(n - 1, cj + markCells); j++)
                {
                    for (int i = Math.Max(0, ci - markCells); i <= Math.Min(n - 1, ci + markCells); i++)
                    {
                        double dE = (i - ci) * step, dN = (j - cj) * step;
                        if (dE * dE + dN * dN <= markRadius * markRadius) covered[j * n + i] = true;
                    }
                }
            }

            // Connected uncovered areas (4-neighbour flood fill).
            int minCells = Math.Max(1, (int)Math.Ceiling(GapMinAreaM2 / (step * step)));
            var gaps = new List<(int Size, (double E, double N) Target)>();
            var visited = new bool[n * n];
            var stack = new Stack<int>();
            var cells = new List<int>();

            for (int startCell = 0; startCell < covered.Length; startCell++)
            {
                if (covered[startCell] || visited[startCell]) continue;

                cells.Clear();
                stack.Push(startCell);
                visited[startCell] = true;
                double sumI = 0, sumJ = 0;
                while (stack.Count > 0)
                {
                    int k = stack.Pop();
                    cells.Add(k);
                    int i = k % n, j = k / n;
                    sumI += i;
                    sumJ += j;
                    if (i > 0) Visit(k - 1);
                    if (i < n - 1) Visit(k + 1);
                    if (j > 0) Visit(k - n);
                    if (j < n - 1) Visit(k + n);
                }

                if (cells.Count < minCells) continue;

                double cI = sumI / cells.Count, cJ = sumJ / cells.Count;
                int best = cells[0];
                double bestDist = double.MaxValue;
                foreach (int k in cells)
                {
                    double dI = k % n - cI, dJ = k / n - cJ;
                    double d = dI * dI + dJ * dJ;
                    if (d < bestDist) { bestDist = d; best = k; }
                }
                gaps.Add((cells.Count, (originE + (best % n) * step, originN + (best / n) * step)));
            }

            gaps.Sort((a, b) => b.Size.CompareTo(a.Size));
            var targets = new List<(double E, double N)>(gaps.Count);
            foreach (var g in gaps) targets.Add(g.Target);
            return targets;

            void Visit(int k)
            {
                if (covered[k] || visited[k]) return;
                visited[k] = true;
                stack.Push(k);
            }
        }

        // Returns null when there is no parcel at the point (the API answers that with HTTP 500 or 404).
        private async Task<FoundParcel> FetchAtAsync(double easting, double northing, Action<int> reportWait, CancellationToken cancellationToken)
        {
            string url = $"{ParcelAtUrl}?x={Inv(easting)}&y={Inv(northing)}";

            for (int attempt = 0; ; attempt++)
            {
                TimeSpan sinceLast = DateTime.UtcNow - _lastRequestUtc;
                if (sinceLast < MinRequestInterval)
                    await Task.Delay(MinRequestInterval - sinceLast, cancellationToken);
                _lastRequestUtc = DateTime.UtcNow;

                using (var response = await _client.GetAsync(url, cancellationToken))
                {
                    if ((int)response.StatusCode == 429)
                    {
                        if (attempt >= MaxRateLimitRetries)
                            throw new RateLimitException("OENY request limit reached (HTTP 429). Try again in a few minutes.");

                        TimeSpan? retryAfter = response.Headers.RetryAfter?.Delta;
                        int waitSeconds = (int)Math.Min(MaxRetryAfterSeconds, Math.Max(5, retryAfter?.TotalSeconds ?? 60));
                        reportWait?.Invoke(waitSeconds);
                        await Task.Delay(TimeSpan.FromSeconds(waitSeconds), cancellationToken);
                        reportWait?.Invoke(0);
                        continue;
                    }

                    if (response.StatusCode == System.Net.HttpStatusCode.InternalServerError ||
                        response.StatusCode == System.Net.HttpStatusCode.NotFound)
                        return null;

                    response.EnsureSuccessStatusCode();

                    // The API sends UTF-8 without a charset; decode explicitly so accented town names survive.
                    byte[] bytes = await response.Content.ReadAsByteArrayAsync();
                    return ParseParcel(Encoding.UTF8.GetString(bytes));
                }
            }
        }

        private static FoundParcel ParseParcel(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            JObject root = JObject.Parse(json);

            JToken geometry = root["outline"];
            if (geometry == null || geometry.Type == JTokenType.Null) return null;

            var parcel = new FoundParcel
            {
                Raw = new OenyShapefileReader.RawParcel
                {
                    Hrsz = root.Value<string>("lotNumber") ?? "?",
                    KshKod = root["settlement"]?.Value<string>("kshCode") ?? string.Empty,
                    TownName = root["settlement"]?.Value<string>("name")
                }
            };

            // Polygon: [ring][point][xy], MultiPolygon: [polygon][ring][point][xy]
            string type = geometry.Value<string>("type");
            if (!(geometry["coordinates"] is JArray coordinates)) return null;
            IEnumerable<JToken> polygons = type == "Polygon" ? new JToken[] { coordinates } : (IEnumerable<JToken>)coordinates;

            var rawPolygons = new List<List<List<(double E, double N)>>>();
            var allRings = new List<List<(double E, double N)>>();
            foreach (JToken polygonToken in polygons)
            {
                var rings = new List<List<(double E, double N)>>();
                foreach (JToken ringToken in polygonToken)
                {
                    var ring = new List<(double E, double N)>();
                    foreach (JToken p in ringToken)
                        ring.Add(((double)p[0], (double)p[1]));
                    ring = BufferedOutline.OpenRing(ring);
                    if (ring.Count < 3) continue;
                    rings.Add(ring);
                    allRings.Add(ring);
                }
                rawPolygons.Add(rings);
            }

            // The outline is the parcel buffered outwards by ~2 m (a highlight shape); shrink it back to the true border.
            double buffer = BufferedOutline.EstimateBufferDistance(allRings);

            foreach (var rings in rawPolygons)
            {
                Polygon polygon = null;
                for (int r = 0; r < rings.Count; r++)
                {
                    var ring = BufferedOutline.Shrink(rings[r], buffer, r > 0);
                    if (ring.Count < 3) continue;

                    parcel.Raw.Rings.Add(ring);

                    if (polygon == null)
                    {
                        polygon = new Polygon { Outer = ring };
                        foreach (var p in ring)
                        {
                            if (p.E < polygon.MinE) polygon.MinE = p.E;
                            if (p.E > polygon.MaxE) polygon.MaxE = p.E;
                            if (p.N < polygon.MinN) polygon.MinN = p.N;
                            if (p.N > polygon.MaxN) polygon.MaxN = p.N;
                        }
                    }
                    else
                    {
                        polygon.Holes.Add(ring);
                    }
                }
                if (polygon != null) parcel.Polygons.Add(polygon);
            }

            return parcel.Polygons.Count > 0 ? parcel : null;
        }

        // Walks every ring of the parcel and adds a probe point every ProbeStepM, ProbeOffsetM outside the parcel.
        private static void EnqueueProbes(FoundParcel parcel, Queue<((double E, double N), bool)> queue, bool fromStart)
        {
            foreach (Polygon polygon in parcel.Polygons)
            {
                AddRingProbes(polygon.Outer, false, queue, fromStart);
                foreach (var hole in polygon.Holes)
                    AddRingProbes(hole, true, queue, fromStart);
            }
        }

        private static void AddRingProbes(List<(double E, double N)> ring, bool isHole,
            Queue<((double E, double N), bool)> queue, bool fromStart)
        {
            // Outward side depends on winding: for a counter-clockwise outer ring the right-hand normal points out.
            // For a hole the "outside of the parcel" is inside the hole, so the side flips.
            bool ccw = SignedArea(ring) > 0;
            double side = (ccw ? 1.0 : -1.0) * (isHole ? -1.0 : 1.0);

            double carry = 0; // distance along the ring since the last probe
            int n = ring.Count;
            for (int i = 0; i < n; i++)
            {
                var a = ring[i];
                var b = ring[(i + 1) % n];
                double dE = b.E - a.E, dN = b.N - a.N;
                double len = Math.Sqrt(dE * dE + dN * dN);
                if (len < 1e-6) continue;

                double uE = dE / len, uN = dN / len;
                // Right-hand normal of the edge direction, flipped as needed.
                double nE = uN * side, nN = -uE * side;

                double t = ProbeStepM - carry;
                if (i == 0) t = 0;
                for (; t < len; t += ProbeStepM)
                {
                    double sE = a.E + uE * t, sN = a.N + uN * t;
                    queue.Enqueue(((sE + nE * ProbeOffsetM, sN + nN * ProbeOffsetM), fromStart));
                }
                carry = len - (t - ProbeStepM);
            }
        }

        private static bool IsInsideAny(List<FoundParcel> parcels, (double E, double N) pt)
        {
            foreach (var parcel in parcels)
            {
                foreach (var polygon in parcel.Polygons)
                {
                    if (IsInsidePolygon(polygon, pt)) return true;
                }
            }
            return false;
        }

        private static bool IsInsidePolygon(Polygon polygon, (double E, double N) pt)
        {
            if (pt.E < polygon.MinE || pt.E > polygon.MaxE || pt.N < polygon.MinN || pt.N > polygon.MaxN) return false;
            if (!PointInRing(pt, polygon.Outer)) return false;
            foreach (var hole in polygon.Holes)
            {
                if (PointInRing(pt, hole)) return false;
            }
            return true;
        }

        private static bool IsNearMiss(List<(double E, double N)> misses, (double E, double N) pt)
        {
            const double limitSq = MissSkipRadiusM * MissSkipRadiusM;
            foreach (var m in misses)
            {
                double dE = m.E - pt.E, dN = m.N - pt.N;
                if (dE * dE + dN * dN < limitSq) return true;
            }
            return false;
        }

        private static bool PointInRing((double E, double N) pt, List<(double E, double N)> ring)
        {
            bool inside = false;
            int j = ring.Count - 1;
            for (int i = 0; i < ring.Count; j = i++)
            {
                if (((ring[i].N > pt.N) != (ring[j].N > pt.N)) &&
                    (pt.E < (ring[j].E - ring[i].E) * (pt.N - ring[i].N) / (ring[j].N - ring[i].N) + ring[i].E))
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        private static double SignedArea(List<(double E, double N)> ring)
        {
            double area = 0;
            int j = ring.Count - 1;
            for (int i = 0; i < ring.Count; j = i++)
                area += (ring[j].E * ring[i].N) - (ring[i].E * ring[j].N);
            return area / 2.0;
        }

        private static string Inv(double value) => value.ToString("R", CultureInfo.InvariantCulture);
    }
}
