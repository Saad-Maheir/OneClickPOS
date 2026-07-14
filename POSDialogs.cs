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
    //  PAYMENT DIALOG
    // =====================================================
    public class PaymentDialog : Form
    {
        public string PaymentMethod { get; private set; } = "Cash";
        public decimal PaidAmount { get; private set; }
        public decimal ChangeAmount { get; private set; }
        private readonly decimal total;
        private TextBox txtPaid;
        private Label lblChange;
        private string selectedMethod = "Cash";

        public PaymentDialog(decimal total)
        {
            this.total = total;
            InitializeForm();
        }

        private void InitializeForm()
        {
            this.Text = "إنهاء الطلب - الدفع";
            this.Size = new Size(420, 480);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Theme.Surface;
            this.RightToLeft = RightToLeft.Yes;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            int y = 20;
            this.Controls.Add(Theme.CreateLabel($"💰 الإجمالي المطلوب", Theme.FontBold, Theme.TextSecondary, 20, y));
            y += 26;
            this.Controls.Add(Theme.CreateLabel(Theme.FormatMoney(total), new Font("Segoe UI", 22, FontStyle.Bold), Theme.Success, 20, y));
            y += 50;

            this.Controls.Add(Theme.CreateLabel("طريقة الدفع:", Theme.FontBold, Theme.TextSecondary, 20, y));
            y += 28;

            var methods = new[] { ("💵 نقداً", "Cash"), ("💳 فيزا/بطاقة", "Card"), ("📋 آجل", "Credit") };
            int mx = 20;
            foreach (var (label, method) in methods)
            {
                var m = method;
                var btn = Theme.CreateButton(label, method == "Cash" ? Theme.PrimaryLight : Theme.SurfaceLight,
                    Color.White, mx, y, 115, 40);
                btn.Tag = method;
                btn.Click += (s, e) =>
                {
                    selectedMethod = m;
                    PaymentMethod = m;
                    foreach (Control c in this.Controls)
                        if (c is Button b && b.Tag is string t && new[] { "Cash", "Card", "Credit" }.Contains(t))
                            b.BackColor = Theme.SurfaceLight;
                    btn.BackColor = Theme.PrimaryLight;
                };
                this.Controls.Add(btn);
                mx += 125;
            }
            y += 55;

            this.Controls.Add(Theme.CreateLabel("المبلغ المستلم:", Theme.FontBold, Theme.TextSecondary, 20, y));
            y += 28;
            txtPaid = new TextBox
            {
                Location = new Point(20, y),
                Size = new Size(360, 40),
                BackColor = Theme.SurfaceLight,
                ForeColor = Theme.TextPrimary,
                Font = new Font("Segoe UI", 16),
                BorderStyle = BorderStyle.FixedSingle,
                Text = total.ToString("N2"),
            };
            txtPaid.TextChanged += (s, e) =>
            {
                if (decimal.TryParse(txtPaid.Text, out decimal paid))
                {
                    ChangeAmount = paid - total;
                    lblChange.Text = $"الفكة: {Theme.FormatMoney(ChangeAmount)}";
                    lblChange.ForeColor = ChangeAmount >= 0 ? Theme.Success : Theme.Danger;
                }
            };
            this.Controls.Add(txtPaid);
            y += 50;

            // Quick amount buttons
            var amounts = new[] { 10, 20, 50, 100, 200, 500 };
            int ax = 20;
            foreach (var amt in amounts)
            {
                var amtCopy = amt;
                var btn = Theme.CreateButton($"{amt}", Theme.SurfaceLight, Theme.TextPrimary, ax, y, 57, 32);
                btn.Click += (s, e) => { txtPaid.Text = amtCopy.ToString(); };
                this.Controls.Add(btn);
                ax += 62;
            }
            y += 45;

            lblChange = Theme.CreateLabel($"الفكة: {Theme.FormatMoney(0)}", new Font("Segoe UI", 13, FontStyle.Bold), Theme.Accent, 20, y);
            this.Controls.Add(lblChange);
            y += 45;

            var btnConfirm = Theme.CreateButton("✅ تأكيد الدفع", Theme.Success, Color.White, 20, y, 360, 48);
            btnConfirm.Font = new Font("Segoe UI", 13, FontStyle.Bold);
            btnConfirm.Click += (s, e) =>
            {
                if (!decimal.TryParse(txtPaid.Text, out decimal paid) || paid < total && selectedMethod == "Cash")
                {
                    Theme.ShowError("المبلغ المستلم أقل من الإجمالي");
                    return;
                }
                PaidAmount = paid;
                ChangeAmount = paid - total;
                PaymentMethod = selectedMethod;
                this.DialogResult = DialogResult.OK;
                this.Close();
            };
            this.Controls.Add(btnConfirm);
        }
    }

    // =====================================================
    //  DISCOUNT DIALOG
    // =====================================================
    public class DiscountDialog : Form
    {
        public decimal DiscountValue { get; private set; }
        public string DiscountType { get; private set; }
        private TextBox txtValue;
        private RadioButton rbPercent, rbFixed;

        public DiscountDialog(decimal currentValue, string currentType)
        {
            DiscountValue = currentValue;
            DiscountType = currentType;
            InitializeForm();
        }

        private void InitializeForm()
        {
            this.Text = "تطبيق خصم";
            this.Size = new Size(320, 260);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Theme.Surface;
            this.RightToLeft = RightToLeft.Yes;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            int y = 20;
            this.Controls.Add(Theme.CreateLabel("نوع الخصم:", Theme.FontBold, Theme.TextSecondary, 20, y));
            y += 30;

            rbPercent = new RadioButton { Text = "نسبة مئوية (%)", Location = new Point(20, y), Font = Theme.FontBody, ForeColor = Theme.TextPrimary, Checked = DiscountType == "Percent", BackColor = Color.Transparent };
            rbFixed = new RadioButton { Text = "مبلغ ثابت (ر.س)", Location = new Point(170, y), Font = Theme.FontBody, ForeColor = Theme.TextPrimary, Checked = DiscountType == "Fixed", BackColor = Color.Transparent };
            this.Controls.Add(rbPercent);
            this.Controls.Add(rbFixed);
            y += 40;

            this.Controls.Add(Theme.CreateLabel("قيمة الخصم:", Theme.FontBold, Theme.TextSecondary, 20, y));
            y += 26;
            txtValue = Theme.CreateTextBox(20, y, 270);
            txtValue.Font = new Font("Segoe UI", 13);
            txtValue.Height = 38;
            txtValue.Text = DiscountValue.ToString("N2");
            this.Controls.Add(txtValue);
            y += 55;

            var btnApply = Theme.CreateButton("✅ تطبيق الخصم", Theme.Accent, Color.Black, 20, y, 270, 42);
            btnApply.Click += (s, e) =>
            {
                if (decimal.TryParse(txtValue.Text, out decimal val))
                {
                    DiscountValue = val;
                    DiscountType = rbPercent.Checked ? "Percent" : "Fixed";
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else Theme.ShowError("قيمة الخصم غير صحيحة");
            };
            this.Controls.Add(btnApply);
        }
    }

    // =====================================================
    //  SIZE SELECTOR DIALOG
    // =====================================================
    public class SizeSelectorForm : Form
    {
        public string? SelectedSizeName { get; private set; }
        public decimal SelectedPrice { get; private set; }

        public SizeSelectorForm(Product product)
        {
            this.Text = $"اختر الحجم - {product.Name}";
            this.Size = new Size(340, 80 + product.Sizes.Count * 54);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Theme.Surface;
            this.RightToLeft = RightToLeft.Yes;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;

            this.Controls.Add(Theme.CreateLabel($"اختر حجم {product.Name}:", Theme.FontBold, Theme.TextPrimary, 20, 15));

            int y = 50;
            foreach (var size in product.Sizes)
            {
                var sizeCopy = size;
                var btn = Theme.CreateButton($"{size.SizeName}  -  {Theme.FormatMoney(size.Price)}", Theme.Primary, Color.White, 20, y, 290, 44);
                btn.Click += (s, e) =>
                {
                    SelectedSizeName = sizeCopy.SizeName;
                    SelectedPrice = sizeCopy.Price;
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                };
                this.Controls.Add(btn);
                y += 50;
            }
        }
    }

    // =====================================================
    //  MERGE TABLE DIALOG
    // =====================================================
    public class MergeTableDialog : Form
    {
        public int TargetTableId { get; private set; }

        public MergeTableDialog()
        {
            this.Text = "دمج الطاولات";
            this.Size = new Size(360, 300);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Theme.Surface;
            this.RightToLeft = RightToLeft.Yes;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;

            this.Controls.Add(Theme.CreateLabel("اختر طاولة للدمج معها:", Theme.FontBold, Theme.TextPrimary, 20, 20));

            var grid = Theme.CreateDataGrid();
            grid.Location = new Point(10, 50);
            grid.Size = new Size(330, 180);
            grid.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "رقم الطاولة", Width = 100 },
                new DataGridViewTextBoxColumn { HeaderText = "الصالة", Width = 110 },
                new DataGridViewTextBoxColumn { HeaderText = "الحالة", Width = 100 }
            );

            try
            {
                var tables = BusinessLogic.GetTables();
                foreach (var t in tables)
                    grid.Rows.Add(t.TableNumber, t.HallName, t.Status);
            }
            catch { }

            this.Controls.Add(grid);

            var btnMerge = Theme.CreateButton("🔀 دمج", Theme.Success, Color.White, 20, 240, 140, 40);
            btnMerge.Click += (s, e) =>
            {
                if (grid.CurrentRow?.Index >= 0)
                {
                    var tables = BusinessLogic.GetTables();
                    if (grid.CurrentRow.Index < tables.Count)
                    {
                        TargetTableId = tables[grid.CurrentRow.Index].TableID;
                        this.DialogResult = DialogResult.OK;
                        this.Close();
                    }
                }
            };
            this.Controls.Add(btnMerge);

            var btnCancel = Theme.CreateButton("إلغاء", Theme.Danger, Color.White, 175, 240, 140, 40);
            btnCancel.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };
            this.Controls.Add(btnCancel);
        }
    }

    // =====================================================
    //  SPLIT BILL DIALOG
    // =====================================================
    public class SplitBillDialog : Form
    {
        public SplitBillDialog(List<OrderItem> items)
        {
            this.Text = "تقسيم الشيك";
            this.Size = new Size(500, 420);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Theme.Surface;
            this.RightToLeft = RightToLeft.Yes;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;

            this.Controls.Add(Theme.CreateLabel("اختر الأصناف للفاتورة المنفصلة:", Theme.FontBold, Theme.TextPrimary, 20, 15));

            var grid = Theme.CreateDataGrid();
            grid.Location = new Point(10, 45);
            grid.Size = new Size(470, 250);
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = true;
            grid.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "الصنف", Width = 200 },
                new DataGridViewTextBoxColumn { HeaderText = "الكمية", Width = 70 },
                new DataGridViewTextBoxColumn { HeaderText = "السعر", Width = 100 },
                new DataGridViewTextBoxColumn { HeaderText = "الإجمالي", Width = 100 }
            );
            foreach (var i in items)
                grid.Rows.Add(i.ProductName, i.Quantity, Theme.FormatMoney(i.UnitPrice), Theme.FormatMoney(i.TotalPrice));

            this.Controls.Add(grid);

            var btnSplit = Theme.CreateButton("✂ إنشاء فاتورة منفصلة", Theme.PrimaryLight, Color.White, 20, 310, 220, 42);
            btnSplit.Click += (s, e) =>
            {
                if (grid.SelectedRows.Count == 0) { Theme.ShowError("لم تختر أي صنف"); return; }
                decimal splitTotal = grid.SelectedRows.Cast<DataGridViewRow>().Sum(r => decimal.Parse(r.Cells[3].Value?.ToString()?.Replace(" ر.س", "") ?? "0"));
                Theme.ShowInfo($"فاتورة منفصلة بقيمة: {Theme.FormatMoney(splitTotal)}\n(يمكن الطباعة من شاشة الكاشير)");
                this.DialogResult = DialogResult.OK;
                this.Close();
            };
            this.Controls.Add(btnSplit);

            var btnClose = Theme.CreateButton("إغلاق", Theme.SurfaceLight, Theme.TextPrimary, 255, 310, 220, 42);
            btnClose.Click += (s, e) => this.Close();
            this.Controls.Add(btnClose);
        }
    }

    // =====================================================
    //  PENDING ORDERS DIALOG
    // =====================================================
    public class PendingOrdersDialog : Form
    {
        public Order? SelectedOrder { get; private set; }

        public PendingOrdersDialog()
        {
            this.Text = "الطلبات المعلقة";
            this.Size = new Size(560, 400);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Theme.Surface;
            this.RightToLeft = RightToLeft.Yes;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;

            var grid = Theme.CreateDataGrid();
            grid.Location = new Point(10, 10);
            grid.Size = new Size(530, 300);
            grid.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "#", Width = 60 },
                new DataGridViewTextBoxColumn { HeaderText = "النوع", Width = 90 },
                new DataGridViewTextBoxColumn { HeaderText = "الطاولة", Width = 90 },
                new DataGridViewTextBoxColumn { HeaderText = "العميل", Width = 130 },
                new DataGridViewTextBoxColumn { HeaderText = "الإجمالي", Width = 100 },
                new DataGridViewTextBoxColumn { HeaderText = "الوقت", Width = 60 }
            );

            List<Order> pending = new();
            try
            {
                pending = BusinessLogic.GetOrdersToday().Where(o => o.Status == "Pending").ToList();
                foreach (var o in pending)
                    grid.Rows.Add(o.OrderID, o.OrderType, o.TableNumber, o.CustomerName, Theme.FormatMoney(o.Total), o.CreatedAt.ToString("HH:mm"));
            }
            catch { }

            this.Controls.Add(grid);

            var btnSelect = Theme.CreateButton("✅ فتح الطلب المحدد", Theme.Success, Color.White, 10, 322, 260, 42);
            btnSelect.Click += (s, e) =>
            {
                int idx = grid.CurrentRow?.Index ?? -1;
                if (idx >= 0 && idx < pending.Count)
                {
                    SelectedOrder = pending[idx];
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
            };
            this.Controls.Add(btnSelect);

            var btnClose = Theme.CreateButton("إغلاق", Theme.SurfaceLight, Theme.TextPrimary, 285, 322, 255, 42);
            btnClose.Click += (s, e) => this.Close();
            this.Controls.Add(btnClose);
        }
    }
}
