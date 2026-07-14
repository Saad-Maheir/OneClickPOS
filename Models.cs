using System;
using System.Collections.Generic;

namespace OneClickPOS.Models
{
    public class User
    {
        public int UserID { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; } // Admin, Cashier, Supervisor
        public bool IsActive { get; set; }
    }

    public class UserPermission
    {
        public int PermissionID { get; set; }
        public int UserID { get; set; }
        public string ModuleName { get; set; }
        public bool CanRead { get; set; }
        public bool CanWrite { get; set; }
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
    }

    public class Hall
    {
        public int HallID { get; set; }
        public string Name { get; set; }
        public bool IsActive { get; set; }
    }

    public class TableInfo
    {
        public int TableID { get; set; }
        public int HallID { get; set; }
        public string TableNumber { get; set; }
        public int Capacity { get; set; }
        public string Status { get; set; } // Empty, Occupied
        public int? MergedWithTableID { get; set; }
        public bool IsActive { get; set; }
        
        // Navigation / display properties
        public string HallName { get; set; }
    }

    public class Category
    {
        public int CategoryID { get; set; }
        public string Name { get; set; }
        public string ColorCode { get; set; }
        public string IconName { get; set; }
        public bool IsActive { get; set; }
    }

    public class Product
    {
        public int ProductID { get; set; }
        public int CategoryID { get; set; }
        public string Name { get; set; }
        public string Barcode { get; set; }
        public decimal BasePrice { get; set; }
        public decimal Cost { get; set; }
        public string Unit { get; set; }
        public bool TrackInventory { get; set; }
        public bool IsActive { get; set; }

        // Navigation
        public string CategoryName { get; set; }
        public List<ProductSize> Sizes { get; set; } = new List<ProductSize>();
        public List<RecipeItem> Recipe { get; set; } = new List<RecipeItem>();
    }

    public class ProductSize
    {
        public int SizeID { get; set; }
        public int ProductID { get; set; }
        public string SizeName { get; set; }
        public decimal Price { get; set; }
    }

    public class AddonGroup
    {
        public int GroupID { get; set; }
        public string Name { get; set; }
        public string SelectionType { get; set; } // Single, Multiple
        public bool IsRequired { get; set; }
        public List<AddonItem> Addons { get; set; } = new List<AddonItem>();
    }

    public class AddonItem
    {
        public int AddonID { get; set; }
        public int GroupID { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public bool IsSelected { get; set; } // UI State
    }

    public class RawMaterial
    {
        public int MaterialID { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public string Unit { get; set; }
        public decimal Quantity { get; set; }
        public decimal MinQuantity { get; set; }
        public decimal Cost { get; set; }
        public int? SupplierID { get; set; }
        public string SupplierName { get; set; }
    }

    public class RecipeItem
    {
        public int RecipeID { get; set; }
        public int ProductID { get; set; }
        public int MaterialID { get; set; }
        public string MaterialName { get; set; }
        public string MaterialUnit { get; set; }
        public decimal QuantityRequired { get; set; }
    }

    public class Customer
    {
        public int CustomerID { get; set; }
        public string Name { get; set; }
        public string Phone { get; set; }
        public string Address { get; set; }
        public decimal Balance { get; set; }
        public bool IsActive { get; set; }
    }

    public class Supplier
    {
        public int SupplierID { get; set; }
        public string Name { get; set; }
        public string Phone { get; set; }
        public string Address { get; set; }
        public decimal Balance { get; set; }
        public bool IsActive { get; set; }
    }

    public class Shift
    {
        public int ShiftID { get; set; }
        public int UserID { get; set; }
        public string UserName { get; set; }
        public DateTime OpenTime { get; set; }
        public DateTime? CloseTime { get; set; }
        public decimal OpenBalance { get; set; }
        public decimal? CloseBalance { get; set; }
        public decimal? ExpectedBalance { get; set; }
        public decimal? Difference { get; set; }
        public string Notes { get; set; }
        public string Status { get; set; } // Active, Closed
    }

