using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace StarRailTimeStop.Uninstaller
{
    internal static class Program
    {
        private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\StarRailTimeStop";

        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length >= 3 && string.Equals(args[0], "--cleanup", StringComparison.OrdinalIgnoreCase))
            {
                Cleanup(args[1], args[2]);
                return 0;
            }

            if (args.Length >= 1 && string.Equals(args[0], "--silent", StringComparison.OrdinalIgnoreCase))
            {
                CloseRunningApp(true);
                Uninstall();
                return 0;
            }

            Application.EnableVisualStyles();
            DialogResult result = MessageBox.Show(
                "确定要卸载「崩铁时停」吗？\r\n\r\n程序文件、快捷方式和卸载项会被删除。\r\nViGEmBus 驱动会保留，以免影响其他程序。",
                "卸载 崩铁时停",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);
            if (result != DialogResult.Yes)
            {
                return 0;
            }

            if (!CloseRunningApp(false))
            {
                return 0;
            }
            Uninstall();
            return 0;
        }

        private static void Uninstall()
        {
            string installDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string selfExe = Assembly.GetExecutingAssembly().Location;

            TryDelete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "崩铁时停.lnk"));
            TryDelete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "崩铁时停.lnk"));

            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
            }
            catch
            {
            }

            try
            {
                string[] files = Directory.GetFiles(installDir, "*", SearchOption.AllDirectories);
                for (int i = 0; i < files.Length; i++)
                {
                    if (!string.Equals(Path.GetFullPath(files[i]), Path.GetFullPath(selfExe), StringComparison.OrdinalIgnoreCase))
                    {
                        TryDelete(files[i]);
                    }
                }
            }
            catch
            {
            }

            try
            {
                string[] dirs = Directory.GetDirectories(installDir);
                for (int i = 0; i < dirs.Length; i++)
                {
                    try
                    {
                        Directory.Delete(dirs[i], true);
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }

            string temp = Path.Combine(Path.GetTempPath(), "StarRailTimeStop_uninstall_" + Process.GetCurrentProcess().Id + ".exe");
            try
            {
                File.Copy(selfExe, temp, true);
                ProcessStartInfo info = new ProcessStartInfo(temp, "--cleanup " + Process.GetCurrentProcess().Id + " \"" + installDir + "\"");
                info.UseShellExecute = false;
                info.CreateNoWindow = true;
                info.WorkingDirectory = Path.GetTempPath();
                Process.Start(info);
            }
            catch
            {
                MoveFileEx(selfExe, null, 4);
            }
        }

        private static void Cleanup(string pidText, string installDir)
        {
            int pid;
            if (int.TryParse(pidText, out pid))
            {
                try
                {
                    Process process = Process.GetProcessById(pid);
                    process.WaitForExit(8000);
                }
                catch
                {
                }
            }

            for (int i = 0; i < 40; i++)
            {
                try
                {
                    if (Directory.Exists(installDir))
                    {
                        Directory.Delete(installDir, true);
                    }
                    if (!Directory.Exists(installDir))
                    {
                        break;
                    }
                }
                catch
                {
                }
                Thread.Sleep(200);
            }

            string self = Assembly.GetExecutingAssembly().Location;
            try
            {
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = "cmd.exe";
                info.Arguments = "/d /c ping -n 2 127.0.0.1 >nul & del /f /q \"" + self + "\"";
                info.CreateNoWindow = true;
                info.UseShellExecute = false;
                info.WorkingDirectory = Path.GetTempPath();
                info.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(info);
            }
            catch
            {
                MoveFileEx(self, null, 4);
            }
        }

        private static bool CloseRunningApp(bool silent)
        {
            Process[] processes = Process.GetProcessesByName("StarRailTimeStop");
            if (processes.Length == 0)
            {
                return true;
            }

            if (!silent)
            {
                DialogResult result = MessageBox.Show(
                    "检测到「崩铁时停」正在运行。卸载前需要先关闭它。\r\n\r\n是否自动关闭并继续卸载？",
                    "卸载 崩铁时停",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button1);
                if (result != DialogResult.Yes)
                {
                    return false;
                }
            }

            for (int i = 0; i < processes.Length; i++)
            {
                try
                {
                    processes[i].Kill();
                    processes[i].WaitForExit(3000);
                }
                catch
                {
                }
            }
            return true;
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool MoveFileEx(string existingFileName, string newFileName, int flags);
    }
}
