using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using OneClickPOS.BLL;

namespace OneClickPOS
{
    public class LoginForm : Form
    {
        private TextBox txtUsername;
        private TextBox txtPassword;
        private Button btnLogin;
        private Label lblError;
        private Panel pnlCard;

        public LoginForm()
        {
            InitializeForm();
        }

        private void InitializeForm()
        {
            // Form properties
            this.Text = "OneClick POS - تسجيل الدخول";
            this.Size = new Size(500, 620);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Theme.Background;
            this.RightToLeft = RightToLeft.Yes;
            this.RightToLeftLayout = true;

            // Background gradient panel
            var bgPanel = new Panel { Dock = DockStyle.Fill };
            bgPanel.Paint += (s, e) =>
            {
                using var br = new LinearGradientBrush(bgPanel.ClientRectangle,
                    Color.FromArgb(15, 23, 42), Color.FromArgb(30, 58, 138), 135f);
                e.Graphics.FillRectangle(br, bgPanel.ClientRectangle);
            };
            this.Controls.Add(bgPanel);

            // Card panel
            pnlCard = new Panel
            {
                Size = new Size(360, 440),
                BackColor = Theme.Surface,
                Location = new Point(70, 90),
                Padding = new Padding(30),
            };
            bgPanel.Controls.Add(pnlCard);

            int cy = 20;

            // Logo / title area
            var lblLogo = new Label
            {
                Text = "🏪",
                Font = new Font("Segoe UI Emoji", 36),
                ForeColor = Theme.Accent,
                AutoSize = true,
                Location = new Point(130, cy),
                BackColor = Color.Transparent,
            };
            pnlCard.Controls.Add(lblLogo);
            cy += 80;

            var lblTitle = new Label
            {
                Text = "OneClick POS",
                Font = new Font("Segoe UI", 20, FontStyle.Bold),
                ForeColor = Theme.TextPrimary,
                AutoSize = true,
                Location = new Point(80, cy),
                BackColor = Color.Transparent,
            };
            pnlCard.Controls.Add(lblTitle);
            cy += 36;

            var lblSub = new Label
            {
                Text = "نظام إدارة المطاعم المتكامل",
                Font = Theme.FontBody,
                ForeColor = Theme.TextSecondary,
                AutoSize = true,
                Location = new Point(85, cy),
                BackColor = Color.Transparent,
            };
            pnlCard.Controls.Add(lblSub);
            cy += 40;

            // Divider
            var div = new Panel { Size = new Size(300, 1), Location = new Point(30, cy), BackColor = Theme.Border };
            pnlCard.Controls.Add(div);
            cy += 20;

            // Username
            var lblUser = new Label
            {
                Text = "اسم المستخدم",
                Font = Theme.FontBold,
                ForeColor = Theme.TextSecondary,
                AutoSize = true,
                Location = new Point(30, cy),
                BackColor = Color.Transparent,
            };
            pnlCard.Controls.Add(lblUser);
            cy += 22;

            txtUsername = new TextBox
            {
                Size = new Size(300, 36),
                Location = new Point(30, cy),
                BackColor = Theme.SurfaceLight,
                ForeColor = Theme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 12),
                RightToLeft = RightToLeft.Yes,
            };
            pnlCard.Controls.Add(txtUsername);
            cy += 50;

            // Password
            var lblPass = new Label
            {
                Text = "كلمة المرور",
                Font = Theme.FontBold,
                ForeColor = Theme.TextSecondary,
                AutoSize = true,
                Location = new Point(30, cy),
                BackColor = Color.Transparent,
            };
            pnlCard.Controls.Add(lblPass);
            cy += 22;

            txtPassword = new TextBox
            {
                Size = new Size(300, 36),
                Location = new Point(30, cy),
                BackColor = Theme.SurfaceLight,
                ForeColor = Theme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 12),
                PasswordChar = '●',
                RightToLeft = RightToLeft.Yes,
            };
            pnlCard.Controls.Add(txtPassword);
            cy += 50;

            // Error label
            lblError = new Label
            {
                Text = "",
                Font = Theme.FontBody,
                ForeColor = Theme.Danger,
                AutoSize = true,
                Location = new Point(30, cy),
                BackColor = Color.Transparent,
            };
            pnlCard.Controls.Add(lblError);
            cy += 28;

            // Login button
            btnLogin = new Button
            {
                Text = "تسجيل الدخول",
                Size = new Size(300, 45),
                Location = new Point(30, cy),
                BackColor = Theme.PrimaryLight,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Cursor = Cursors.Hand,
            };
            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.FlatAppearance.MouseOverBackColor = Color.FromArgb(37, 99, 235);
            btnLogin.Click += BtnLogin_Click;
            pnlCard.Controls.Add(btnLogin);

            // Footer
            var lblFooter = new Label
            {
                Text = "© 2025 OneClick POS - جميع الحقوق محفوظة",
                Font = new Font("Segoe UI", 8),
                ForeColor = Color.FromArgb(100, 100, 120),
                AutoSize = false,
                Size = new Size(500, 20),
                Location = new Point(0, 560),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
            };
            bgPanel.Controls.Add(lblFooter);

            // Enter key triggers login
            this.AcceptButton = btnLogin;
            txtUsername.Text = "admin";
        }

        private void BtnLogin_Click(object? sender, EventArgs e)
        {
            lblError.Text = "";
            string user = txtUsername.Text.Trim();
            string pass = txtPassword.Text;

            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
            {
                lblError.Text = "⚠ يرجى إدخال اسم المستخدم وكلمة المرور";
                return;
            }

            btnLogin.Enabled = false;
            btnLogin.Text = "جاري الدخول...";
            Application.DoEvents();

            try
            {
                var result = BusinessLogic.Login(user, pass);
                if (result != null)
                {
                    var dash = new DashboardForm();
                    dash.Show();
                    this.Hide();
                }
                else
                {
                    lblError.Text = "✕ اسم المستخدم أو كلمة المرور غير صحيحة";
                }
            }
            catch (Exception ex)
            {
                lblError.Text = "✕ خطأ في الاتصال: " + ex.Message;
            }
            finally
            {
                btnLogin.Enabled = true;
                btnLogin.Text = "تسجيل الدخول";
            }
        }
    }
}
