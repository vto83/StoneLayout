using System.Drawing;
using System.Drawing.Imaging;
using System.Text;
using TemplateScanner.Camera;
using TemplateScanner.Core;
using TemplateScanner.Export;
using TemplateScanner.UI;

namespace TemplateScanner
{
    public partial class Form1 : Form
    {
        // ── Сервисы ───────────────────────────────────────────────────
        private readonly CalibrationService _calib   = new();
        private readonly ProjectService     _project = new();
        private readonly CaptureDevice      _camera;

        // ── Состояние ─────────────────────────────────────────────────
        private Bitmap?          _sourceImage;
        private Bitmap?          _renderedImage;
        private ContourModel?    _contour;
        private MeasurementModel _measurement  = new();
        private List<PointF>     _calibPoints  = new();
        private bool             _calibMode;
        private bool             _measureMode;
        private bool             _contourEditMode;
        private bool             _showGrid;
        private bool             _draggingWhole;
        private int              _dragIdx = -1;
        private PointF           _lastDrag;
        private string           _projectPath = "";
        private DxfVersion       _dxfVersion  = DxfVersion.R2000;

        // ── UI ────────────────────────────────────────────────────────
        private readonly PropertiesPanel _propsPanel = new();
        private readonly Button btnOpenImage       = new();
        private readonly Button btnOpenCamera      = new();
        private readonly Button btnCaptureCamera   = new();
        private readonly Button btnResetShot       = new();
        private readonly Button btnStartCalib      = new();
        private readonly Button btnSaveCalib       = new();
        private readonly Button btnMeasure         = new();
        private readonly Button btnDetectContour   = new();
        private readonly Button btnEditContour     = new();
        private readonly Button btnSaveDxf         = new();
        private readonly Button btnSaveSvg         = new();
        private readonly Button btnSavePng         = new();
        private readonly Button btnSaveProject     = new();
        private readonly Button btnOpenProject     = new();
        private readonly Button btnTestAccuracy    = new();
        private readonly Button btnExportTestDxf   = new();
        private readonly Button btnToggleGrid      = new();
        private readonly NumericUpDown nudReference = new();
        private readonly NumericUpDown nudThreshold = new();
        private readonly NumericUpDown nudMinArea   = new();
        private readonly CheckBox chkDarkObject    = new();
        private readonly Label lblCalibState       = new();
        private readonly Label lblResult           = new();

        public Form1()
        {
            InitializeComponent();
            _camera = new CaptureDevice(pictureMain);
            BuildLeftPanel();
            BuildRightPanel();
            WireMenu();
            _calib.CalibrationChanged += (_, _) => RefreshAll();
            _propsPanel.UnitChanged   += (_, _) => RefreshAll();
            _calib.TryLoad();
            SetStatus(_calib.IsCalibrated
                ? "Калибровка загружена: " + _calib.PrecisionHint()
                : "Загрузите фото или откройте проект .tsp");
        }

