using System;
using System.Drawing;
using System.Windows.Forms;
using OneClickPOS.BLL;
using OneClickPOS.Models;

namespace OneClickPOS
{
    public class ShiftForm : Form
    {
        public ShiftForm()
        {
            this.Text = "إدارة الوردية";
            this.Size = new Size(450, 420);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Theme.Surface;
            this.RightToLeft = RightToLeft.Yes;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            int y = 20;
            this.Controls.Add(Theme.CreateLabel("⏰ إدارة وردية الكاشير", Theme.FontHeading, Theme.TextPrimary, 20, y));
            y += 40;

            var shift = BusinessLogic.ActiveShift;
            if (shift != null)
            {
                // Shift is open - show close shift UI
                this.Controls.Add(Theme.CreateLabel($"✅ الوردية مفتوحة منذ: {shift.OpenTime:HH:mm dd/MM/yyyy}", Theme.FontBody, Theme.Success, 20, y)); y += 28;
                this.Controls.Add(Theme.CreateLabel($"الكاشير: {shift.UserName}", Theme.FontBody, Theme.TextPrimary, 20, y)); y += 28;
                this.Controls.Add(Theme.CreateLabel($"الرصيد الافتتاحي: {Theme.FormatMoney(shift.OpenBalance)}", Theme.FontBold, Theme.Accent, 20, y)); y += 40;

                this.Controls.Add(Theme.CreateLabel("الكاش الفعلي في الدرج:", Theme.FontBold, Theme.TextSecondary, 20, y)); y += 28;
                var txtClose = Theme.CreateTextBox(20, y, 390); txtClose.Font = new Font("Segoe UI", 14); txtClose.Height = 40;
                this.Controls.Add(txtClose); y += 55;

                this.Controls.Add(Theme.CreateLabel("ملاحظات الإغلاق:", Theme.FontBold, Theme.TextSecondary, 20, y)); y += 28;
                var txtNotes = Theme.CreateTextBox(20, y, 390); this.Controls.Add(txtNotes); y += 50;

                var btnClose = Theme.CreateButton("🔒 إغلاق الوردية", Theme.Danger, Color.White, 20, y, 390, 46);
                btnClose.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                btnClose.Click += (s, e) =>
                {
                    if (!decimal.TryParse(txtClose.Text, out decimal closeAmt))
                    { Theme.ShowError("أدخل الكاش الفعلي بشكل صحيح"); return; }
                    if (Theme.Confirm("هل تريد إغلاق الوردية الآن؟") == DialogResult.Yes)
                    {
                        try
                        {
                            var closed = BusinessLogic.CloseShift(closeAmt, txtNotes.Text);
                            string diff = closed.Difference >= 0 ? $"زيادة: {Theme.FormatMoney(closed.Difference ?? 0)}" : $"عجز: {Theme.FormatMoney(Math.Abs(closed.Difference ?? 0))}";
                            Theme.ShowInfo($"تم إغلاق الوردية بنجاح\n{diff}");
                            this.Close();
                        }
                        catch (Exception ex) { Theme.ShowError("خطأ: " + ex.Message); }
                    }
                };
                this.Controls.Add(btnClose);
            }
            else
            {
                // No active shift - show open shift UI
                this.Controls.Add(Theme.CreateLabel("⚠ لا توجد وردية نشطة حالياً", Theme.FontBody, Theme.Warning, 20, y)); y += 28;
                this.Controls.Add(Theme.CreateLabel("افتح وردية جديدة لبدء العمل", Theme.FontSmall, Theme.TextSecondary, 20, y)); y += 40;

                this.Controls.Add(Theme.CreateLabel("الرصيد الافتتاحي للدرج:", Theme.FontBold, Theme.TextSecondary, 20, y)); y += 28;
                var txtOpen = Theme.CreateTextBox(20, y, 390); txtOpen.Font = new Font("Segoe UI", 14); txtOpen.Height = 40; txtOpen.Text = "0";
                this.Controls.Add(txtOpen); y += 60;

                var btnOpen = Theme.CreateButton("🔓 فتح وردية جديدة", Theme.Success, Color.White, 20, y, 390, 50);
                btnOpen.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                btnOpen.Click += (s, e) =>
                {
                    if (!decimal.TryParse(txtOpen.Text, out decimal openAmt))
                    { Theme.ShowError("أدخل الرصيد الافتتاحي بشكل صحيح"); return; }
                    try
                    {
                        BusinessLogic.OpenShift(openAmt);
                        Theme.ShowInfo("✅ تم فتح الوردية بنجاح");
                        this.Close();
                    }
                    catch (Exception ex) { Theme.ShowError("خطأ: " + ex.Message); }
                };
                this.Controls.Add(btnOpen);
            }
        }
    }
}
