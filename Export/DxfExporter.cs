using System.Drawing;
using System.Globalization;
using System.Text;

namespace TemplateScanner.Export
{
    public enum DxfVersion { R12, R2000, R2018 }

    public static class DxfExporter
    {
        // Слои согласно ТЗ
        private const string LayerContour = "CONTOUR";
        private const string LayerCut     = "CUT";
        private const string LayerText    = "TEXT";
        private const string LayerMarks   = "MARKS";

        public static string Build(
            List<PointF>  points,
            RectangleF    bounds,
            double        mmPerPixel,
            DxfVersion    version = DxfVersion.R2000,
            string        partName = "")
        {
            double scale = mmPerPixel > 0 ? mmPerPixel : 1.0;
            var ci   = CultureInfo.InvariantCulture;
            var sb   = new StringBuilder();

            // ── HEADER ──────────────────────────────────────────────
            sb.AppendLine("0\nSECTION\n2\nHEADER");
            sb.AppendLine($"9\n$ACADVER\n1\n{VersionString(version)}");
            sb.AppendLine("9\n$INSUNITS\n70\n4"); // 4 = мм
            sb.AppendLine("9\n$MEASUREMENT\n70\n1");
            sb.AppendLine("0\nENDSEC");

            // ── TABLES (слои) ────────────────────────────────────────
            sb.AppendLine("0\nSECTION\n2\nTABLES");
            sb.AppendLine("0\nTABLE\n2\nLAYER\n70\n4");
            AppendLayer(sb, LayerContour, 3);   // зелёный
            AppendLayer(sb, LayerCut,     1);   // красный
            AppendLayer(sb, LayerText,    7);   // белый/чёрный
            AppendLayer(sb, LayerMarks,   2);   // жёлтый
            sb.AppendLine("0\nENDTAB\n0\nENDSEC");

            // ── ENTITIES ─────────────────────────────────────────────
            sb.AppendLine("0\nSECTION\n2\nENTITIES");

            // LWPOLYLINE — основной контур на слое CONTOUR
            sb.AppendLine("0\nLWPOLYLINE");
            sb.AppendLine($"8\n{LayerContour}");
            sb.AppendLine($"90\n{points.Count}");
            sb.AppendLine("70\n1"); // замкнутый

            foreach (var pt in points)
            {
                double x = (pt.X - bounds.Left) * scale;
                double y = (bounds.Bottom - pt.Y) * scale;  // flip Y
                sb.AppendLine($"10\n{x.ToString("0.####", ci)}");
                sb.AppendLine($"20\n{y.ToString("0.####", ci)}");
            }

            // TEXT — имя детали на слое TEXT
            if (!string.IsNullOrWhiteSpace(partName))
            {
                double cx = bounds.Width  * scale / 2.0;
                double cy = bounds.Height * scale / 2.0;
                sb.AppendLine("0\nTEXT");
                sb.AppendLine($"8\n{LayerText}");
                sb.AppendLine($"10\n{cx.ToString("0.####", ci)}");
                sb.AppendLine($"20\n{cy.ToString("0.####", ci)}");
                sb.AppendLine("30\n0.0");
                sb.AppendLine("40\n5.0");  // высота текста
                sb.AppendLine($"1\n{partName}");
                sb.AppendLine("72\n1");    // по центру
            }

            // Засечки (MARKS) — угловые маркеры для контроля положения
            AppendCornerMarks(sb, bounds, scale, ci);

            sb.AppendLine("0\nENDSEC\n0\nEOF");
            return sb.ToString();
        }

        // ── Генерация тест-квадрата 1000×1000 мм ──────────────────────
        public static string BuildTestSquare(double sideMm = 1000)
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine("0\nSECTION\n2\nHEADER");
            sb.AppendLine("9\n$ACADVER\n1\nAC1015");
            sb.AppendLine("9\n$INSUNITS\n70\n4");
            sb.AppendLine("0\nENDSEC\n0\nSECTION\n2\nENTITIES");
            sb.AppendLine("0\nLWPOLYLINE");
            sb.AppendLine($"8\n{LayerCut}");
            sb.AppendLine("90\n4\n70\n1");
            var corners = new[] {(0,0),(sideMm,0),(sideMm,sideMm),(0,sideMm)};
            foreach (var (x, y) in corners)
            {
                sb.AppendLine($"10\n{x.ToString("0.####", ci)}");
                sb.AppendLine($"20\n{y.ToString("0.####", ci)}");
            }
            sb.AppendLine("0\nTEXT");
            sb.AppendLine($"8\n{LayerText}");
            sb.AppendLine($"10\n{(sideMm/2).ToString("0.####", ci)}");
            sb.AppendLine($"20\n{(sideMm/2).ToString("0.####", ci)}");
            sb.AppendLine("30\n0.0\n40\n20.0");
            sb.AppendLine($"1\nТест {sideMm:0}x{sideMm:0} мм\n72\n1");
            sb.AppendLine("0\nENDSEC\n0\nEOF");
            return sb.ToString();
        }

        // ── SVG ───────────────────────────────────────────────────────
        public static string BuildSvg(
            List<PointF> points,
            RectangleF   bounds,
            double       mmPerPixel,
            string       partName = "")
        {
            double scale = mmPerPixel > 0 ? mmPerPixel : 1.0;
            var ci    = CultureInfo.InvariantCulture;
            double w  = Math.Max(bounds.Width  * scale, 1);
            double h  = Math.Max(bounds.Height * scale, 1);
            string unit = mmPerPixel > 0 ? "mm" : "px";

            var pts = string.Join(" ", points.Select(p =>
            {
                double x = (p.X - bounds.Left) * scale;
                double y = (p.Y - bounds.Top)  * scale;
                return $"{x.ToString("0.####", ci)},{y.ToString("0.####", ci)}";
            }));

            var textEl = string.IsNullOrWhiteSpace(partName) ? "" :
                $"\n  <text x=\"{(w/2).ToString("0.##", ci)}\" y=\"{(h/2).ToString("0.##", ci)}\" " +
                $"text-anchor=\"middle\" font-size=\"5\" fill=\"#555\">{partName}</text>";

            return $"""
                   <?xml version="1.0" encoding="UTF-8"?>
                   <svg xmlns="http://www.w3.org/2000/svg"
                        width="{w.ToString("0.####", ci)}{unit}"
                        height="{h.ToString("0.####", ci)}{unit}"
                        viewBox="0 0 {w.ToString("0.####", ci)} {h.ToString("0.####", ci)}">
                     <title>TemplateScanner — {partName}</title>
                     <polygon points="{pts}"
                              fill="none" stroke="#00a86b"
                              stroke-width="{Math.Max(scale * 0.5, 0.2).ToString("0.####", ci)}"/>{textEl}
                   </svg>
                   """;
        }

        // ── Приватные вспомогательные ─────────────────────────────────
        private static string VersionString(DxfVersion v) => v switch
        {
            DxfVersion.R12   => "AC1009",
            DxfVersion.R2018 => "AC1032",
            _                => "AC1015" // R2000
        };

        private static void AppendLayer(StringBuilder sb, string name, int color)
        {
            sb.AppendLine($"0\nLAYER\n2\n{name}\n70\n0\n62\n{color}\n6\nCONTINUOUS");
        }

        private static void AppendCornerMarks(StringBuilder sb,
            RectangleF bounds, double scale, CultureInfo ci)
        {
            double w = bounds.Width  * scale;
            double h = bounds.Height * scale;
            double t = 5; // длина засечки 5 мм

            var marks = new[]
            {
                ($"10\n0\n20\n0",        $"10\n{t.ToString("0.##",ci)}\n20\n0"),
                ($"10\n0\n20\n0",        $"10\n0\n20\n{t.ToString("0.##",ci)}"),
                ($"10\n{w.ToString("0.##",ci)}\n20\n0", $"10\n{(w-t).ToString("0.##",ci)}\n20\n0"),
                ($"10\n{w.ToString("0.##",ci)}\n20\n0", $"10\n{w.ToString("0.##",ci)}\n20\n{t.ToString("0.##",ci)}"),
            };

            foreach (var (from, to) in marks)
            {
                sb.AppendLine($"0\nLINE\n8\n{LayerMarks}");
                sb.AppendLine(from); sb.AppendLine("30\n0.0");
                sb.AppendLine(to);   sb.AppendLine("31\n0.0");
            }
        }
    }
}
