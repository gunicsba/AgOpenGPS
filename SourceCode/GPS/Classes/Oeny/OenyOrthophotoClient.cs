using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace AgOpenGPS.Classes.Oeny
{
    // Downloads orthophoto tiles from the OENY HRSZ search page's WMTS service (EOV tile grid, 512 px tiles).
    // The service redirects requests without the HRSZ search page as Referer.
    public class OenyOrthophotoClient
    {
        private const string WmtsUrl = "https://www.oeny.hu/hk-fomi-mapservice/ortofoto/lf/hrszkereso/wmts";
        private const string RefererUrl = "https://www.oeny.hu/oeny/hrsz-kereso/";

        // "EOV" tile matrix set from GetCapabilities: top-left corner (easting, northing), 512 px tiles,
        // one scale denominator per level (00..10). Resolution = scale * 0.28 mm per pixel.
        private const double OriginEasting = 426000.0;
        private const double OriginNorthing = 363000.0;
        public const int TilePixels = 512;
        private static readonly double[] ScaleDenominators =
        {
            4724702.380952499, 1889880.9523810714, 944940.476190357, 472470.2380953571, 188988.09523821427,
            94494.04761892857, 47247.02380964285, 18898.809523928572, 9449.404761785714, 4724.702381071428, 1889.8809525
        };

        private const int MaxParallelDownloads = 4;

        private static readonly HttpClient _client = CreateClient();

        public class Tile
        {
            public int Level, Col, Row;
            // EOV of the tile's top-left corner and its edge length in meters.
            public double MinEasting, MaxNorthing, SizeM;
            public Bitmap Image;
        }

        private static HttpClient CreateClient()
        {
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
            client.DefaultRequestHeaders.Referrer = new Uri(RefererUrl);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (AgOpenGPS)");
            return client;
        }

        public static double TileSizeM(int level) => ScaleDenominators[level] * 0.00028 * TilePixels;

        // Most detailed level whose tiles covering the area stay within maxTiles.
        public static int PickLevel(double widthM, double heightM, int maxTiles)
        {
            for (int level = ScaleDenominators.Length - 1; level > 0; level--)
            {
                double size = TileSizeM(level);
                int count = ((int)Math.Ceiling(widthM / size) + 1) * ((int)Math.Ceiling(heightM / size) + 1);
                if (count <= maxTiles) return level;
            }
            return 0;
        }

        // Tile keys (level, col, row) covering the EOV rectangle.
        public static List<(int Level, int Col, int Row)> TilesFor(int level, double minE, double minN, double maxE, double maxN)
        {
            double size = TileSizeM(level);
            int col0 = (int)Math.Floor((minE - OriginEasting) / size);
            int col1 = (int)Math.Floor((maxE - OriginEasting) / size);
            int row0 = (int)Math.Floor((OriginNorthing - maxN) / size);
            int row1 = (int)Math.Floor((OriginNorthing - minN) / size);

            var keys = new List<(int, int, int)>();
            for (int row = row0; row <= row1; row++)
                for (int col = col0; col <= col1; col++)
                    if (col >= 0 && row >= 0) keys.Add((level, col, row));
            return keys;
        }

        // Downloads the tiles; each one is handed to tileLoaded (on the caller's context) as soon as it is ready.
        // opacity 0..1 is baked into the bitmap over a white background, so drawing needs no alpha blending.
        public async Task DownloadTilesAsync(IEnumerable<(int Level, int Col, int Row)> keys, float opacity,
            Action<Tile> tileLoaded, CancellationToken cancellationToken)
        {
            using (var gate = new SemaphoreSlim(MaxParallelDownloads))
            {
                var tasks = new List<Task>();
                foreach (var key in keys)
                {
                    tasks.Add(DownloadOneAsync(key, opacity, tileLoaded, gate, cancellationToken));
                }
                await Task.WhenAll(tasks);
            }
        }

        private static async Task DownloadOneAsync((int Level, int Col, int Row) key, float opacity,
            Action<Tile> tileLoaded, SemaphoreSlim gate, CancellationToken cancellationToken)
        {
            await gate.WaitAsync(cancellationToken);
            byte[] bytes;
            try
            {
                string url = $"{WmtsUrl}?layer=orto_lf&style=default&tilematrixset=EOV&Service=WMTS&Request=GetTile" +
                             $"&Version=1.0.0&Format=image%2Fpng&TileMatrix={key.Level:00}" +
                             $"&TileCol={key.Col.ToString(CultureInfo.InvariantCulture)}&TileRow={key.Row.ToString(CultureInfo.InvariantCulture)}";
                using (var response = await _client.GetAsync(url, cancellationToken))
                {
                    // Outside the photo coverage, or the server is busy: just leave that tile empty.
                    if (!response.IsSuccessStatusCode) return;
                    bytes = await response.Content.ReadAsByteArrayAsync();
                }
            }
            catch (HttpRequestException) { return; }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested) { return; } // timeout
            finally
            {
                gate.Release();
            }

            Bitmap faded;
            try
            {
                faded = Fade(bytes, opacity);
            }
            catch (ArgumentException)
            {
                return; // not an image (e.g. an error page)
            }

            double size = TileSizeM(key.Level);
            tileLoaded(new Tile
            {
                Level = key.Level,
                Col = key.Col,
                Row = key.Row,
                MinEasting = OriginEasting + key.Col * size,
                MaxNorthing = OriginNorthing - key.Row * size,
                SizeM = size,
                Image = faded
            });
        }

        private static Bitmap Fade(byte[] bytes, float opacity)
        {
            using (var ms = new MemoryStream(bytes))
            using (var source = Image.FromStream(ms))
            {
                var result = new Bitmap(source.Width, source.Height, PixelFormat.Format24bppRgb);
                using (var g = Graphics.FromImage(result))
                using (var attributes = new ImageAttributes())
                {
                    g.Clear(Color.White);
                    attributes.SetColorMatrix(new ColorMatrix { Matrix33 = opacity });
                    g.DrawImage(source, new Rectangle(0, 0, source.Width, source.Height),
                        0, 0, source.Width, source.Height, GraphicsUnit.Pixel, attributes);
                }
                return result;
            }
        }
    }
}
