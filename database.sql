-- ==========================================
-- SQL SERVER DATABASE SETUP SCRIPT FOR ONECLICK POS
-- ==========================================

CREATE DATABASE OneClickPOS;
GO

USE OneClickPOS;
GO

-- 1. Users Table
CREATE TABLE Users (
    UserID INT IDENTITY(1,1) PRIMARY KEY,
    Username NVARCHAR(50) UNIQUE NOT NULL,
    PasswordHash NVARCHAR(255) NOT NULL,
    FullName NVARCHAR(100) NOT NULL,
    Role NVARCHAR(20) NOT NULL CHECK (Role IN ('Admin', 'Cashier', 'Supervisor')),
    IsActive BIT DEFAULT 1
);

-- 2. User Permissions Table
CREATE TABLE UserPermissions (
    PermissionID INT IDENTITY(1,1) PRIMARY KEY,
    UserID INT FOREIGN KEY REFERENCES Users(UserID) ON DELETE CASCADE,
    ModuleName NVARCHAR(50) NOT NULL,
    CanRead BIT DEFAULT 0,
    CanWrite BIT DEFAULT 0,
    CanEdit BIT DEFAULT 0,
    CanDelete BIT DEFAULT 0
);

-- 3. Halls Table
CREATE TABLE Halls (
    HallID INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL,
    IsActive BIT DEFAULT 1
);

-- 4. Tables Table
CREATE TABLE Tables (
    TableID INT IDENTITY(1,1) PRIMARY KEY,
    HallID INT FOREIGN KEY REFERENCES Halls(HallID),
    TableNumber NVARCHAR(20) NOT NULL,
    Capacity INT NOT NULL,
    Status NVARCHAR(20) DEFAULT 'Empty' CHECK (Status IN ('Empty', 'Occupied')),
    MergedWithTableID INT NULL,
    IsActive BIT DEFAULT 1
);

-- 5. Categories Table
CREATE TABLE Categories (
    CategoryID INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL,
    ColorCode NVARCHAR(10) NULL,
    IconName NVARCHAR(50) NULL,
    IsActive BIT DEFAULT 1
);

-- 6. Products Table
CREATE TABLE Products (
    ProductID INT IDENTITY(1,1) PRIMARY KEY,
    CategoryID INT FOREIGN KEY REFERENCES Categories(CategoryID),
    Name NVARCHAR(100) NOT NULL,
    Barcode NVARCHAR(50) UNIQUE NULL,
    BasePrice DECIMAL(18,2) NOT NULL DEFAULT 0.00,
    Cost DECIMAL(18,2) NOT NULL DEFAULT 0.00,
    Unit NVARCHAR(20) NULL,
    TrackInventory BIT DEFAULT 0,
    IsActive BIT DEFAULT 1
);

-- 7. Product Sizes Table
CREATE TABLE ProductSizes (
    SizeID INT IDENTITY(1,1) PRIMARY KEY,
    ProductID INT FOREIGN KEY REFERENCES Products(ProductID) ON DELETE CASCADE,
    SizeName NVARCHAR(50) NOT NULL,
    Price DECIMAL(18,2) NOT NULL
);

-- 8. Addon Groups Table
CREATE TABLE AddonGroups (
    GroupID INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL,
    SelectionType NVARCHAR(10) CHECK (SelectionType IN ('Single', 'Multiple')),
    IsRequired BIT DEFAULT 0
);

-- 9. Addon Items Table
CREATE TABLE AddonItems (
    AddonID INT IDENTITY(1,1) PRIMARY KEY,
    GroupID INT FOREIGN KEY REFERENCES AddonGroups(GroupID) ON DELETE CASCADE,
    Name NVARCHAR(50) NOT NULL,
    Price DECIMAL(18,2) NOT NULL DEFAULT 0.00
);

-- 10. Product Addon Mapping Table
CREATE TABLE ProductAddonMapping (
    ProductID INT FOREIGN KEY REFERENCES Products(ProductID) ON DELETE CASCADE,
    GroupID INT FOREIGN KEY REFERENCES AddonGroups(GroupID) ON DELETE CASCADE,
    PRIMARY KEY (ProductID, GroupID)
);

-- 11. Raw Materials Table
CREATE TABLE RawMaterials (
    MaterialID INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Category NVARCHAR(50) NULL,
    Unit NVARCHAR(20) NOT NULL,
    Quantity DECIMAL(18,3) NOT NULL DEFAULT 0.000,
    MinQuantity DECIMAL(18,3) NOT NULL DEFAULT 0.000,
    Cost DECIMAL(18,2) NOT NULL DEFAULT 0.00,
    SupplierID INT NULL
);

-- 12. Recipes Table
CREATE TABLE Recipes (
    RecipeID INT IDENTITY(1,1) PRIMARY KEY,
    ProductID INT FOREIGN KEY REFERENCES Products(ProductID) ON DELETE CASCADE,
    MaterialID INT FOREIGN KEY REFERENCES RawMaterials(MaterialID),
    QuantityRequired DECIMAL(18,3) NOT NULL
);

