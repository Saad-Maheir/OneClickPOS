using System;
using System.IO;
using System.Data;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using Dapper;

namespace OneClickPOS.DAL
{
    public static class DatabaseHelper
    {
        private static string _dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "OneClickPOS.db");
        public static string ConnectionString => $"Data Source={_dbPath};";

        public static SqliteConnection GetConnection()
        {
            return new SqliteConnection(ConnectionString);
        }

        public static void InitializeDatabase()
        {
            try
            {
                // Ensure directory exists
                string dir = Path.GetDirectoryName(_dbPath)!;
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                using var conn = GetConnection();
                conn.Open();

                // Enable WAL mode for better performance
                conn.Execute("PRAGMA journal_mode=WAL;");
                conn.Execute("PRAGMA foreign_keys=ON;");

                CreateTables(conn);
                SeedData(conn);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "فشل تهيئة قاعدة البيانات:\n" + ex.Message,
                    "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                throw;
            }
        }

        private static void CreateTables(SqliteConnection conn)
        {
            string sql = @"
CREATE TABLE IF NOT EXISTS Users (
    UserID INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT UNIQUE NOT NULL,
    PasswordHash TEXT NOT NULL,
    FullName TEXT NOT NULL,
    Role TEXT NOT NULL DEFAULT 'Cashier',
    IsActive INTEGER DEFAULT 1
);

CREATE TABLE IF NOT EXISTS UserPermissions (
    PermissionID INTEGER PRIMARY KEY AUTOINCREMENT,
    UserID INTEGER REFERENCES Users(UserID) ON DELETE CASCADE,
    ModuleName TEXT NOT NULL,
    CanRead INTEGER DEFAULT 0,
    CanWrite INTEGER DEFAULT 0,
    CanEdit INTEGER DEFAULT 0,
    CanDelete INTEGER DEFAULT 0
);

CREATE TABLE IF NOT EXISTS Halls (
    HallID INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    IsActive INTEGER DEFAULT 1
);

CREATE TABLE IF NOT EXISTS Tables (
    TableID INTEGER PRIMARY KEY AUTOINCREMENT,
    HallID INTEGER REFERENCES Halls(HallID),
    TableNumber TEXT NOT NULL,
    Capacity INTEGER NOT NULL,
    Status TEXT DEFAULT 'Empty',
    MergedWithTableID INTEGER NULL,
    IsActive INTEGER DEFAULT 1
);

CREATE TABLE IF NOT EXISTS Categories (
    CategoryID INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    ColorCode TEXT NULL,
    IconName TEXT NULL,
    IsActive INTEGER DEFAULT 1
);

CREATE TABLE IF NOT EXISTS Products (
    ProductID INTEGER PRIMARY KEY AUTOINCREMENT,
    CategoryID INTEGER REFERENCES Categories(CategoryID),
    Name TEXT NOT NULL,
    Barcode TEXT UNIQUE NULL,
    BasePrice REAL NOT NULL DEFAULT 0.0,
    Cost REAL NOT NULL DEFAULT 0.0,
    Unit TEXT NULL,
    TrackInventory INTEGER DEFAULT 0,
    IsActive INTEGER DEFAULT 1
);

CREATE TABLE IF NOT EXISTS ProductSizes (
    SizeID INTEGER PRIMARY KEY AUTOINCREMENT,
    ProductID INTEGER REFERENCES Products(ProductID) ON DELETE CASCADE,
    SizeName TEXT NOT NULL,
    Price REAL NOT NULL
);

CREATE TABLE IF NOT EXISTS AddonGroups (
    GroupID INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    SelectionType TEXT DEFAULT 'Multiple',
    IsRequired INTEGER DEFAULT 0
);

CREATE TABLE IF NOT EXISTS AddonItems (
    AddonID INTEGER PRIMARY KEY AUTOINCREMENT,
    GroupID INTEGER REFERENCES AddonGroups(GroupID) ON DELETE CASCADE,
    Name TEXT NOT NULL,
    Price REAL NOT NULL DEFAULT 0.0
);

CREATE TABLE IF NOT EXISTS ProductAddonMapping (
    ProductID INTEGER REFERENCES Products(ProductID) ON DELETE CASCADE,
    GroupID INTEGER REFERENCES AddonGroups(GroupID) ON DELETE CASCADE,
    PRIMARY KEY (ProductID, GroupID)
);

CREATE TABLE IF NOT EXISTS RawMaterials (
    MaterialID INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    Category TEXT NULL,
    Unit TEXT NOT NULL,
    Quantity REAL NOT NULL DEFAULT 0.0,
    MinQuantity REAL NOT NULL DEFAULT 0.0,
    Cost REAL NOT NULL DEFAULT 0.0,
    SupplierID INTEGER NULL
);

CREATE TABLE IF NOT EXISTS Recipes (
    RecipeID INTEGER PRIMARY KEY AUTOINCREMENT,
    ProductID INTEGER REFERENCES Products(ProductID) ON DELETE CASCADE,
    MaterialID INTEGER REFERENCES RawMaterials(MaterialID),
    QuantityRequired REAL NOT NULL
);

CREATE TABLE IF NOT EXISTS Customers (
    CustomerID INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    Phone TEXT NULL,
    Address TEXT NULL,
    Balance REAL DEFAULT 0.0,
    IsActive INTEGER DEFAULT 1
);

CREATE TABLE IF NOT EXISTS Suppliers (
    SupplierID INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    Phone TEXT NULL,
    Address TEXT NULL,
    Balance REAL DEFAULT 0.0,
    IsActive INTEGER DEFAULT 1
);

CREATE TABLE IF NOT EXISTS Shifts (
    ShiftID INTEGER PRIMARY KEY AUTOINCREMENT,
    UserID INTEGER REFERENCES Users(UserID),
    OpenTime TEXT NOT NULL DEFAULT (datetime('now','localtime')),
    CloseTime TEXT NULL,
    OpenBalance REAL NOT NULL,
    CloseBalance REAL NULL,
    ExpectedBalance REAL NULL,
    Difference REAL NULL,
    Notes TEXT NULL,
    Status TEXT DEFAULT 'Active'
);

CREATE TABLE IF NOT EXISTS Orders (
    OrderID INTEGER PRIMARY KEY AUTOINCREMENT,
    ShiftID INTEGER REFERENCES Shifts(ShiftID),
    OrderType TEXT NOT NULL DEFAULT 'Takeaway',
    CustomerID INTEGER REFERENCES Customers(CustomerID),
    TableID INTEGER REFERENCES Tables(TableID),
    CaptainName TEXT NULL,
    DriverName TEXT NULL,
    Subtotal REAL NOT NULL,
    DiscountValue REAL NOT NULL DEFAULT 0.0,
    DiscountType TEXT NULL,
    TaxRate REAL NOT NULL DEFAULT 0.0,
    TaxAmount REAL NOT NULL DEFAULT 0.0,
    DeliveryFee REAL NOT NULL DEFAULT 0.0,
    Total REAL NOT NULL,
    PaymentMethod TEXT NOT NULL DEFAULT 'Cash',
    PaidAmount REAL NOT NULL,
    ChangeAmount REAL NOT NULL,
    Status TEXT DEFAULT 'Pending',
    CreatedAt TEXT DEFAULT (datetime('now','localtime')),
    Notes TEXT NULL
);

CREATE TABLE IF NOT EXISTS OrderItems (
    OrderItemID INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderID INTEGER REFERENCES Orders(OrderID) ON DELETE CASCADE,
    ProductID INTEGER REFERENCES Products(ProductID),
    SizeName TEXT NULL,
    Quantity INTEGER NOT NULL,
    UnitPrice REAL NOT NULL,
    AddonTotalPrice REAL NOT NULL DEFAULT 0.0,
    TotalPrice REAL NOT NULL,
    Notes TEXT NULL
);

CREATE TABLE IF NOT EXISTS OrderItemAddons (
    OrderItemAddonID INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderItemID INTEGER REFERENCES OrderItems(OrderItemID) ON DELETE CASCADE,
    AddonID INTEGER REFERENCES AddonItems(AddonID),
    Name TEXT NOT NULL,
    Price REAL NOT NULL
);

CREATE TABLE IF NOT EXISTS Purchases (
    PurchaseID INTEGER PRIMARY KEY AUTOINCREMENT,
    ShiftID INTEGER REFERENCES Shifts(ShiftID),
    SupplierID INTEGER REFERENCES Suppliers(SupplierID),
    InvoiceNumber TEXT NULL,
    Total REAL NOT NULL,
    PaymentMethod TEXT NOT NULL DEFAULT 'Cash',
    Date TEXT NOT NULL DEFAULT (date('now','localtime')),
    Notes TEXT NULL,
    CreatedAt TEXT DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS PurchaseItems (
    PurchaseItemID INTEGER PRIMARY KEY AUTOINCREMENT,
    PurchaseID INTEGER REFERENCES Purchases(PurchaseID) ON DELETE CASCADE,
    MaterialID INTEGER REFERENCES RawMaterials(MaterialID),
    Quantity REAL NOT NULL,
    UnitCost REAL NOT NULL,
    Total REAL NOT NULL
);

CREATE TABLE IF NOT EXISTS Expenses (
    ExpenseID INTEGER PRIMARY KEY AUTOINCREMENT,
    ShiftID INTEGER REFERENCES Shifts(ShiftID),
    Category TEXT NOT NULL,
    Amount REAL NOT NULL,
    Date TEXT NOT NULL DEFAULT (date('now','localtime')),
    PaidFrom TEXT NOT NULL DEFAULT 'Cash',
    Description TEXT NULL,
    CreatedAt TEXT DEFAULT (datetime('now','localtime'))
);

CREATE TABLE IF NOT EXISTS CustomerPayments (
    PaymentID INTEGER PRIMARY KEY AUTOINCREMENT,
    CustomerID INTEGER REFERENCES Customers(CustomerID),
    ShiftID INTEGER REFERENCES Shifts(ShiftID),
    Amount REAL NOT NULL,
    Date TEXT DEFAULT (datetime('now','localtime')),
    Notes TEXT NULL
);

CREATE TABLE IF NOT EXISTS SupplierPayments (
    PaymentID INTEGER PRIMARY KEY AUTOINCREMENT,
    SupplierID INTEGER REFERENCES Suppliers(SupplierID),
    ShiftID INTEGER REFERENCES Shifts(ShiftID),
    Amount REAL NOT NULL,
    Date TEXT DEFAULT (datetime('now','localtime')),
    Notes TEXT NULL
);

CREATE TABLE IF NOT EXISTS InventoryAdjustments (
    AdjustmentID INTEGER PRIMARY KEY AUTOINCREMENT,
    ShiftID INTEGER REFERENCES Shifts(ShiftID),
    MaterialID INTEGER REFERENCES RawMaterials(MaterialID),
    PreviousQty REAL NOT NULL,
    NewQty REAL NOT NULL,
    Difference REAL NOT NULL,
    Reason TEXT NOT NULL,
    Date TEXT DEFAULT (datetime('now','localtime'))
);
";
            // Execute each statement separately
            foreach (var stmt in sql.Split(new[] { ";\n\n" }, StringSplitOptions.RemoveEmptyEntries))
            {
                var trimmed = stmt.Trim();
                if (!string.IsNullOrEmpty(trimmed))
                {
                    try { conn.Execute(trimmed + ";"); } catch { }
                }
            }
        }

        private static void SeedData(SqliteConnection conn)
        {
            // Only seed if Users table is empty
            int userCount = conn.QuerySingle<int>("SELECT COUNT(*) FROM Users");
            if (userCount > 0) return;

            conn.Execute(@"
INSERT INTO Users (Username, PasswordHash, FullName, Role, IsActive) VALUES ('admin', '1234', 'المدير العام', 'Admin', 1);
INSERT INTO Users (Username, PasswordHash, FullName, Role, IsActive) VALUES ('cashier', '1234', 'كاشير الوردية', 'Cashier', 1);

INSERT INTO Customers (Name, Phone, Address, Balance, IsActive) VALUES ('عميل نقدي', '0000000000', 'صالة المطعم', 0.0, 1);

INSERT INTO Categories (Name, ColorCode, IconName) VALUES ('مشروبات باردة', '#1565C0', 'GlassWater');
INSERT INTO Categories (Name, ColorCode, IconName) VALUES ('مشروبات ساخنة', '#ff6f00', 'MugHot');
INSERT INTO Categories (Name, ColorCode, IconName) VALUES ('وجبات رئيسية', '#2e7d32', 'Utensils');
INSERT INTO Categories (Name, ColorCode, IconName) VALUES ('حلويات', '#7b1fa2', 'CakeCandles');

INSERT INTO Halls (Name, IsActive) VALUES ('الصالة الرئيسية', 1);
INSERT INTO Halls (Name, IsActive) VALUES ('صالة العائلات', 1);

INSERT INTO Tables (HallID, TableNumber, Capacity, Status, IsActive) VALUES (1, '1-1', 4, 'Empty', 1);
INSERT INTO Tables (HallID, TableNumber, Capacity, Status, IsActive) VALUES (1, '1-2', 4, 'Empty', 1);
INSERT INTO Tables (HallID, TableNumber, Capacity, Status, IsActive) VALUES (1, '1-3', 2, 'Empty', 1);
INSERT INTO Tables (HallID, TableNumber, Capacity, Status, IsActive) VALUES (2, '2-1', 6, 'Empty', 1);
INSERT INTO Tables (HallID, TableNumber, Capacity, Status, IsActive) VALUES (2, '2-2', 8, 'Empty', 1);

INSERT INTO Products (CategoryID, Name, BasePrice, Cost, IsActive) VALUES (1, 'بيبسي', 5.0, 2.0, 1);
INSERT INTO Products (CategoryID, Name, BasePrice, Cost, IsActive) VALUES (1, 'ميرندا', 5.0, 2.0, 1);
INSERT INTO Products (CategoryID, Name, BasePrice, Cost, IsActive) VALUES (1, 'ماء معدني', 3.0, 1.0, 1);
INSERT INTO Products (CategoryID, Name, BasePrice, Cost, IsActive) VALUES (2, 'قهوة عربية', 10.0, 3.0, 1);
INSERT INTO Products (CategoryID, Name, BasePrice, Cost, IsActive) VALUES (2, 'شاي', 8.0, 2.0, 1);
INSERT INTO Products (CategoryID, Name, BasePrice, Cost, IsActive) VALUES (3, 'دجاج مشوي', 45.0, 20.0, 1);
INSERT INTO Products (CategoryID, Name, BasePrice, Cost, IsActive) VALUES (3, 'كباب', 50.0, 22.0, 1);
INSERT INTO Products (CategoryID, Name, BasePrice, Cost, IsActive) VALUES (3, 'برجر', 35.0, 15.0, 1);
INSERT INTO Products (CategoryID, Name, BasePrice, Cost, IsActive) VALUES (4, 'كنافة', 20.0, 8.0, 1);
INSERT INTO Products (CategoryID, Name, BasePrice, Cost, IsActive) VALUES (4, 'أم علي', 18.0, 7.0, 1);
");
        }
    }
}
