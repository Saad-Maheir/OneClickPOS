using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using Dapper;
using OneClickPOS.BLL;
using OneClickPOS.DAL;
using OneClickPOS.Models;

namespace OneClickPOS
{
    // =====================================================
    //  REPORTS FORM
    // =====================================================
    public class ReportsForm : Form
    {
        public ReportsForm()
        {
            this.Text = "التقارير والإحصائيات";
            this.Size = new Size(1100, 720);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Theme.Background;
            this.RightToLeft = RightToLeft.Yes;

            var tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.Font = Theme.FontBody;

            var tabDaily = new TabPage("📊 مراجعة اليومية"); tabDaily.BackColor = Theme.Background;
            var tabOrders = new TabPage("🧾 كشف الطلبات"); tabOrders.BackColor = Theme.Background;
            var tabCaptain = new TabPage("👨‍✈️ حسابات الكابتن والدليفري"); tabCaptain.BackColor = Theme.Background;
            var tabShifts = new TabPage("⏰ سجل الورديات"); tabShifts.BackColor = Theme.Background;

            BuildDailyTab(tabDaily);
            BuildOrdersTab(tabOrders);
            BuildCaptainTab(tabCaptain);
            BuildShiftsTab(tabShifts);

            tabs.TabPages.AddRange(new[] { tabDaily, tabOrders, tabCaptain, tabShifts });
            this.Controls.Add(tabs);
        }

        private void BuildDailyTab(TabPage tab)
        {
            var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20), AutoScroll = true };

            try
            {
                var orders = BusinessLogic.GetOrdersToday().Where(o => o.Status == "Completed").ToList();
                var expenses = BusinessLogic.GetExpensesToday();
                var shift = BusinessLogic.ActiveShift;

                decimal cashSales    = orders.Where(o => o.PaymentMethod == "Cash").Sum(o => o.Total);
                decimal cardSales    = orders.Where(o => o.PaymentMethod == "Card").Sum(o => o.Total);
                decimal creditSales  = orders.Where(o => o.PaymentMethod == "Credit").Sum(o => o.Total);
                decimal totalSales   = orders.Sum(o => o.Total);
                decimal totalExp     = expenses.Where(e => e.PaidFrom == "Cash").Sum(e => e.Amount);
                decimal openBalance  = shift?.OpenBalance ?? 0;
                decimal expectedCash = openBalance + cashSales - totalExp;
                decimal tax          = orders.Sum(o => o.TaxAmount);

                int y = 10;
                panel.Controls.Add(Theme.CreateLabel("📊 مراجعة يومية - " + DateTime.Now.ToString("dd/MM/yyyy"), Theme.FontTitle, Theme.TextPrimary, 0, y)); y += 50;

                var rows = new (string Label, string Value, Color Color)[]
                {
                    ("رصيد افتتاح الوردية", Theme.FormatMoney(openBalance), Theme.Accent),
                    ("المبيعات النقدية", Theme.FormatMoney(cashSales), Theme.Success),
                    ("مبيعات البطاقة (فيزا)", Theme.FormatMoney(cardSales), Theme.PrimaryLight),
                    ("مبيعات الآجل", Theme.FormatMoney(creditSales), Theme.Warning),
                    ("إجمالي المبيعات", Theme.FormatMoney(totalSales), Theme.Success),
                    ("المصروفات النقدية", $"-{Theme.FormatMoney(totalExp)}", Theme.Danger),
                    ("ضريبة القيمة المضافة", Theme.FormatMoney(tax), Theme.TextSecondary),
                    ("صافي الكاش المتوقع", Theme.FormatMoney(expectedCash), Theme.Success),
                };

                foreach (var (label, value, color) in rows)
                {
                    var row = new Panel { Size = new Size(550, 38), Location = new Point(0, y), BackColor = Theme.Surface };
                    row.Paint += (s, e) => e.Graphics.DrawRectangle(new Pen(Theme.Border), 0, 0, row.Width - 1, row.Height - 1);
                    row.Controls.Add(Theme.CreateLabel(label, Theme.FontBody, Theme.TextSecondary, 14, 10));
                    row.Controls.Add(Theme.CreateLabel(value, Theme.FontBold, color, 400, 10));
                    panel.Controls.Add(row);
                    y += 42;
                }
            }
            catch (Exception ex)
            {
                panel.Controls.Add(Theme.CreateLabel("خطأ في تحميل البيانات: " + ex.Message, Theme.FontBody, Theme.Danger, 10, 10));
            }

