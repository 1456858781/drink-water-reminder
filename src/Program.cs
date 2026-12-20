using System;
using System.Threading;
using System.Windows.Forms;

namespace DrinkWaterReminder
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\DrinkWaterReminder_SingleInstance_v1", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("喝水智能提醒已经在运行了，请查看屏幕右下角的托盘图标（小水滴）。",
                        "喝水智能提醒", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                bool autoStart = false;
                if (args != null)
                {
                    foreach (string a in args)
                    {
                        if (string.Equals(a, "--autostart", StringComparison.OrdinalIgnoreCase)) autoStart = true;
                    }
                }

                TrayContext ctx = new TrayContext();
                ctx.Start(autoStart);
                Application.Run(ctx);
                GC.KeepAlive(mutex);
            }
        }
    }
}