-- 13. Customers Table
CREATE TABLE Customers (
    CustomerID INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Phone NVARCHAR(20) NULL,
    Address NVARCHAR(255) NULL,
    Balance DECIMAL(18,2) DEFAULT 0.00,
    IsActive BIT DEFAULT 1
);

-- 14. Suppliers Table
CREATE TABLE Suppliers (
    SupplierID INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Phone NVARCHAR(20) NULL,
    Address NVARCHAR(255) NULL,
    Balance DECIMAL(18,2) DEFAULT 0.00,
    IsActive BIT DEFAULT 1
);

-- 15. Shifts Table
CREATE TABLE Shifts (
    ShiftID INT IDENTITY(1,1) PRIMARY KEY,
    UserID INT FOREIGN KEY REFERENCES Users(UserID),
    OpenTime DATETIME NOT NULL DEFAULT GETDATE(),
    CloseTime DATETIME NULL,
    OpenBalance DECIMAL(18,2) NOT NULL,
    CloseBalance DECIMAL(18,2) NULL,
    ExpectedBalance DECIMAL(18,2) NULL,
    Difference DECIMAL(18,2) NULL,
    Notes NVARCHAR(255) NULL,
    Status NVARCHAR(20) DEFAULT 'Active' CHECK (Status IN ('Active', 'Closed'))
);

-- 16. Orders Table
CREATE TABLE Orders (
    OrderID INT IDENTITY(1,1) PRIMARY KEY,
    ShiftID INT FOREIGN KEY REFERENCES Shifts(ShiftID),
    OrderType NVARCHAR(20) NOT NULL CHECK (OrderType IN ('DineIn', 'Takeaway', 'Delivery')),
    CustomerID INT FOREIGN KEY REFERENCES Customers(CustomerID),
    TableID INT FOREIGN KEY REFERENCES Tables(TableID),
    CaptainName NVARCHAR(50) NULL,
    DriverName NVARCHAR(50) NULL,
    Subtotal DECIMAL(18,2) NOT NULL,
    DiscountValue DECIMAL(18,2) NOT NULL DEFAULT 0.00,
    DiscountType NVARCHAR(10) CHECK (DiscountType IN ('Percent', 'Fixed')),
    TaxRate DECIMAL(5,2) NOT NULL DEFAULT 15.00,
    TaxAmount DECIMAL(18,2) NOT NULL,
    DeliveryFee DECIMAL(18,2) NOT NULL DEFAULT 0.00,
    Total DECIMAL(18,2) NOT NULL,
    PaymentMethod NVARCHAR(20) NOT NULL CHECK (PaymentMethod IN ('Cash', 'Card', 'Credit')),
    PaidAmount DECIMAL(18,2) NOT NULL,
    ChangeAmount DECIMAL(18,2) NOT NULL,
    Status NVARCHAR(20) DEFAULT 'Pending' CHECK (Status IN ('Pending', 'Completed', 'Voided')),
    CreatedAt DATETIME DEFAULT GETDATE(),
    Notes NVARCHAR(255) NULL
);

-- 17. Order Items Table
CREATE TABLE OrderItems (
    OrderItemID INT IDENTITY(1,1) PRIMARY KEY,
    OrderID INT FOREIGN KEY REFERENCES Orders(OrderID) ON DELETE CASCADE,
    ProductID INT FOREIGN KEY REFERENCES Products(ProductID),
    SizeName NVARCHAR(50) NULL,
    Quantity INT NOT NULL,
    UnitPrice DECIMAL(18,2) NOT NULL,
    AddonTotalPrice DECIMAL(18,2) NOT NULL DEFAULT 0.00,
    TotalPrice DECIMAL(18,2) NOT NULL,
    Notes NVARCHAR(255) NULL
);

-- 18. Order Item Addons Table
CREATE TABLE OrderItemAddons (
    OrderItemAddonID INT IDENTITY(1,1) PRIMARY KEY,
    OrderItemID INT FOREIGN KEY REFERENCES OrderItems(OrderItemID) ON DELETE CASCADE,
    AddonID INT FOREIGN KEY REFERENCES AddonItems(AddonID),
    Name NVARCHAR(50) NOT NULL,
    Price DECIMAL(18,2) NOT NULL
);

-- 19. Purchases Table
CREATE TABLE Purchases (
    PurchaseID INT IDENTITY(1,1) PRIMARY KEY,
    ShiftID INT FOREIGN KEY REFERENCES Shifts(ShiftID),
    SupplierID INT FOREIGN KEY REFERENCES Suppliers(SupplierID),
    InvoiceNumber NVARCHAR(50) NULL,
    Total DECIMAL(18,2) NOT NULL,
    PaymentMethod NVARCHAR(20) NOT NULL CHECK (PaymentMethod IN ('Cash', 'Card', 'Credit')),
    Date DATE NOT NULL,
    Notes NVARCHAR(255) NULL,
    CreatedAt DATETIME DEFAULT GETDATE()
);

