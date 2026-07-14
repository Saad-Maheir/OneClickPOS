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
    //  PRODUCTS MANAGEMENT FORM
    // =====================================================
    public class ProductsForm : Form
    {
        private DataGridView gridProducts, gridCategories;

        public ProductsForm()
        {
            this.Text = "إدارة المنتجات والأقسام";
            this.Size = new Size(1100, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Theme.Background;
            this.RightToLeft = RightToLeft.Yes;

            var tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
            tabs.Font = Theme.FontBody;

            var tabProducts = new TabPage("📦 الأصناف");
            tabProducts.BackColor = Theme.Background;
            BuildProductsTab(tabProducts);
            tabs.TabPages.Add(tabProducts);

            var tabCats = new TabPage("📁 الأقسام");
            tabCats.BackColor = Theme.Background;
            BuildCategoriesTab(tabCats);
            tabs.TabPages.Add(tabCats);

            this.Controls.Add(tabs);
        }

        private void BuildProductsTab(TabPage tab)
        {
            var toolbar = new Panel { Height = 50, Dock = DockStyle.Top, BackColor = Theme.Surface };
            var btnAdd = Theme.CreateButton("➕ إضافة صنف", Theme.Success, Color.White, 10, 10, 140, 34);
            btnAdd.Click += (s, e) => ShowProductEditor(null);
            toolbar.Controls.Add(btnAdd);
            tab.Controls.Add(toolbar);

            gridProducts = Theme.CreateDataGrid();
            gridProducts.Dock = DockStyle.Fill;
            gridProducts.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "#", Width = 50 },
                new DataGridViewTextBoxColumn { HeaderText = "اسم الصنف", Width = 180 },
                new DataGridViewTextBoxColumn { HeaderText = "القسم", Width = 120 },
                new DataGridViewTextBoxColumn { HeaderText = "السعر", Width = 90 },
                new DataGridViewTextBoxColumn { HeaderText = "التكلفة", Width = 90 },
                new DataGridViewTextBoxColumn { HeaderText = "الباركود", Width = 120 },
                new DataGridViewTextBoxColumn { HeaderText = "الحالة", Width = 70 }
            );

            gridProducts.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0)
                {
                    try
                    {
                        var products = BusinessLogic.GetProducts();
                        if (e.RowIndex < products.Count)
                            ShowProductEditor(products[e.RowIndex]);
                    }
                    catch { }
                }
            };

            tab.Controls.Add(gridProducts);
            LoadProducts();
        }

        private void BuildCategoriesTab(TabPage tab)
        {
            var toolbar = new Panel { Height = 50, Dock = DockStyle.Top, BackColor = Theme.Surface };
            var btnAdd = Theme.CreateButton("➕ إضافة قسم", Theme.Success, Color.White, 10, 10, 140, 34);
            btnAdd.Click += (s, e) =>
            {
                var name = Microsoft.VisualBasic.Interaction.InputBox("اسم القسم الجديد:", "قسم جديد");
                if (!string.IsNullOrWhiteSpace(name))
                {
                    using var conn = DatabaseHelper.GetConnection();
                    conn.Execute("INSERT INTO Categories (Name, IsActive) VALUES (@name, 1)", new { name });
                    LoadCategories();
                }
            };
            toolbar.Controls.Add(btnAdd);
            tab.Controls.Add(toolbar);

            gridCategories = Theme.CreateDataGrid();
            gridCategories.Dock = DockStyle.Fill;
            gridCategories.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "#", Width = 60 },
                new DataGridViewTextBoxColumn { HeaderText = "اسم القسم", Width = 200 },
                new DataGridViewTextBoxColumn { HeaderText = "عدد الأصناف", Width = 120 }
            );
            tab.Controls.Add(gridCategories);
            LoadCategories();
        }

        private void LoadProducts()
        {
            gridProducts.Rows.Clear();
            try
            {
                var products = BusinessLogic.GetProducts();
                foreach (var p in products)
                    gridProducts.Rows.Add(p.ProductID, p.Name, p.CategoryName, Theme.FormatMoney(p.BasePrice), Theme.FormatMoney(p.Cost), p.Barcode, p.IsActive ? "نشط" : "موقوف");
            }
            catch (Exception ex) { Theme.ShowError("خطأ في تحميل الأصناف: " + ex.Message); }
        }

        private void LoadCategories()
        {
            gridCategories.Rows.Clear();
            try
            {
                var cats = BusinessLogic.GetCategories();
                var products = BusinessLogic.GetProducts();
                foreach (var c in cats)
                    gridCategories.Rows.Add(c.CategoryID, c.Name, products.Count(p => p.CategoryID == c.CategoryID));
            }
            catch { }
        }

        private void ShowProductEditor(Product? existing)
        {
            var dlg = new ProductEditorDialog(existing);
            if (dlg.ShowDialog(this) == DialogResult.OK) LoadProducts();
        }
    }

    // =====================================================
    //  PRODUCT EDITOR DIALOG
    // =====================================================
    public class ProductEditorDialog : Form
    {
        private readonly Product? _existing;
        private TextBox txtName, txtBarcode, txtPrice, txtCost;
        private ComboBox cmbCategory;

        public ProductEditorDialog(Product? existing)
        {
            _existing = existing;
            this.Text = existing == null ? "إضافة صنف جديد" : "تعديل الصنف";
            this.Size = new Size(440, 380);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Theme.Surface;
            this.RightToLeft = RightToLeft.Yes;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;

            int y = 20;
            void AddRow(string label, Control ctrl)
            {
                this.Controls.Add(Theme.CreateLabel(label, Theme.FontBold, Theme.TextSecondary, 20, y));
                y += 24; ctrl.Location = new Point(20, y); ctrl.Width = 390;
                this.Controls.Add(ctrl); y += 44;
            }

            this.Controls.Add(Theme.CreateLabel(this.Text, Theme.FontHeading, Theme.TextPrimary, 20, y)); y += 40;

            cmbCategory = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Theme.SurfaceLight, ForeColor = Theme.TextPrimary, Font = Theme.FontBody };
            AddRow("القسم:", cmbCategory);
            txtName    = Theme.CreateTextBox(0, 0, 0); AddRow("اسم الصنف:", txtName);
            txtPrice   = Theme.CreateTextBox(0, 0, 0); AddRow("السعر:", txtPrice);
            txtCost    = Theme.CreateTextBox(0, 0, 0); AddRow("التكلفة:", txtCost);
            txtBarcode = Theme.CreateTextBox(0, 0, 0); AddRow("الباركود:", txtBarcode);

            try
            {
                var cats = BusinessLogic.GetCategories();
                foreach (var c in cats) cmbCategory.Items.Add(new ComboItem(c.CategoryID, c.Name));
                if (existing != null)
                {
                    for (int i = 0; i < cmbCategory.Items.Count; i++)
                        if (((ComboItem)cmbCategory.Items[i]).Id == existing.CategoryID) { cmbCategory.SelectedIndex = i; break; }
                    txtName.Text    = existing.Name;
                    txtPrice.Text   = existing.BasePrice.ToString("N2");
                    txtCost.Text    = existing.Cost.ToString("N2");
                    txtBarcode.Text = existing.Barcode ?? "";
                }
                else if (cmbCategory.Items.Count > 0) cmbCategory.SelectedIndex = 0;
            }
            catch { }

            var btnSave = Theme.CreateButton("💾 حفظ", Theme.Success, Color.White, 20, y, 190, 42);
            btnSave.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtName.Text)) { Theme.ShowError("أدخل اسم الصنف"); return; }
                if (!decimal.TryParse(txtPrice.Text, out decimal price)) { Theme.ShowError("السعر غير صحيح"); return; }
                decimal.TryParse(txtCost.Text, out decimal cost);
                int catId = cmbCategory.SelectedItem is ComboItem ci ? ci.Id : 0;

                using var conn = DatabaseHelper.GetConnection();
                if (_existing == null)
                    conn.Execute("INSERT INTO Products (CategoryID, Name, Barcode, BasePrice, Cost, IsActive) VALUES (@catId, @name, @barcode, @price, @cost, 1)",
                        new { catId, name = txtName.Text, barcode = txtBarcode.Text, price, cost });
                else
                    conn.Execute("UPDATE Products SET CategoryID=@catId, Name=@name, Barcode=@barcode, BasePrice=@price, Cost=@cost WHERE ProductID=@id",
                        new { catId, name = txtName.Text, barcode = txtBarcode.Text, price, cost, id = _existing.ProductID });
                this.DialogResult = DialogResult.OK;
                this.Close();
            };
            this.Controls.Add(btnSave);

            var btnCancel = Theme.CreateButton("إلغاء", Theme.SurfaceLight, Theme.TextPrimary, 220, y, 190, 42);
            btnCancel.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };
            this.Controls.Add(btnCancel);
        }
    }

    // =====================================================
    //  TABLES MANAGEMENT FORM
    // =====================================================
    public class TablesForm : Form
    {
        private FlowLayoutPanel pnlTables;
        private ComboBox cmbHall;

        public TablesForm()
        {
            this.Text = "إدارة الطاولات";
            this.Size = new Size(900, 620);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Theme.Background;
            this.RightToLeft = RightToLeft.Yes;

            var header = new Panel { Height = 55, Dock = DockStyle.Top, BackColor = Theme.Surface };

            this.Controls.Add(Theme.CreateLabel("🪑 الطاولات والصالات", Theme.FontHeading, Theme.TextPrimary, 10, 10));
            header.Controls.Add(Theme.CreateLabel("الصالة:", Theme.FontBold, Theme.TextSecondary, 10, 18));

            cmbHall = new ComboBox { Location = new Point(70, 14), Size = new Size(160, 28), DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Theme.SurfaceLight, ForeColor = Theme.TextPrimary };
            cmbHall.Items.Add("الكل");
            try
            {
                using var conn = DatabaseHelper.GetConnection();
                var halls = conn.Query<Hall>("SELECT * FROM Halls WHERE IsActive=1").ToList();
                foreach (var h in halls) cmbHall.Items.Add(h.Name);
            }
            catch { }
            cmbHall.SelectedIndex = 0;
            cmbHall.SelectedIndexChanged += (s, e) => LoadTables();
            header.Controls.Add(cmbHall);

            var btnRefresh = Theme.CreateButton("🔄 تحديث", Theme.PrimaryLight, Color.White, 245, 13, 100, 32);
            btnRefresh.Click += (s, e) => LoadTables();
            header.Controls.Add(btnRefresh);

            var btnAdd = Theme.CreateButton("➕ إضافة طاولة", Theme.Success, Color.White, 360, 13, 150, 32);
            btnAdd.Click += (s, e) => AddTable();
            header.Controls.Add(btnAdd);

            this.Controls.Add(header);

            pnlTables = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.Background, Padding = new Padding(15), WrapContents = true };
            this.Controls.Add(pnlTables);

            LoadTables();
        }

        private void LoadTables()
        {
            pnlTables.Controls.Clear();
            try
            {
                var tables = BusinessLogic.GetTables();
                foreach (var t in tables)
                {
                    var tCopy = t;
                    bool occupied = t.Status == "Occupied";
                    var card = new Panel
                    {
                        Size = new Size(140, 120),
                        BackColor = occupied ? Color.FromArgb(60, 20, 20) : Color.FromArgb(20, 60, 30),
                        Margin = new Padding(8),
                        Cursor = Cursors.Hand,
                    };
                    card.Paint += (s, e) =>
                    {
                        using var pen = new Pen(occupied ? Theme.Danger : Theme.Success, 2);
                        e.Graphics.DrawRectangle(pen, 1, 1, card.Width - 3, card.Height - 3);
                    };

                    var lblNum = new Label { Text = tCopy.TableNumber, Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = occupied ? Theme.Danger : Theme.Success, AutoSize = false, Size = new Size(140, 40), TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.Transparent, Location = new Point(0, 10) };
                    var lblHall = new Label { Text = tCopy.HallName, Font = Theme.FontSmall, ForeColor = Theme.TextSecondary, AutoSize = false, Size = new Size(140, 20), TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.Transparent, Location = new Point(0, 52) };
                    var lblStatus = new Label { Text = occupied ? "🔴 مشغولة" : "🟢 فارغة", Font = Theme.FontBold, ForeColor = occupied ? Theme.Danger : Theme.Success, AutoSize = false, Size = new Size(140, 22), TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.Transparent, Location = new Point(0, 72) };

                    card.Controls.AddRange(new Control[] { lblNum, lblHall, lblStatus });
                    card.Click += (s, e) =>
                    {
                        if (occupied && Theme.Confirm($"تحرير الطاولة {tCopy.TableNumber}؟") == DialogResult.Yes)
                        {
                            BusinessLogic.UpdateTableStatus(tCopy.TableID, "Empty");
                            LoadTables();
                        }
                    };
                    pnlTables.Controls.Add(card);
                }
            }
            catch (Exception ex) { Theme.ShowError("خطأ: " + ex.Message); }
        }

        private void AddTable()
        {
            var num = Microsoft.VisualBasic.Interaction.InputBox("رقم الطاولة الجديدة:", "طاولة جديدة");
            if (!string.IsNullOrWhiteSpace(num))
            {
                using var conn = DatabaseHelper.GetConnection();
                conn.Execute("INSERT INTO Tables (HallID, TableNumber, Capacity, Status, IsActive) VALUES (1, @num, 4, 'Empty', 1)", new { num });
                LoadTables();
            }
        }
    }

    // =====================================================
    //  CUSTOMERS FORM
    // =====================================================
    public class CustomersForm : Form
    {
        private DataGridView grid;

        public CustomersForm()
        {
            this.Text = "إدارة العملاء";
            this.Size = new Size(900, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Theme.Background;
            this.RightToLeft = RightToLeft.Yes;

            var toolbar = new Panel { Height = 50, Dock = DockStyle.Top, BackColor = Theme.Surface };
            var btnAdd = Theme.CreateButton("➕ إضافة عميل", Theme.Success, Color.White, 10, 10, 150, 32);
            btnAdd.Click += (s, e) => AddEditCustomer(null);
            toolbar.Controls.Add(btnAdd);
            this.Controls.Add(toolbar);

            grid = Theme.CreateDataGrid();
            grid.Dock = DockStyle.Fill;
            grid.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "#", Width = 60 },
                new DataGridViewTextBoxColumn { HeaderText = "الاسم", Width = 180 },
                new DataGridViewTextBoxColumn { HeaderText = "الهاتف", Width = 130 },
                new DataGridViewTextBoxColumn { HeaderText = "العنوان", Width = 200 },
                new DataGridViewTextBoxColumn { HeaderText = "الرصيد", Width = 110 }
            );
            grid.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0) { var custs = BusinessLogic.GetCustomers(); if (e.RowIndex < custs.Count) AddEditCustomer(custs[e.RowIndex]); }
            };
            this.Controls.Add(grid);
            LoadCustomers();
        }

        private void LoadCustomers()
        {
            grid.Rows.Clear();
            foreach (var c in BusinessLogic.GetCustomers())
                grid.Rows.Add(c.CustomerID, c.Name, c.Phone, c.Address, Theme.FormatMoney(c.Balance));
        }

        private void AddEditCustomer(Customer? existing)
        {
            var dlg = new CustomerEditorDialog(existing);
            if (dlg.ShowDialog(this) == DialogResult.OK) LoadCustomers();
        }
    }

    public class CustomerEditorDialog : Form
    {
        private readonly Customer? _existing;
        private TextBox txtName, txtPhone, txtAddress;

        public CustomerEditorDialog(Customer? existing)
        {
            _existing = existing;
            this.Text = existing == null ? "إضافة عميل" : "تعديل عميل";
            this.Size = new Size(400, 320);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Theme.Surface;
            this.RightToLeft = RightToLeft.Yes;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;

            int y = 20;
            this.Controls.Add(Theme.CreateLabel(this.Text, Theme.FontHeading, Theme.TextPrimary, 20, y)); y += 40;

            void AddRow(string lbl, TextBox tb)
            {
                this.Controls.Add(Theme.CreateLabel(lbl, Theme.FontBold, Theme.TextSecondary, 20, y)); y += 22;
                tb.Location = new Point(20, y); tb.Width = 340; this.Controls.Add(tb); y += 40;
            }
            txtName    = Theme.CreateTextBox(0, 0, 0); AddRow("الاسم:", txtName);
            txtPhone   = Theme.CreateTextBox(0, 0, 0); AddRow("الهاتف:", txtPhone);
            txtAddress = Theme.CreateTextBox(0, 0, 0); AddRow("العنوان:", txtAddress);

            if (existing != null)
            {
                txtName.Text    = existing.Name;
                txtPhone.Text   = existing.Phone ?? "";
                txtAddress.Text = existing.Address ?? "";
            }

            var btnSave = Theme.CreateButton("💾 حفظ", Theme.Success, Color.White, 20, y, 160, 42);
            btnSave.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtName.Text)) { Theme.ShowError("أدخل اسم العميل"); return; }
                using var conn = DatabaseHelper.GetConnection();
                if (_existing == null)
                    conn.Execute("INSERT INTO Customers (Name, Phone, Address, Balance, IsActive) VALUES (@n, @p, @a, 0, 1)",
                        new { n = txtName.Text, p = txtPhone.Text, a = txtAddress.Text });
                else
                    conn.Execute("UPDATE Customers SET Name=@n, Phone=@p, Address=@a WHERE CustomerID=@id",
                        new { n = txtName.Text, p = txtPhone.Text, a = txtAddress.Text, id = _existing.CustomerID });
                this.DialogResult = DialogResult.OK; this.Close();
            };
            this.Controls.Add(btnSave);
            var btnCancel = Theme.CreateButton("إلغاء", Theme.SurfaceLight, Theme.TextPrimary, 200, y, 160, 42);
            btnCancel.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };
            this.Controls.Add(btnCancel);
        }
    }

    // =====================================================
    //  SUPPLIERS FORM
    // =====================================================
    public class SuppliersForm : Form
    {
        private DataGridView grid;

        public SuppliersForm()
        {
            this.Text = "إدارة الموردين";
            this.Size = new Size(900, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Theme.Background;
            this.RightToLeft = RightToLeft.Yes;

            var toolbar = new Panel { Height = 50, Dock = DockStyle.Top, BackColor = Theme.Surface };
            var btnAdd = Theme.CreateButton("➕ إضافة مورد", Theme.Success, Color.White, 10, 10, 150, 32);
            btnAdd.Click += (s, e) =>
            {
                var dlg = new SupplierEditorDialog(null);
                if (dlg.ShowDialog(this) == DialogResult.OK) LoadSuppliers();
            };
            toolbar.Controls.Add(btnAdd);
            this.Controls.Add(toolbar);

            grid = Theme.CreateDataGrid();
            grid.Dock = DockStyle.Fill;
            grid.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "#", Width = 60 },
                new DataGridViewTextBoxColumn { HeaderText = "اسم المورد", Width = 200 },
                new DataGridViewTextBoxColumn { HeaderText = "الهاتف", Width = 130 },
                new DataGridViewTextBoxColumn { HeaderText = "العنوان", Width = 200 },
                new DataGridViewTextBoxColumn { HeaderText = "الرصيد الآجل", Width = 120 }
            );
            grid.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0)
                {
                    var supp = BusinessLogic.GetSuppliers();
                    if (e.RowIndex < supp.Count)
                    {
                        var dlg = new SupplierEditorDialog(supp[e.RowIndex]);
                        if (dlg.ShowDialog(this) == DialogResult.OK) LoadSuppliers();
                    }
                }
            };
            this.Controls.Add(grid);
            LoadSuppliers();
        }

        private void LoadSuppliers()
        {
            grid.Rows.Clear();
            foreach (var s in BusinessLogic.GetSuppliers())
                grid.Rows.Add(s.SupplierID, s.Name, s.Phone, s.Address, Theme.FormatMoney(s.Balance));
        }
    }

    public class SupplierEditorDialog : Form
    {
        private readonly Supplier? _existing;
        private TextBox txtName, txtPhone, txtAddress;

        public SupplierEditorDialog(Supplier? existing)
        {
            _existing = existing;
            this.Text = existing == null ? "إضافة مورد" : "تعديل مورد";
            this.Size = new Size(400, 300);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Theme.Surface;
            this.RightToLeft = RightToLeft.Yes;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;

            int y = 20;
            this.Controls.Add(Theme.CreateLabel(this.Text, Theme.FontHeading, Theme.TextPrimary, 20, y)); y += 40;
            void AddRow(string lbl, TextBox tb)
            {
                this.Controls.Add(Theme.CreateLabel(lbl, Theme.FontBold, Theme.TextSecondary, 20, y)); y += 22;
                tb.Location = new Point(20, y); tb.Width = 340; this.Controls.Add(tb); y += 40;
            }
            txtName    = Theme.CreateTextBox(0, 0, 0); AddRow("الاسم:", txtName);
            txtPhone   = Theme.CreateTextBox(0, 0, 0); AddRow("الهاتف:", txtPhone);
            txtAddress = Theme.CreateTextBox(0, 0, 0); AddRow("العنوان:", txtAddress);

            if (existing != null) { txtName.Text = existing.Name; txtPhone.Text = existing.Phone ?? ""; txtAddress.Text = existing.Address ?? ""; }

            var btnSave = Theme.CreateButton("💾 حفظ", Theme.Success, Color.White, 20, y, 160, 42);
            btnSave.Click += (s, e) =>
            {
                using var conn = DatabaseHelper.GetConnection();
                if (_existing == null)
                    conn.Execute("INSERT INTO Suppliers (Name, Phone, Address, Balance, IsActive) VALUES (@n, @p, @a, 0, 1)", new { n = txtName.Text, p = txtPhone.Text, a = txtAddress.Text });
                else
                    conn.Execute("UPDATE Suppliers SET Name=@n, Phone=@p, Address=@a WHERE SupplierID=@id", new { n = txtName.Text, p = txtPhone.Text, a = txtAddress.Text, id = _existing.SupplierID });
                this.DialogResult = DialogResult.OK; this.Close();
            };
            this.Controls.Add(btnSave);
        }
    }

    // =====================================================
    //  INVENTORY FORM
    // =====================================================
    public class InventoryForm : Form
    {
        private DataGridView grid;

        public InventoryForm()
        {
            this.Text = "إدارة المخازن والخامات";
            this.Size = new Size(1000, 640);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Theme.Background;
            this.RightToLeft = RightToLeft.Yes;

            var toolbar = new Panel { Height = 50, Dock = DockStyle.Top, BackColor = Theme.Surface };
            var btnAdd = Theme.CreateButton("➕ إضافة خامة", Theme.Success, Color.White, 10, 10, 150, 32);
            btnAdd.Click += (s, e) => ShowMaterialEditor(null);
            toolbar.Controls.Add(btnAdd);

            var btnAdjust = Theme.CreateButton("⚖ تسوية الجرد", Theme.Accent, Color.Black, 170, 10, 150, 32);
            btnAdjust.Click += (s, e) => ShowAdjustmentDialog();
            toolbar.Controls.Add(btnAdjust);
            this.Controls.Add(toolbar);

            grid = Theme.CreateDataGrid();
            grid.Dock = DockStyle.Fill;
            grid.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "#", Width = 55 },
                new DataGridViewTextBoxColumn { HeaderText = "اسم الخامة", Width = 180 },
                new DataGridViewTextBoxColumn { HeaderText = "الفئة", Width = 110 },
                new DataGridViewTextBoxColumn { HeaderText = "الوحدة", Width = 80 },
                new DataGridViewTextBoxColumn { HeaderText = "الكمية الحالية", Width = 120 },
                new DataGridViewTextBoxColumn { HeaderText = "الحد الأدنى", Width = 100 },
                new DataGridViewTextBoxColumn { HeaderText = "التكلفة", Width = 90 }
            );
            grid.CellFormatting += (s, e) =>
            {
                if (e.ColumnIndex == 4 && e.RowIndex >= 0)
                {
                    var inv = BusinessLogic.GetInventory();
                    if (e.RowIndex < inv.Count && inv[e.RowIndex].Quantity <= inv[e.RowIndex].MinQuantity)
                        e.CellStyle.BackColor = Color.FromArgb(60, 10, 10);
                }
            };
            this.Controls.Add(grid);
            LoadInventory();
        }

        private void LoadInventory()
        {
            grid.Rows.Clear();
            foreach (var m in BusinessLogic.GetInventory())
                grid.Rows.Add(m.MaterialID, m.Name, m.Category, m.Unit, m.Quantity.ToString("N3"), m.MinQuantity.ToString("N3"), Theme.FormatMoney(m.Cost));
        }

        private void ShowMaterialEditor(RawMaterial? existing)
        {
            var dlg = new MaterialEditorDialog(existing);
            if (dlg.ShowDialog(this) == DialogResult.OK) LoadInventory();
        }

        private void ShowAdjustmentDialog()
        {
            int idx = grid.CurrentRow?.Index ?? -1;
            if (idx < 0) { Theme.ShowError("اختر خامة أولاً"); return; }
            var inv = BusinessLogic.GetInventory();
            if (idx < inv.Count)
            {
                var mat = inv[idx];
                var newQtyStr = Microsoft.VisualBasic.Interaction.InputBox($"أدخل الكمية الفعلية لـ ({mat.Name}):", "تسوية الجرد", mat.Quantity.ToString("N3"));
                if (decimal.TryParse(newQtyStr, out decimal newQty))
                {
                    var reason = Microsoft.VisualBasic.Interaction.InputBox("سبب التسوية:", "سبب التسوية", "جرد فعلي");
                    try
                    {
                        BusinessLogic.SaveInventoryAdjustment(mat.MaterialID, newQty, reason);
                        Theme.ShowInfo("تم تسجيل تسوية الجرد بنجاح");
                        LoadInventory();
                    }
                    catch (Exception ex) { Theme.ShowError("خطأ: " + ex.Message); }
                }
            }
        }
    }

    public class MaterialEditorDialog : Form
    {
        private readonly RawMaterial? _existing;
        private TextBox txtName, txtCat, txtUnit, txtQty, txtMinQty, txtCost;

        public MaterialEditorDialog(RawMaterial? existing)
        {
            _existing = existing;
            this.Text = existing == null ? "إضافة خامة" : "تعديل خامة";
            this.Size = new Size(420, 420);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Theme.Surface;
            this.RightToLeft = RightToLeft.Yes;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;

            int y = 15;
            this.Controls.Add(Theme.CreateLabel(this.Text, Theme.FontHeading, Theme.TextPrimary, 20, y)); y += 38;
            void Row(string lbl, TextBox tb)
            {
                this.Controls.Add(Theme.CreateLabel(lbl, Theme.FontBold, Theme.TextSecondary, 20, y)); y += 20;
                tb.Location = new Point(20, y); tb.Width = 360; this.Controls.Add(tb); y += 36;
            }
            txtName   = Theme.CreateTextBox(0, 0, 0); Row("اسم الخامة:", txtName);
            txtCat    = Theme.CreateTextBox(0, 0, 0); Row("الفئة:", txtCat);
            txtUnit   = Theme.CreateTextBox(0, 0, 0); Row("الوحدة (كغ، لتر، قطعة):", txtUnit);
            txtQty    = Theme.CreateTextBox(0, 0, 0); Row("الكمية الحالية:", txtQty);
            txtMinQty = Theme.CreateTextBox(0, 0, 0); Row("الحد الأدنى للتنبيه:", txtMinQty);
            txtCost   = Theme.CreateTextBox(0, 0, 0); Row("التكلفة للوحدة:", txtCost);

            if (existing != null)
            {
                txtName.Text   = existing.Name;
                txtCat.Text    = existing.Category ?? "";
                txtUnit.Text   = existing.Unit;
                txtQty.Text    = existing.Quantity.ToString("N3");
                txtMinQty.Text = existing.MinQuantity.ToString("N3");
                txtCost.Text   = existing.Cost.ToString("N2");
            }

            var btnSave = Theme.CreateButton("💾 حفظ", Theme.Success, Color.White, 20, y, 175, 40);
            btnSave.Click += (s, e) =>
            {
                decimal.TryParse(txtQty.Text, out decimal qty);
                decimal.TryParse(txtMinQty.Text, out decimal minQty);
                decimal.TryParse(txtCost.Text, out decimal cost);
                using var conn = DatabaseHelper.GetConnection();
                if (_existing == null)
                    conn.Execute("INSERT INTO RawMaterials (Name, Category, Unit, Quantity, MinQuantity, Cost) VALUES (@n, @c, @u, @q, @mq, @co)",
                        new { n = txtName.Text, c = txtCat.Text, u = txtUnit.Text, q = qty, mq = minQty, co = cost });
                else
                    conn.Execute("UPDATE RawMaterials SET Name=@n, Category=@c, Unit=@u, Quantity=@q, MinQuantity=@mq, Cost=@co WHERE MaterialID=@id",
                        new { n = txtName.Text, c = txtCat.Text, u = txtUnit.Text, q = qty, mq = minQty, co = cost, id = _existing.MaterialID });
                this.DialogResult = DialogResult.OK; this.Close();
            };
            this.Controls.Add(btnSave);
        }
    }

    // =====================================================
    //  EXPENSES FORM
    // =====================================================
    public class ExpensesForm : Form
    {
        private DataGridView grid;

        public ExpensesForm()
        {
            this.Text = "المصروفات النثرية";
            this.Size = new Size(800, 580);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Theme.Background;
            this.RightToLeft = RightToLeft.Yes;

            var toolbar = new Panel { Height = 50, Dock = DockStyle.Top, BackColor = Theme.Surface };
            var btnAdd = Theme.CreateButton("➕ إضافة مصروف", Theme.Success, Color.White, 10, 10, 160, 32);
            btnAdd.Click += (s, e) => AddExpense();
            toolbar.Controls.Add(btnAdd);
            this.Controls.Add(toolbar);

            grid = Theme.CreateDataGrid();
            grid.Dock = DockStyle.Fill;
            grid.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "#", Width = 60 },
                new DataGridViewTextBoxColumn { HeaderText = "الفئة", Width = 150 },
                new DataGridViewTextBoxColumn { HeaderText = "المبلغ", Width = 110 },
                new DataGridViewTextBoxColumn { HeaderText = "من", Width = 90 },
                new DataGridViewTextBoxColumn { HeaderText = "الوصف", Width = 250 },
                new DataGridViewTextBoxColumn { HeaderText = "التاريخ", Width = 110 }
            );
            this.Controls.Add(grid);
            LoadExpenses();
        }

        private void LoadExpenses()
        {
            grid.Rows.Clear();
            foreach (var e in BusinessLogic.GetExpensesToday())
                grid.Rows.Add(e.ExpenseID, e.Category, Theme.FormatMoney(e.Amount), e.PaidFrom, e.Description, e.Date.ToString("dd/MM/yyyy"));
        }

        private void AddExpense()
        {
            if (BusinessLogic.ActiveShift == null) { Theme.ShowError("يجب فتح وردية أولاً"); return; }
            var dlg = new ExpenseEditorDialog();
            if (dlg.ShowDialog(this) == DialogResult.OK) LoadExpenses();
        }
    }

    public class ExpenseEditorDialog : Form
    {
        private TextBox txtCategory, txtAmount, txtDesc;
        private RadioButton rbCash, rbCard;

        public ExpenseEditorDialog()
        {
            this.Text = "إضافة مصروف";
            this.Size = new Size(380, 340);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Theme.Surface;
            this.RightToLeft = RightToLeft.Yes;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;

            int y = 20;
            this.Controls.Add(Theme.CreateLabel("إضافة مصروف نثري", Theme.FontHeading, Theme.TextPrimary, 20, y)); y += 40;
            void Row(string lbl, TextBox tb)
            {
                this.Controls.Add(Theme.CreateLabel(lbl, Theme.FontBold, Theme.TextSecondary, 20, y)); y += 20;
                tb.Location = new Point(20, y); tb.Width = 320; this.Controls.Add(tb); y += 36;
            }
            txtCategory = Theme.CreateTextBox(0, 0, 0); Row("الفئة (إيجار، كهرباء، نثريات...):", txtCategory);
            txtAmount   = Theme.CreateTextBox(0, 0, 0); Row("المبلغ (ر.س):", txtAmount);
            txtDesc     = Theme.CreateTextBox(0, 0, 0); Row("الوصف:", txtDesc);

            rbCash = new RadioButton { Text = "نقداً", Location = new Point(20, y), Checked = true, ForeColor = Theme.TextPrimary, BackColor = Color.Transparent, Font = Theme.FontBody };
            rbCard = new RadioButton { Text = "بطاقة", Location = new Point(100, y), ForeColor = Theme.TextPrimary, BackColor = Color.Transparent, Font = Theme.FontBody };
            this.Controls.Add(rbCash); this.Controls.Add(rbCard); y += 40;

            var btnSave = Theme.CreateButton("💾 حفظ المصروف", Theme.Success, Color.White, 20, y, 320, 42);
            btnSave.Click += (s, e) =>
            {
                if (!decimal.TryParse(txtAmount.Text, out decimal amount)) { Theme.ShowError("المبلغ غير صحيح"); return; }
                try
                {
                    BusinessLogic.SaveExpense(txtCategory.Text, amount, rbCash.Checked ? "Cash" : "Card", txtDesc.Text);
                    this.DialogResult = DialogResult.OK; this.Close();
                }
                catch (Exception ex) { Theme.ShowError("خطأ: " + ex.Message); }
            };
            this.Controls.Add(btnSave);
        }
    }

    // =====================================================
    //  PURCHASES FORM
    // =====================================================
    public class PurchasesForm : Form
    {
        private DataGridView grid;

        public PurchasesForm()
        {
            this.Text = "فواتير المشتريات";
            this.Size = new Size(1000, 650);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Theme.Background;
            this.RightToLeft = RightToLeft.Yes;

            var toolbar = new Panel { Height = 50, Dock = DockStyle.Top, BackColor = Theme.Surface };
            var btnAdd = Theme.CreateButton("➕ فاتورة شراء جديدة", Theme.Success, Color.White, 10, 10, 180, 32);
            btnAdd.Click += (s, e) =>
            {
                var dlg = new PurchaseEditorDialog();
                if (dlg.ShowDialog(this) == DialogResult.OK) LoadPurchases();
            };
            toolbar.Controls.Add(btnAdd);
            this.Controls.Add(toolbar);

            grid = Theme.CreateDataGrid();
            grid.Dock = DockStyle.Fill;
            grid.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "#", Width = 60 },
                new DataGridViewTextBoxColumn { HeaderText = "المورد", Width = 160 },
                new DataGridViewTextBoxColumn { HeaderText = "رقم الفاتورة", Width = 130 },
                new DataGridViewTextBoxColumn { HeaderText = "الإجمالي", Width = 110 },
                new DataGridViewTextBoxColumn { HeaderText = "طريقة الدفع", Width = 120 },
                new DataGridViewTextBoxColumn { HeaderText = "التاريخ", Width = 110 }
            );
            this.Controls.Add(grid);
            LoadPurchases();
        }

        private void LoadPurchases()
        {
            grid.Rows.Clear();
            try
            {
                using var conn = DatabaseHelper.GetConnection();
                var purchases = conn.Query<Purchase>(@"SELECT p.*, s.Name as SupplierName FROM Purchases p LEFT JOIN Suppliers s ON p.SupplierID = s.SupplierID ORDER BY p.PurchaseID DESC LIMIT 100").ToList();
                foreach (var p in purchases)
                    grid.Rows.Add(p.PurchaseID, p.SupplierName, p.InvoiceNumber, Theme.FormatMoney(p.Total), p.PaymentMethod, p.Date.ToString("dd/MM/yyyy"));
            }
            catch { }
        }
    }

    public class PurchaseEditorDialog : Form
    {
        private ComboBox cmbSupplier;
        private TextBox txtInvoice, txtNotes;
        private RadioButton rbCash, rbCard, rbCredit;
        private DataGridView gridItems;
        private List<PurchaseItem> items = new();

        public PurchaseEditorDialog()
        {
            this.Text = "فاتورة شراء جديدة";
            this.Size = new Size(800, 600);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Theme.Surface;
            this.RightToLeft = RightToLeft.Yes;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;

            int y = 15;
            this.Controls.Add(Theme.CreateLabel("فاتورة مشتريات جديدة", Theme.FontHeading, Theme.TextPrimary, 20, y)); y += 40;

            this.Controls.Add(Theme.CreateLabel("المورد:", Theme.FontBold, Theme.TextSecondary, 20, y));
            cmbSupplier = new ComboBox { Location = new Point(80, y - 2), Size = new Size(200, 28), DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Theme.SurfaceLight, ForeColor = Theme.TextPrimary };
            try
            {
                foreach (var s in BusinessLogic.GetSuppliers())
                    cmbSupplier.Items.Add(new ComboItem(s.SupplierID, s.Name));
                if (cmbSupplier.Items.Count > 0) cmbSupplier.SelectedIndex = 0;
            }
            catch { }
            this.Controls.Add(cmbSupplier);

            this.Controls.Add(Theme.CreateLabel("رقم الفاتورة:", Theme.FontBold, Theme.TextSecondary, 300, y));
            txtInvoice = Theme.CreateTextBox(400, y - 2, 150); this.Controls.Add(txtInvoice); y += 44;

            // Payment method
            this.Controls.Add(Theme.CreateLabel("الدفع:", Theme.FontBold, Theme.TextSecondary, 20, y));
            rbCash   = new RadioButton { Text = "نقداً",  Location = new Point(80, y),  Checked = true, ForeColor = Theme.TextPrimary, BackColor = Color.Transparent };
            rbCard   = new RadioButton { Text = "بطاقة",  Location = new Point(160, y), ForeColor = Theme.TextPrimary, BackColor = Color.Transparent };
            rbCredit = new RadioButton { Text = "آجل",    Location = new Point(240, y), ForeColor = Theme.TextPrimary, BackColor = Color.Transparent };
            this.Controls.AddRange(new Control[] { rbCash, rbCard, rbCredit }); y += 38;

            // Items grid
            this.Controls.Add(Theme.CreateLabel("الأصناف المشتراة:", Theme.FontBold, Theme.TextSecondary, 20, y)); y += 22;
            gridItems = Theme.CreateDataGrid();
            gridItems.Location = new Point(20, y);
            gridItems.Size = new Size(740, 200);
            gridItems.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "الخامة", Width = 200 },
                new DataGridViewTextBoxColumn { HeaderText = "الكمية", Width = 120 },
                new DataGridViewTextBoxColumn { HeaderText = "سعر الوحدة", Width = 130 },
                new DataGridViewTextBoxColumn { HeaderText = "الإجمالي", Width = 120 }
            );
            this.Controls.Add(gridItems);
            y += 215;

            var btnAddItem = Theme.CreateButton("➕ إضافة خامة", Theme.PrimaryLight, Color.White, 20, y, 160, 34);
            btnAddItem.Click += (s, e) =>
            {
                var mats = BusinessLogic.GetInventory();
                if (mats.Count == 0) return;
                var names = mats.ConvertAll(m => m.Name).ToArray();
                var selected = Microsoft.VisualBasic.Interaction.InputBox("اختر الخامة:", "خامة", names[0]);
                var mat = mats.FirstOrDefault(m => m.Name == selected);
                if (mat != null)
                {
                    var qtyStr = Microsoft.VisualBasic.Interaction.InputBox("الكمية:", "كمية", "1");
                    var costStr = Microsoft.VisualBasic.Interaction.InputBox("سعر الوحدة:", "سعر", mat.Cost.ToString("N2"));
                    decimal.TryParse(qtyStr, out decimal qty); decimal.TryParse(costStr, out decimal cost);
                    var item = new PurchaseItem { MaterialID = mat.MaterialID, MaterialName = mat.Name, MaterialUnit = mat.Unit, Quantity = qty, UnitCost = cost, Total = qty * cost };
                    items.Add(item);
                    gridItems.Rows.Add(item.MaterialName, item.Quantity, Theme.FormatMoney(item.UnitCost), Theme.FormatMoney(item.Total));
                }
            };
            this.Controls.Add(btnAddItem);
            y += 46;

            this.Controls.Add(Theme.CreateLabel("ملاحظات:", Theme.FontBold, Theme.TextSecondary, 20, y));
            txtNotes = Theme.CreateTextBox(100, y - 2, 300); this.Controls.Add(txtNotes); y += 44;

            var btnSave = Theme.CreateButton("💾 حفظ الفاتورة", Theme.Success, Color.White, 20, y, 200, 44);
            btnSave.Click += (s, e) =>
            {
                if (items.Count == 0) { Theme.ShowError("أضف خامات للفاتورة"); return; }
                if (BusinessLogic.ActiveShift == null) { Theme.ShowError("يجب فتح وردية أولاً"); return; }
                int suppId = cmbSupplier.SelectedItem is ComboItem ci ? ci.Id : 0;
                decimal total = items.Sum(i => i.Total);
                string method = rbCash.Checked ? "Cash" : rbCard.Checked ? "Card" : "Credit";
                try
                {
                    using var conn = DatabaseHelper.GetConnection();
                    conn.Open();
                    using var trans = conn.BeginTransaction();
                    int purchId = conn.QuerySingle<int>(
                        "INSERT INTO Purchases (ShiftID, SupplierID, InvoiceNumber, Total, PaymentMethod, Date, Notes, CreatedAt) VALUES (@s, @sup, @inv, @tot, @pm, CAST(GETDATE() as DATE), @notes, GETDATE()); SELECT SCOPE_IDENTITY();",
                        new { s = BusinessLogic.ActiveShift.ShiftID, sup = suppId, inv = txtInvoice.Text, tot = total, pm = method, notes = txtNotes.Text }, trans);
                    foreach (var item in items)
                    {
                        conn.Execute("INSERT INTO PurchaseItems (PurchaseID, MaterialID, Quantity, UnitCost, Total) VALUES (@p, @m, @q, @uc, @t)",
                            new { p = purchId, m = item.MaterialID, q = item.Quantity, uc = item.UnitCost, t = item.Total }, trans);
                        conn.Execute("UPDATE RawMaterials SET Quantity = Quantity + @q WHERE MaterialID = @m", new { q = item.Quantity, m = item.MaterialID }, trans);
                    }
                    if (method == "Credit")
                        conn.Execute("UPDATE Suppliers SET Balance = Balance + @total WHERE SupplierID = @suppId", new { total, suppId }, trans);
                    trans.Commit();
                    this.DialogResult = DialogResult.OK; this.Close();
                }
                catch (Exception ex) { Theme.ShowError("خطأ: " + ex.Message); }
            };
            this.Controls.Add(btnSave);
        }
    }
}