    public class Order
    {
        public int OrderID { get; set; }
        public int ShiftID { get; set; }
        public string OrderType { get; set; } // DineIn, Takeaway, Delivery
        public int CustomerID { get; set; }
        public string CustomerName { get; set; }
        public int? TableID { get; set; }
        public string TableNumber { get; set; }
        public string CaptainName { get; set; }
        public string DriverName { get; set; }
        public decimal Subtotal { get; set; }
        public decimal DiscountValue { get; set; }
        public string DiscountType { get; set; } // Percent, Fixed
        public decimal TaxRate { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal DeliveryFee { get; set; }
        public decimal Total { get; set; }
        public string PaymentMethod { get; set; } // Cash, Card, Credit
        public decimal PaidAmount { get; set; }
        public decimal ChangeAmount { get; set; }
        public string Status { get; set; } // Pending, Completed, Voided
        public DateTime CreatedAt { get; set; }
        public string Notes { get; set; }
        public List<OrderItem> Items { get; set; } = new List<OrderItem>();
    }

    public class OrderItem
    {
        public int OrderItemID { get; set; }
        public int OrderID { get; set; }
        public int ProductID { get; set; }
        public string ProductName { get; set; }
        public string SizeName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal AddonTotalPrice { get; set; }
        public decimal TotalPrice { get; set; }
        public string Notes { get; set; }
        public List<OrderItemAddon> Addons { get; set; } = new List<OrderItemAddon>();
        
        // State helper for UI key mapping
        public string Key => $"{ProductID}_{SizeName ?? ""}_{string.Join(",", AddonIds)}";
        private List<int> AddonIds => Addons?.ConvertAll(a => a.AddonID) ?? new List<int>();
    }

    public class OrderItemAddon
    {
        public int OrderItemAddonID { get; set; }
        public int OrderItemID { get; set; }
        public int AddonID { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
    }

    public class Purchase
    {
        public int PurchaseID { get; set; }
        public int ShiftID { get; set; }
        public int SupplierID { get; set; }
        public string SupplierName { get; set; }
        public string InvoiceNumber { get; set; }
        public decimal Total { get; set; }
        public string PaymentMethod { get; set; } // Cash, Card, Credit
        public DateTime Date { get; set; }
        public string Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<PurchaseItem> Items { get; set; } = new List<PurchaseItem>();
    }

    public class PurchaseItem
    {
        public int PurchaseItemID { get; set; }
        public int PurchaseID { get; set; }
        public int MaterialID { get; set; }
        public string MaterialName { get; set; }
        public string MaterialUnit { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitCost { get; set; }
        public decimal Total { get; set; }
    }

    public class Expense
    {
        public int ExpenseID { get; set; }
        public int ShiftID { get; set; }
        public string Category { get; set; }
        public decimal Amount { get; set; }
        public DateTime Date { get; set; }
        public string PaidFrom { get; set; } // Cash, Card
        public string Description { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CustomerPayment
    {
        public int PaymentID { get; set; }
        public int CustomerID { get; set; }
        public string CustomerName { get; set; }
        public int ShiftID { get; set; }
        public decimal Amount { get; set; }
        public DateTime Date { get; set; }
        public string Notes { get; set; }
    }

    public class SupplierPayment
    {
        public int PaymentID { get; set; }
        public int SupplierID { get; set; }
        public string SupplierName { get; set; }
        public int ShiftID { get; set; }
        public decimal Amount { get; set; }
        public DateTime Date { get; set; }
        public string Notes { get; set; }
    }

    public class InventoryAdjustment
    {
        public int AdjustmentID { get; set; }
        public int ShiftID { get; set; }
        public int MaterialID { get; set; }
        public string MaterialName { get; set; }
        public decimal PreviousQty { get; set; }
        public decimal NewQty { get; set; }
        public decimal Difference { get; set; }
        public string Reason { get; set; }
        public DateTime Date { get; set; }
    }
}
