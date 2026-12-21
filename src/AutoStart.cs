using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Principal;
using System.Text;
using System.Xml;
using Microsoft.Win32;

namespace StarRailTimeStop
{
    internal static class AutoStart
    {
        public const string HiddenArgument = "--hidden";
        private const string TaskName = "StarRailTimeStop";
        private const string LegacyRunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string LegacyValueName = "StarRailTimeStop";

        public static bool IsEnabled(string executablePath)
        {
            return InspectTask(executablePath, false);
        }

        private static bool MatchesTask(string xml, string executablePath)
        {
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            document.LoadXml(xml);
            XmlNodeList actions = document.SelectNodes("/*[local-name()='Task']/*[local-name()='Actions']/*");
            if (actions.Count != 1 || actions[0].LocalName != "Exec")
            {
                return false;
            }
            XmlNode commandNode = actions[0].SelectSingleNode("*[local-name()='Command']");
            XmlNode argumentsNode = actions[0].SelectSingleNode("*[local-name()='Arguments']");
            if (commandNode == null)
            {
                return false;
            }

            string command = commandNode.InnerText.Trim().Trim('"');
            string arguments = argumentsNode == null ? string.Empty : argumentsNode.InnerText.Trim();
            if (!string.Equals(arguments, HiddenArgument, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return string.Equals(
                Path.GetFullPath(command),
                Path.GetFullPath(executablePath),
                StringComparison.OrdinalIgnoreCase);
        }

        public static void Enable(string executablePath)
        {
            if (!Elevation.IsElevated())
            {
                throw new InvalidOperationException("需要管理员权限才能创建开机自启动任务。");
            }

            string tempPath = Path.Combine(
                Path.GetTempPath(),
                "StarRailTimeStop_task_" + Process.GetCurrentProcess().Id + ".xml");
            try
            {
                File.WriteAllText(tempPath, BuildTaskXml(executablePath), Encoding.Unicode);
                string stdout;
                string stderr;
                int exitCode = RunSchtasks(
                    "/Create /TN \"" + TaskName + "\" /XML \"" + tempPath + "\" /F",
                    out stdout,
                    out stderr);
                if (exitCode != 0)
                {
                    string detail = string.IsNullOrEmpty(stderr) ? stdout : stderr;
                    throw new InvalidOperationException("创建计划任务失败：" + detail.Trim());
                }
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }

            DeleteLegacyRunValue(executablePath);
        }

        public static void Disable(string executablePath)
        {
            RemoveMatchingTask(executablePath);
            DeleteLegacyRunValue(executablePath);
        }

        public static void RemoveMatchingTask(string executablePath)
        {
            InspectTask(executablePath, true);
        }

        public static bool MigrateLegacy(string executablePath)
        {
            string legacy = GetLegacyRunValue();
            if (!string.Equals(legacy, BuildLegacyCommand(executablePath), StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!IsEnabled(executablePath))
            {
                Enable(executablePath);
            }
            else
            {
                DeleteLegacyRunValue(executablePath);
            }
            return true;
        }

        // The CLI cannot reliably distinguish "missing" from "access denied" across locales.
        private static bool InspectTask(string executablePath, bool remove)
        {
            dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
            dynamic folder = null;
            try
            {
                service.Connect();
                folder = service.GetFolder("\\");
                if (!TaskMatches((object)folder, executablePath))
                {
                    return false;
                }
                if (remove)
                {
                    folder.DeleteTask(TaskName, 0);
                    if (TaskMatches((object)folder, executablePath))
                    {
                        throw new InvalidOperationException("删除后仍检测到此程序的开机自启动任务。");
                    }
                }
                return true;
            }
            catch (COMException ex)
            {
                if (ex.ErrorCode == unchecked((int)0x80070005))
                {
                    throw new UnauthorizedAccessException("没有权限管理开机自启动任务。", ex);
                }
                throw;
            }
            finally
            {
                if (folder != null) Marshal.FinalReleaseComObject((object)folder);
                Marshal.FinalReleaseComObject((object)service);
            }
        }

        private static bool TaskMatches(dynamic folder, string executablePath)
        {
            dynamic task;
            try
            {
                task = folder.GetTask(TaskName);
            }
            catch (Exception ex)
            {
                // HRESULT_FROM_WIN32(ERROR_FILE_NOT_FOUND) is the only expected absence.
                if (ex.HResult == unchecked((int)0x80070002)) return false;
                throw;
            }
            try
            {
                return MatchesTask((string)task.Xml, executablePath);
            }
            finally
            {
                Marshal.FinalReleaseComObject((object)task);
            }
        }

        private static string BuildTaskXml(string executablePath)
        {
            WindowsIdentity identity = WindowsIdentity.GetCurrent();
            if (identity.User == null)
            {
                throw new InvalidOperationException("无法读取当前用户的安全标识符。");
            }
            string userSid = identity.User.Value;
            string escapedCommand = SecurityElement.Escape("\"" + executablePath + "\"");
            string escapedSid = SecurityElement.Escape(userSid);

            return "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" +
                "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\r\n" +
                "  <RegistrationInfo>\r\n" +
                "    <Description>崩铁时停 - 登录后在后台隐藏运行</Description>\r\n" +
                "    <URI>\\" + TaskName + "</URI>\r\n" +
                "  </RegistrationInfo>\r\n" +
                "  <Principals>\r\n" +
                "    <Principal id=\"Author\">\r\n" +
                "      <UserId>" + escapedSid + "</UserId>\r\n" +
                "      <LogonType>InteractiveToken</LogonType>\r\n" +
                "      <RunLevel>HighestAvailable</RunLevel>\r\n" +
                "    </Principal>\r\n" +
                "  </Principals>\r\n" +
                "  <Settings>\r\n" +
                "    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>\r\n" +
                "    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>\r\n" +
                "    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>\r\n" +
                "    <AllowHardTerminate>true</AllowHardTerminate>\r\n" +
                "    <StartWhenAvailable>false</StartWhenAvailable>\r\n" +
                "    <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>\r\n" +
                "    <IdleSettings>\r\n" +
                "      <StopOnIdleEnd>false</StopOnIdleEnd>\r\n" +
                "      <RestartOnIdle>false</RestartOnIdle>\r\n" +
                "    </IdleSettings>\r\n" +
                "    <AllowStartOnDemand>true</AllowStartOnDemand>\r\n" +
                "    <Enabled>true</Enabled>\r\n" +
                "    <Hidden>false</Hidden>\r\n" +
                "    <RunOnlyIfIdle>false</RunOnlyIfIdle>\r\n" +
                "    <WakeToRun>false</WakeToRun>\r\n" +
                "    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>\r\n" +
                "    <Priority>7</Priority>\r\n" +
                "  </Settings>\r\n" +
                "  <Triggers>\r\n" +
                "    <LogonTrigger>\r\n" +
                "      <Enabled>true</Enabled>\r\n" +
                "      <UserId>" + escapedSid + "</UserId>\r\n" +
                "    </LogonTrigger>\r\n" +
                "  </Triggers>\r\n" +
                "  <Actions Context=\"Author\">\r\n" +
                "    <Exec>\r\n" +
                "      <Command>" + escapedCommand + "</Command>\r\n" +
                "      <Arguments>" + HiddenArgument + "</Arguments>\r\n" +
                "    </Exec>\r\n" +
                "  </Actions>\r\n" +
                "</Task>\r\n";
        }

        private static int RunSchtasks(string arguments, out string stdout, out string stderr)
        {
            ProcessStartInfo info = new ProcessStartInfo();
            info.FileName = Path.Combine(Environment.SystemDirectory, "schtasks.exe");
            info.Arguments = arguments;
            info.UseShellExecute = false;
            info.CreateNoWindow = true;
            info.RedirectStandardOutput = true;
            info.RedirectStandardError = true;
            info.StandardOutputEncoding = Encoding.Default;
            info.StandardErrorEncoding = Encoding.Default;

            using (Process process = Process.Start(info))
            {
                if (process == null)
                {
                    throw new InvalidOperationException("无法启动计划任务工具。");
                }
                stdout = process.StandardOutput.ReadToEnd();
                stderr = process.StandardError.ReadToEnd();
                process.WaitForExit();
                return process.ExitCode;
            }
        }

        private static string GetLegacyRunValue()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(LegacyRunKeyPath, false))
            {
                if (key == null)
                {
                    return null;
                }
                return key.GetValue(LegacyValueName) as string;
            }
        }

        public static void DeleteLegacyRunValue(string executablePath)
        {
            if (!string.Equals(GetLegacyRunValue(), BuildLegacyCommand(executablePath), StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(LegacyRunKeyPath, true))
            {
                if (key != null)
                {
                    key.DeleteValue(LegacyValueName, false);
                }
            }
        }

        private static string BuildLegacyCommand(string executablePath)
        {
            return "\"" + executablePath + "\" " + HiddenArgument;
        }
    }
}
