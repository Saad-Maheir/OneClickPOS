using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using OneClickPOS.BLL;
using OneClickPOS.Models;

namespace OneClickPOS
{
    public class DashboardForm : Form
    {
        private Panel pnlSidebar;
        private Panel pnlContent;
        private Panel pnlHeader;
        private Label lblClock;
        private System.Windows.Forms.Timer clockTimer;
        private string activeModule = "dashboard";

        public DashboardForm()
        {
            InitializeForm();
        }

        private void InitializeForm()
        {
            this.Text = "OneClick POS - لوحة التحكم";
            this.WindowState = FormWindowState.Maximized;
            this.BackColor = Theme.Background;
            this.RightToLeft = RightToLeft.Yes;
            this.RightToLeftLayout = true;
            this.FormClosed += (s, e) => Application.Exit();

            BuildHeader();
            BuildSidebar();
            BuildContent();
            LoadDashboard();

            // Clock timer
            clockTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            clockTimer.Tick += (s, e) =>
            {
                lblClock.Text = DateTime.Now.ToString("HH:mm:ss  dd/MM/yyyy");
            };
            clockTimer.Start();
        }

        private void BuildHeader()
        {
            pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 58,
                BackColor = Theme.PrimaryDark,
                Padding = new Padding(10, 0, 10, 0),
            };
            this.Controls.Add(pnlHeader);

            // Logo
            var lblLogo = new Label
            {
                Text = "🏪 OneClick POS",
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                ForeColor = Theme.Accent,
                AutoSize = true,
                Location = new Point(10, 15),
                BackColor = Color.Transparent,
            };
            pnlHeader.Controls.Add(lblLogo);

            // Clock
            lblClock = new Label
            {
                Text = DateTime.Now.ToString("HH:mm:ss  dd/MM/yyyy"),
                Font = new Font("Segoe UI", 10),
                ForeColor = Theme.TextSecondary,
                AutoSize = true,
                Location = new Point(180, 18),
                BackColor = Color.Transparent,
            };
            pnlHeader.Controls.Add(lblClock);

            // User info
            var userText = BusinessLogic.CurrentUser?.FullName ?? "";
            var shiftText = BusinessLogic.ActiveShift != null
                ? $"وردية مفتوحة منذ {BusinessLogic.ActiveShift.OpenTime:HH:mm}"
                : "لا توجد وردية نشطة";

            var lblUser = new Label
            {
                Text = $"👤 {userText}  |  🕐 {shiftText}",
                Font = new Font("Segoe UI", 9),
                ForeColor = Theme.TextSecondary,
                AutoSize = true,
                BackColor = Color.Transparent,
                Location = new Point(400, 19),
            };
            pnlHeader.Controls.Add(lblUser);

            // Logout button
            var btnLogout = Theme.CreateButton("⬅ خروج", Theme.Danger, Color.White, pnlHeader.Width - 120, 12, 110, 34);
            btnLogout.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            btnLogout.Location = new Point(12, 12);
            btnLogout.Click += (s, e) =>
            {
                if (Theme.Confirm("هل تريد تسجيل الخروج من النظام؟") == DialogResult.Yes)
                {
                    BusinessLogic.Logout();
                    new LoginForm().Show();
                    this.Close();
                }
            };
            pnlHeader.Controls.Add(btnLogout);
        }

        private void BuildSidebar()
        {
            pnlSidebar = new Panel
            {
                Dock = DockStyle.Right,
                Width = 200,
                BackColor = Theme.PrimaryDark,
                Padding = new Padding(0, 5, 0, 0),
            };
            this.Controls.Add(pnlSidebar);

            var navItems = new (string Icon, string Label, string Module)[]
            {
                ("🏠", "الرئيسية",       "dashboard"),
                ("🛒", "الكاشير (POS)",  "pos"),
                ("🏷️", "المنتجات",       "products"),
                ("🪑", "الطاولات",       "tables"),
                ("👥", "العملاء",        "customers"),
                ("🚚", "الموردين",       "suppliers"),
                ("📦", "المخازن",        "inventory"),
                ("🧾", "المشتريات",      "purchases"),
                ("💸", "المصروفات",      "expenses"),
                ("📊", "التقارير",       "reports"),
                ("⚙️", "الإعدادات",     "settings"),
            };

            int y = 10;
            foreach (var (icon, label, module) in navItems)
            {
                var btn = new Button
                {
                    Text = $"{icon}  {label}",
                    Size = new Size(200, 44),
                    Location = new Point(0, y),
                    BackColor = Theme.PrimaryDark,
                    ForeColor = Theme.TextSecondary,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 10),
                    Cursor = Cursors.Hand,
                    TextAlign = ContentAlignment.MiddleRight,
                    Padding = new Padding(0, 0, 16, 0),
                    Tag = module,
                };
                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 58, 138);
                btn.Click += NavBtn_Click;
                pnlSidebar.Controls.Add(btn);
                y += 44;

