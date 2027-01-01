using System.Drawing;
using System.Text.Json.Serialization;

namespace TemplateScanner.Core
{
    // ── Единицы измерения ──────────────────────────────────────────────
    public enum MeasurementUnit { Mm, Cm, M }

    public static class UnitHelper
    {
        public static double Convert(double mm, MeasurementUnit unit) => unit switch
        {
            MeasurementUnit.Cm => mm / 10.0,
            MeasurementUnit.M  => mm / 1000.0,
            _                  => mm
        };

        public static string Suffix(MeasurementUnit unit) => unit switch
        {
            MeasurementUnit.Cm => "см",
            MeasurementUnit.M  => "м",
            _                  => "мм"
        };

        public static string Format(double mm, MeasurementUnit unit) =>
            $"{Convert(mm, unit):0.###} {Suffix(unit)}";
    }

    // ── Калибровка ─────────────────────────────────────────────────────
    public sealed record CalibrationData(
        double MillimetersPerPixel,
        double ReferenceMillimeters,
        double PixelDistance,
        string Method,          // "TwoPoint" | "ArUco" | "Chessboard"
        DateTime SavedAt,
        double ReprojectionError = 0.0,
        // матрица камеры 3x3 (для ArUco / Chessboard, иначе null)
        double[]? CameraMatrix = null,
        double[]? DistCoeffs   = null);

    // ── Данные контура ─────────────────────────────────────────────────
    public sealed class ContourModel
    {
        public List<PointF> Points { get; set; } = new();
        public RectangleF   Bounds { get; set; } = RectangleF.Empty;
        public float        AreaPixels { get; set; }
        public float        PerimeterPixels { get; set; }

        // Вычислить периметр по текущим точкам
        public void RecalcPerimeter()
        {
            if (Points.Count < 2) { PerimeterPixels = 0; return; }
            float p = 0;
            for (int i = 0; i < Points.Count; i++)
            {
                var a = Points[i];
                var b = Points[(i + 1) % Points.Count];
                var dx = a.X - b.X; var dy = a.Y - b.Y;
                p += MathF.Sqrt(dx * dx + dy * dy);
            }
            PerimeterPixels = p;
        }

        public void RecalcBounds()
        {
            if (Points.Count == 0) { Bounds = RectangleF.Empty; return; }
            float minX = Points.Min(p => p.X), minY = Points.Min(p => p.Y);
            float maxX = Points.Max(p => p.X), maxY = Points.Max(p => p.Y);
            Bounds = RectangleF.FromLTRB(minX, minY,
                Math.Max(minX + 1, maxX), Math.Max(minY + 1, maxY));
        }

        public ContourModel Clone()
        {
            var c = new ContourModel
            {
                Points         = new List<PointF>(Points),
                Bounds         = Bounds,
                AreaPixels     = AreaPixels,
                PerimeterPixels = PerimeterPixels
            };
            return c;
        }
    }

    // ── Результат поиска компонент ─────────────────────────────────────
    public sealed record ComponentResult(
        List<PointF> Points,
        RectangleF   Bounds,
        int          AreaPixels);

    // ── Измерение (2 точки) ────────────────────────────────────────────
    public sealed class MeasurementModel
    {
        public PointF? A { get; set; }
        public PointF? B { get; set; }
        public bool    IsComplete => A.HasValue && B.HasValue;

        public double PixelDistance()
        {
            if (!IsComplete) return 0;
            var dx = A!.Value.X - B!.Value.X;
            var dy = A!.Value.Y - B!.Value.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        public double AngleDeg()
        {
            if (!IsComplete) return 0;
            return Math.Atan2(B!.Value.Y - A!.Value.Y, B!.Value.X - A!.Value.X) * 180.0 / Math.PI;
        }
    }

    // ── Файл проекта .tsp ──────────────────────────────────────────────
    public sealed class ProjectFile
    {
        public int Version { get; set; } = 2;
        public DateTime SavedAt { get; set; } = DateTime.Now;
        public string? ImageBase64 { get; set; }      // PNG в base64
        public string? ImageFileName { get; set; }
        public CalibrationData? Calibration { get; set; }
        public List<SerializablePointF> ContourPoints { get; set; } = new();
        public float ContourAreaPixels { get; set; }
        public float ContourPerimeterPixels { get; set; }
        public string Notes { get; set; } = "";
    }

    // PointF не сериализуется нативно — храним как запись
    public readonly record struct SerializablePointF(float X, float Y)
    {
        public PointF ToPointF() => new(X, Y);
        public static SerializablePointF From(PointF p) => new(p.X, p.Y);
    }

    // ── Результат теста точности ───────────────────────────────────────
    public sealed class AccuracyTestResult
    {
        public double NominalMm   { get; set; } = 1000;
        public double MeasuredMm  { get; set; }
        public double ErrorX      { get; set; }
        public double ErrorY      { get; set; }
        public double CorrectionK { get; set; } = 1.0;
        public bool   IsWithinTolerance => Math.Abs(ErrorX) <= 1.0 && Math.Abs(ErrorY) <= 1.0;
    }
}