        // ── Построение левой панели ───────────────────────────────────
        private void BuildLeftPanel()
        {
            panelMenu.Controls.Clear();
            panelMenu.Padding   = new Padding(10);
            panelMenu.BackColor = Color.FromArgb(238, 242, 246);
            statusStrip1.Dock   = DockStyle.Bottom;
            panelMenu.Controls.Add(statusStrip1);

            var layout = new TableLayoutPanel
            {
                Dock        = DockStyle.Fill,
                ColumnCount = 1,
                AutoScroll  = true,
                Padding     = new Padding(0, 0, 0, 8)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            // Заголовок
            AddRow(layout, Label("TemplateScanner", 12, FontStyle.Bold, 30));
            AddRow(layout, Label("Снимок → контур → DXF", 8.5f, FontStyle.Italic, 22));

            // Фото / Камера
            AddRow(layout, Separator("📷 Изображение"));
            Btn(btnOpenImage,     "Открыть фото…");
            Btn(btnOpenProject,   "Открыть проект .tsp…");
            Btn(btnOpenCamera,    "Включить камеру");
            Btn(btnCaptureCamera, "Снимок с камеры");
            Btn(btnResetShot,     "Сбросить снимок");
            foreach (var b in new[]{btnOpenImage,btnOpenProject,btnOpenCamera,
                                    btnCaptureCamera,btnResetShot})
                AddRow(layout, b);

            // Калибровка
            AddRow(layout, Separator("📐 Калибровка"));
            var lblRef = Label("Эталонное расстояние, мм:", 9f, FontStyle.Regular, 20);
            ConfigNud(nudReference, 0.1m, 100000m, 100m, 1);
            lblCalibState.AutoSize = false;
            lblCalibState.Height   = 46;
            lblCalibState.Dock     = DockStyle.Top;
            lblCalibState.Font     = new Font(Font.FontFamily, 9f, FontStyle.Bold);
            Btn(btnStartCalib,    "Калибровать по 2 точкам");
            Btn(btnSaveCalib,     "Сохранить калибровку");
            Btn(btnTestAccuracy,  "Тест точности…");
            Btn(btnExportTestDxf, "Создать тест-квадрат DXF");
            Btn(btnToggleGrid,    "Показать сетку");
            foreach (var c in new Control[]{lblRef, nudReference, btnStartCalib,
                                            btnSaveCalib, lblCalibState,
                                            btnTestAccuracy, btnExportTestDxf, btnToggleGrid})
                AddRow(layout, c);

            // Контур
            AddRow(layout, Separator("✏ Контур"));
            var lblThr = Label("Порог яркости (0–255):", 9f, FontStyle.Regular, 20);
            ConfigNud(nudThreshold, 0, 255, 128, 0);
            var lblMin = Label("Мин. площадь, пикс.:", 9f, FontStyle.Regular, 20);
            ConfigNud(nudMinArea, 10, 100_000_000, 500, 0);
            chkDarkObject.Text    = "Объект темнее фона";
            chkDarkObject.AutoSize = true;
            chkDarkObject.Margin  = new Padding(0, 6, 0, 6);
            Btn(btnDetectContour, "Найти контур");
            Btn(btnEditContour,   "Редактировать контур");
            Btn(btnMeasure,       "Измерить длину / угол");
            foreach (var c in new Control[]{lblThr, nudThreshold, lblMin, nudMinArea,
                                            chkDarkObject, btnDetectContour,
                                            btnEditContour, btnMeasure})
                AddRow(layout, c);

            // Экспорт
            AddRow(layout, Separator("📄 Экспорт"));
            Btn(btnSaveDxf,     "Сохранить DXF…");
            Btn(btnSaveSvg,     "Сохранить SVG…");
            Btn(btnSavePng,     "Сохранить PNG…");
            Btn(btnSaveProject, "Сохранить проект .tsp…");
            foreach (var b in new[]{btnSaveDxf,btnSaveSvg,btnSavePng,btnSaveProject})
                AddRow(layout, b);

            // Лог
            AddRow(layout, Separator("ℹ Информация"));
            lblResult.AutoSize  = false;
            lblResult.Dock      = DockStyle.Top;
            lblResult.Height    = 180;
            lblResult.Font      = new Font(Font.FontFamily, 9f);
            AddRow(layout, lblResult);

            panelMenu.Controls.Add(layout);
            panelMenu.Controls.SetChildIndex(layout, 0);

            // События
            btnOpenImage.Click      += (_, _) => OpenImage();
            btnOpenProject.Click    += (_, _) => OpenProject();
            btnOpenCamera.Click     += (_, _) => StartCamera();
            btnCaptureCamera.Click  += (_, _) => CaptureFromCamera();
            btnResetShot.Click      += (_, _) => ResetShot();
            btnStartCalib.Click     += (_, _) => StartCalibration();
            btnSaveCalib.Click      += (_, _) => DoSaveCalibration();
            btnTestAccuracy.Click   += (_, _) => RunAccuracyTest();
            btnExportTestDxf.Click  += (_, _) => ExportTestSquare();
            btnToggleGrid.Click     += (_, _) => ToggleGrid();
            btnDetectContour.Click  += (_, _) => DetectContour();
            btnEditContour.Click    += (_, _) => ToggleContourEdit();
            btnMeasure.Click        += (_, _) => StartMeasurement();
            btnSaveDxf.Click        += (_, _) => SaveDxf();
            btnSaveSvg.Click        += (_, _) => SaveSvg();
            btnSavePng.Click        += (_, _) => SavePng();
            btnSaveProject.Click    += (_, _) => SaveProject();

            pictureMain.MouseClick += PicClick;
            pictureMain.MouseDown  += PicDown;
            pictureMain.MouseMove  += PicMove;
            pictureMain.MouseUp    += PicUp;
            pictureMain.Resize     += (_, _) => _camera.Resize();

            // Правый клик по изображению — меню редактора
            pictureMain.MouseUp += PicContextMenu;
        }

        private void BuildRightPanel()
        {
            Controls.Add(_propsPanel);
            _propsPanel.BringToFront();
        }

        // ── Меню ──────────────────────────────────────────────────────
        private void WireMenu()
        {
            Text = "StoneLayout  •  Лекала камня";
            menuStrip1.Items.Add("Раскладка на камне…", null, (_,_) => {
                if (!_calib.IsCalibrated || _contour == null || _contour.Points.Count < 3) {
                    MessageBox.Show("Откалибруйте фото лекала и найдите контур."); return;
                }
                using var file = new OpenFileDialog { Title="Фото плиты, обрезанное по краям", Filter="Фото|*.jpg;*.jpeg;*.png;*.bmp" };
                if(file.ShowDialog()!=DialogResult.OK) return;
                try {
                    using var photo = new Bitmap(file.FileName);
                    using var layout = new StoneWindow(photo, _contour.Points.Select(p=>new PointF((float)_calib.ToMm(p.X),(float)_calib.ToMm(p.Y))).ToArray());
                    layout.ShowDialog(this);
                } catch(Exception ex){MessageBox.Show(ex.Message);}
            });
            // Файл
            файлToolStripMenuItem.DropDownItems.Clear();
            файлToolStripMenuItem.DropDownItems.Add("Открыть фото…",     null, (_, _) => OpenImage());
            файлToolStripMenuItem.DropDownItems.Add("Открыть проект .tsp…", null, (_, _) => OpenProject());
            файлToolStripMenuItem.DropDownItems.Add("Сохранить проект…", null, (_, _) => SaveProject());
            файлToolStripMenuItem.DropDownItems.Add("-");
            файлToolStripMenuItem.DropDownItems.Add("Сохранить DXF…",    null, (_, _) => SaveDxf());
            файлToolStripMenuItem.DropDownItems.Add("Сохранить SVG…",    null, (_, _) => SaveSvg());
            файлToolStripMenuItem.DropDownItems.Add("Сохранить PNG…",    null, (_, _) => SavePng());
            файлToolStripMenuItem.DropDownItems.Add("-");
            файлToolStripMenuItem.DropDownItems.Add("Выход",             null, (_, _) => Close());

            // Камера
            камераToolStripMenuItem.DropDownItems.Clear();
            камераToolStripMenuItem.DropDownItems.Add("Включить камеру",   null, (_, _) => StartCamera());
            камераToolStripMenuItem.DropDownItems.Add("Снимок с камеры",   null, (_, _) => CaptureFromCamera());

            // Калибровка
            калибровкаToolStripMenuItem.DropDownItems.Clear();
            калибровкаToolStripMenuItem.DropDownItems.Add("Калибровать по 2 точкам", null, (_, _) => StartCalibration());
            калибровкаToolStripMenuItem.DropDownItems.Add("Сохранить калибровку",    null, (_, _) => DoSaveCalibration());
            калибровкаToolStripMenuItem.DropDownItems.Add("Тест точности…",          null, (_, _) => RunAccuracyTest());
            калибровкаToolStripMenuItem.DropDownItems.Add("Создать тест-квадрат DXF", null, (_, _) => ExportTestSquare());

            // Контур
            контурToolStripMenuItem.DropDownItems.Clear();
            контурToolStripMenuItem.DropDownItems.Add("Найти контур",        null, (_, _) => DetectContour());
            контурToolStripMenuItem.DropDownItems.Add("Редактировать контур", null, (_, _) => ToggleContourEdit());
            контурToolStripMenuItem.DropDownItems.Add("Измерить длину/угол",  null, (_, _) => StartMeasurement());

            // DXF
            dXFToolStripMenuItem.DropDownItems.Clear();
            var r12 = new ToolStripMenuItem("DXF R12")   { Tag = DxfVersion.R12 };
            var r2k = new ToolStripMenuItem("DXF 2000")  { Tag = DxfVersion.R2000, Checked = true };
            var r18 = new ToolStripMenuItem("DXF 2018")  { Tag = DxfVersion.R2018 };
            foreach (var item in new[] { r12, r2k, r18 })
            {
                item.Click += (s, _) =>
                {
                    _dxfVersion = (DxfVersion)((ToolStripMenuItem)s!).Tag!;
                    r12.Checked = _dxfVersion == DxfVersion.R12;
                    r2k.Checked = _dxfVersion == DxfVersion.R2000;
                    r18.Checked = _dxfVersion == DxfVersion.R2018;
                };
                dXFToolStripMenuItem.DropDownItems.Add(item);
            }
            dXFToolStripMenuItem.DropDownItems.Add("-");
            dXFToolStripMenuItem.DropDownItems.Add("Сохранить DXF…", null, (_, _) => SaveDxf());
            dXFToolStripMenuItem.DropDownItems.Add("Сохранить SVG…", null, (_, _) => SaveSvg());

            // Настройки
            настройкиToolStripMenuItem.DropDownItems.Clear();
            настройкиToolStripMenuItem.DropDownItems.Add("Показать/скрыть сетку", null, (_, _) => ToggleGrid());

            // Помощь
            помощьToolStripMenuItem.DropDownItems.Clear();
            помощьToolStripMenuItem.DropDownItems.Add("О программе", null, (_, _) => AboutDialog());
        }

        // ── Изображение ───────────────────────────────────────────────
        private void OpenImage()
        {
            using var dlg = new OpenFileDialog
            {
                Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp;*.tif;*.tiff|Все файлы|*.*",
                Title  = "Открыть фото"
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            LoadImage(dlg.FileName);
        }

        private void LoadImage(string path)
        {
            StopCamera();
            using var tmp = new Bitmap(path);
            SetSourceImage(new Bitmap(tmp));
            SetStatus($"Фото загружено: {_sourceImage!.Width} × {_sourceImage.Height} px");
        }

        private void SetSourceImage(Bitmap bmp)
        {
            _sourceImage?.Dispose();
            _sourceImage = bmp;
            _contour     = null;
            _calibPoints.Clear();
            _measurement = new();
            _calibMode   = false;
            _measureMode = false;
            SetContourEditMode(false);
            RefreshAll();
        }

        private void ResetShot()
        {
            StopCamera();
            _sourceImage?.Dispose();
            _renderedImage?.Dispose();
            _sourceImage   = null;
            _renderedImage = null;
            _contour       = null;
            _calibPoints.Clear();
            _measurement   = new();
            _calibMode     = false;
            _measureMode   = false;
            SetContourEditMode(false);
            pictureMain.Image = null;
            _propsPanel.Clear();
            lblResult.Text = "Снимок сброшен. Калибровка сохранена.";
            SetStatus("Снимок сброшен.");
        }

        // ── Камера ────────────────────────────────────────────────────
        private void StartCamera()
        {
            if (_camera.IsOpen) { SetStatus("Камера уже включена."); return; }
            pictureMain.Image = null;
            if (!_camera.Open())
            {
                MessageBox.Show(this,
                    "Не удалось подключиться к камере.\nПроверьте, что камера свободна и доступна Windows.",
                    "Камера", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            else SetStatus("Камера включена. Нажмите «Снимок с камеры».");
        }

        private void CaptureFromCamera()
        {
            if (!_camera.IsOpen) StartCamera();
            if (!_camera.IsOpen) return;
            var bmp = _camera.Capture();
            if (bmp is null)
            {
                MessageBox.Show(this, "Камера не передала изображение.",
                    "Камера", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            SetSourceImage(bmp);
            StopCamera();
            SetStatus($"Снимок: {_sourceImage!.Width} × {_sourceImage.Height} px");
        }

        private void StopCamera() => _camera.Close();

        // ── Проект .tsp ───────────────────────────────────────────────
        private void OpenProject()
        {
            using var dlg = new OpenFileDialog
            {
                Filter = ProjectService.ExtensionFilter,
                Title  = "Открыть проект"
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                var (img, contour, calib, notes) = _project.Load(dlg.FileName);
                if (img != null) SetSourceImage(img);
                _contour = contour;
                if (calib != null)
                {
                    // Загружаем калибровку из проекта, но не перезаписываем глобальную
                    // (отдельный метод в сервисе)
                }
                _projectPath = dlg.FileName;
                lblResult.Text = $"Проект открыт.\r\n{notes}";
                RefreshAll();
                SetStatus($"Проект загружен: {Path.GetFileName(dlg.FileName)}");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Ошибка загрузки проекта:\r\n{ex.Message}",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveProject()
        {
            var path = _projectPath;
            if (string.IsNullOrEmpty(path))
            {
                using var dlg = new SaveFileDialog
                {
                    Filter   = ProjectService.ExtensionFilter,
                    FileName = "project.tsp",
                    Title    = "Сохранить проект"
                };
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                path = dlg.FileName;
            }
            try
            {
                _project.Save(path, _sourceImage, _contour, _calib.Current);
                _projectPath = path;
                SetStatus($"Проект сохранён: {Path.GetFileName(path)}");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Ошибка сохранения:\r\n{ex.Message}",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ── Калибровка ────────────────────────────────────────────────
        private void StartCalibration()
        {
            if (_sourceImage is null)
            {
                MessageBox.Show(this,
                    "Сначала сделайте снимок или откройте фото.",
                    "Калибровка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _calibPoints.Clear();
            _calibMode   = true;
            _measureMode = false;
            SetContourEditMode(false);
            RenderOverlay();
            SetStatus("Калибровка: кликните начало эталона.");
            lblResult.Text =
                "Калибровка активна.\r\n\r\n" +
                "1. Введите реальную длину эталона выше.\r\n" +
                "2. Кликните первую точку (начало линейки).\r\n" +
                "3. Кликните вторую точку (конец).";
        }

        private void DoSaveCalibration()
        {
            if (!_calib.IsCalibrated)
            {
                MessageBox.Show(this, "Сначала выполните калибровку.",
                    "Калибровка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                _calib.Save();
                MessageBox.Show(this, "Калибровка сохранена.",
                    "Калибровка", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Ошибка: {ex.Message}",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RunAccuracyTest()
        {
            if (!_calib.IsCalibrated)
            {
                MessageBox.Show(this, "Сначала выполните калибровку.",
                    "Тест точности", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            using var dlg = new AccuracyTestDialog();
            if (dlg.ShowDialog(this) == DialogResult.OK && dlg.ApplyCorrection && dlg.Result != null)
            {
                _calib.ApplyCorrection(dlg.Result.CorrectionK);
                _calib.Save();
                SetStatus($"Коррекция применена: K={dlg.Result.CorrectionK:0.######}. Калибровка сохранена.");
                RefreshAll();
            }
        }

        private void ExportTestSquare()
        {
            using var dlg = new SaveFileDialog
            {
                Filter   = "DXF файл|*.dxf",
                FileName = "test_1000x1000mm.dxf",
                Title    = "Сохранить тест-квадрат DXF"
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            File.WriteAllText(dlg.FileName, DxfExporter.BuildTestSquare(), Encoding.ASCII);
            MessageBox.Show(this,
                "Тест-квадрат 1000×1000 мм сохранён.\r\n\r\n" +
                "Распечатайте или вырежьте, измерьте стороны штангенциркулем,\r\n" +
                "затем запустите «Тест точности» и введите реальные значения.",
                "Тест-квадрат", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ToggleGrid()
        {
            _showGrid = !_showGrid;
            btnToggleGrid.Text = _showGrid ? "Скрыть сетку" : "Показать сетку";
            RenderOverlay();
        }

        // ── Поиск контура ─────────────────────────────────────────────
        private void DetectContour()
        {
            if (_sourceImage is null)
            {
                MessageBox.Show(this, "Сначала откройте фото.", "Контур",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Cursor = Cursors.WaitCursor;
            SetContourEditMode(false);
            SetStatus("Ищу контур…");
            Application.DoEvents();

            try
            {
                // Нормализация яркости перед поиском
                using var normalized = ContourEngine.NormalizeBrightness(_sourceImage);
                var result = ContourEngine.FindLargestComponent(
                    normalized,
                    (byte)nudThreshold.Value,
                    chkDarkObject.Checked,
                    (int)nudMinArea.Value);

                if (result.Points.Count == 0)
                {
                    _contour = null;
                    lblResult.Text = "Контур не найден.\r\nИзмените порог яркости или мин. площадь.";
                    SetStatus("Контур не найден.");
                    RenderOverlay();
                    return;
                }

                _contour = new ContourModel
                {
                    Points     = result.Points,
                    Bounds     = result.Bounds,
                    AreaPixels = result.AreaPixels
                };
                _contour.RecalcPerimeter();
                RefreshAll();
                SetStatus($"Контур найден: {_contour.Points.Count:N0} точек.");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        // ── Редактирование контура ────────────────────────────────────
        private void ToggleContourEdit()
        {
            if (!_contourEditMode && (_contour is null || _contour.Points.Count < 3))
            {
                MessageBox.Show(this, "Сначала найдите контур.",
                    "Редактирование", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            SetContourEditMode(!_contourEditMode);
            if (_contourEditMode)
            {
                _calibMode   = false;
                _measureMode = false;
                lblResult.Text =
                    "Редактирование контура:\r\n" +
                    "• Тяните оранжевую точку — перемещает точку.\r\n" +
                    "• Тяните внутрь контура — двигает весь контур.\r\n" +
                    "• Правый клик на контуре — добавить/удалить точку.\r\n" +
                    "• Нажмите кнопку снова — выйти из режима.";
                SetStatus("Редактирование контура. Тяните точки или весь контур.");
            }
            else
            {
                _contour?.RecalcBounds();
                _contour?.RecalcPerimeter();
                RefreshAll();
                SetStatus("Редактирование завершено.");
            }
            RenderOverlay();
        }

        private void SetContourEditMode(bool on)
        {
            _contourEditMode = on && _contour is not null && _contour.Points.Count >= 3;
            _draggingWhole   = false;
            _dragIdx         = -1;
            btnEditContour.Text       = _contourEditMode ? "Закончить правку" : "Редактировать контур";
            pictureMain.Cursor        = _contourEditMode ? Cursors.Hand : Cursors.Default;
        }

        // ── Правый клик — добавить/удалить точку контура ─────────────
        private void PicContextMenu(object? s, MouseEventArgs e)
        {
            if (!_contourEditMode || e.Button != MouseButtons.Right || _sourceImage is null) return;
            var ip = CoordTransform.ClientToImage(e.Location, _sourceImage, pictureMain);
            if (ip is null) return;

            int nearest = FindNearestContourIdx(ip.Value);
            var menu    = new ContextMenuStrip();

            if (nearest >= 0)
            {
                menu.Items.Add("Удалить точку", null, (_, _) =>
                {
                    if (_contour!.Points.Count > 3)
                    {
                        _contour.Points.RemoveAt(nearest);
                        _contour.RecalcBounds(); _contour.RecalcPerimeter();
                        RefreshAll();
                    }
                });
            }

            // Добавить точку между ближайшими двумя
            menu.Items.Add("Добавить точку здесь", null, (_, _) =>
            {
                if (_contour is null) return;
                int insIdx = FindBestInsertIndex(ip.Value);
                _contour.Points.Insert(insIdx, ip.Value);
                _contour.RecalcBounds(); _contour.RecalcPerimeter();
                RefreshAll();
            });

            menu.Show(pictureMain, e.Location);
        }

        private int FindBestInsertIndex(PointF p)
        {
            if (_contour is null || _contour.Points.Count < 2) return 0;
            int   best = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < _contour.Points.Count; i++)
            {
                var a = _contour.Points[i];
                var b = _contour.Points[(i + 1) % _contour.Points.Count];
                float mx = (a.X + b.X) / 2, my = (a.Y + b.Y) / 2;
                float dx = p.X - mx, dy = p.Y - my;
                float d = dx * dx + dy * dy;
                if (d < bestDist) { bestDist = d; best = i + 1; }
            }
            return best;
        }

        // ── Измерение ─────────────────────────────────────────────────
        private void StartMeasurement()
        {
            if (_sourceImage is null)
            {
                MessageBox.Show(this, "Сначала откройте фото.", "Измерение",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _measurement = new();
            _measureMode = true;
            _calibMode   = false;
            SetContourEditMode(false);
            RenderOverlay();
            SetStatus("Кликните 2 точки для измерения.");
        }

        // ── Мышь по PictureBox ────────────────────────────────────────
        private void PicClick(object? s, MouseEventArgs e)
        {
            if (_sourceImage is null) return;
            if (e.Button != MouseButtons.Left) return;
            var ip = CoordTransform.ClientToImage(e.Location, _sourceImage, pictureMain);
            if (ip is null) return;

            if (_calibMode)
            {
                _calibPoints.Add(ip.Value);
                if (_calibPoints.Count == 1)
                    SetStatus("Первая точка. Кликните вторую.");
                else if (_calibPoints.Count == 2)
                {
                    try
                    {
                        var data = _calib.CalibrateByTwoPoints(
                            _calibPoints[0], _calibPoints[1],
                            (double)nudReference.Value);
                        _calibMode = false;
                        SetStatus("Калибровка выполнена и сохранена. " + _calib.PrecisionHint());
                        _calib.Save();
                        lblResult.Text =
                            $"Калибровка готова.\r\n" +
                            $"Эталон: {data.ReferenceMillimeters:0.###} мм\r\n" +
                            $"На снимке: {data.PixelDistance:0.##} px\r\n" +
                            $"Масштаб: {data.MillimetersPerPixel:0.#####} мм/px";
                        RefreshAll();
                    }
                    catch (Exception ex)
                    {
                        _calibPoints.Clear();
                        SetStatus($"Ошибка: {ex.Message}");
                    }
                }
                RenderOverlay();
                return;
            }

            if (_measureMode)
            {
                if (!_measurement.A.HasValue)     _measurement.A = ip.Value;
                else if (!_measurement.B.HasValue) { _measurement.B = ip.Value; _measureMode = false; }
                RenderOverlay();
                if (_measurement.IsComplete)
                {
                    var unit = _propsPanel.SelectedUnit;
                    double dist = _measurement.PixelDistance();
                    string len  = _calib.FormatLength(dist, unit);
                    lblResult.Text =
                        $"Измерение: {len}\r\n" +
                        $"Угол: {_measurement.AngleDeg():0.##}°\r\n\r\n" +
                        lblResult.Text;
                    SetStatus("Измерение готово.");
                }
                else SetStatus("Кликните вторую точку.");
            }
        }

        private void PicDown(object? s, MouseEventArgs e)
        {
            if (!_contourEditMode || _sourceImage is null || e.Button != MouseButtons.Left) return;
            var ip = CoordTransform.ClientToImage(e.Location, _sourceImage, pictureMain);
            if (ip is null) return;
            _dragIdx = FindNearestContourIdx(ip.Value);
            _draggingWhole = _dragIdx < 0 && IsInsideContour(ip.Value);
            _lastDrag = ip.Value;
            if (_dragIdx >= 0 || _draggingWhole) pictureMain.Capture = true;
        }

        private void PicUp(object? s, MouseEventArgs e)
        {
            if (!_contourEditMode) return;
            if (_dragIdx >= 0 || _draggingWhole)
            {
                _contour?.RecalcBounds(); _contour?.RecalcPerimeter();
                RefreshAll();
            }
            _dragIdx = -1; _draggingWhole = false;
            pictureMain.Capture = false;
        }

        private void PicMove(object? s, MouseEventArgs e)
        {
            if (_sourceImage is null) return;
            var ip = CoordTransform.ClientToImage(e.Location, _sourceImage, pictureMain);
            if (ip is null) return;

            if (ip.HasValue)
            {
                lblX.Text = $"X = {ip.Value.X:0}";
                lblY.Text = $"Y = {ip.Value.Y:0}";
            }

            if (!_contourEditMode || _contour is null) return;

            if (e.Button == MouseButtons.Left && (_dragIdx >= 0 || _draggingWhole))
            {
                var delta = new PointF(ip.Value.X - _lastDrag.X, ip.Value.Y - _lastDrag.Y);
                if (delta.X != 0 || delta.Y != 0)
                {
                    MoveContourSelection(delta);
                    _lastDrag = ip.Value;
                    RenderOverlay();
                }
                return;
            }

            pictureMain.Cursor = FindNearestContourIdx(ip.Value) >= 0
                ? Cursors.SizeAll
                : IsInsideContour(ip.Value) ? Cursors.Hand : Cursors.Default;
        }

        private void MoveContourSelection(PointF d)
        {
            if (_contour is null || _sourceImage is null) return;
            if (_dragIdx >= 0)
            {
                var pt = _contour.Points[_dragIdx];
                _contour.Points[_dragIdx] = new PointF(
                    Math.Clamp(pt.X + d.X, 0, _sourceImage.Width),
                    Math.Clamp(pt.Y + d.Y, 0, _sourceImage.Height));
            }
            else if (_draggingWhole)
            {
                float minX = _contour.Points.Min(p => p.X);
                float minY = _contour.Points.Min(p => p.Y);
                float maxX = _contour.Points.Max(p => p.X);
                float maxY = _contour.Points.Max(p => p.Y);
                float dx = Math.Clamp(d.X, -minX, _sourceImage.Width  - maxX);
                float dy = Math.Clamp(d.Y, -minY, _sourceImage.Height - maxY);
                for (int i = 0; i < _contour.Points.Count; i++)
                    _contour.Points[i] = new PointF(
                        _contour.Points[i].X + dx, _contour.Points[i].Y + dy);
            }
        }

        // ── Геометрические вспомогательные ───────────────────────────
        private int FindNearestContourIdx(PointF p)
        {
            if (_contour is null) return -1;
            float radius = _sourceImage is null ? 10f : _sourceImage.Width / 160f;
            float best = radius * radius;
            int   idx  = -1;
            for (int i = 0; i < _contour.Points.Count; i++)
            {
                float dx = _contour.Points[i].X - p.X;
                float dy = _contour.Points[i].Y - p.Y;
                float d  = dx * dx + dy * dy;
                if (d <= best) { best = d; idx = i; }
            }
            return idx;
        }

        private bool IsInsideContour(PointF p)
        {
            if (_contour is null || _contour.Points.Count < 3) return false;
            bool inside = false;
            var pts = _contour.Points;
            for (int i = 0, j = pts.Count - 1; i < pts.Count; j = i++)
            {
                var a = pts[i]; var b = pts[j];
                if (a.Y > p.Y != b.Y > p.Y &&
                    p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X)
                    inside = !inside;
            }
            return inside;
        }

        // ── Экспорт ───────────────────────────────────────────────────
        private void SaveDxf()
        {
            if (_contour is null || _contour.Points.Count < 3)
            {
                Warn("Сначала найдите контур.", "DXF"); return;
            }
            using var dlg = new SaveFileDialog
                { Filter = "DXF|*.dxf", FileName = "contour.dxf" };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            string name = Path.GetFileNameWithoutExtension(dlg.FileName);
            File.WriteAllText(dlg.FileName,
                DxfExporter.Build(
                    _contour.Points, _contour.Bounds,
                    _calib.IsCalibrated ? _calib.Current!.MillimetersPerPixel : 1.0,
                    _dxfVersion, name),
                Encoding.ASCII);
            SetStatus($"DXF сохранён ({_dxfVersion}): {Path.GetFileName(dlg.FileName)}");
        }

        private void SaveSvg()
        {
            if (_contour is null || _contour.Points.Count < 3)
            {
                Warn("Сначала найдите контур.", "SVG"); return;
            }
            using var dlg = new SaveFileDialog
                { Filter = "SVG|*.svg", FileName = "contour.svg" };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            File.WriteAllText(dlg.FileName,
                DxfExporter.BuildSvg(
                    _contour.Points, _contour.Bounds,
                    _calib.IsCalibrated ? _calib.Current!.MillimetersPerPixel : 1.0,
                    Path.GetFileNameWithoutExtension(dlg.FileName)),
                Encoding.UTF8);
            SetStatus("SVG сохранён.");
        }

        private void SavePng()
        {
            if (_renderedImage is null) { Warn("Сначала откройте фото.", "PNG"); return; }
            using var dlg = new SaveFileDialog
                { Filter = "PNG|*.png", FileName = "scan.png" };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            _renderedImage.Save(dlg.FileName, ImageFormat.Png);
            SetStatus("PNG сохранён.");
        }

        // ── Рендер оверлея ────────────────────────────────────────────
        private void RenderOverlay()
        {
            StopCamera();
            if (_sourceImage is null) { pictureMain.Image = null; return; }
            _renderedImage?.Dispose();
            _renderedImage = OverlayRenderer.Render(
                _sourceImage, _contour, _calibPoints, _measurement,
                _contourEditMode, _showGrid, _calib, _propsPanel.SelectedUnit);
            pictureMain.Image = _renderedImage;
        }

        private void RefreshAll()
        {
            RenderOverlay();
            UpdateCalibDisplay();
            _propsPanel.Update(_contour, _calib, _propsPanel.SelectedUnit);
            UpdateResultText();
        }

        private void UpdateCalibDisplay()
        {
            lblScale.Text = _calib.IsCalibrated
                ? $"1 px = {_calib.Current!.MillimetersPerPixel:0.#####} мм"
                : "Масштаб: не задан";
            lblCalibState.Text = _calib.IsCalibrated
                ? $"Калибровка: {_calib.Current!.Method}\r\n{_calib.PrecisionHint()}"
                : "Калибровка: не задана";
        }

        private void UpdateResultText()
        {
            if (_contour is null || _contour.Points.Count < 3) return;
            var sb  = new StringBuilder();
            var u   = _propsPanel.SelectedUnit;
            sb.AppendLine($"Контур: {_contour.Points.Count:N0} точек");
            sb.AppendLine($"Площадь: {_contour.AreaPixels:N0} px²");
            if (_calib.IsCalibrated)
            {
                double mpp = _calib.Current!.MillimetersPerPixel;
                sb.AppendLine($"Ширина:   {UnitHelper.Format(_contour.Bounds.Width  * mpp, u)}");
                sb.AppendLine($"Высота:   {UnitHelper.Format(_contour.Bounds.Height * mpp, u)}");
                sb.AppendLine($"Периметр: {UnitHelper.Format(_contour.PerimeterPixels * mpp, u)}");
                sb.AppendLine($"Площадь:  {UnitHelper.Format(_contour.AreaPixels * mpp * mpp, u)}²");
            }
            lblResult.Text = sb.ToString();
        }

        // ── О программе ───────────────────────────────────────────────
        private void AboutDialog()
        {
            MessageBox.Show(this,
                "TemplateScanner v2.0\r\n\r\n" +
                "Оцифровка выкроек и шаблонов.\r\n" +
                "Снимок → контур → DXF/SVG за 2 минуты.\r\n\r\n" +
                "Форматы экспорта: DXF R12/2000/2018, SVG, PNG, TSP.\r\n" +
                "Слои DXF: CONTOUR, CUT, TEXT, MARKS.",
                "О программе", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // ── Статусная строка ─────────────────────────────────────────
        private void SetStatus(string text) => lblStatus.Text = text;

        private void Warn(string msg, string title) =>
            MessageBox.Show(this, msg, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);

        // ── UI-хелперы ────────────────────────────────────────────────
        private static void Btn(Button b, string text)
        {
            b.Text   = text;
            b.Height = 36;
            b.Dock   = DockStyle.Top;
            b.Margin = new Padding(0, 3, 0, 3);
        }

        private static void ConfigNud(NumericUpDown n,
            decimal min, decimal max, decimal val, int dec)
        {
            n.Minimum = min; n.Maximum = max; n.Value = val;
            n.DecimalPlaces = dec; n.Dock = DockStyle.Top;
            n.Margin = new Padding(0, 2, 0, 6);
            n.ThousandsSeparator = true;
        }

        private static Label Label(string text, float size,
            FontStyle style, int height)
            => new()
            {
                Text      = text,
                Font      = new Font(SystemFonts.DefaultFont.FontFamily, size, style),
                AutoSize  = false,
                Height    = height,
                Dock      = DockStyle.Top
            };

        private static Panel Separator(string text)
        {
            var p = new Panel { Dock = DockStyle.Top, Height = 28, Padding = new Padding(0,10,0,2) };
            p.Controls.Add(new Label
            {
                Text      = text,
                Font      = new Font(SystemFonts.DefaultFont.FontFamily, 8.5f, FontStyle.Bold),
                Dock      = DockStyle.Fill,
                ForeColor = Color.FromArgb(80, 100, 130)
            });
            return p;
        }

        private static void AddRow(TableLayoutPanel t, Control c)
        {
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.Add(c);
        }

        // ── Жизненный цикл формы ─────────────────────────────────────
        private void Form1_Load(object sender, EventArgs e) { }
        private void panelMenu_Paint(object sender, PaintEventArgs e) { }
        private void lblStatus_Click(object sender, EventArgs e) { }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _camera.Close();
            base.OnFormClosing(e);
        }
    }
}

