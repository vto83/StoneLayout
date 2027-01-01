using System.Drawing;
using System.Drawing.Imaging;
using System.Text.Json;

namespace TemplateScanner.Core
{
    public sealed class ProjectService
    {
        public const string Extension    = ".tsp";
        public const string ExtensionFilter = "TemplateScanner проект (*.tsp)|*.tsp";

        private static readonly JsonSerializerOptions _jsonOpts =
            new() { WriteIndented = true };

        // ── Сохранить проект ─────────────────────────────────────────
        public void Save(string path,
            Bitmap?         image,
            ContourModel?   contour,
            CalibrationData? calibration,
            string notes = "")
        {
            var pf = new ProjectFile
            {
                SavedAt     = DateTime.Now,
                Calibration = calibration,
                Notes       = notes
            };

            if (image is not null)
            {
                pf.ImageFileName = Path.GetFileName(path);
                using var ms = new MemoryStream();
                image.Save(ms, ImageFormat.Png);
                pf.ImageBase64 = Convert.ToBase64String(ms.ToArray());
            }

            if (contour is not null)
            {
                pf.ContourPoints = contour.Points
                    .Select(SerializablePointF.From)
                    .ToList();
                pf.ContourAreaPixels      = contour.AreaPixels;
                pf.ContourPerimeterPixels = contour.PerimeterPixels;
            }

            File.WriteAllText(path,
                JsonSerializer.Serialize(pf, _jsonOpts),
                System.Text.Encoding.UTF8);
        }

        // ── Загрузить проект ─────────────────────────────────────────
        public (Bitmap? image, ContourModel? contour, CalibrationData? calibration, string notes)
            Load(string path)
        {
            var json = File.ReadAllText(path, System.Text.Encoding.UTF8);
            var pf   = JsonSerializer.Deserialize<ProjectFile>(json)
                       ?? throw new InvalidDataException("Неверный формат файла .tsp");

            Bitmap? image = null;
            if (!string.IsNullOrWhiteSpace(pf.ImageBase64))
            {
                var bytes = Convert.FromBase64String(pf.ImageBase64);
                using var ms = new MemoryStream(bytes);
                image = new Bitmap(ms);
            }

            ContourModel? contour = null;
            if (pf.ContourPoints.Count > 0)
            {
                contour = new ContourModel
                {
                    Points         = pf.ContourPoints.Select(p => p.ToPointF()).ToList(),
                    AreaPixels     = pf.ContourAreaPixels,
                    PerimeterPixels = pf.ContourPerimeterPixels
                };
                contour.RecalcBounds();
            }

            return (image, contour, pf.Calibration, pf.Notes);
        }
    }
}