                if (module == "dashboard" || module == "pos" || module == "tables")
                {
                    var sep = new Panel { Size = new Size(200, 1), Location = new Point(0, y), BackColor = Theme.Border };
                    pnlSidebar.Controls.Add(sep);
                    y += 1;
                }
            }

            // Shift button at bottom
            var btnShift = Theme.CreateButton("🔓 إدارة الوردية", Theme.Accent, Color.Black, 0, 0, 200, 44);
            btnShift.Dock = DockStyle.Bottom;
            btnShift.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            btnShift.Click += (s, e) =>
            {
                using var sf = new ShiftForm();
                sf.ShowDialog(this);
                LoadDashboard();
            };
            pnlSidebar.Controls.Add(btnShift);
        }

        private void NavBtn_Click(object? sender, EventArgs e)
        {
            if (sender is Button btn && btn.Tag is string module)
            {
                // Update button styles
                foreach (Control c in pnlSidebar.Controls)
                {
                    if (c is Button b && b.Tag is string)
                    {
                        b.BackColor = Theme.PrimaryDark;
                        b.ForeColor = Theme.TextSecondary;
                    }
                }
                btn.BackColor = Theme.Primary;
                btn.ForeColor = Color.White;

                activeModule = module;
                OpenModule(module);
            }
        }

        private void OpenModule(string module)
        {
            switch (module)
            {
                case "dashboard": LoadDashboard(); break;
                case "pos":
                    if (BusinessLogic.ActiveShift == null)
                    {
                        Theme.ShowError("يجب فتح وردية أولاً قبل استخدام الكاشير");
                        return;
                    }
                    new POSForm().Show(); break;
                case "products":    new ProductsForm().Show(); break;
                case "tables":      new TablesForm().Show(); break;
                case "customers":   new CustomersForm().Show(); break;
                case "suppliers":   new SuppliersForm().Show(); break;
                case "inventory":   new InventoryForm().Show(); break;
                case "purchases":   new PurchasesForm().Show(); break;
                case "expenses":    new ExpensesForm().Show(); break;
                case "reports":     new ReportsForm().Show(); break;
                case "settings":    new SettingsForm().Show(); break;
            }
        }

        private void BuildContent()
        {
            pnlContent = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.Background,
                Padding = new Padding(20),
                AutoScroll = true,
            };
            this.Controls.Add(pnlContent);
        }

        public void LoadDashboard()
        {
            pnlContent.Controls.Clear();

            // Title
            var lblTitle = Theme.CreateLabel("📊 لوحة التحكم - ملخص اليوم", Theme.FontHeading, Theme.TextPrimary, 20, 15);
            pnlContent.Controls.Add(lblTitle);

            // Get today's stats
            decimal totalSalesToday = 0, cashTotal = 0, cardTotal = 0, creditTotal = 0;
            int orderCount = 0, tableOccupied = 0;
            List<Order> orders = new();
            List<TableInfo> tables = new();

            try
            {
                orders = BusinessLogic.GetOrdersToday();
                tables = BusinessLogic.GetTables();
                var completed = orders.Where(o => o.Status == "Completed").ToList();
                totalSalesToday = completed.Sum(o => o.Total);
                cashTotal   = completed.Where(o => o.PaymentMethod == "Cash").Sum(o => o.Total);
                cardTotal   = completed.Where(o => o.PaymentMethod == "Card").Sum(o => o.Total);
                creditTotal = completed.Where(o => o.PaymentMethod == "Credit").Sum(o => o.Total);
                orderCount  = completed.Count;
                tableOccupied = tables.Count(t => t.Status == "Occupied");
            }
            catch { }

            // KPI Cards
            var kpis = new (string Label, string Value, Color Color)[]
            {
                ("💰 إجمالي مبيعات اليوم", Theme.FormatMoney(totalSalesToday), Theme.Success),
                ("🧾 عدد الطلبات", orderCount.ToString(), Theme.PrimaryLight),
                ("💵 نقداً", Theme.FormatMoney(cashTotal), Theme.Accent),
                ("💳 فيزا", Theme.FormatMoney(cardTotal), Theme.Warning),
                ("🪑 طاولات مشغولة", $"{tableOccupied} / {tables.Count}", Theme.Danger),
                ("📋 آجل", Theme.FormatMoney(creditTotal), Theme.TextSecondary),
            };

            int kpiX = 10, kpiY = 60;
            foreach (var kpi in kpis)
            {
                var card = new Panel
                {
                    Size = new Size(210, 100),
                    Location = new Point(kpiX, kpiY),
                    BackColor = Theme.Surface,
                };
                card.Paint += (s, e) =>
                {
                    e.Graphics.DrawRectangle(new Pen(Theme.Border), 0, 0, card.Width - 1, card.Height - 1);
                    using var accent = new SolidBrush(kpi.Color);
                    e.Graphics.FillRectangle(accent, 0, 0, 5, card.Height);
                };

                var lbl1 = Theme.CreateLabel(kpi.Label, Theme.FontSmall, Theme.TextSecondary, 12, 12);
                var lbl2 = Theme.CreateLabel(kpi.Value, new Font("Segoe UI", 16, FontStyle.Bold), kpi.Color, 12, 38);
                card.Controls.Add(lbl1);
                card.Controls.Add(lbl2);
                pnlContent.Controls.Add(card);

                kpiX += 220;
                if (kpiX > 1300)
                {
                    kpiX = 10;
                    kpiY += 115;
                }
            }

            // Recent Orders Table
            int tableY = kpiY + 125;
            var lblOrders = Theme.CreateLabel("🧾 آخر الطلبات اليوم", Theme.FontHeading, Theme.TextPrimary, 10, tableY);
            pnlContent.Controls.Add(lblOrders);
            tableY += 35;

            var grid = Theme.CreateDataGrid();
            grid.Location = new Point(10, tableY);
            grid.Size = new Size(pnlContent.Width - 220, 280);
            grid.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            grid.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "#", DataPropertyName = "OrderID", Width = 60 },
                new DataGridViewTextBoxColumn { HeaderText = "النوع", DataPropertyName = "OrderType", Width = 100 },
                new DataGridViewTextBoxColumn { HeaderText = "العميل", DataPropertyName = "CustomerName", Width = 140 },
                new DataGridViewTextBoxColumn { HeaderText = "الطاولة", DataPropertyName = "TableNumber", Width = 80 },
                new DataGridViewTextBoxColumn { HeaderText = "الإجمالي", DataPropertyName = "Total", Width = 110 },
                new DataGridViewTextBoxColumn { HeaderText = "الدفع", DataPropertyName = "PaymentMethod", Width = 90 },
                new DataGridViewTextBoxColumn { HeaderText = "الحالة", DataPropertyName = "Status", Width = 90 },
                new DataGridViewTextBoxColumn { HeaderText = "الوقت", DataPropertyName = "CreatedAt", Width = 130 }
            );

            grid.DataSource = orders.Take(30).ToList();
            pnlContent.Controls.Add(grid);

            // Shift info panel
            var shiftCard = new Panel
            {
                Size = new Size(200, 200),
                Location = new Point(10 + 220 * 6 - 200 - 10, kpiY),
                BackColor = Theme.Surface,
            };
            shiftCard.Paint += (s, e) =>
                e.Graphics.DrawRectangle(new Pen(Theme.Border), 0, 0, shiftCard.Width - 1, shiftCard.Height - 1);

            if (BusinessLogic.ActiveShift != null)
            {
                var shift = BusinessLogic.ActiveShift;
                shiftCard.Controls.Add(Theme.CreateLabel("📋 الوردية الحالية", Theme.FontBold, Theme.Accent, 10, 10));
                shiftCard.Controls.Add(Theme.CreateLabel($"الكاشير: {shift.UserName}", Theme.FontBody, Theme.TextPrimary, 10, 38));
                shiftCard.Controls.Add(Theme.CreateLabel($"بدأت: {shift.OpenTime:HH:mm}", Theme.FontBody, Theme.TextPrimary, 10, 60));
                shiftCard.Controls.Add(Theme.CreateLabel($"رصيد الافتتاح:", Theme.FontSmall, Theme.TextSecondary, 10, 82));
                shiftCard.Controls.Add(Theme.CreateLabel(Theme.FormatMoney(shift.OpenBalance), Theme.FontBold, Theme.Success, 10, 100));
                shiftCard.Controls.Add(Theme.CreateLabel($"مبيعات اليوم:", Theme.FontSmall, Theme.TextSecondary, 10, 128));
                shiftCard.Controls.Add(Theme.CreateLabel(Theme.FormatMoney(totalSalesToday), Theme.FontBold, Theme.PrimaryLight, 10, 148));
            }
            else
            {
                shiftCard.Controls.Add(Theme.CreateLabel("⚠ لا توجد وردية", Theme.FontBold, Theme.Warning, 10, 50));
                shiftCard.Controls.Add(Theme.CreateLabel("افتح وردية جديدة", Theme.FontBody, Theme.TextSecondary, 10, 80));
                shiftCard.Controls.Add(Theme.CreateLabel("من قائمة الجانب", Theme.FontBody, Theme.TextSecondary, 10, 100));
            }
            pnlContent.Controls.Add(shiftCard);
        }
    }
}
