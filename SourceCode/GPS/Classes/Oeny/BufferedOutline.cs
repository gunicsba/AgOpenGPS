using System;
using System.Collections.Generic;

namespace AgOpenGPS.Classes.Oeny
{
    // The OENY "parcels/at" API does not return the true parcel border but a highlight shape: the parcel
    // buffered outwards by roughly 2 m (the exact distance differs per parcel, e.g. 1.93 or 2.05 m).
    // Neighbouring parcels therefore overlap by about 4 m. Every convex corner of such a shape is a
    // circular arc centred on the true corner, with the buffer distance as radius, so the distance can be
    // measured from the arcs and the border shrunk back by it.
    public static class BufferedOutline
    {
        // Arc detection: consecutive segments shorter than this are arc candidates (arc chords are ~0.2 m).
        private const double MaxArcSegmentM = 0.6;
        // Short runs (e.g. 3 segments of a real, finely digitized corner) can fit a circle by chance; buffer arcs
        // at an ordinary corner have 15-20 segments.
        private const int MinArcSegments = 4;
        // A run counts as an arc when every point is this close to the fitted circle.
        private const double MaxArcResidualM = 0.01;
        private const double MinBufferM = 0.2;
        private const double MaxBufferM = 20.0;
        // Points within this distance of a cluster's first point are merged after the shrink
        // (each arc collapses to a small cluster around the true corner).
        private const double MergeToleranceM = 0.15;

        // Drops the closing duplicate point and any repeated consecutive points.
        public static List<(double E, double N)> OpenRing(List<(double E, double N)> ring)
        {
            var result = new List<(double E, double N)>(ring.Count);
            foreach (var p in ring)
            {
                if (result.Count > 0 && Dist(result[result.Count - 1], p) < 1e-6) continue;
                result.Add(p);
            }
            if (result.Count > 1 && Dist(result[0], result[result.Count - 1]) < 1e-6)
                result.RemoveAt(result.Count - 1);
            return result;
        }

        // Median radius of the corner arcs found in the rings, weighted by arc length in points, so the long true
        // buffer arcs win over short accidental ones. 0 when the outline has no arcs (not buffered).
        public static double EstimateBufferDistance(IEnumerable<List<(double E, double N)>> rings)
        {
            var arcs = new List<(double Radius, int Points)>();
            foreach (var ring in rings)
                CollectArcRadii(ring, arcs);

            if (arcs.Count == 0) return 0;
            arcs.Sort((a, b) => a.Radius.CompareTo(b.Radius));

            int total = 0;
            foreach (var a in arcs) total += a.Points;
            int half = 0;
            foreach (var a in arcs)
            {
                half += a.Points;
                if (half * 2 >= total) return a.Radius;
            }
            return arcs[arcs.Count - 1].Radius;
        }

        // Moves every edge of the (open) ring by distance towards the parcel's interior and returns the new ring.
        // For a hole ring the interior of the parcel is outside the hole, so the hole grows.
        public static List<(double E, double N)> Shrink(List<(double E, double N)> ring, double distance, bool isHole)
        {
            int n = ring.Count;
            if (n < 3 || distance <= 0) return ring;

            // Interior is on the left of a counter-clockwise outer ring; the side flips for clockwise and for holes.
            bool ccw = SignedArea(ring) > 0;
            double side = (ccw ? 1.0 : -1.0) * (isHole ? -1.0 : 1.0);

            var shifted = new List<(double E, double N)>(n);
            for (int i = 0; i < n; i++)
            {
                var prev = ring[(i - 1 + n) % n];
                var cur = ring[i];
                var next = ring[(i + 1) % n];

                var u1 = Unit(prev, cur);
                var u2 = Unit(cur, next);
                // Left-hand normals scaled by side point into the parcel.
                var n1 = (-u1.N * side, u1.E * side);
                var n2 = (-u2.N * side, u2.E * side);

                var p1 = (cur.E + n1.Item1 * distance, cur.N + n1.Item2 * distance);
                var p2 = (cur.E + n2.Item1 * distance, cur.N + n2.Item2 * distance);

                double cross = u1.E * u2.N - u1.N * u2.E;
                (double E, double N) pt;
                if (Math.Abs(cross) < 1e-3)
                {
                    // (Nearly) straight through: just shift the point.
                    pt = ((p1.Item1 + p2.Item1) / 2, (p1.Item2 + p2.Item2) / 2);
                }
                else
                {
                    // Intersection of the two shifted edge lines.
                    double t = ((p2.Item1 - p1.Item1) * u2.N - (p2.Item2 - p1.Item2) * u2.E) / cross;
                    pt = (p1.Item1 + u1.E * t, p1.Item2 + u1.N * t);

                    // A very sharp spike would shoot far away; keep it bounded.
                    if (Dist(pt, cur) > 10 * distance)
                        pt = ((p1.Item1 + p2.Item1) / 2, (p1.Item2 + p2.Item2) / 2);
                }
                shifted.Add(pt);
            }

            return MergeClusters(shifted);
        }

        private static void CollectArcRadii(List<(double E, double N)> ring, List<(double Radius, int Points)> arcs)
        {
            int n = ring.Count;
            if (n < MinArcSegments + 2) return;

            var isShort = new bool[n];
            bool anyLong = false;
            for (int i = 0; i < n; i++)
            {
                isShort[i] = Dist(ring[i], ring[(i + 1) % n]) < MaxArcSegmentM;
                if (!isShort[i]) anyLong = true;
            }
            if (!anyLong) return;

            // Start right after a long segment so no run is split by the ring's wrap-around.
            int start = 0;
            while (isShort[start]) start++;

            var run = new List<(double E, double N)>();
            for (int k = 1; k <= n; k++)
            {
                int i = (start + k) % n;
                if (isShort[i] && k < n)
                {
                    if (run.Count == 0) run.Add(ring[i]);
                    run.Add(ring[(i + 1) % n]);
                    continue;
                }

                if (run.Count >= MinArcSegments + 1 && FitCircle(run, out double r, out double residual) &&
                    residual < MaxArcResidualM && r >= MinBufferM && r <= MaxBufferM)
                {
                    arcs.Add((r, run.Count));
                }
                run.Clear();
            }
        }

