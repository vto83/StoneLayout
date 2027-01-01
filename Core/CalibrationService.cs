using System.Drawing;
using System.Text.Json;

namespace TemplateScanner.Core
{
    public sealed class CalibrationService
    {
        private static readonly JsonSerializerOptions _jsonOpts =
            new() { WriteIndented = true };

        public string FilePath { get; }
        public CalibrationData? Current { get; private set; }
        public bool IsCalibrated => Current is { MillimetersPerPixel: > 0 };

        public event EventHandler? CalibrationChanged;

        public CalibrationService(string? filePath = null)
        {
            FilePath = filePath ?? DefaultPath();
        }

        // ── Двухточечная калибровка ───────────────────────────────────
        public CalibrationData CalibrateByTwoPoints(
            PointF a, PointF b, double referenceMm)
        {
            double px = Distance(a, b);
            if (px < 1) throw new InvalidOperationException(
                "Точки слишком близко. Выберите дальние концы эталона.");

            var data = new CalibrationData(
                MillimetersPerPixel: referenceMm / px,
                ReferenceMillimeters: referenceMm,
                PixelDistance: px,
                Method: "TwoPoint",
                SavedAt: DateTime.Now,
                ReprojectionError: 0);

            Current = data;
            CalibrationChanged?.Invoke(this, EventArgs.Empty);
            return data;
        }

        // ── Загрузить из файла ────────────────────────────────────────
        public bool TryLoad()
        {
            try
            {
                if (!File.Exists(FilePath)) return false;
                var json = File.ReadAllText(FilePath, System.Text.Encoding.UTF8);
                var data = JsonSerializer.Deserialize<CalibrationData>(json);
                if (data is null || data.MillimetersPerPixel <= 0) return false;
                Current = data;
                CalibrationChanged?.Invoke(this, EventArgs.Empty);
                return true;
            }
            catch { return false; }
        }

        // ── Сохранить в файл ─────────────────────────────────────────
        public void Save()
        {
            if (Current is null) throw new InvalidOperationException("Нет данных калибровки.");
            var dir = Path.GetDirectoryName(FilePath)!;
            Directory.CreateDirectory(dir);
            File.WriteAllText(FilePath,
                JsonSerializer.Serialize(Current, _jsonOpts),
                System.Text.Encoding.UTF8);
        }

        // ── Тест точности: оператор вводит реальные X и Y ────────────
        public AccuracyTestResult TestAccuracy(double nominalMm,
            double measuredX, double measuredY)
        {
            return new AccuracyTestResult
            {
                NominalMm   = nominalMm,
                MeasuredMm  = (measuredX + measuredY) / 2.0,
                ErrorX      = measuredX - nominalMm,
                ErrorY      = measuredY - nominalMm,
                CorrectionK = nominalMm / Math.Max((measuredX + measuredY) / 2.0, 0.001)
            };
        }

        // ── Применить коэффициент коррекции ──────────────────────────
        public void ApplyCorrection(double correctionK)
        {
            if (Current is null) return;
            Current = Current with
            {
                MillimetersPerPixel = Current.MillimetersPerPixel * correctionK,
                SavedAt = DateTime.Now
            };
            CalibrationChanged?.Invoke(this, EventArgs.Empty);
        }

        // ── Конвертер мм → текущие единицы ───────────────────────────
        public string FormatLength(double pixels, MeasurementUnit unit)
        {
            if (!IsCalibrated) return $"{pixels:0.##} px";
            return UnitHelper.Format(pixels * Current!.MillimetersPerPixel, unit);
        }

        public double ToMm(double pixels) =>
            IsCalibrated ? pixels * Current!.MillimetersPerPixel : 0;

        public string PrecisionHint()
        {
            if (!IsCalibrated) return "Калибровка не выполнена";
            var mpp = Current!.MillimetersPerPixel;
            return mpp <= 0.3
                ? $"1 px = {mpp:0.#####} мм — точность ≤0.3 мм достижима"
                : $"1 px = {mpp:0.#####} мм — для ≤0.3 мм нужно больше пикселей";
        }

        // ── Вспомогательное ──────────────────────────────────────────
        private static double Distance(PointF a, PointF b)
        {
            var dx = a.X - b.X; var dy = a.Y - b.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private static string DefaultPath() =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "StoneLayout", "calibration.json");
    }
}

