using System.Drawing;
using TemplateScanner.Core;

namespace TemplateScanner.UI
{
    /// <summary>
    /// Правая панель свойств текущего контура.
    /// Отображает: ширина, высота, площадь, периметр, кол-во точек.
    /// Обновляется при любом изменении контура или единиц.
    /// </summary>
    public sealed class PropertiesPanel : Panel
    {
        // ── Единицы измерения ─────────────────────────────────────────
        private readonly ComboBox _cmbUnit = new();

        // ── Поля ──────────────────────────────────────────────────────
        private readonly Label _valWidth      = MakeValue();
        private readonly Label _valHeight     = MakeValue();
        private readonly Label _valArea       = MakeValue();
        private readonly Label _valPerimeter  = MakeValue();
        private readonly Label _valPoints     = MakeValue();
        private readonly Label _valCalib      = MakeValue();

        public MeasurementUnit SelectedUnit =>
            (MeasurementUnit)_cmbUnit.SelectedIndex;

        public event EventHandler? UnitChanged;

        public PropertiesPanel()
        {
            Width     = 220;
            Dock      = DockStyle.Right;
            Padding   = new Padding(10);
            BackColor = Color.FromArgb(245, 247, 250);

            var layout = new TableLayoutPanel
            {
                Dock        = DockStyle.Fill,
                ColumnCount = 2,
                AutoSize    = true
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));

            var title = new Label
            {
                Text      = "Свойства",
                Font      = new Font(SystemFonts.DefaultFont.FontFamily, 10, FontStyle.Bold),
                Dock      = DockStyle.Top,
                Height    = 28,
                BackColor = Color.Transparent
            };

            var lblUnit = new Label { Text = "Единицы:", Dock = DockStyle.Fill };
            _cmbUnit.Items.AddRange(new object[] { "мм", "см", "м" });
            _cmbUnit.SelectedIndex = 0;
            _cmbUnit.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbUnit.Dock          = DockStyle.Fill;
            _cmbUnit.SelectedIndexChanged += (_, _) =>
            {
                UnitChanged?.Invoke(this, EventArgs.Empty);
            };

            AddProp(layout, "Ширина:",    _valWidth);
            AddProp(layout, "Высота:",    _valHeight);
            AddProp(layout, "Площадь:",   _valArea);
            AddProp(layout, "Периметр:",  _valPerimeter);
            AddProp(layout, "Точек:",     _valPoints);
            AddProp(layout, "Масштаб:",   _valCalib);

            // Единицы в верх
            var unitRow = new Panel { Dock = DockStyle.Top, Height = 30 };
            unitRow.Controls.Add(_cmbUnit);
            unitRow.Controls.Add(lblUnit);

            Controls.Add(layout);
            Controls.Add(unitRow);
            Controls.Add(title);

            Clear();
        }

        // ── Публичное обновление ──────────────────────────────────────
        public void Update(ContourModel? contour, CalibrationService calib, MeasurementUnit unit)
        {
            _valCalib.Text = calib.IsCalibrated
                ? $"1px={calib.Current!.MillimetersPerPixel:0.####}мм"
                : "—";

            if (contour is null || contour.Points.Count < 3)
            {
                Clear(keepCalib: true);
                return;
            }

            _valPoints.Text = contour.Points.Count.ToString("N0");

            if (calib.IsCalibrated)
            {
                double mpp = calib.Current!.MillimetersPerPixel;
                double wMm = contour.Bounds.Width  * mpp;
                double hMm = contour.Bounds.Height * mpp;
                double aMm = contour.AreaPixels     * mpp * mpp;
                double pMm = contour.PerimeterPixels * mpp;

                _valWidth.Text     = UnitHelper.Format(wMm, unit);
                _valHeight.Text    = UnitHelper.Format(hMm, unit);
                _valArea.Text      = FormatArea(aMm, unit);
                _valPerimeter.Text = UnitHelper.Format(pMm, unit);
            }
            else
            {
                _valWidth.Text     = $"{contour.Bounds.Width:0} px";
                _valHeight.Text    = $"{contour.Bounds.Height:0} px";
                _valArea.Text      = $"{contour.AreaPixels:N0} px²";
                _valPerimeter.Text = $"{contour.PerimeterPixels:N0} px";
            }
        }

        public void Clear(bool keepCalib = false)
        {
            _valWidth.Text     = "—";
            _valHeight.Text    = "—";
            _valArea.Text      = "—";
            _valPerimeter.Text = "—";
            _valPoints.Text    = "—";
            if (!keepCalib) _valCalib.Text = "—";
        }

        // ── Вспомогательные ──────────────────────────────────────────
        private static string FormatArea(double mm2, MeasurementUnit unit) => unit switch
        {
            MeasurementUnit.Cm => $"{mm2 / 100.0:0.###} см²",
            MeasurementUnit.M  => $"{mm2 / 1_000_000.0:0.######} м²",
            _                  => $"{mm2:0.###} мм²"
        };

        private static Label MakeValue() => new()
        {
            AutoSize  = false,
            Dock      = DockStyle.Fill,
            Height    = 24,
            TextAlign = System.Drawing.ContentAlignment.MiddleRight,
            Font      = new Font(SystemFonts.DefaultFont.FontFamily, 9f, FontStyle.Bold)
        };

        private static void AddProp(TableLayoutPanel t, string caption, Label value)
        {
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            var lbl = new Label
            {
                Text      = caption,
                Dock      = DockStyle.Fill,
                Height    = 24,
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            };
            t.Controls.Add(lbl);
            t.Controls.Add(value);
        }
    }
}
