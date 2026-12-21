using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace StarRailTimeStop
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static void Main()
        {
            try
            {
                SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                MessageBox.Show("启动失败：\r\n" + ex.Message, "崩铁时停", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
