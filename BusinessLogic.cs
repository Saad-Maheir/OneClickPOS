using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Microsoft.Data.Sqlite;
using Dapper;
using OneClickPOS.Models;
using OneClickPOS.DAL;

namespace OneClickPOS.BLL
{
    public static class BusinessLogic
    {
        public static User CurrentUser { get; set; }
        public static Shift ActiveShift { get; set; }

        // ===== AUTHENTICATION =====
        public static User Login(string username, string password)
        {
            using var conn = DatabaseHelper.GetConnection();
            var user = conn.QueryFirstOrDefault<User>(
                "SELECT * FROM Users WHERE Username = @username AND PasswordHash = @password AND IsActive = 1",
                new { username, password });
            if (user != null)
            {
                CurrentUser = user;
                ActiveShift = GetActiveShift();
            }
            return user;
        }

        public static void Logout()
        {
            CurrentUser = null;
            ActiveShift = null;
        }

        // ===== SHIFTS =====
        public static Shift GetActiveShift()
        {
            using var conn = DatabaseHelper.GetConnection();
            return conn.QueryFirstOrDefault<Shift>(
                "SELECT s.*, u.FullName as UserName FROM Shifts s JOIN Users u ON s.UserID = u.UserID WHERE s.Status = 'Active'");
        }

        public static Shift OpenShift(decimal openBalance)
        {
            if (CurrentUser == null) throw new Exception("يجب تسجيل الدخول أولاً");
            using var conn = DatabaseHelper.GetConnection();
            int id = conn.QuerySingle<int>(
                @"INSERT INTO Shifts (UserID, OpenTime, OpenBalance, Status)
                  VALUES (@UserID, datetime('now','localtime'), @openBalance, 'Active');
                  SELECT last_insert_rowid();",
                new { UserID = CurrentUser.UserID, openBalance });
            ActiveShift = new Shift
            {
                ShiftID = id,
                UserID = CurrentUser.UserID,
                UserName = CurrentUser.FullName,
                OpenTime = DateTime.Now,
                OpenBalance = openBalance,
                Status = "Active"
            };
            return ActiveShift;
        }

        public static Shift CloseShift(decimal closeBalance, string notes)
        {
            if (ActiveShift == null) throw new Exception("لا توجد وردية نشطة");
            using var conn = DatabaseHelper.GetConnection();

            decimal cashSales = conn.QuerySingle<decimal>(
                "SELECT COALESCE(SUM(Total), 0) FROM Orders WHERE ShiftID = @ShiftID AND PaymentMethod = 'Cash' AND Status = 'Completed'",
                new { ShiftID = ActiveShift.ShiftID });
            decimal cashExpenses = conn.QuerySingle<decimal>(
                "SELECT COALESCE(SUM(Amount), 0) FROM Expenses WHERE ShiftID = @ShiftID AND PaidFrom = 'Cash'",
                new { ShiftID = ActiveShift.ShiftID });

            decimal expected = ActiveShift.OpenBalance + cashSales - cashExpenses;
            decimal diff = closeBalance - expected;

            conn.Execute(@"UPDATE Shifts SET CloseTime = datetime('now','localtime'),
                           CloseBalance = @closeBalance, ExpectedBalance = @expected,
                           Difference = @diff, Notes = @notes, Status = 'Closed'
                           WHERE ShiftID = @ShiftID",
                new { closeBalance, expected, diff, notes, ShiftID = ActiveShift.ShiftID });

            var closed = ActiveShift;
            closed.CloseTime = DateTime.Now;
            closed.CloseBalance = closeBalance;
            closed.ExpectedBalance = expected;
            closed.Difference = diff;
            closed.Notes = notes;
            closed.Status = "Closed";
            ActiveShift = null;
            return closed;
        }

        public static List<Shift> GetShiftLogs()
        {
            using var conn = DatabaseHelper.GetConnection();
            return conn.Query<Shift>(
                "SELECT s.*, u.FullName as UserName FROM Shifts s JOIN Users u ON s.UserID = u.UserID ORDER BY s.ShiftID DESC").ToList();
        }

