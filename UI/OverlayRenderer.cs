using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using TemplateScanner.Core;

namespace TemplateScanner.UI
{
    /// <summary>
    /// Рисует поверх исходного изображения: контур, точки, измерения, сетку.
    /// Возвращает готовый Bitmap для отображения в PictureBox.
    /// </summary>
    public static class OverlayRenderer
    {
        public static Bitmap Render(
            Bitmap            source,
            ContourModel?     contour,
            List<PointF>      calibPoints,
            MeasurementModel? measurement,
            bool              contourEditMode,
            bool              showGrid,
            CalibrationService calib,
            MeasurementUnit   unit)
        {
            var result = new Bitmap(source);
            using var g = Graphics.FromImage(result);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float penW = Math.Max(2f, source.Width / 900f);

            // ── Контур ────────────────────────────────────────────────
            if (contour is not null && contour.Points.Count > 2)
            {
                DrawContour(g, contour, penW, contourEditMode);
                DrawBoundingBox(g, contour.Bounds, source.Width);
            }

            // ── Точки калибровки ──────────────────────────────────────
            DrawCalibPoints(g, calibPoints, penW);

            // ── Измерение ─────────────────────────────────────────────
            if (measurement is not null && measurement.A.HasValue)
                DrawMeasurement(g, measurement, penW, calib, unit, source);

            // ── Сетка (опционально) ───────────────────────────────────
            if (showGrid && calib.IsCalibrated)
                DrawGrid(g, source, calib);

            return result;
        }

        // ── Контур ────────────────────────────────────────────────────
        private static void DrawContour(Graphics g, ContourModel c,
            float penW, bool editMode)
        {
            var pts = c.Points.ToArray();
            using var pen = new Pen(Color.Lime, penW);
            g.DrawPolygon(pen, pts);

            if (!editMode) return;

            // Оранжевые точки-ручки для редактирования
            float r = Math.Max(6f, penW * 2);
            using var brush = new SolidBrush(Color.Orange);
            using var borderPen = new Pen(Color.White, 1.5f);
            foreach (var pt in pts)
            {
                g.FillEllipse(brush, pt.X - r, pt.Y - r, r * 2, r * 2);
                g.DrawEllipse(borderPen, pt.X - r, pt.Y - r, r * 2, r * 2);
            }
        }

        private static void DrawBoundingBox(Graphics g, RectangleF b, int imgW)
        {
            using var pen = new Pen(Color.DeepSkyBlue, Math.Max(1f, imgW / 1400f));
            pen.DashStyle = DashStyle.Dash;
            g.DrawRectangle(pen, b.X, b.Y, b.Width, b.Height);
        }

        // ── Калибровочные точки ───────────────────────────────────────
        private static void DrawCalibPoints(Graphics g, List<PointF> pts, float penW)
        {
            if (pts.Count == 0) return;
            using var brush = new SolidBrush(Color.Red);
            using var pen   = new Pen(Color.Red, penW);
            float r = 8f;
            foreach (var pt in pts)
                g.FillEllipse(brush, pt.X - r, pt.Y - r, r * 2, r * 2);
            if (pts.Count == 2)
                g.DrawLine(pen, pts[0], pts[1]);
        }

        // ── Измерение ─────────────────────────────────────────────────
        private static void DrawMeasurement(
            Graphics g, MeasurementModel m, float penW,
            CalibrationService calib, MeasurementUnit unit, Bitmap src)
        {
            using var brush = new SolidBrush(Color.Yellow);
            using var pen   = new Pen(Color.Yellow, penW);
            float r = 8f;

            g.FillEllipse(brush, m.A!.Value.X - r, m.A.Value.Y - r, r * 2, r * 2);
            if (m.B.HasValue)
            {
                g.FillEllipse(brush, m.B.Value.X - r, m.B.Value.Y - r, r * 2, r * 2);
                g.DrawLine(pen, m.A.Value, m.B.Value);

                // Подпись
                double dist = m.PixelDistance();
                string text = calib.IsCalibrated
                    ? calib.FormatLength(dist, unit)
                    : $"{dist:0.##} px";
                text += $"  {m.AngleDeg():0.#}°";

                float midX = (m.A.Value.X + m.B.Value.X) / 2f;
                float midY = (m.A.Value.Y + m.B.Value.Y) / 2f;
                using var font = new Font(
                    SystemFonts.DefaultFont.FontFamily,
                    Math.Max(12f, src.Width / 90f), FontStyle.Bold);
                var size = g.MeasureString(text, font);
                var rect = new RectangleF(midX + 8, midY + 8,
                    size.Width + 10, size.Height + 6);
                using var bg = new SolidBrush(Color.FromArgb(190, 0, 0, 0));
                using var fg = new SolidBrush(Color.White);
                g.FillRectangle(bg, rect);
                g.DrawString(text, font, fg, rect.X + 5, rect.Y + 3);
            }
        }

        // ── Сетка по калибровке ───────────────────────────────────────
        private static void DrawGrid(Graphics g, Bitmap src, CalibrationService calib)
        {
            if (!calib.IsCalibrated) return;
            double mpp  = calib.Current!.MillimetersPerPixel;
            // шаг сетки: 10 мм или 50 мм в зависимости от масштаба
            double stepMm = mpp > 0.5 ? 50.0 : 10.0;
            double stepPx = stepMm / mpp;
            if (stepPx < 10) return;

            using var pen = new Pen(Color.FromArgb(40, Color.White), 1f);
            for (double x = 0; x < src.Width; x += stepPx)
                g.DrawLine(pen, (float)x, 0, (float)x, src.Height);
            for (double y = 0; y < src.Height; y += stepPx)
                g.DrawLine(pen, 0, (float)y, src.Width, (float)y);
        }
    }

    // ── Преобразование координат PictureBox ↔ изображение ─────────────
    public static class CoordTransform
    {
        public static PointF? ClientToImage(Point client, Bitmap image, PictureBox box)
        {
            if (box.ClientSize.Width == 0 || box.ClientSize.Height == 0) return null;
            var (drawW, drawH, offX, offY) = CalcLayout(image, box);

            if (client.X < offX || client.Y < offY ||
                client.X >= offX + drawW || client.Y >= offY + drawH)
                return null;

            float x = (client.X - offX) * image.Width  / (float)drawW;
            float y = (client.Y - offY) * image.Height / (float)drawH;
            return new PointF(
                Math.Clamp(x, 0, image.Width  - 1),
                Math.Clamp(y, 0, image.Height - 1));
        }

        private static (int drawW, int drawH, int offX, int offY)
            CalcLayout(Bitmap img, PictureBox box)
        {
            double imgAsp = (double)img.Width / img.Height;
            double boxAsp = (double)box.ClientSize.Width / box.ClientSize.Height;
            int dw, dh, ox, oy;
            if (boxAsp > imgAsp)
            {
                dh = box.ClientSize.Height;
                dw = (int)Math.Round(dh * imgAsp);
                ox = (box.ClientSize.Width - dw) / 2;
                oy = 0;
            }
            else
            {
                dw = box.ClientSize.Width;
                dh = (int)Math.Round(dw / imgAsp);
                ox = 0;
                oy = (box.ClientSize.Height - dh) / 2;
            }
            return (dw, dh, ox, oy);
        }
    }
}
