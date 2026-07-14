using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using OneClickPOS.BLL;
using OneClickPOS.Models;

namespace OneClickPOS
{
    /// <summary>
    /// Main Cashier / Point of Sale screen.
    /// Layout: Left = Cart | Center = Products | Right = Categories
    /// </summary>
    public class POSForm : Form
    {
        // State
        private Order currentOrder = new Order
        {
            OrderType = "Takeaway",
            PaymentMethod = "Cash",
            TaxRate = 15,
            Status = "Pending"
        };
        private List<OrderItem> cart = new();
        private List<Category> categories = new();
        private List<Product> allProducts = new();
        private int selectedCategoryId = 0;

        // Panels
        private Panel pnlLeft, pnlCenter, pnlRight, pnlBottom;
        private DataGridView gridCart;
        private Panel pnlTotals;
        private FlowLayoutPanel pnlProducts;
        private FlowLayoutPanel pnlCategories;
        private Label lblSubtotal, lblTax, lblDiscount, lblTotal;
        private TextBox txtSearch;
        private ComboBox cmbOrderType, cmbTable, cmbCustomer;

        public POSForm()
        {
            InitializeForm();
            LoadData();
        }

        private void InitializeForm()
        {
            this.Text = "OneClick POS - الكاشير";
            this.WindowState = FormWindowState.Maximized;
            this.BackColor = Theme.Background;
            this.RightToLeft = RightToLeft.Yes;
            this.RightToLeftLayout = true;

            BuildHeader();
            BuildLayout();
        }

        private void BuildHeader()
        {
            var pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = Theme.PrimaryDark,
                Padding = new Padding(8, 0, 8, 0),
            };

            // Order type
            var lblType = Theme.CreateLabel("نوع الطلب:", Theme.FontBold, Theme.TextSecondary, 10, 16);
            pnlHeader.Controls.Add(lblType);

            cmbOrderType = new ComboBox
            {
                Location = new Point(90, 14),
                Size = new Size(130, 26),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Theme.SurfaceLight,
                ForeColor = Theme.TextPrimary,
                Font = Theme.FontBold,
            };
            cmbOrderType.Items.AddRange(new[] { "Takeaway", "DineIn", "Delivery" });
            cmbOrderType.SelectedIndex = 0;
            cmbOrderType.SelectedIndexChanged += (s, e) =>
            {
                currentOrder.OrderType = cmbOrderType.SelectedItem?.ToString() ?? "Takeaway";
                RefreshOrderTypeUI();
            };
            pnlHeader.Controls.Add(cmbOrderType);

            // Table selector
            var lblTable = Theme.CreateLabel("الطاولة:", Theme.FontBold, Theme.TextSecondary, 235, 16);
            pnlHeader.Controls.Add(lblTable);

            cmbTable = new ComboBox
            {
                Location = new Point(300, 14),
                Size = new Size(130, 26),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Theme.SurfaceLight,
                ForeColor = Theme.TextPrimary,
                Font = Theme.FontBody,
            };
            pnlHeader.Controls.Add(cmbTable);

            // Customer selector
            var lblCust = Theme.CreateLabel("العميل:", Theme.FontBold, Theme.TextSecondary, 450, 16);
            pnlHeader.Controls.Add(lblCust);

            cmbCustomer = new ComboBox
            {
                Location = new Point(510, 14),
                Size = new Size(160, 26),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Theme.SurfaceLight,
                ForeColor = Theme.TextPrimary,
                Font = Theme.FontBody,
            };
            pnlHeader.Controls.Add(cmbCustomer);

            // New Order button
            var btnNew = Theme.CreateButton("➕ طلب جديد", Theme.Success, Color.White, 690, 11, 120, 32);
            btnNew.Click += (s, e) => NewOrder();
            pnlHeader.Controls.Add(btnNew);

            // Back button
            var btnBack = Theme.CreateButton("⬅ رجوع", Theme.SurfaceLight, Theme.TextPrimary, 820, 11, 100, 32);
            btnBack.Click += (s, e) => this.Close();
            pnlHeader.Controls.Add(btnBack);

            this.Controls.Add(pnlHeader);
        }

        private void BuildLayout()
        {
            // Right panel - Categories
            pnlRight = new Panel
            {
                Dock = DockStyle.Right,
                Width = 145,
                BackColor = Theme.PrimaryDark,
                AutoScroll = true,
            };
            this.Controls.Add(pnlRight);

            // Left panel - Cart
            pnlLeft = new Panel
            {
                Dock = DockStyle.Left,
                Width = 360,
                BackColor = Theme.Surface,
            };
            this.Controls.Add(pnlLeft);

            // Bottom action bar
            pnlBottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 55,
                BackColor = Theme.PrimaryDark,
                Padding = new Padding(8),
            };
            BuildBottomBar();
            this.Controls.Add(pnlBottom);