            tab.Controls.Add(panel);
        }

        private void BuildOrdersTab(TabPage tab)
        {
            var toolbar = new Panel { Height = 50, Dock = DockStyle.Top, BackColor = Theme.Surface };

            var dtFrom = new DateTimePicker { Location = new Point(20, 12), Width = 140, Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            var dtTo   = new DateTimePicker { Location = new Point(175, 12), Width = 140, Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            toolbar.Controls.Add(Theme.CreateLabel("من:", Theme.FontBold, Theme.TextSecondary, 0, 18));
            toolbar.Controls.Add(dtFrom);
            toolbar.Controls.Add(Theme.CreateLabel("إلى:", Theme.FontBold, Theme.TextSecondary, 160, 18));
            toolbar.Controls.Add(dtTo);

            var grid = Theme.CreateDataGrid();
            grid.Dock = DockStyle.Fill;
            grid.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "#", Width = 60 },
                new DataGridViewTextBoxColumn { HeaderText = "النوع", Width = 100 },
                new DataGridViewTextBoxColumn { HeaderText = "العميل", Width = 150 },
                new DataGridViewTextBoxColumn { HeaderText = "الطاولة", Width = 80 },
                new DataGridViewTextBoxColumn { HeaderText = "الإجمالي", Width = 110 },
                new DataGridViewTextBoxColumn { HeaderText = "الدفع", Width = 90 },
                new DataGridViewTextBoxColumn { HeaderText = "الحالة", Width = 90 },
                new DataGridViewTextBoxColumn { HeaderText = "الوقت", Width = 130 }
            );

            var btnSearch = Theme.CreateButton("🔍 بحث", Theme.PrimaryLight, Color.White, 340, 12, 100, 32);
            btnSearch.Click += (s, e) =>
            {
                grid.Rows.Clear();
                try
                {
                    using var conn = DatabaseHelper.GetConnection();
                    var orders = conn.Query<Order>(@"SELECT o.*, c.Name as CustomerName, t.TableNumber 
                        FROM Orders o LEFT JOIN Customers c ON o.CustomerID=c.CustomerID LEFT JOIN Tables t ON o.TableID=t.TableID
                        WHERE CAST(o.CreatedAt as DATE) BETWEEN @from AND @to ORDER BY o.OrderID DESC",
                        new { from = dtFrom.Value.Date, to = dtTo.Value.Date }).ToList();
                    foreach (var o in orders)
                        grid.Rows.Add(o.OrderID, o.OrderType, o.CustomerName, o.TableNumber, Theme.FormatMoney(o.Total), o.PaymentMethod, o.Status, o.CreatedAt.ToString("dd/MM HH:mm"));
                }
                catch { }
            };
            toolbar.Controls.Add(btnSearch);
            tab.Controls.Add(toolbar);
            tab.Controls.Add(grid);
        }

        private void BuildCaptainTab(TabPage tab)
        {
            var panel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(15) };

            try
            {
                var orders = BusinessLogic.GetOrdersToday().Where(o => o.Status == "Completed").ToList();

                // Captain accounts
                var captainGroups = orders.Where(o => o.OrderType == "DineIn" && !string.IsNullOrWhiteSpace(o.CaptainName))
                    .GroupBy(o => o.CaptainName)
                    .Select(g => new { Captain = g.Key, Count = g.Count(), Total = g.Sum(o => o.Total) })
                    .ToList();

                int y = 10;
                panel.Controls.Add(Theme.CreateLabel("👨‍✈️ حسابات كابتن الصالة", Theme.FontHeading, Theme.TextPrimary, 0, y)); y += 36;

                var capGrid = Theme.CreateDataGrid();
                capGrid.Location = new Point(0, y); capGrid.Size = new Size(700, 150);
                capGrid.Columns.AddRange(
                    new DataGridViewTextBoxColumn { HeaderText = "اسم الكابتن", Width = 200 },
                    new DataGridViewTextBoxColumn { HeaderText = "عدد الطلبات", Width = 130 },
                    new DataGridViewTextBoxColumn { HeaderText = "إجمالي المبيعات", Width = 160 }
                );
                foreach (var c in captainGroups)
                    capGrid.Rows.Add(c.Captain, c.Count, Theme.FormatMoney(c.Total));
                if (!captainGroups.Any())
                    capGrid.Rows.Add("لا توجد بيانات", "-", "-");
                panel.Controls.Add(capGrid);
                y += 165;

                // Delivery accounts
                var deliveryGroups = orders.Where(o => o.OrderType == "Delivery" && !string.IsNullOrWhiteSpace(o.DriverName))
                    .GroupBy(o => o.DriverName)
                    .Select(g => new { Driver = g.Key, Count = g.Count(), Total = g.Sum(o => o.Total), DeliveryFees = g.Sum(o => o.DeliveryFee) })
                    .ToList();

                panel.Controls.Add(Theme.CreateLabel("🏍 حسابات كابتن التوصيل (الطيار)", Theme.FontHeading, Theme.TextPrimary, 0, y)); y += 36;

                var drivGrid = Theme.CreateDataGrid();
                drivGrid.Location = new Point(0, y); drivGrid.Size = new Size(700, 150);
                drivGrid.Columns.AddRange(
                    new DataGridViewTextBoxColumn { HeaderText = "اسم الطيار", Width = 180 },
                    new DataGridViewTextBoxColumn { HeaderText = "عدد الطلبات", Width = 120 },
                    new DataGridViewTextBoxColumn { HeaderText = "إجمالي المبيعات", Width = 150 },
                    new DataGridViewTextBoxColumn { HeaderText = "رسوم التوصيل", Width = 140 }
                );
                foreach (var d in deliveryGroups)
                    drivGrid.Rows.Add(d.Driver, d.Count, Theme.FormatMoney(d.Total), Theme.FormatMoney(d.DeliveryFees));
                if (!deliveryGroups.Any())
                    drivGrid.Rows.Add("لا توجد بيانات", "-", "-", "-");
                panel.Controls.Add(drivGrid);
            }
            catch (Exception ex)
            {
                panel.Controls.Add(Theme.CreateLabel("خطأ: " + ex.Message, Theme.FontBody, Theme.Danger, 10, 10));
            }

            tab.Controls.Add(panel);
        }

        private void BuildShiftsTab(TabPage tab)
        {
            var grid = Theme.CreateDataGrid();
            grid.Dock = DockStyle.Fill;
            grid.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "#", Width = 55 },
                new DataGridViewTextBoxColumn { HeaderText = "الكاشير", Width = 140 },
                new DataGridViewTextBoxColumn { HeaderText = "بداية الوردية", Width = 140 },
                new DataGridViewTextBoxColumn { HeaderText = "نهاية الوردية", Width = 140 },
                new DataGridViewTextBoxColumn { HeaderText = "الافتتاحي", Width = 100 },
                new DataGridViewTextBoxColumn { HeaderText = "الإغلاق الفعلي", Width = 120 },
                new DataGridViewTextBoxColumn { HeaderText = "المتوقع", Width = 100 },
                new DataGridViewTextBoxColumn { HeaderText = "الفرق", Width = 90 },
                new DataGridViewTextBoxColumn { HeaderText = "الحالة", Width = 80 }
            );

            try
            {
                foreach (var s in BusinessLogic.GetShiftLogs())
                    grid.Rows.Add(s.ShiftID, s.UserName, s.OpenTime.ToString("dd/MM HH:mm"),
                        s.CloseTime?.ToString("dd/MM HH:mm") ?? "مفتوحة",
                        Theme.FormatMoney(s.OpenBalance),
                        s.CloseBalance.HasValue ? Theme.FormatMoney(s.CloseBalance.Value) : "-",
                        s.ExpectedBalance.HasValue ? Theme.FormatMoney(s.ExpectedBalance.Value) : "-",
                        s.Difference.HasValue ? Theme.FormatMoney(s.Difference.Value) : "-",
                        s.Status);
            }
            catch { }

            tab.Controls.Add(grid);
        }
    }

    // =====================================================
    //  SETTINGS FORM
    // =====================================================
    public class SettingsForm : Form
    {
        private DataGridView gridUsers;

        public SettingsForm()
        {
            this.Text = "الإعدادات وإدارة المستخدمين";
            this.Size = new Size(900, 640);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Theme.Background;
            this.RightToLeft = RightToLeft.Yes;

            var tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.Font = Theme.FontBody;

            var tabUsers = new TabPage("👥 المستخدمون"); tabUsers.BackColor = Theme.Background;
            BuildUsersTab(tabUsers);
            tabs.TabPages.Add(tabUsers);

            var tabGeneral = new TabPage("⚙ الإعدادات العامة"); tabGeneral.BackColor = Theme.Background;
            BuildGeneralTab(tabGeneral);
            tabs.TabPages.Add(tabGeneral);

            this.Controls.Add(tabs);
        }

        private void BuildUsersTab(TabPage tab)
        {
            var toolbar = new Panel { Height = 50, Dock = DockStyle.Top, BackColor = Theme.Surface };
            var btnAdd = Theme.CreateButton("➕ إضافة مستخدم", Theme.Success, Color.White, 10, 10, 160, 32);
            btnAdd.Click += (s, e) =>
            {
                var dlg = new UserEditorDialog(null);
                if (dlg.ShowDialog(this) == DialogResult.OK) LoadUsers();
            };
            toolbar.Controls.Add(btnAdd);
            tab.Controls.Add(toolbar);

            gridUsers = Theme.CreateDataGrid();
            gridUsers.Dock = DockStyle.Fill;
            gridUsers.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "#", Width = 60 },
                new DataGridViewTextBoxColumn { HeaderText = "اسم الدخول", Width = 150 },
                new DataGridViewTextBoxColumn { HeaderText = "الاسم الكامل", Width = 200 },
                new DataGridViewTextBoxColumn { HeaderText = "الدور", Width = 120 },
                new DataGridViewTextBoxColumn { HeaderText = "الحالة", Width = 90 }
            );
            gridUsers.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0)
                {
                    using var conn = DatabaseHelper.GetConnection();
                    var users = conn.Query<User>("SELECT * FROM Users").ToList();
                    if (e.RowIndex < users.Count)
                    {
                        var dlg = new UserEditorDialog(users[e.RowIndex]);
                        if (dlg.ShowDialog(this) == DialogResult.OK) LoadUsers();
                    }
                }
            };
            tab.Controls.Add(gridUsers);
            LoadUsers();
        }

        private void LoadUsers()
        {
            gridUsers.Rows.Clear();
            using var conn = DatabaseHelper.GetConnection();
            try
            {
                var users = conn.Query<User>("SELECT * FROM Users").ToList();
                foreach (var u in users)
                    gridUsers.Rows.Add(u.UserID, u.Username, u.FullName, u.Role, u.IsActive ? "نشط" : "موقوف");
            }
            catch { }
        }

        private void BuildGeneralTab(TabPage tab)
        {
            var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20) };
            int y = 20;
            panel.Controls.Add(Theme.CreateLabel("⚙ إعدادات عامة للنظام", Theme.FontHeading, Theme.TextPrimary, 0, y)); y += 50;
            panel.Controls.Add(Theme.CreateLabel("سلسلة الاتصال بقاعدة البيانات:", Theme.FontBold, Theme.TextSecondary, 0, y)); y += 24;

            var txtConn = new TextBox
            {
                Location = new Point(0, y), Width = 700, Height = 32,
                BackColor = Theme.SurfaceLight, ForeColor = Theme.TextPrimary,
                Font = new Font("Consolas", 10),
                Text = DatabaseHelper.ConnectionString,
            };
            panel.Controls.Add(txtConn); y += 50;

            var btnSave = Theme.CreateButton("💾 فتح مجلد قاعدة البيانات", Theme.Success, Color.White, 0, y, 250, 42);
            btnSave.Click += (s, e) =>
            {
                try { System.Diagnostics.Process.Start("explorer.exe", System.IO.Path.GetDirectoryName(txtConn.Text)!); }
                catch { Theme.ShowInfo("مسار قاعدة البيانات: " + txtConn.Text); }
            };
            panel.Controls.Add(btnSave);
            tab.Controls.Add(panel);
        }
    }

    public class UserEditorDialog : Form
    {
        private readonly User? _existing;
        private TextBox txtUsername, txtFullName, txtPassword;
        private ComboBox cmbRole;

        public UserEditorDialog(User? existing)
        {
            _existing = existing;
            this.Text = existing == null ? "إضافة مستخدم" : "تعديل مستخدم";
            this.Size = new Size(400, 380);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Theme.Surface;
            this.RightToLeft = RightToLeft.Yes;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;

            int y = 20;
            this.Controls.Add(Theme.CreateLabel(this.Text, Theme.FontHeading, Theme.TextPrimary, 20, y)); y += 40;

            void Row(string lbl, Control ctrl)
            {
                this.Controls.Add(Theme.CreateLabel(lbl, Theme.FontBold, Theme.TextSecondary, 20, y)); y += 22;
                ctrl.Location = new Point(20, y); ctrl.Width = 340;
                if (ctrl is TextBox tb) tb.Height = 32;
                this.Controls.Add(ctrl); y += 40;
            }

            txtUsername = Theme.CreateTextBox(0, 0, 0); Row("اسم الدخول:", txtUsername);
            txtFullName = Theme.CreateTextBox(0, 0, 0); Row("الاسم الكامل:", txtFullName);
            txtPassword = Theme.CreateTextBox(0, 0, 0); txtPassword.PasswordChar = '●'; Row("كلمة المرور:", txtPassword);

            cmbRole = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Theme.SurfaceLight, ForeColor = Theme.TextPrimary, Font = Theme.FontBody };
            cmbRole.Items.AddRange(new[] { "Admin", "Supervisor", "Cashier" });
            cmbRole.SelectedIndex = 2;
            Row("الدور:", cmbRole);

            if (existing != null)
            {
                txtUsername.Text = existing.Username;
                txtFullName.Text = existing.FullName;
                txtPassword.Text = existing.PasswordHash;
                int roleIdx = cmbRole.Items.IndexOf(existing.Role);
                if (roleIdx >= 0) cmbRole.SelectedIndex = roleIdx;
            }

            var btnSave = Theme.CreateButton("💾 حفظ", Theme.Success, Color.White, 20, y, 160, 42);
            btnSave.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtUsername.Text)) { Theme.ShowError("أدخل اسم المستخدم"); return; }
                using var conn = DatabaseHelper.GetConnection();
                if (_existing == null)
                    conn.Execute("INSERT INTO Users (Username, PasswordHash, FullName, Role, IsActive) VALUES (@u, @p, @f, @r, 1)",
                        new { u = txtUsername.Text, p = txtPassword.Text, f = txtFullName.Text, r = cmbRole.SelectedItem?.ToString() });
                else
                    conn.Execute("UPDATE Users SET Username=@u, PasswordHash=@p, FullName=@f, Role=@r WHERE UserID=@id",
                        new { u = txtUsername.Text, p = txtPassword.Text, f = txtFullName.Text, r = cmbRole.SelectedItem?.ToString(), id = _existing.UserID });
                this.DialogResult = DialogResult.OK; this.Close();
            };
            this.Controls.Add(btnSave);
            var btnCancel = Theme.CreateButton("إلغاء", Theme.SurfaceLight, Theme.TextPrimary, 200, y, 160, 42);
            btnCancel.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };
            this.Controls.Add(btnCancel);
        }
    }
}
