using System.Drawing;
using TemplateScanner.Core;

namespace TemplateScanner.UI
{
    public sealed class AccuracyTestDialog : Form
    {
        private readonly NumericUpDown _nudX = new();
        private readonly NumericUpDown _nudY = new();
        private readonly NumericUpDown _nudNominal = new();
        private readonly Label _lblResult = new();
        private readonly Button _btnCalc   = new();
        private readonly Button _btnApply  = new();
        private readonly Button _btnCancel = new();

        public AccuracyTestResult? Result { get; private set; }
        public bool ApplyCorrection { get; private set; }

        public AccuracyTestDialog(double nominalMm = 1000)
        {
            Text            = "Тест точности калибровки";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition   = FormStartPosition.CenterParent;
            MaximizeBox     = false; MinimizeBox = false;
            ClientSize      = new Size(420, 400);
            Padding         = new Padding(16);

            var layout = new TableLayoutPanel
            {
                Dock        = DockStyle.Fill,
                ColumnCount = 2,
                RowCount    = 8,
                AutoSize    = true
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));

            var info = new Label
            {
                Text = "Вырежьте квадрат из DXF, измерьте штангенциркулем\nи введите реальные значения сторон X и Y.",
                AutoSize    = false,
                Height      = 50,
                Dock        = DockStyle.Top,
                ForeColor   = SystemColors.GrayText
            };

            ConfigNud(_nudNominal, 10, 5000, (decimal)nominalMm, 1);
            ConfigNud(_nudX,       1,  5000, (decimal)nominalMm, 2);
            ConfigNud(_nudY,       1,  5000, (decimal)nominalMm, 2);

            _lblResult.AutoSize = false;
            _lblResult.Height   = 120;
            _lblResult.Dock     = DockStyle.Top;
            _lblResult.Font     = new Font(Font.FontFamily, 9.5f);

            _btnCalc.Text  = "Рассчитать";
            _btnCalc.Dock  = DockStyle.Top;
            _btnCalc.Height = 36;

            _btnApply.Text    = "Применить коррекцию";
            _btnApply.Dock    = DockStyle.Top;
            _btnApply.Height  = 36;
            _btnApply.Enabled = false;

            _btnCancel.Text    = "Закрыть";
            _btnCancel.Dock    = DockStyle.Top;
            _btnCancel.Height  = 36;
            _btnCancel.DialogResult = DialogResult.Cancel;

            AddRow(layout, new Label { Text = "Номинальный размер, мм:", Dock = DockStyle.Fill }, _nudNominal);
            AddRow(layout, new Label { Text = "Измеренная сторона X, мм:", Dock = DockStyle.Fill }, _nudX);
            AddRow(layout, new Label { Text = "Измеренная сторона Y, мм:", Dock = DockStyle.Fill }, _nudY);

            Controls.Add(layout);

            var panel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 340
            };
            panel.Controls.Add(_btnCancel);
            panel.Controls.Add(_btnApply);
            panel.Controls.Add(_btnCalc);
            panel.Controls.Add(_lblResult);
            panel.Controls.Add(info);
            Controls.Add(panel);

            _btnCalc.Click   += OnCalc;
            _btnApply.Click  += OnApply;
            _btnCancel.Click += (_, _) => Close();
        }

        private void OnCalc(object? s, EventArgs e)
        {
            var svc = new CalibrationService();
            Result = svc.TestAccuracy(
                (double)_nudNominal.Value,
                (double)_nudX.Value,
                (double)_nudY.Value);

            string ok = Result.IsWithinTolerance ? "✔ В допуске ±1 мм" : "✖ ПРЕВЫШЕН допуск ±1 мм";
            _lblResult.ForeColor = Result.IsWithinTolerance ? Color.Green : Color.Red;
            _lblResult.Text =
                $"{ok}\r\n\r\n" +
                $"Ошибка X: {Result.ErrorX:+0.###;-0.###;0} мм\r\n" +
                $"Ошибка Y: {Result.ErrorY:+0.###;-0.###;0} мм\r\n" +
                $"Коэффициент коррекции: {Result.CorrectionK:0.######}\r\n\r\n" +
                (!Result.IsWithinTolerance
                    ? "Нажмите «Применить коррекцию» чтобы скорректировать масштаб."
                    : "Калибровка точна, коррекция не требуется.");

            _btnApply.Enabled = !Result.IsWithinTolerance;
        }

        private void OnApply(object? s, EventArgs e)
        {
            ApplyCorrection = true;
            DialogResult    = DialogResult.OK;
            Close();
        }

        private static void ConfigNud(NumericUpDown n, decimal min, decimal max, decimal val, int dec)
        {
            n.Minimum = min; n.Maximum = max; n.Value = val;
            n.DecimalPlaces = dec; n.Dock = DockStyle.Fill;
        }

        private static void AddRow(TableLayoutPanel t, Control left, Control right)
        {
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.Add(left); t.Controls.Add(right);
        }
    }
}
