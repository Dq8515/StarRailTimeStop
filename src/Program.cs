using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace StarRailTimeStop
{
    internal static class Program
    {
        internal static readonly int ShowWindowMessage = (int)RegisterWindowMessageW("StarRailTimeStop.ShowWindow");
        private const string MutexName = "Local\\StarRailTimeStop.SingleInstance";

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern uint RegisterWindowMessageW(string lpString);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowW(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool PostMessageW(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll")]
        private static extern bool AllowSetForegroundWindow(uint processId);

        [STAThread]
        private static void Main(string[] args)
        {
            bool startHidden = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], AutoStart.HiddenArgument, StringComparison.OrdinalIgnoreCase))
                {
                    startHidden = true;
                }
            }

            if (!startHidden && TryShowExistingWindow())
            {
                return;
            }

            if (!Elevation.IsElevated())
            {
                if (startHidden)
                {
                    return;
                }

                try
                {
                    if (Elevation.RestartElevated(BuildArguments(args)))
                    {
                        return;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "请求管理员权限失败：\r\n" + ex.Message,
                        "崩铁时停",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return;
                }

                MessageBox.Show(
                    "崩铁时停需要管理员权限才能捕获游戏输入。",
                    "崩铁时停",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            bool createdNew;
            using (Mutex instanceLock = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    if (!startHidden)
                    {
                        ShowExistingWindow();
                    }
                    return;
                }

                try
                {
                    SetProcessDPIAware();
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.Run(new MainForm(startHidden));
                }
                catch (Exception ex)
                {
                    MessageBox.Show("启动失败：\r\n" + ex.Message, "崩铁时停", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private static bool TryShowExistingWindow()
        {
            IntPtr hwnd = FindWindowW(null, "崩铁时停");
            if (hwnd == IntPtr.Zero)
            {
                return false;
            }
            AllowForeground(hwnd);
            return PostMessageW(hwnd, ShowWindowMessage, IntPtr.Zero, IntPtr.Zero);
        }

        private static void ShowExistingWindow()
        {
            for (int i = 0; i < 40; i++)
            {
                IntPtr hwnd = FindWindowW(null, "崩铁时停");
                if (hwnd != IntPtr.Zero)
                {
                    AllowForeground(hwnd);
                    PostMessageW(hwnd, ShowWindowMessage, IntPtr.Zero, IntPtr.Zero);
                    return;
                }
                Thread.Sleep(50);
            }
        }

        private static void AllowForeground(IntPtr hwnd)
        {
            uint processId;
            if (GetWindowThreadProcessId(hwnd, out processId) != 0 && processId != 0)
            {
                AllowSetForegroundWindow(processId);
            }
        }

        private static string BuildArguments(string[] args)
        {
            if (args == null || args.Length == 0)
            {
                return string.Empty;
            }

            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < args.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append(' ');
                }
                string arg = args[i];
                if (arg.IndexOf(' ') >= 0 || arg.IndexOf('"') >= 0)
                {
                    builder.Append('"');
                    builder.Append(arg.Replace("\"", "\\\""));
                    builder.Append('"');
                }
                else
                {
                    builder.Append(arg);
                }
            }
            return builder.ToString();
        }
    }
}
