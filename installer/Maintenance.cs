using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace StarRailTimeStop
{
    internal static class Maintenance
    {
        internal const string HelperArgument = "--prepare-maintenance";

        // Only closing the app and removing its task may need elevation. Files, shortcuts
        // and HKCU always stay with the user who started setup or uninstall.
        internal static bool Prepare(IWin32Window owner, string exe, bool silent, Action<string> removeTask)
        {
            bool askToClose = false;
            if (!silent)
            {
                try { askToClose = FindInstance(exe) != 0; }
                catch (UnauthorizedAccessException) { askToClose = true; }
            }
            if (askToClose)
            {
                string operation = removeTask == null ? "安装" : "卸载";
                if (MessageBox.Show(owner, "检测到「崩铁时停」正在运行。是否关闭它并继续" + operation + "？",
                    operation + " 崩铁时停", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    return false;
                }
            }

            try
            {
                PrepareCore(exe, removeTask);
            }
            catch (UnauthorizedAccessException)
            {
                if (silent || Elevation.IsElevated()) throw;
                ProcessStartInfo info = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location);
                info.Arguments = removeTask == null ? HelperArgument + " \"" + exe + "\"" : HelperArgument;
                info.UseShellExecute = true;
                info.Verb = "runas";
                try
                {
                    using (Process helper = Process.Start(info))
                    {
                        if (helper == null) throw new InvalidOperationException("无法启动管理员权限助手。");
                        helper.WaitForExit();
                        if (helper.ExitCode != 0) return false;
                    }
                }
                catch (Win32Exception ex)
                {
                    if (ex.NativeErrorCode != 1223) throw;
                    throw new InvalidOperationException("已取消管理员授权。为避免文件残留，本次操作已停止。");
                }
            }
            CheckStopped(exe);
            return true;
        }

        internal static int RunHelper(string exe, Action<string> removeTask)
        {
            try
            {
                if (!Elevation.IsElevated() || !Path.IsPathRooted(exe) ||
                    !string.Equals(Path.GetFileName(exe), Installation.AppName, StringComparison.OrdinalIgnoreCase))
                {
                    return 1;
                }
                PrepareCore(exe, removeTask);
                return 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("未能关闭主程序或清理开机自启动任务，已停止操作。\r\n" + ex.Message,
                    "崩铁时停", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        private static void PrepareCore(string exe, Action<string> removeTask)
        {
            int pid = FindInstance(exe);
            if (pid != 0)
            {
                // FindWindow also sees the hidden main window. Do not act on a title alone.
                IntPtr window = FindWindowW(null, "崩铁时停");
                int owner;
                if (window != IntPtr.Zero && GetWindowThreadProcessId(window, out owner) != 0 && owner == pid)
                {
                    const int WM_CLOSE = 0x0010;
                    if (!PostMessageW(window, WM_CLOSE, IntPtr.Zero, IntPtr.Zero))
                    {
                        ThrowWin32Error(Marshal.GetLastWin32Error());
                    }
                    Stopwatch timeout = Stopwatch.StartNew();
                    while (timeout.ElapsedMilliseconds < 5000 && FindInstance(exe) != 0)
                    {
                        Thread.Sleep(100);
                    }
                }
                CheckStopped(exe);
            }
            if (removeTask != null) removeTask(exe);
        }

        internal static void CheckStopped(string exe)
        {
            if (FindInstance(exe) != 0)
            {
                throw new InvalidOperationException("崩铁时停尚未退出。请关闭主窗口或从托盘退出后重试。");
            }
        }

        private static int FindInstance(string exe)
        {
            Process[] processes = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Installation.AppName));
            try
            {
                foreach (Process process in processes)
                {
                    const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
                    IntPtr handle = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, process.Id);
                    if (handle == IntPtr.Zero)
                    {
                        int error = Marshal.GetLastWin32Error();
                        if (error == 87) continue; // exited between enumeration and OpenProcess
                        ThrowWin32Error(error);
                    }
                    try
                    {
                        StringBuilder path = new StringBuilder(32768);
                        int size = path.Capacity;
                        if (!QueryFullProcessImageName(handle, 0, path, ref size))
                        {
                            ThrowWin32Error(Marshal.GetLastWin32Error());
                        }
                        if (Installation.SamePath(path.ToString(), exe)) return process.Id;
                    }
                    finally
                    {
                        CloseHandle(handle);
                    }
                }
                return 0;
            }
            finally
            {
                foreach (Process process in processes) process.Dispose();
            }
        }

        private static void ThrowWin32Error(int error)
        {
            if (error == 5) throw new UnauthorizedAccessException("没有权限关闭正在运行的崩铁时停。");
            throw new Win32Exception(error);
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowW(string className, string title);
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out int pid);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool PostMessageW(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint access, bool inheritHandle, int pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool QueryFullProcessImageName(IntPtr process, int flags, StringBuilder path, ref int size);
        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr handle);
    }
}
