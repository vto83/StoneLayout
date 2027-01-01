using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace TemplateScanner.Core
{
    /// <summary>
    /// Чистый C#-движок без внешних зависимостей.
    /// Используется когда OpenCV недоступен.
    /// </summary>
    public static class ContourEngine
    {
        // ── Публичный вход ────────────────────────────────────────────
        public static ComponentResult FindLargestComponent(
            Bitmap image,
            byte   threshold,
            bool   darkObject,
            int    minArea,
            IProgress<int>? progress = null)
        {
            using var bmp = ConvertTo24bpp(image);
            int width  = bmp.Width;
            int height = bmp.Height;

            var bytes = LockAndCopy(bmp, out int stride);
            progress?.Report(10);

            var mask = BuildMask(bytes, stride, width, height, threshold, darkObject);
            progress?.Report(30);

            var (bestPixels, bestBounds, fallbackPixels, fallbackBounds) =
                FloodFillComponents(mask, width, height, minArea);
            progress?.Report(70);

            var pixels = bestPixels.Count > 0 ? bestPixels : fallbackPixels;
            var bounds = bestPixels.Count > 0 ? bestBounds  : fallbackBounds;
            if (pixels.Count == 0)
                return new ComponentResult(new List<PointF>(), RectangleF.Empty, 0);

            var component = new bool[width * height];
            foreach (var px in pixels) component[px] = true;

            var contour = BuildOuterContour(component, pixels, width, height);
            progress?.Report(100);

            var rf = new RectangleF(bounds.X, bounds.Y, bounds.Width, bounds.Height);
            return new ComponentResult(contour, rf, pixels.Count);
        }

        // ── Нормализация яркости (простой CLAHE-аналог) ───────────────
        public static Bitmap NormalizeBrightness(Bitmap src)
        {
            using var bmp = ConvertTo24bpp(src);
            int w = bmp.Width, h = bmp.Height;
            var bytes = LockAndCopy(bmp, out int stride);

            // Гистограмма
            var hist = new int[256];
            for (int y = 0; y < h; y++)
            {
                int row = y * stride;
                for (int x = 0; x < w; x++)
                {
                    int b = bytes[row + x * 3];
                    int g = bytes[row + x * 3 + 1];
                    int r = bytes[row + x * 3 + 2];
                    hist[(r * 299 + g * 587 + b * 114) / 1000]++;
                }
            }

            // Обрезать 1% хвостов
            int total = w * h;
            int clip = total / 100;
            int lo = 0, hi = 255, acc = 0;
            for (; lo < 256 && acc < clip; lo++) acc += hist[lo];
            acc = 0;
            for (; hi > 0 && acc < clip; hi--) acc += hist[hi];

            // LUT
            var lut = new byte[256];
            float range = hi - lo;
            for (int i = 0; i < 256; i++)
                lut[i] = (byte)Math.Clamp((i - lo) / range * 255f, 0, 255);

            // Применить
            var result = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            var data2 = result.LockBits(new Rectangle(0, 0, w, h),
                ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            var outBytes = new byte[Math.Abs(data2.Stride) * h];
            for (int y = 0; y < h; y++)
            {
                int rowIn  = y * stride;
                int rowOut = y * Math.Abs(data2.Stride);
                for (int x = 0; x < w; x++)
                {
                    outBytes[rowOut + x * 3]     = lut[bytes[rowIn + x * 3]];
                    outBytes[rowOut + x * 3 + 1] = lut[bytes[rowIn + x * 3 + 1]];
                    outBytes[rowOut + x * 3 + 2] = lut[bytes[rowIn + x * 3 + 2]];
                }
            }
            Marshal.Copy(outBytes, 0, data2.Scan0, outBytes.Length);
            result.UnlockBits(data2);
            return result;
        }

        // ── Вспомогательные ──────────────────────────────────────────
        private static Bitmap ConvertTo24bpp(Bitmap src)
        {
            var b = new Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb);
            using var g = Graphics.FromImage(b);
            g.DrawImageUnscaled(src, 0, 0);
            return b;
        }

        private static byte[] LockAndCopy(Bitmap bmp, out int stride)
        {
            var data = bmp.LockBits(
                new Rectangle(0, 0, bmp.Width, bmp.Height),
                ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            stride = Math.Abs(data.Stride);
            var bytes = new byte[stride * bmp.Height];
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            bmp.UnlockBits(data);
            return bytes;
        }

        private static bool[] BuildMask(
            byte[] bytes, int stride, int width, int height,
            byte threshold, bool darkObject)
        {
            var mask = new bool[width * height];
            for (int y = 0; y < height; y++)
            {
                int row = y * stride, idx = y * width;
                for (int x = 0; x < width; x++)
                {
                    int b = bytes[row + x * 3];
                    int g = bytes[row + x * 3 + 1];
                    int r = bytes[row + x * 3 + 2];
                    int gray = (r * 299 + g * 587 + b * 114) / 1000;
                    mask[idx + x] = darkObject ? gray <= threshold : gray >= threshold;
                }
            }
            return mask;
        }

        private static (List<int> best, Rectangle bestBounds,
                        List<int> fallback, Rectangle fallbackBounds)
            FloodFillComponents(bool[] mask, int width, int height, int minArea)
        {
            int total = width * height;
            var visited  = new bool[total];
            var queue    = new int[total];
            var best     = new List<int>();
            var bestBounds  = Rectangle.Empty;
            var fallback    = new List<int>();
            var fallbackBounds = Rectangle.Empty;

            for (int i = 0; i < total; i++)
            {
                if (!mask[i] || visited[i]) continue;

                int head = 0, tail = 0;
                queue[tail++] = i;
                visited[i] = true;
                var pixels = new List<int>();
                int minX = width, minY = height, maxX = 0, maxY = 0;

                while (head < tail)
                {
                    int cur = queue[head++];
                    pixels.Add(cur);
                    int x = cur % width, y = cur / width;
                    if (x < minX) minX = x; if (x > maxX) maxX = x;
                    if (y < minY) minY = y; if (y > maxY) maxY = y;

                    void Try(int next, bool cond)
                    {
                        if (cond && mask[next] && !visited[next])
                        { visited[next] = true; queue[tail++] = next; }
                    }
                    Try(cur - 1,     x > 0);
                    Try(cur + 1,     x < width - 1);
                    Try(cur - width, y > 0);
                    Try(cur + width, y < height - 1);
                }

                if (pixels.Count < minArea) continue;

                var bounds = Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
                bool touchesFrame = minX == 0 || minY == 0 ||
                                    maxX == width - 1 || maxY == height - 1;

                if (pixels.Count > fallback.Count)
                    { fallback = pixels; fallbackBounds = bounds; }

                if (!touchesFrame && pixels.Count > best.Count)
                    { best = pixels; bestBounds = bounds; }
            }
            return (best, bestBounds, fallback, fallbackBounds);
        }

        // ── Построение внешнего контура ───────────────────────────────
        private static List<PointF> BuildOuterContour(
            bool[] component, List<int> pixels, int width, int height)
        {
            var edges   = new List<(Point S, Point E)>();
            var byStart = new Dictionary<Point, List<int>>();

            foreach (int px in pixels)
            {
                int x = px % width, y = px / width;
                if (y == 0           || !component[px - width]) AddEdge(new Point(x,y),   new Point(x+1,y));
                if (x == width - 1   || !component[px + 1])     AddEdge(new Point(x+1,y), new Point(x+1,y+1));
                if (y == height - 1  || !component[px + width])  AddEdge(new Point(x+1,y+1), new Point(x,y+1));
                if (x == 0           || !component[px - 1])     AddEdge(new Point(x,y+1), new Point(x,y));
            }

            var used     = new bool[edges.Count];
            var bestLoop = new List<PointF>();
            double bestArea = 0;

            for (int i = 0; i < edges.Count; i++)
            {
                if (used[i]) continue;
                var loop = FollowLoop(i, edges, byStart, used);
                if (loop.Count < 4) continue;
                double area = Math.Abs(PolygonArea(loop));
                if (area > bestArea) { bestArea = area; bestLoop = loop; }
            }

            return SimplifyContour(bestLoop);

            void AddEdge(Point s, Point e)
            {
                int idx = edges.Count;
                edges.Add((s, e));
                if (!byStart.TryGetValue(s, out var list))
                    byStart[s] = list = new List<int>();
                list.Add(idx);
            }
        }

        private static List<PointF> FollowLoop(
            int start,
            List<(Point S, Point E)> edges,
            Dictionary<Point, List<int>> byStart,
            bool[] used)
        {
            var loop  = new List<PointF>();
            var first = edges[start].S;
            int cur   = start;

            while (true)
            {
                var (s, e) = edges[cur];
                used[cur] = true;
                if (loop.Count == 0) loop.Add(new PointF(s.X, s.Y));
                if (e == first) break;
                loop.Add(new PointF(e.X, e.Y));
                if (!byStart.TryGetValue(e, out var nexts)) break;
                int nxt = nexts.FirstOrDefault(idx => !used[idx], -1);
                if (nxt < 0) break;
                cur = nxt;
            }
            return loop;
        }

        private static List<PointF> SimplifyContour(List<PointF> pts)
        {
            if (pts.Count < 4) return pts;
            var out2 = new List<PointF>();
            for (int i = 0; i < pts.Count; i++)
            {
                var prev = pts[(i - 1 + pts.Count) % pts.Count];
                var cur  = pts[i];
                var next = pts[(i + 1) % pts.Count];
                int dx1 = Math.Sign(cur.X - prev.X), dy1 = Math.Sign(cur.Y - prev.Y);
                int dx2 = Math.Sign(next.X - cur.X),  dy2 = Math.Sign(next.Y - cur.Y);
                if (dx1 != dx2 || dy1 != dy2) out2.Add(cur);
            }
            return out2.Count >= 3 ? out2 : pts;
        }

        private static double PolygonArea(List<PointF> pts)
        {
            double a = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                var p1 = pts[i]; var p2 = pts[(i + 1) % pts.Count];
                a += p1.X * p2.Y - p2.X * p1.Y;
            }
            return a / 2.0;
        }
    }
}