        // ===== CATEGORIES & PRODUCTS =====
        public static List<Category> GetCategories()
        {
            using var conn = DatabaseHelper.GetConnection();
            return conn.Query<Category>("SELECT * FROM Categories WHERE IsActive = 1").ToList();
        }

        public static List<Product> GetProducts(int? categoryId = null)
        {
            using var conn = DatabaseHelper.GetConnection();
            string sql = @"SELECT p.*, c.Name as CategoryName
                           FROM Products p JOIN Categories c ON p.CategoryID = c.CategoryID
                           WHERE p.IsActive = 1";
            if (categoryId.HasValue) sql += " AND p.CategoryID = @categoryId";
            var products = conn.Query<Product>(sql, new { categoryId }).ToList();
            foreach (var p in products)
            {
                p.Sizes = conn.Query<ProductSize>(
                    "SELECT * FROM ProductSizes WHERE ProductID = @ProductID", new { ProductID = p.ProductID }).ToList();
                p.Recipe = conn.Query<RecipeItem>(
                    @"SELECT r.*, m.Name as MaterialName, m.Unit as MaterialUnit
                      FROM Recipes r JOIN RawMaterials m ON r.MaterialID = m.MaterialID
                      WHERE r.ProductID = @ProductID", new { ProductID = p.ProductID }).ToList();
            }
            return products;
        }

        // ===== TABLES =====
        public static List<TableInfo> GetTables()
        {
            using var conn = DatabaseHelper.GetConnection();
            return conn.Query<TableInfo>(
                "SELECT t.*, h.Name as HallName FROM Tables t JOIN Halls h ON t.HallID = h.HallID WHERE t.IsActive = 1").ToList();
        }

        public static void UpdateTableStatus(int tableId, string status)
        {
            using var conn = DatabaseHelper.GetConnection();
            conn.Execute("UPDATE Tables SET Status = @status WHERE TableID = @tableId", new { status, tableId });
        }

        // ===== CUSTOMERS & SUPPLIERS =====
        public static List<Customer> GetCustomers()
        {
            using var conn = DatabaseHelper.GetConnection();
            return conn.Query<Customer>("SELECT * FROM Customers WHERE IsActive = 1").ToList();
        }

        public static List<Supplier> GetSuppliers()
        {
            using var conn = DatabaseHelper.GetConnection();
            return conn.Query<Supplier>("SELECT * FROM Suppliers WHERE IsActive = 1").ToList();
        }

        // ===== ORDERS =====
        public static Order GetActiveOrderForTable(int tableId)
        {
            using var conn = DatabaseHelper.GetConnection();
            var order = conn.QueryFirstOrDefault<Order>(
                "SELECT * FROM Orders WHERE TableID = @tableId AND Status = 'Pending'", new { tableId });
            if (order != null) LoadOrderSubDetails(conn, order);
            return order;
        }

        private static void LoadOrderSubDetails(SqliteConnection conn, Order order)
        {
            order.Items = conn.Query<OrderItem>(
                @"SELECT oi.*, p.Name as ProductName
                  FROM OrderItems oi JOIN Products p ON oi.ProductID = p.ProductID
                  WHERE oi.OrderID = @OrderID", new { OrderID = order.OrderID }).ToList();
            foreach (var item in order.Items)
            {
                item.Addons = conn.Query<OrderItemAddon>(
                    "SELECT * FROM OrderItemAddons WHERE OrderItemID = @OrderItemID",
                    new { OrderItemID = item.OrderItemID }).ToList();
            }
        }

        public static Order SaveOrder(Order order)
        {
            if (ActiveShift == null) throw new Exception("يجب فتح وردية أولاً قبل تسجيل الطلب");
            order.ShiftID = ActiveShift.ShiftID;

            using var conn = DatabaseHelper.GetConnection();
            conn.Open();
            using var trans = conn.BeginTransaction();
            try
            {
                if (order.OrderID == 0)
                {
                    order.OrderID = conn.QuerySingle<int>(
                        @"INSERT INTO Orders (ShiftID, OrderType, CustomerID, TableID, CaptainName, DriverName,
                          Subtotal, DiscountValue, DiscountType, TaxRate, TaxAmount, DeliveryFee, Total,
                          PaymentMethod, PaidAmount, ChangeAmount, Status, CreatedAt, Notes)
                          VALUES (@ShiftID, @OrderType, @CustomerID, @TableID, @CaptainName, @DriverName,
                          @Subtotal, @DiscountValue, @DiscountType, @TaxRate, @TaxAmount, @DeliveryFee, @Total,
                          @PaymentMethod, @PaidAmount, @ChangeAmount, @Status, datetime('now','localtime'), @Notes);
                          SELECT last_insert_rowid();", order, trans);
                }
                else
                {
                    conn.Execute(
                        @"UPDATE Orders SET OrderType=@OrderType, CustomerID=@CustomerID, TableID=@TableID,
                          CaptainName=@CaptainName, DriverName=@DriverName, Subtotal=@Subtotal,
                          DiscountValue=@DiscountValue, DiscountType=@DiscountType, TaxRate=@TaxRate,
                          TaxAmount=@TaxAmount, DeliveryFee=@DeliveryFee, Total=@Total,
                          PaymentMethod=@PaymentMethod, PaidAmount=@PaidAmount, ChangeAmount=@ChangeAmount,
                          Status=@Status, Notes=@Notes WHERE OrderID=@OrderID", order, trans);
                    conn.Execute("DELETE FROM OrderItems WHERE OrderID = @OrderID",
                        new { OrderID = order.OrderID }, trans);
                }

                foreach (var item in order.Items)
                {
                    item.OrderID = order.OrderID;
                    item.OrderItemID = conn.QuerySingle<int>(
                        @"INSERT INTO OrderItems (OrderID, ProductID, SizeName, Quantity, UnitPrice, AddonTotalPrice, TotalPrice, Notes)
                          VALUES (@OrderID, @ProductID, @SizeName, @Quantity, @UnitPrice, @AddonTotalPrice, @TotalPrice, @Notes);
                          SELECT last_insert_rowid();", item, trans);

                    foreach (var addon in item.Addons)
                    {
                        addon.OrderItemID = item.OrderItemID;
                        conn.Execute(
                            "INSERT INTO OrderItemAddons (OrderItemID, AddonID, Name, Price) VALUES (@OrderItemID, @AddonID, @Name, @Price)",
                            addon, trans);
                    }

                    if (order.Status == "Completed")
                        ReduceRecipeStock(conn, trans, item.ProductID, item.Quantity);
                }

                if (order.TableID.HasValue)
                {
                    string tStatus = order.Status == "Pending" ? "Occupied" : "Empty";
                    conn.Execute("UPDATE Tables SET Status = @tStatus WHERE TableID = @TableID",
                        new { tStatus, TableID = order.TableID.Value }, trans);
                }

                if (order.Status == "Completed" && order.PaymentMethod == "Credit" && order.CustomerID > 0)
                {
                    conn.Execute("UPDATE Customers SET Balance = Balance + @Total WHERE CustomerID = @CustomerID",
                        new { Total = order.Total, CustomerID = order.CustomerID }, trans);
                }

                trans.Commit();
                return order;
            }
            catch
            {
                trans.Rollback();
                throw;
            }
        }

        private static void ReduceRecipeStock(IDbConnection conn, IDbTransaction trans, int productId, int quantitySold)
        {
            var recipe = conn.Query<RecipeItem>(
                "SELECT * FROM Recipes WHERE ProductID = @productId", new { productId }, trans).ToList();
            foreach (var ing in recipe)
            {
                decimal used = ing.QuantityRequired * quantitySold;
                conn.Execute("UPDATE RawMaterials SET Quantity = Quantity - @used WHERE MaterialID = @MaterialID",
                    new { used, MaterialID = ing.MaterialID }, trans);
            }
        }

        public static List<Order> GetOrdersToday()
        {
            using var conn = DatabaseHelper.GetConnection();
            return conn.Query<Order>(
                @"SELECT o.*, c.Name as CustomerName, t.TableNumber
                  FROM Orders o
                  LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                  LEFT JOIN Tables t ON o.TableID = t.TableID
                  WHERE date(o.CreatedAt) = date('now','localtime')
                  ORDER BY o.OrderID DESC").ToList();
        }

        // ===== RAW MATERIALS & INVENTORY =====
        public static List<RawMaterial> GetInventory()
        {
            using var conn = DatabaseHelper.GetConnection();
            return conn.Query<RawMaterial>(
                @"SELECT r.*, s.Name as SupplierName
                  FROM RawMaterials r LEFT JOIN Suppliers s ON r.SupplierID = s.SupplierID").ToList();
        }

        public static void SaveInventoryAdjustment(int materialId, decimal newQty, string reason)
        {
            if (ActiveShift == null) throw new Exception("يجب فتح وردية أولاً");
            using var conn = DatabaseHelper.GetConnection();
            conn.Open();
            using var trans = conn.BeginTransaction();
            try
            {
                decimal currentQty = conn.QuerySingle<decimal>(
                    "SELECT Quantity FROM RawMaterials WHERE MaterialID = @materialId",
                    new { materialId }, trans);
                decimal diff = newQty - currentQty;

                conn.Execute(
                    @"INSERT INTO InventoryAdjustments (ShiftID, MaterialID, PreviousQty, NewQty, Difference, Reason, Date)
                      VALUES (@ShiftID, @materialId, @currentQty, @newQty, @diff, @reason, datetime('now','localtime'))",
                    new { ShiftID = ActiveShift.ShiftID, materialId, currentQty, newQty, diff, reason }, trans);

                conn.Execute("UPDATE RawMaterials SET Quantity = @newQty WHERE MaterialID = @materialId",
                    new { newQty, materialId }, trans);

                trans.Commit();
            }
            catch { trans.Rollback(); throw; }
        }

        // ===== EXPENSES =====
        public static List<Expense> GetExpensesToday()
        {
            using var conn = DatabaseHelper.GetConnection();
            return conn.Query<Expense>(
                "SELECT * FROM Expenses WHERE date(Date) = date('now','localtime') ORDER BY ExpenseID DESC").ToList();
        }

        public static void SaveExpense(string category, decimal amount, string paidFrom, string desc)
        {
            if (ActiveShift == null) throw new Exception("يجب فتح وردية أولاً");
            using var conn = DatabaseHelper.GetConnection();
            conn.Execute(
                @"INSERT INTO Expenses (ShiftID, Category, Amount, Date, PaidFrom, Description, CreatedAt)
                  VALUES (@ShiftID, @category, @amount, date('now','localtime'), @paidFrom, @desc, datetime('now','localtime'))",
                new { ShiftID = ActiveShift.ShiftID, category, amount, paidFrom, desc });
        }

        // ===== USERS MANAGEMENT =====
        public static List<User> GetUsers()
        {
            using var conn = DatabaseHelper.GetConnection();
            return conn.Query<User>("SELECT * FROM Users ORDER BY UserID").ToList();
        }

        public static void SaveUser(User user)
        {
            using var conn = DatabaseHelper.GetConnection();
            if (user.UserID == 0)
            {
                conn.Execute(
                    "INSERT INTO Users (Username, PasswordHash, FullName, Role, IsActive) VALUES (@Username, @PasswordHash, @FullName, @Role, @IsActive)",
                    user);
            }
            else
            {
                conn.Execute(
                    "UPDATE Users SET Username=@Username, FullName=@FullName, Role=@Role, IsActive=@IsActive WHERE UserID=@UserID",
                    user);
            }
        }

        public static void ChangePassword(int userId, string newPassword)
        {
            using var conn = DatabaseHelper.GetConnection();
            conn.Execute("UPDATE Users SET PasswordHash = @newPassword WHERE UserID = @userId",
                new { newPassword, userId });
        }
    }
}
