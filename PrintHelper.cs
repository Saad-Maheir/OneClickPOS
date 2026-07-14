using System;
using System.Drawing;
using System.Drawing.Printing;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using OneClickPOS.Models;

namespace OneClickPOS
{
    public static class PrintHelper
    {
        private static Order? _order;
        private static List<OrderItem>? _items;

        public static void PrintReceipt(Order order, List<OrderItem> items)
        {
            _order = order;
            _items = items;

            var pd = new PrintDocument();
            pd.DefaultPageSettings.PaperSize = new PaperSize("Receipt", 310, 1000);
            pd.PrintPage += PrintPage;

            var ppd = new PrintPreviewDialog
            {
                Document = pd,
                WindowState = FormWindowState.Maximized,
                Text = "معاينة الفاتورة"
            };
            ppd.ShowDialog();
        }

        private static void PrintPage(object sender, PrintPageEventArgs e)
        {
            if (_order == null || _items == null) return;

            Graphics g = e.Graphics;
            g.PageUnit = GraphicsUnit.Pixel;

            var fontTitle = new Font("Arial", 14, FontStyle.Bold);
            var fontBold  = new Font("Arial", 10, FontStyle.Bold);
            var fontNorm  = new Font("Arial", 9, FontStyle.Regular);
            var fontSmall = new Font("Arial", 8, FontStyle.Regular);
            var brush = Brushes.Black;
            float y = 10, width = 270;

            // Header
            g.DrawString("OneClick POS", fontTitle, brush, new RectangleF(0, y, width, 30), new StringFormat { Alignment = StringAlignment.Center });
            y += 28;
            g.DrawString("نظام إدارة المطاعم المتكامل", fontNorm, brush, new RectangleF(0, y, width, 20), new StringFormat { Alignment = StringAlignment.Center });
            y += 22;
            g.DrawString(DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"), fontSmall, brush, new RectangleF(0, y, width, 20), new StringFormat { Alignment = StringAlignment.Center });
            y += 22;
            DrawLine(g, y, width); y += 8;

            g.DrawString($"فاتورة رقم: {_order.OrderID}", fontBold, brush, 5, y); y += 18;
            g.DrawString($"نوع الطلب: {_order.OrderType}", fontNorm, brush, 5, y); y += 18;
            if (!string.IsNullOrWhiteSpace(_order.TableNumber))
            { g.DrawString($"الطاولة: {_order.TableNumber}", fontNorm, brush, 5, y); y += 18; }
            if (!string.IsNullOrWhiteSpace(_order.CaptainName))
            { g.DrawString($"الكابتن: {_order.CaptainName}", fontNorm, brush, 5, y); y += 18; }
            DrawLine(g, y, width); y += 8;

            // Items
            foreach (var item in _items)
            {
                string desc = item.ProductName;
                if (!string.IsNullOrWhiteSpace(item.SizeName)) desc += $" ({item.SizeName})";
                g.DrawString(desc, fontNorm, brush, 5, y);
                g.DrawString($"{item.Quantity} x {item.UnitPrice:N2}", fontNorm, brush, new RectangleF(0, y, width - 5, 18), new StringFormat { Alignment = StringAlignment.Far });
                y += 18;
                g.DrawString($"  = {Theme.FormatMoney(item.TotalPrice)}", fontNorm, brush, new RectangleF(0, y, width - 5, 18), new StringFormat { Alignment = StringAlignment.Far });
                y += 18;
            }

            DrawLine(g, y, width); y += 8;

            // Totals
            DrawRow(g, fontNorm, brush, "الإجمالي الفرعي:", Theme.FormatMoney(_order.Subtotal), width, ref y);
            if (_order.DiscountValue > 0)
                DrawRow(g, fontNorm, brush, "الخصم:", $"-{Theme.FormatMoney(_order.DiscountValue)}", width, ref y);
            DrawRow(g, fontNorm, brush, "ضريبة ق.م (15%):", Theme.FormatMoney(_order.TaxAmount), width, ref y);
            if (_order.DeliveryFee > 0)
                DrawRow(g, fontNorm, brush, "رسوم التوصيل:", Theme.FormatMoney(_order.DeliveryFee), width, ref y);

            DrawLine(g, y, width); y += 8;
            DrawRow(g, fontTitle, brush, "الإجمالي:", Theme.FormatMoney(_order.Total), width, ref y);
            DrawRow(g, fontBold, brush, "المدفوع:", Theme.FormatMoney(_order.PaidAmount), width, ref y);
            DrawRow(g, fontBold, brush, "الفكة:", Theme.FormatMoney(_order.ChangeAmount), width, ref y);

            DrawLine(g, y, width); y += 10;
            g.DrawString("شكراً لزيارتكم.. نتشرف بخدمتكم", fontSmall, brush,
                new RectangleF(0, y, width, 20), new StringFormat { Alignment = StringAlignment.Center });
        }

        private static void DrawLine(Graphics g, float y, float w)
        {
            g.DrawLine(Pens.Black, 5, y, w - 5, y);
        }

        private static void DrawRow(Graphics g, Font font, Brush brush, string label, string value, float width, ref float y)
        {
            g.DrawString(label, font, brush, 5, y);
            g.DrawString(value, font, brush, new RectangleF(0, y, width - 5, 18), new StringFormat { Alignment = StringAlignment.Far });
            y += 18;
        }
    }
}