        // Algebraic (Kasa) least-squares circle fit.
        private static bool FitCircle(List<(double E, double N)> pts, out double radius, out double maxResidual)
        {
            radius = 0;
            maxResidual = double.MaxValue;

            double mE = 0, mN = 0;
            foreach (var p in pts) { mE += p.E; mN += p.N; }
            mE /= pts.Count;
            mN /= pts.Count;

            double suu = 0, svv = 0, suv = 0, suuu = 0, svvv = 0, suvv = 0, svuu = 0;
            foreach (var p in pts)
            {
                double u = p.E - mE, v = p.N - mN;
                suu += u * u; svv += v * v; suv += u * v;
                suuu += u * u * u; svvv += v * v * v; suvv += u * v * v; svuu += v * u * u;
            }

            double det = suu * svv - suv * suv;
            if (Math.Abs(det) < 1e-12) return false; // collinear points, not an arc

            double uc = (0.5 * (suuu + suvv) * svv - 0.5 * (svvv + svuu) * suv) / det;
            double vc = (0.5 * (svvv + svuu) * suu - 0.5 * (suuu + suvv) * suv) / det;
            var center = (uc + mE, vc + mN);

            double sum = 0;
            foreach (var p in pts) sum += Dist(p, center);
            radius = sum / pts.Count;

            maxResidual = 0;
            foreach (var p in pts) maxResidual = Math.Max(maxResidual, Math.Abs(Dist(p, center) - radius));
            return true;
        }

        // Replaces each run of consecutive points within MergeToleranceM of the run's first point by their average.
        // Measured from the first point (not chained) so a densely digitized curve is thinned, never collapsed.
        private static List<(double E, double N)> MergeClusters(List<(double E, double N)> pts)
        {
            var result = new List<(double E, double N)>(pts.Count);
            int i = 0;
            while (i < pts.Count)
            {
                double sumE = pts[i].E, sumN = pts[i].N;
                int count = 1;
                int j = i + 1;
                while (j < pts.Count && Dist(pts[j], pts[i]) < MergeToleranceM)
                {
                    sumE += pts[j].E;
                    sumN += pts[j].N;
                    count++;
                    j++;
                }
                result.Add((sumE / count, sumN / count));
                i = j;
            }

            // The cluster may wrap around the ring's start.
            while (result.Count > 3 && Dist(result[0], result[result.Count - 1]) < MergeToleranceM)
            {
                var last = result[result.Count - 1];
                result[0] = ((result[0].E + last.E) / 2, (result[0].N + last.N) / 2);
                result.RemoveAt(result.Count - 1);
            }
            return result;
        }

        // Moves vertices of different parcels that are within tolerance of each other onto one shared point,
        // so neighbouring parcels share exact corners again (needed by PolygonUnion's shared-edge merge).
        public static void SnapSharedVertices(List<List<(double E, double N)>> rings, double tolerance)
        {
            var grid = new Dictionary<(long, long), List<(double E, double N)>>();
            double tolSq = tolerance * tolerance;

            foreach (var ring in rings)
            {
                for (int k = 0; k < ring.Count; k++)
                {
                    var p = ring[k];
                    long ci = (long)Math.Floor(p.E / tolerance), cj = (long)Math.Floor(p.N / tolerance);

                    bool snapped = false;
                    for (long di = -1; di <= 1 && !snapped; di++)
                    {
                        for (long dj = -1; dj <= 1 && !snapped; dj++)
                        {
                            if (!grid.TryGetValue((ci + di, cj + dj), out var reps)) continue;
                            foreach (var rep in reps)
                            {
                                double dE = rep.E - p.E, dN = rep.N - p.N;
                                if (dE * dE + dN * dN <= tolSq)
                                {
                                    ring[k] = rep;
                                    snapped = true;
                                    break;
                                }
                            }
                        }
                    }

                    if (!snapped)
                    {
                        if (!grid.TryGetValue((ci, cj), out var list)) grid[(ci, cj)] = list = new List<(double E, double N)>();
                        list.Add(p);
                    }
                }
            }

            // Snapping can put two consecutive vertices of one ring on the same point; drop the repeats.
            for (int r = 0; r < rings.Count; r++)
            {
                var cleaned = OpenRing(rings[r]);
                rings[r].Clear();
                rings[r].AddRange(cleaned);
            }
        }

        private static (double E, double N) Unit((double E, double N) a, (double E, double N) b)
        {
            double dE = b.E - a.E, dN = b.N - a.N;
            double len = Math.Sqrt(dE * dE + dN * dN);
            return len < 1e-12 ? (0.0, 0.0) : (dE / len, dN / len);
        }

        private static double Dist((double E, double N) a, (double E, double N) b)
        {
            double dE = a.E - b.E, dN = a.N - b.N;
            return Math.Sqrt(dE * dE + dN * dN);
        }

        private static double SignedArea(List<(double E, double N)> ring)
        {
            double area = 0;
            int j = ring.Count - 1;
            for (int i = 0; i < ring.Count; j = i++)
                area += ring[j].E * ring[i].N - ring[i].E * ring[j].N;
            return area / 2.0;
        }
    }
}
