namespace TemplateScanner
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            menuStrip1                  = new MenuStrip();
            файлToolStripMenuItem        = new ToolStripMenuItem();
            камераToolStripMenuItem      = new ToolStripMenuItem();
            калибровкаToolStripMenuItem  = new ToolStripMenuItem();
            контурToolStripMenuItem      = new ToolStripMenuItem();
            dXFToolStripMenuItem         = new ToolStripMenuItem();
            настройкиToolStripMenuItem   = new ToolStripMenuItem();
            помощьToolStripMenuItem      = new ToolStripMenuItem();
            panelMenu                   = new Panel();
            statusStrip1                = new StatusStrip();
            lblStatus                   = new ToolStripStatusLabel();
            lblScale                    = new ToolStripStatusLabel();
            lblX                        = new ToolStripStatusLabel();
            lblY                        = new ToolStripStatusLabel();
            pictureMain                 = new PictureBox();

            menuStrip1.SuspendLayout();
            panelMenu.SuspendLayout();
            statusStrip1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)pictureMain).BeginInit();
            SuspendLayout();

            // menuStrip1
            menuStrip1.ImageScalingSize = new Size(20, 20);
            menuStrip1.Items.AddRange(new ToolStripItem[]
            {
                файлToolStripMenuItem, камераToolStripMenuItem,
                калибровкаToolStripMenuItem, контурToolStripMenuItem,
                dXFToolStripMenuItem, настройкиToolStripMenuItem,
                помощьToolStripMenuItem
            });
            menuStrip1.Location = new Point(0, 0);
            menuStrip1.Name     = "menuStrip1";
            menuStrip1.Size     = new Size(1400, 28);
            menuStrip1.TabIndex = 0;
            menuStrip1.Text     = "menuStrip1";

            файлToolStripMenuItem.Name        = "файлToolStripMenuItem";
            файлToolStripMenuItem.Size        = new Size(59, 24);
            файлToolStripMenuItem.Text        = "Файл";
            камераToolStripMenuItem.Name      = "камераToolStripMenuItem";
            камераToolStripMenuItem.Size      = new Size(76, 24);
            камераToolStripMenuItem.Text      = "Камера";
            калибровкаToolStripMenuItem.Name  = "калибровкаToolStripMenuItem";
            калибровкаToolStripMenuItem.Size  = new Size(107, 24);
            калибровкаToolStripMenuItem.Text  = "Калибровка";
            контурToolStripMenuItem.Name      = "контурToolStripMenuItem";
            контурToolStripMenuItem.Size      = new Size(72, 24);
            контурToolStripMenuItem.Text      = "Контур";
            dXFToolStripMenuItem.Name         = "dXFToolStripMenuItem";
            dXFToolStripMenuItem.Size         = new Size(50, 24);
            dXFToolStripMenuItem.Text         = "DXF";
            настройкиToolStripMenuItem.Name   = "настройкиToolStripMenuItem";
            настройкиToolStripMenuItem.Size   = new Size(98, 24);
            настройкиToolStripMenuItem.Text   = "Настройки";
            помощьToolStripMenuItem.Name      = "помощьToolStripMenuItem";
            помощьToolStripMenuItem.Size      = new Size(83, 24);
            помощьToolStripMenuItem.Text      = "Помощь";

            // panelMenu (левая панель, 310 px)
            panelMenu.BackColor = System.Drawing.SystemColors.GradientInactiveCaption;
            panelMenu.Controls.Add(statusStrip1);
            panelMenu.Dock      = DockStyle.Left;
            panelMenu.Location  = new Point(0, 28);
            panelMenu.Name      = "panelMenu";
            panelMenu.Size      = new Size(310, 695);
            panelMenu.TabIndex  = 1;
            panelMenu.Paint    += panelMenu_Paint;

            // statusStrip1 (внутри panelMenu)
            statusStrip1.ImageScalingSize = new Size(20, 20);
            statusStrip1.Items.AddRange(new ToolStripItem[]
                { lblStatus, lblScale, lblX, lblY });
            statusStrip1.Location = new Point(0, 669);
            statusStrip1.Name     = "statusStrip1";
            statusStrip1.Size     = new Size(310, 26);
            statusStrip1.Text     = "statusStrip1";

            lblStatus.Name = "lblStatus"; lblStatus.Text = "Готово";
            lblStatus.Click += lblStatus_Click;
            lblScale.Name  = "lblScale";  lblScale.Text  = "Масштаб: —";
            lblX.Name      = "lblX";      lblX.Text      = "X = 0";
            lblY.Name      = "lblY";      lblY.Text      = "Y = 0";

            // pictureMain (центр, Fill — оставшееся место между левой и правой панелями)
            pictureMain.BackColor   = System.Drawing.SystemColors.ControlLight;
            pictureMain.BorderStyle = BorderStyle.FixedSingle;
            pictureMain.Dock        = DockStyle.Fill;
            pictureMain.Location    = new Point(310, 28);
            pictureMain.Name        = "pictureMain";
            pictureMain.SizeMode    = PictureBoxSizeMode.Zoom;
            pictureMain.TabIndex    = 2;
            pictureMain.TabStop     = false;

            // Form1
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode       = AutoScaleMode.Font;
            ClientSize          = new Size(1400, 723);
            Controls.Add(pictureMain);
            Controls.Add(panelMenu);
            Controls.Add(menuStrip1);
            MainMenuStrip = menuStrip1;
            Name          = "Form1";
            Text          = "TemplateScanner";
            WindowState   = FormWindowState.Maximized;
            Load         += Form1_Load;

            menuStrip1.ResumeLayout(false);
            menuStrip1.PerformLayout();
            panelMenu.ResumeLayout(false);
            panelMenu.PerformLayout();
            statusStrip1.ResumeLayout(false);
            statusStrip1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)pictureMain).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        // ── Поля дизайнера ────────────────────────────────────────────
        private MenuStrip              menuStrip1;
        private ToolStripMenuItem      файлToolStripMenuItem;
        private ToolStripMenuItem      камераToolStripMenuItem;
        private ToolStripMenuItem      калибровкаToolStripMenuItem;
        private ToolStripMenuItem      контурToolStripMenuItem;
        private ToolStripMenuItem      dXFToolStripMenuItem;
        private ToolStripMenuItem      настройкиToolStripMenuItem;
        private ToolStripMenuItem      помощьToolStripMenuItem;
        private Panel                  panelMenu;
        private PictureBox             pictureMain;
        private StatusStrip            statusStrip1;
        private ToolStripStatusLabel   lblStatus;
        private ToolStripStatusLabel   lblScale;
        private ToolStripStatusLabel   lblX;
        private ToolStripStatusLabel   lblY;
    }
}