-- 20. Purchase Items Table
CREATE TABLE PurchaseItems (
    PurchaseItemID INT IDENTITY(1,1) PRIMARY KEY,
    PurchaseID INT FOREIGN KEY REFERENCES Purchases(PurchaseID) ON DELETE CASCADE,
    MaterialID INT FOREIGN KEY REFERENCES RawMaterials(MaterialID),
    Quantity DECIMAL(18,3) NOT NULL,
    UnitCost DECIMAL(18,2) NOT NULL,
    Total DECIMAL(18,2) NOT NULL
);

-- 21. Expenses Table
CREATE TABLE Expenses (
    ExpenseID INT IDENTITY(1,1) PRIMARY KEY,
    ShiftID INT FOREIGN KEY REFERENCES Shifts(ShiftID),
    Category NVARCHAR(50) NOT NULL,
    Amount DECIMAL(18,2) NOT NULL,
    Date DATE NOT NULL,
    PaidFrom NVARCHAR(20) NOT NULL CHECK (PaidFrom IN ('Cash', 'Card')),
    Description NVARCHAR(255) NULL,
    CreatedAt DATETIME DEFAULT GETDATE()
);

-- 22. Customer Payments Table
CREATE TABLE CustomerPayments (
    PaymentID INT IDENTITY(1,1) PRIMARY KEY,
    CustomerID INT FOREIGN KEY REFERENCES Customers(CustomerID),
    ShiftID INT FOREIGN KEY REFERENCES Shifts(ShiftID),
    Amount DECIMAL(18,2) NOT NULL,
    Date DATETIME DEFAULT GETDATE(),
    Notes NVARCHAR(255) NULL
);

-- 23. Supplier Payments Table
CREATE TABLE SupplierPayments (
    PaymentID INT IDENTITY(1,1) PRIMARY KEY,
    SupplierID INT FOREIGN KEY REFERENCES Suppliers(SupplierID),
    ShiftID INT FOREIGN KEY REFERENCES Shifts(ShiftID),
    Amount DECIMAL(18,2) NOT NULL,
    Date DATETIME DEFAULT GETDATE(),
    Notes NVARCHAR(255) NULL
);

-- 24. Inventory Adjustments Table
CREATE TABLE InventoryAdjustments (
    AdjustmentID INT IDENTITY(1,1) PRIMARY KEY,
    ShiftID INT FOREIGN KEY REFERENCES Shifts(ShiftID),
    MaterialID INT FOREIGN KEY REFERENCES RawMaterials(MaterialID),
    PreviousQty DECIMAL(18,3) NOT NULL,
    NewQty DECIMAL(18,3) NOT NULL,
    Difference DECIMAL(18,3) NOT NULL,
    Reason NVARCHAR(100) NOT NULL,
    Date DATETIME DEFAULT GETDATE()
);

-- ==========================================
-- SEED DATA
-- ==========================================

-- Insert Default Admin User (Password is '1234' hashed using a simple custom hash, we'll hash it inside C# programmatically)
INSERT INTO Users (Username, PasswordHash, FullName, Role, IsActive)
VALUES ('admin', '1234', 'المدير العام', 'Admin', 1);

INSERT INTO Users (Username, PasswordHash, FullName, Role, IsActive)
VALUES ('cashier', '1234', 'كاشير الوردية', 'Cashier', 1);

-- Insert Default General Customer (for Cash transactions)
INSERT INTO Customers (Name, Phone, Address, Balance, IsActive)
VALUES (N'عميل نقدي', '0000000000', N'صالة المطعم', 0.00, 1);

-- Insert General Categories
INSERT INTO Categories (Name, ColorCode, IconName) VALUES (N'مشروبات باردة', '#1565C0', 'GlassWater');
INSERT INTO Categories (Name, ColorCode, IconName) VALUES (N'مشروبات ساخنة', '#ff6f00', 'MugHot');
INSERT INTO Categories (Name, ColorCode, IconName) VALUES (N'وجبات رئيسية', '#2e7d32', 'Utensils');
INSERT INTO Categories (Name, ColorCode, IconName) VALUES (N'حلويات', '#7b1fa2', 'CakeCandles');

-- Insert Default Halls
INSERT INTO Halls (Name, IsActive) VALUES (N'الصالة الرئيسية', 1);
INSERT INTO Halls (Name, IsActive) VALUES (N'صالة العائلات', 1);

-- Insert Default Tables
INSERT INTO Tables (HallID, TableNumber, Capacity, Status, IsActive) VALUES (1, '1-1', 4, 'Empty', 1);
INSERT INTO Tables (HallID, TableNumber, Capacity, Status, IsActive) VALUES (1, '1-2', 4, 'Empty', 1);
INSERT INTO Tables (HallID, TableNumber, Capacity, Status, IsActive) VALUES (1, '1-3', 2, 'Empty', 1);
INSERT INTO Tables (HallID, TableNumber, Capacity, Status, IsActive) VALUES (2, '2-1', 6, 'Empty', 1);
INSERT INTO Tables (HallID, TableNumber, Capacity, Status, IsActive) VALUES (2, '2-2', 8, 'Empty', 1);
