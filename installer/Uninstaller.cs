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
        private const string TempPrefix = "StarRailTimeStop_uninstall_";

        [STAThread]
        private static int Main(string[] args)
        {
            string self = Assembly.GetExecutingAssembly().Location;
            string installDir = Path.GetDirectoryName(self);
            string exePath = Path.Combine(installDir, Installation.AppName);
            bool silent = args.Length == 1 && string.Equals(args[0], "--silent", StringComparison.OrdinalIgnoreCase);
            if (args.Length == 1 && args[0] == Maintenance.HelperArgument)
            {
                return Maintenance.RunHelper(exePath, AutoStart.RemoveMatchingTask);
            }

            try
            {
                if (args.Length == 3 && args[0] == "--cleanup")
                {
                    return Cleanup(self, args[1], args[2]) ? 0 : 1;
                }
                if (args.Length != 0 && !silent) return 1;
                Application.EnableVisualStyles();
                Installation.CheckDirectory(installDir, false);
                if (!Installation.SamePath(self, Path.Combine(installDir, Installation.UninstallerName))) return 1;

                if (!silent && MessageBox.Show(
                    "确定要卸载「崩铁时停」吗？\r\n\r\n将删除程序文件、快捷方式和对应的开机启动项。\r\n保留 mapping.ini、其他个人文件和 ViGEmBus 驱动。",
                    "卸载 崩铁时停", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                {
                    return 0;
                }

                // Leave the installation and its registry entry intact on a failed preflight.
                if (!Maintenance.Prepare(null, exePath, silent, AutoStart.RemoveMatchingTask)) return 1;
                AutoStart.DeleteLegacyRunValue(exePath);
                Installation.CheckDirectory(installDir, false);
                Maintenance.CheckStopped(exePath);
                DeleteShortcut(Environment.SpecialFolder.DesktopDirectory, exePath);
                DeleteShortcut(Environment.SpecialFolder.Programs, exePath);

                Installation.RemovePayload(installDir);

                // A running executable cannot delete itself. The copy can only remove the
                // matching Uninstall.exe after the parent exits, never a directory tree.
                string temp = Path.Combine(Path.GetTempPath(), TempPrefix + Guid.NewGuid().ToString("N") + ".exe");
                File.Copy(self, temp, false);
                string mode = silent ? "silent" : "interactive";
                ProcessStartInfo info = new ProcessStartInfo(temp, "--cleanup " + Process.GetCurrentProcess().Id + " " + mode);
                info.UseShellExecute = false;
                info.CreateNoWindow = true;
                info.WorkingDirectory = Path.GetTempPath();
                info.EnvironmentVariables["StarRailTimeStopCleanupPath"] = installDir;
                using (Process worker = Process.Start(info))
                {
                    if (worker == null) throw new InvalidOperationException("无法启动卸载清理程序。");
                }
                return 0;
            }
            catch (Exception ex)
            {
                if (!silent && !(args.Length == 3 && args[0] == "--cleanup" && args[2] == "silent"))
                {
                    MessageBox.Show("卸载未完成，请解决以下问题后重试。\r\n" + ex.Message,
                        "卸载 崩铁时停", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return 1;
            }
        }

        private static bool Cleanup(string self, string pidText, string mode)
        {
            int pid;
            Guid id;
            string name = Path.GetFileNameWithoutExtension(self);
            if (!int.TryParse(pidText, out pid) || pid <= 0 || (mode != "silent" && mode != "interactive") ||
                !Installation.SamePath(Path.GetDirectoryName(self), Path.GetTempPath()) ||
                !name.StartsWith(TempPrefix, StringComparison.Ordinal) ||
                !Guid.TryParseExact(name.Substring(TempPrefix.Length), "N", out id))
            {
                return false;
            }

            try
            {
                try
                {
                    using (Process parent = Process.GetProcessById(pid))
                    {
                        if (!parent.WaitForExit(8000)) throw new TimeoutException("卸载程序尚未退出。");
                    }
                }
                catch (ArgumentException) { } // The parent already exited.

                string directory = Environment.GetEnvironmentVariable("StarRailTimeStopCleanupPath");
                Installation.CheckDirectory(directory, false);
                string uninstaller = Path.Combine(directory, Installation.UninstallerName);
                if (File.Exists(Path.Combine(directory, Installation.AppName)) ||
                    !SameFile(self, uninstaller))
                {
                    throw new InvalidOperationException("安装内容已变化，已停止清理。");
                }
                for (int i = 0; ; i++)
                {
                    try
                    {
                        File.Delete(uninstaller);
                        break;
                    }
                    catch (IOException)
                    {
                        if (i >= 19) throw;
                        Thread.Sleep(100);
                    }
                }
                if (Installation.IsRegistered(directory))
                {
                    Registry.CurrentUser.DeleteSubKeyTree(Installation.RegistryPath, false);
                }
                Installation.DeleteIfEmpty(directory);
                return true;
            }
            finally
            {
                RemoveTemporaryCopy(self, id);
            }
        }

        private static bool SameFile(string copy, string original)
        {
            if (new FileInfo(copy).Length != new FileInfo(original).Length) return false;
            byte[] first = File.ReadAllBytes(copy);
            byte[] second = File.ReadAllBytes(original);
            if (first.Length != second.Length) return false;
            for (int i = 0; i < first.Length; i++)
            {
                if (first[i] != second[i]) return false;
            }
            return true;
        }

        private static void RemoveTemporaryCopy(string self, Guid id)
        {
            try
            {
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = Path.Combine(Environment.SystemDirectory, "cmd.exe");
                info.Arguments = "/d /c ping -n 2 127.0.0.1 >nul & del /f /q " + TempPrefix + id.ToString("N") + ".exe";
                info.CreateNoWindow = true;
                info.UseShellExecute = false;
                info.WorkingDirectory = Path.GetTempPath();
                info.WindowStyle = ProcessWindowStyle.Hidden;
                using (Process cleanup = Process.Start(info)) { }
            }
            catch (System.ComponentModel.Win32Exception)
            {
                MoveFileEx(self, null, 4);
            }
        }

        private static void DeleteShortcut(Environment.SpecialFolder folder, string exe)
        {
            string directory = Environment.GetFolderPath(folder);
            if (string.IsNullOrEmpty(directory)) return;
            string path = Path.Combine(directory, "崩铁时停.lnk");
            if (!File.Exists(path)) return;

            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
            dynamic link = null;
            try
            {
                link = shell.CreateShortcut(path);
                if (Installation.SamePath((string)link.TargetPath, exe)) File.Delete(path);
            }
            finally
            {
                if (link != null) Marshal.FinalReleaseComObject((object)link);
                Marshal.FinalReleaseComObject((object)shell);
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool MoveFileEx(string existingFileName, string newFileName, int flags);
    }
}
