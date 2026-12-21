using System;
using System.IO;
using Microsoft.Win32;

namespace StarRailTimeStop
{
    internal static class Installation
    {
        internal const string RegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\StarRailTimeStop";
        internal const string AppName = "StarRailTimeStop.exe";
        internal const string UninstallerName = "Uninstall.exe";

        // Keep the installer and uninstaller on the same explicit list. mapping.ini belongs to the user.
        internal static readonly string[,] Files = {
            { "payload.app", AppName },
            { "payload.vigemclient", "ViGEmClient.dll" },
            { "payload.uninstall", UninstallerName },
            { "payload.license", @"licenses\LICENSE" },
            { "payload.notices", @"licenses\THIRD-PARTY-NOTICES.md" },
            { "payload.iconsource", @"licenses\icon-source.txt" }
        };

        internal static bool SamePath(string first, string second)
        {
            return !string.IsNullOrEmpty(first) && !string.IsNullOrEmpty(second)
                && string.Equals(Path.GetFullPath(first).TrimEnd('\\'), Path.GetFullPath(second).TrimEnd('\\'),
                    StringComparison.OrdinalIgnoreCase);
        }

        internal static bool IsRegistered(string directory)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RegistryPath))
            {
                if (key == null || !SamePath(key.GetValue("InstallLocation") as string, directory))
                {
                    return false;
                }
                string command = key.GetValue("UninstallString") as string;
                return string.Equals(command, "\"" + Path.Combine(directory, UninstallerName) + "\"",
                    StringComparison.OrdinalIgnoreCase);
            }
        }

        internal static void CheckDirectory(string directory, bool installing)
        {
            if (string.IsNullOrWhiteSpace(directory) || !Path.IsPathRooted(directory) ||
                SamePath(directory, Path.GetPathRoot(directory)))
            {
                throw new InvalidOperationException("不能使用磁盘根目录。");
            }
            RejectLink(directory);
            RejectLink(Path.Combine(directory, "mapping.ini"));
            if (installing && Directory.Exists(directory))
            {
                string[] entries = Directory.GetFileSystemEntries(directory);
                bool onlySettings = entries.Length == 1 && File.Exists(Path.Combine(directory, "mapping.ini"));
                if (entries.Length != 0 && !onlySettings && !IsRegistered(directory))
                {
                    throw new InvalidOperationException("请使用空文件夹或当前用户已登记的崩铁时停安装目录。");
                }
            }
            if (!installing && !IsRegistered(directory))
            {
                throw new InvalidOperationException("当前目录与已登记的安装位置不符，已停止卸载。");
            }
            RejectLink(Path.Combine(directory, "licenses"));
            for (int i = 0; i < Files.GetLength(0); i++)
            {
                RejectLink(Path.Combine(directory, Files[i, 1]));
            }
        }

        internal static void RemovePayload(string directory)
        {
            CheckDirectory(directory, false);
            for (int i = 0; i < Files.GetLength(0); i++)
            {
                string name = Files[i, 1];
                if (name == UninstallerName) continue;
                string path = Path.Combine(directory, name);
                try
                {
                    File.Delete(path);
                }
                catch (DirectoryNotFoundException) { } // The licenses directory may already be gone.
            }
            DeleteIfEmpty(Path.Combine(directory, "licenses"));
        }

        private static void RejectLink(string path)
        {
            try
            {
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                {
                    throw new InvalidOperationException("为保护其他文件，无法处理链接或联接点：" + path);
                }
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }

        internal static void DeleteIfEmpty(string directory)
        {
            RejectLink(directory);
            if (Directory.Exists(directory) && Directory.GetFileSystemEntries(directory).Length == 0)
            {
                Directory.Delete(directory, false);
            }
        }
    }
}