            // Center panel - Products
            pnlCenter = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.Background,
                Padding = new Padding(5),
                AutoScroll = true,
            };
            this.Controls.Add(pnlCenter);

            BuildCartPanel();
            BuildProductsPanel();
        }

        private void BuildCartPanel()
        {
            // Cart title
            var lblCart = Theme.CreateLabel("🛒 سلة الطلب", Theme.FontHeading, Theme.TextPrimary, 8, 8);
            pnlLeft.Controls.Add(lblCart);

            // Cart grid
            gridCart = Theme.CreateDataGrid();
            gridCart.Location = new Point(4, 42);
            gridCart.Size = new Size(352, 320);
            gridCart.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "الصنف", Width = 130 },
                new DataGridViewTextBoxColumn { HeaderText = "الكمية", Width = 55, ReadOnly = false },
                new DataGridViewTextBoxColumn { HeaderText = "السعر", Width = 80 },
                new DataGridViewTextBoxColumn { HeaderText = "الإجمالي", Width = 85 }
            );
            gridCart.ReadOnly = false;
            gridCart.Columns[1].ReadOnly = false;
            gridCart.CellEndEdit += GridCart_CellEndEdit;
            pnlLeft.Controls.Add(gridCart);

            // Remove item button
            var btnRemove = Theme.CreateButton("🗑 حذف الصنف", Theme.Danger, Color.White, 4, 368, 170, 34);
            btnRemove.Click += (s, e) =>
            {
                if (gridCart.CurrentRow?.Index >= 0 && gridCart.CurrentRow.Index < cart.Count)
                {
                    cart.RemoveAt(gridCart.CurrentRow.Index);
                    RefreshCart();
                }
            };
            pnlLeft.Controls.Add(btnRemove);

            // Notes button
            var btnNote = Theme.CreateButton("📝 ملاحظة", Theme.SurfaceLight, Theme.TextPrimary, 182, 368, 170, 34);
            btnNote.Click += (s, e) =>
            {
                if (gridCart.CurrentRow?.Index >= 0 && gridCart.CurrentRow.Index < cart.Count)
                {
                    var note = Microsoft.VisualBasic.Interaction.InputBox("ملاحظة للصنف:", "ملاحظة", cart[gridCart.CurrentRow.Index].Notes ?? "");
                    cart[gridCart.CurrentRow.Index].Notes = note;
                    RefreshCart();
                }
            };
            pnlLeft.Controls.Add(btnNote);

            // Totals section
            pnlTotals = new Panel
            {
                Location = new Point(4, 410),
                Size = new Size(352, 150),
                BackColor = Theme.SurfaceLight,
            };
            pnlLeft.Controls.Add(pnlTotals);

            lblSubtotal = Theme.CreateLabel("الإجمالي الفرعي: 0.00 ر.س", Theme.FontBody, Theme.TextPrimary, 10, 10);
            lblDiscount  = Theme.CreateLabel("الخصم: 0.00 ر.س", Theme.FontBody, Theme.Warning, 10, 34);
            lblTax       = Theme.CreateLabel("ض. القيمة المضافة (15%): 0.00 ر.س", Theme.FontBody, Theme.TextSecondary, 10, 58);
            lblTotal     = Theme.CreateLabel("الإجمالي: 0.00 ر.س", new Font("Segoe UI", 14, FontStyle.Bold), Theme.Success, 10, 90);

            pnlTotals.Controls.AddRange(new Control[] { lblSubtotal, lblDiscount, lblTax, lblTotal });

            // Checkout Buttons
            var btnCheckout = Theme.CreateButton("✅ إنهاء وطباعة", Theme.Success, Color.White, 4, 565, 352, 50);
            btnCheckout.Font = new Font("Segoe UI", 13, FontStyle.Bold);
            btnCheckout.Click += (s, e) => ShowPaymentDialog();
            pnlLeft.Controls.Add(btnCheckout);

            var btnDiscount = Theme.CreateButton("🏷 تطبيق خصم", Theme.Accent, Color.Black, 4, 622, 170, 36);
            btnDiscount.Click += (s, e) => ApplyDiscount();
            pnlLeft.Controls.Add(btnDiscount);

            var btnSave = Theme.CreateButton("💾 حفظ الطلب", Theme.SurfaceLight, Theme.TextPrimary, 182, 622, 174, 36);
            btnSave.Click += (s, e) => SavePendingOrder();
            pnlLeft.Controls.Add(btnSave);
        }

        private void BuildProductsPanel()
        {
            // Search
            txtSearch = new TextBox
            {
                Dock = DockStyle.Top,
                Height = 34,
                BackColor = Theme.SurfaceLight,
                ForeColor = Theme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 11),
                PlaceholderText = "🔍 ابحث عن صنف...",
                RightToLeft = RightToLeft.Yes,
            };
            txtSearch.TextChanged += (s, e) => FilterProducts(txtSearch.Text);
            pnlCenter.Controls.Add(txtSearch);

            // Products flow panel
            pnlProducts = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Theme.Background,
                Padding = new Padding(5),
                WrapContents = true,
            };
            pnlCenter.Controls.Add(pnlProducts);
        }

        private void BuildBottomBar()
        {
            var actions = new (string Label, Color Color, EventHandler Click)[]
            {
                ("🔀 دمج طاولة", Theme.SurfaceLight, (s, e) => ShowMergeTableDialog()),
                ("✂ تقسيم الشيك", Theme.SurfaceLight, (s, e) => ShowSplitBillDialog()),
                ("🖨 طباعة", Theme.SurfaceLight, (s, e) => PrintOrder()),
                ("📋 الطلبات المعلقة", Theme.PrimaryLight, (s, e) => ShowPendingOrders()),
            };
            int x = 10;
            foreach (var (label, color, click) in actions)
            {
                var btn = Theme.CreateButton(label, color, Color.White, x, 10, 160, 36);
                btn.Click += click;
                pnlBottom.Controls.Add(btn);
                x += 170;
            }
        }

        private void LoadData()
        {
            try
            {
                categories = BusinessLogic.GetCategories();
                allProducts = BusinessLogic.GetProducts();
                var customers = BusinessLogic.GetCustomers();
                var tables = BusinessLogic.GetTables().Where(t => t.Status == "Empty" || t.Status == "Occupied").ToList();

                // Populate combos
                cmbCustomer.Items.Clear();
                foreach (var c in customers)
                    cmbCustomer.Items.Add(new ComboItem(c.CustomerID, c.Name));
                if (cmbCustomer.Items.Count > 0) cmbCustomer.SelectedIndex = 0;

                cmbTable.Items.Clear();
                foreach (var t in tables)
                    cmbTable.Items.Add(new ComboItem(t.TableID, $"طاولة {t.TableNumber} ({t.Status})"));
                if (cmbTable.Items.Count > 0) cmbTable.SelectedIndex = 0;

                BuildCategoryButtons();
                ShowProducts(allProducts);
            }
            catch (Exception ex)
            {
                Theme.ShowError("خطأ في تحميل البيانات: " + ex.Message);
            }
        }

        private void BuildCategoryButtons()
        {
            pnlCategories = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = true,
                AutoScroll = true,
                BackColor = Theme.PrimaryDark,
                Padding = new Padding(4),
            };

            // "الكل" button
            var btnAll = new Button
            {
                Text = "📋 الكل",
                Size = new Size(133, 55),
                BackColor = Theme.Primary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = Theme.FontBold,
                Cursor = Cursors.Hand,
                Tag = 0,
                Margin = new Padding(2),
            };
            btnAll.FlatAppearance.BorderSize = 0;
            btnAll.Click += (s, e) =>
            {
                selectedCategoryId = 0;
                ShowProducts(allProducts);
            };
            pnlCategories.Controls.Add(btnAll);

            foreach (var cat in categories)
            {
                var catCopy = cat;
                var btn = new Button
                {
                    Text = cat.Name,
                    Size = new Size(133, 55),
                    BackColor = Color.FromArgb(30, 58, 138),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Font = Theme.FontBody,
                    Cursor = Cursors.Hand,
                    Tag = cat.CategoryID,
                    Margin = new Padding(2),
                };
                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.MouseOverBackColor = Theme.PrimaryLight;
                btn.Click += (s, e) =>
                {
                    selectedCategoryId = catCopy.CategoryID;
                    ShowProducts(allProducts.Where(p => p.CategoryID == catCopy.CategoryID).ToList());
                };
                pnlCategories.Controls.Add(btn);
            }

            pnlRight.Controls.Clear();
            pnlRight.Controls.Add(pnlCategories);
        }

        private void ShowProducts(List<Product> products)
        {
            pnlProducts.Controls.Clear();
            foreach (var prod in products)
            {
                var prodCopy = prod;
                var btn = new Button
                {
                    Size = new Size(130, 90),
                    BackColor = Theme.Surface,
                    ForeColor = Theme.TextPrimary,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 9.5f),
                    Cursor = Cursors.Hand,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Padding = new Padding(4),
                    Margin = new Padding(4),
                    Tag = prodCopy,
                };

                btn.Text = $"{prodCopy.Name}\n{Theme.FormatMoney(prodCopy.BasePrice)}";
                btn.FlatAppearance.BorderColor = Theme.Border;
                btn.FlatAppearance.BorderSize = 1;
                btn.FlatAppearance.MouseOverBackColor = Theme.SurfaceLight;
                btn.Click += (s, e) => AddProductToCart(prodCopy);
                pnlProducts.Controls.Add(btn);
            }
        }

        private void FilterProducts(string term)
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                var filtered = selectedCategoryId > 0
                    ? allProducts.Where(p => p.CategoryID == selectedCategoryId).ToList()
                    : allProducts;
                ShowProducts(filtered);
            }
            else
            {
                var filtered = allProducts.Where(p => p.Name.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
                ShowProducts(filtered);
            }
        }

        private void AddProductToCart(Product prod)
        {
            string? selectedSize = null;
            decimal price = prod.BasePrice;

            // If product has sizes, show size selection dialog
            if (prod.Sizes.Count > 0)
            {
                using var sizeForm = new SizeSelectorForm(prod);
                if (sizeForm.ShowDialog(this) == DialogResult.OK)
                {
                    selectedSize = sizeForm.SelectedSizeName;
                    price = sizeForm.SelectedPrice;
                }
                else return;
            }

            // Check if same product+size already in cart
            var existing = cart.FirstOrDefault(i => i.ProductID == prod.ProductID && i.SizeName == selectedSize);
            if (existing != null)
            {
                existing.Quantity++;
                existing.TotalPrice = (existing.UnitPrice + existing.AddonTotalPrice) * existing.Quantity;
            }
            else
            {
                cart.Add(new OrderItem
                {
                    ProductID = prod.ProductID,
                    ProductName = prod.Name,
                    SizeName = selectedSize,
                    Quantity = 1,
                    UnitPrice = price,
                    AddonTotalPrice = 0,
                    TotalPrice = price,
                    Addons = new List<OrderItemAddon>()
                });
            }
            RefreshCart();
        }

        private void GridCart_CellEndEdit(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex == 1 && e.RowIndex < cart.Count)
            {
                var cell = gridCart.Rows[e.RowIndex].Cells[1];
                if (int.TryParse(cell.Value?.ToString(), out int qty) && qty > 0)
                {
                    cart[e.RowIndex].Quantity = qty;
                    cart[e.RowIndex].TotalPrice = (cart[e.RowIndex].UnitPrice + cart[e.RowIndex].AddonTotalPrice) * qty;
                }
                else if (qty == 0)
                {
                    cart.RemoveAt(e.RowIndex);
                }
                RefreshCart();
            }
        }

        private void RefreshCart()
        {
            gridCart.Rows.Clear();
            foreach (var item in cart)
            {
                string name = item.ProductName + (item.SizeName != null ? $" ({item.SizeName})" : "");
                gridCart.Rows.Add(name, item.Quantity, Theme.FormatMoney(item.UnitPrice), Theme.FormatMoney(item.TotalPrice));
            }
            UpdateTotals();
        }

        private void UpdateTotals()
        {
            decimal subtotal = cart.Sum(i => i.TotalPrice);
            decimal discount = currentOrder.DiscountType == "Percent"
                ? subtotal * (currentOrder.DiscountValue / 100)
                : currentOrder.DiscountValue;
            decimal afterDiscount = subtotal - discount;
            decimal tax = afterDiscount * (currentOrder.TaxRate / 100);
            decimal deliveryFee = currentOrder.DeliveryFee;
            decimal total = afterDiscount + tax + deliveryFee;

            currentOrder.Subtotal = subtotal;
            currentOrder.TaxAmount = tax;
            currentOrder.Total = total;

            lblSubtotal.Text = $"الإجمالي الفرعي: {Theme.FormatMoney(subtotal)}";
            lblDiscount.Text  = $"الخصم: -{Theme.FormatMoney(discount)}";
            lblTax.Text       = $"ض.ق.م (15%): {Theme.FormatMoney(tax)}";
            lblTotal.Text     = $"الإجمالي: {Theme.FormatMoney(total)}";
        }

        private void ApplyDiscount()
        {
            using var dlg = new DiscountDialog(currentOrder.DiscountValue, currentOrder.DiscountType ?? "Fixed");
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                currentOrder.DiscountValue = dlg.DiscountValue;
                currentOrder.DiscountType = dlg.DiscountType;
                UpdateTotals();
            }
        }

        private void ShowPaymentDialog()
        {
            if (cart.Count == 0)
            {
                Theme.ShowError("لا توجد أصناف في الطلب");
                return;
            }

            // Prepare order
            if (cmbCustomer.SelectedItem is ComboItem cust)
                currentOrder.CustomerID = cust.Id;
            if (cmbTable.SelectedItem is ComboItem table)
                currentOrder.TableID = table.Id;
            currentOrder.Items = cart.ToList();

            UpdateTotals();

            using var payDlg = new PaymentDialog(currentOrder.Total);
            if (payDlg.ShowDialog(this) == DialogResult.OK)
            {
                currentOrder.PaymentMethod = payDlg.PaymentMethod;
                currentOrder.PaidAmount = payDlg.PaidAmount;
                currentOrder.ChangeAmount = payDlg.ChangeAmount;
                currentOrder.Status = "Completed";

                try
                {
                    BusinessLogic.SaveOrder(currentOrder);
                    Theme.ShowInfo($"✅ تم إنهاء الطلب بنجاح!\nالإجمالي: {Theme.FormatMoney(currentOrder.Total)}\nالفكة: {Theme.FormatMoney(payDlg.ChangeAmount)}");
                    NewOrder();
                }
                catch (Exception ex)
                {
                    Theme.ShowError("خطأ في حفظ الطلب: " + ex.Message);
                }
            }
        }

        private void SavePendingOrder()
        {
            if (cart.Count == 0) { Theme.ShowError("لا توجد أصناف للحفظ"); return; }
            currentOrder.Items = cart.ToList();
            currentOrder.Status = "Pending";
            if (cmbCustomer.SelectedItem is ComboItem cust) currentOrder.CustomerID = cust.Id;
            if (cmbTable.SelectedItem is ComboItem table) currentOrder.TableID = table.Id;
            UpdateTotals();
            try
            {
                BusinessLogic.SaveOrder(currentOrder);
                Theme.ShowInfo("تم حفظ الطلب كمعلق");
            }
            catch (Exception ex) { Theme.ShowError("خطأ في الحفظ: " + ex.Message); }
        }

        private void NewOrder()
        {
            cart.Clear();
            currentOrder = new Order
            {
                OrderType = cmbOrderType.SelectedItem?.ToString() ?? "Takeaway",
                PaymentMethod = "Cash",
                TaxRate = 15,
                Status = "Pending"
            };
            RefreshCart();
        }

        private void RefreshOrderTypeUI()
        {
            bool isDineIn = currentOrder.OrderType == "DineIn";
            cmbTable.Visible = isDineIn;
        }

        private void ShowMergeTableDialog()
        {
            using var dlg = new MergeTableDialog();
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                // Reload pending order from merged table
                if (dlg.TargetTableId > 0)
                {
                    var merged = BusinessLogic.GetActiveOrderForTable(dlg.TargetTableId);
                    if (merged != null)
                    {
                        foreach (var item in merged.Items)
                            cart.Add(item);
                        RefreshCart();
                    }
                }
            }
        }

        private void ShowSplitBillDialog()
        {
            if (cart.Count == 0) { Theme.ShowError("لا توجد أصناف للتقسيم"); return; }
            using var dlg = new SplitBillDialog(cart);
            dlg.ShowDialog(this);
        }

        private void ShowPendingOrders()
        {
            using var dlg = new PendingOrdersDialog();
            if (dlg.ShowDialog(this) == DialogResult.OK && dlg.SelectedOrder != null)
            {
                currentOrder = dlg.SelectedOrder;
                cart = currentOrder.Items.ToList();
                RefreshCart();
            }
        }

        private void PrintOrder()
        {
            if (cart.Count == 0) { Theme.ShowError("لا توجد أصناف للطباعة"); return; }
            UpdateTotals();
            PrintHelper.PrintReceipt(currentOrder, cart);
        }
    }

    // Helper class for ComboBox items
    public class ComboItem
    {
        public int Id { get; }
        public string Label { get; }
        public ComboItem(int id, string label) { Id = id; Label = label; }
        public override string ToString() => Label;
    }
}
