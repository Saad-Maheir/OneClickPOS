using System;
using System.Drawing;
using System.Windows.Forms;

namespace OneClickPOS
{
    /// <summary>
    /// Centralized design system for OneClick POS.
    /// All colors, fonts, and styling helpers live here.
    /// </summary>
    public static class Theme
    {
        // === COLORS ===
        public static readonly Color Primary       = Color.FromArgb(30, 58, 138);    // Deep Navy
        public static readonly Color PrimaryLight  = Color.FromArgb(59, 130, 246);   // Bright Blue
        public static readonly Color PrimaryDark   = Color.FromArgb(15, 23, 42);     // Very Dark Navy
        public static readonly Color Accent        = Color.FromArgb(245, 158, 11);   // Amber/Gold
        public static readonly Color Success       = Color.FromArgb(16, 185, 129);   // Emerald Green
        public static readonly Color Danger        = Color.FromArgb(239, 68, 68);    // Red
        public static readonly Color Warning       = Color.FromArgb(251, 191, 36);   // Yellow
        public static readonly Color Background    = Color.FromArgb(15, 23, 42);     // Dark background
        public static readonly Color Surface       = Color.FromArgb(30, 41, 59);     // Card surface
        public static readonly Color SurfaceLight  = Color.FromArgb(51, 65, 85);     // Lighter surface
        public static readonly Color TextPrimary   = Color.FromArgb(241, 245, 249);  // Near-white
        public static readonly Color TextSecondary = Color.FromArgb(148, 163, 184);  // Gray
        public static readonly Color Border        = Color.FromArgb(51, 65, 85);     // Border color
        public static readonly Color White         = Color.White;

        // Category button colors
        public static readonly Color[] CategoryColors = {
            Color.FromArgb(30, 58, 138), Color.FromArgb(124, 45, 18),
            Color.FromArgb(20, 83, 45),  Color.FromArgb(88, 28, 135),
            Color.FromArgb(6, 78, 59),   Color.FromArgb(120, 53, 15),
            Color.FromArgb(15, 23, 42),  Color.FromArgb(30, 41, 59),
        };

        // === FONTS ===
        public static readonly Font FontTitle   = new Font("Segoe UI", 18, FontStyle.Bold);
        public static readonly Font FontHeading = new Font("Segoe UI", 13, FontStyle.Bold);
        public static readonly Font FontBody    = new Font("Segoe UI", 10, FontStyle.Regular);
        public static readonly Font FontSmall   = new Font("Segoe UI", 8.5f, FontStyle.Regular);
        public static readonly Font FontBold    = new Font("Segoe UI", 10, FontStyle.Bold);
        public static readonly Font FontLarge   = new Font("Segoe UI", 22, FontStyle.Bold);
        public static readonly Font FontPOS     = new Font("Segoe UI", 11, FontStyle.Regular);

        // === HELPERS ===
        public static Panel CreateCard(int x, int y, int width, int height, string title = "")
        {
            var panel = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(width, height),
                BackColor = Surface,
                Padding = new Padding(12)
            };
            panel.Paint += (s, e) =>
            {
                // Draw rounded border
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using var pen = new Pen(Border, 1);
                e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
            };
            return panel;
        }

        public static Button CreateButton(string text, Color backColor, Color foreColor, int x, int y, int w, int h)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = backColor,
                ForeColor = foreColor,
                FlatStyle = FlatStyle.Flat,
                Font = FontBold,
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter,
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = ControlPaint.Light(backColor);
            return btn;
        }

        public static Label CreateLabel(string text, Font font, Color color, int x, int y, int w = 0, int h = 0)
        {
            return new Label
            {
                Text = text,
                Font = font,
                ForeColor = color,
                AutoSize = (w == 0),
                Location = new Point(x, y),
                Size = (w > 0) ? new Size(w, h) : Size.Empty,
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent
            };
        }

        public static TextBox CreateTextBox(int x, int y, int w, Font? font = null)
        {
            return new TextBox
            {
                Location = new Point(x, y),
                Size = new Size(w, 30),
                BackColor = SurfaceLight,
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = font ?? FontBody,
                RightToLeft = RightToLeft.Yes,
            };
        }

        public static DataGridView CreateDataGrid()
        {
            var grid = new DataGridView
            {
                BackgroundColor = Surface,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = PrimaryDark,
                    ForeColor = TextPrimary,
                    Font = FontBold,
                    Alignment = DataGridViewContentAlignment.MiddleCenter,
                    Padding = new Padding(0, 4, 0, 4)
                },
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = Surface,
                    ForeColor = TextPrimary,
                    Font = FontBody,
                    SelectionBackColor = PrimaryLight,
                    SelectionForeColor = White,
                    Alignment = DataGridViewContentAlignment.MiddleCenter,
                },
                AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = SurfaceLight,
                    ForeColor = TextPrimary,
                    SelectionBackColor = PrimaryLight,
                    SelectionForeColor = White,
                },
                GridColor = Border,
                ColumnHeadersHeight = 40,
                RowTemplate = { Height = 36 },
                EnableHeadersVisualStyles = false,
            };
            return grid;
        }

        public static void StyleForm(Form form)
        {
            form.BackColor = Background;
            form.ForeColor = TextPrimary;
            form.Font = FontBody;
            form.RightToLeft = RightToLeft.Yes;
            form.RightToLeftLayout = true;
        }

        public static string FormatMoney(decimal value) => value.ToString("N2") + " ر.س";

        public static DialogResult Confirm(string message, string title = "تأكيد")
        {
            return MessageBox.Show(message, title, MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2,
                MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
        }

        public static void ShowError(string message) =>
            MessageBox.Show(message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error,
                MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);

        public static void ShowInfo(string message) =>
            MessageBox.Show(message, "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Information,
                MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
    }
}
