using System;
using System.Drawing;
using System.Windows.Forms;
using OneClickPOS.BLL;
using OneClickPOS.DAL;

namespace OneClickPOS;

static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        ApplicationConfiguration.Initialize();

        // Initialize the database on startup
        try
        {
            DatabaseHelper.InitializeDatabase();
        }
        catch (Exception ex)
        {
            MessageBox.Show("فشل الاتصال بقاعدة البيانات:\n" + ex.Message,
                "خطأ في التشغيل", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Application.Run(new LoginForm());
    }
}