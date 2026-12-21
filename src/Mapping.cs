using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace StarRailTimeStop
{
    internal static class KeyCatalog
    {
        public const int MouseLeft = 0x101;
        public const int MouseRight = 0x102;
        public const int MouseMiddle = 0x103;
        public const int MouseX1 = 0x104;
        public const int MouseX2 = 0x105;
        public const int Esc = 0x1B;

        private static readonly Dictionary<int, string> DisplayNames = new Dictionary<int, string>();
        private static readonly Dictionary<int, string> Tokens = new Dictionary<int, string>();
        private static readonly Dictionary<string, int> FromTokens = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        static KeyCatalog()
        {
            Add(0x08, "退格", "Backspace");
            Add(0x09, "Tab", "Tab");
            Add(0x0D, "回车", "Enter");
            Add(0x10, "Shift", "Shift");
            Add(0x11, "Ctrl", "Ctrl");
            Add(0x12, "Alt", "Alt");
            Add(0x13, "Pause", "Pause");
            Add(0x14, "CapsLock", "CapsLock");
            Add(0x1B, "Esc", "Esc");
            Add(0x20, "空格", "Space");
            Add(0x21, "PageUp", "PageUp");
            Add(0x22, "PageDown", "PageDown");
            Add(0x23, "End", "End");
            Add(0x24, "Home", "Home");
            Add(0x25, "←", "Left");
            Add(0x26, "↑", "Up");
            Add(0x27, "→", "Right");
            Add(0x28, "↓", "Down");
            Add(0x2C, "PrintScreen", "PrintScreen");
            Add(0x2D, "Insert", "Insert");
            Add(0x2E, "Delete", "Delete");

            for (int code = 0x30; code <= 0x39; code++)
            {
                string name = ((char)code).ToString();
                Add(code, name, name);
            }

            for (int code = 0x41; code <= 0x5A; code++)
            {
                string name = ((char)code).ToString();
                Add(code, name, name);
            }

            Add(0x5B, "左Win", "LWin");
            Add(0x5C, "右Win", "RWin");

            for (int code = 0x60; code <= 0x69; code++)
            {
                string digit = (code - 0x60).ToString(CultureInfo.InvariantCulture);
                Add(code, "小键盘" + digit, "Num" + digit);
            }

            Add(0x6A, "小键盘*", "NumMultiply");
            Add(0x6B, "小键盘+", "NumAdd");
            Add(0x6D, "小键盘-", "NumSubtract");
            Add(0x6E, "小键盘.", "NumDecimal");
            Add(0x6F, "小键盘/", "NumDivide");

            for (int code = 0x70; code <= 0x87; code++)
            {
                string name = "F" + (code - 0x70 + 1).ToString(CultureInfo.InvariantCulture);
                Add(code, name, name);
            }

            Add(0x90, "NumLock", "NumLock");
            Add(0x91, "ScrollLock", "ScrollLock");
            Add(0xA0, "左Shift", "LShift");
            Add(0xA1, "右Shift", "RShift");
            Add(0xA2, "左Ctrl", "LCtrl");
            Add(0xA3, "右Ctrl", "RCtrl");
            Add(0xA4, "左Alt", "LAlt");
            Add(0xA5, "右Alt", "RAlt");
            Add(0xBA, "分号 ;", "Semicolon");
            Add(0xBB, "等号 =", "Equals");
            Add(0xBC, "逗号 ,", "Comma");
            Add(0xBD, "减号 -", "Minus");
            Add(0xBE, "句号 .", "Period");
            Add(0xBF, "斜杠 /", "Slash");
            Add(0xC0, "反引号 `", "Backquote");
            Add(0xDB, "左括号 [", "LBracket");
            Add(0xDC, "反斜杠 \\", "Backslash");
            Add(0xDD, "右括号 ]", "RBracket");
            Add(0xDE, "引号 '", "Quote");

            Add(MouseLeft, "鼠标左键", "Mouse-L");
            Add(MouseRight, "鼠标右键", "Mouse-R");
            Add(MouseMiddle, "鼠标中键", "Mouse-M");
            Add(MouseX1, "鼠标侧键 1（X1）", "Mouse-X1");
            Add(MouseX2, "鼠标侧键 2（X2）", "Mouse-X2");
        }

        private static void Add(int code, string displayName, string token)
        {
            DisplayNames[code] = displayName;
            Tokens[code] = token;
            FromTokens[token] = code;
        }

        public static string DisplayName(int code)
        {
            string name;
            if (DisplayNames.TryGetValue(code, out name))
            {
                return name;
            }
            if (code > 0 && code < 0x100)
            {
                return "按键 0x" + code.ToString("X2");
            }
            return "未知按键";
        }

        public static string Token(int code)
        {
            string token;
            if (Tokens.TryGetValue(code, out token))
            {
                return token;
            }
            if (code > 0 && code < 0x100)
            {
                return "VK_" + code.ToString("X2");
            }
            return "UNKNOWN_" + code.ToString(CultureInfo.InvariantCulture);
        }

        public static bool TryParse(string token, out int code)
        {
            if (FromTokens.TryGetValue(token, out code))
            {
                return true;
            }
            if (token.StartsWith("VK_", StringComparison.OrdinalIgnoreCase))
            {
                int vk;
                if (int.TryParse(token.Substring(3), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out vk) && vk > 0 && vk < 0x100)
                {
                    code = vk;
                    return true;
                }
            }
            code = 0;
            return false;
        }
    }

    internal sealed class MappingConfig
    {
        public const int RowCount = 5;

        public readonly int[] Keys = new int[RowCount];

        public MappingConfig()
        {
            ResetDefaults();
        }

        public void ResetDefaults()
        {
            Keys[0] = KeyCatalog.MouseX2;
            Keys[1] = 0x31;
            Keys[2] = 0x32;
            Keys[3] = 0x33;
            Keys[4] = 0x34;
        }

        public bool TrySetKey(int row, int code)
        {
            for (int i = 0; i < RowCount; i++)
            {
                if (i != row && Keys[i] == code)
                {
                    return false;
                }
            }
            Keys[row] = code;
            return true;
        }

        public static MappingConfig Load(string path)
        {
            MappingConfig config = new MappingConfig();
            if (!File.Exists(path))
            {
                return config;
            }

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            int[] parsed = new int[RowCount];
            bool[] seen = new bool[RowCount];

            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                int equals = line.IndexOf('=');
                if (equals <= 0)
                {
                    return new MappingConfig();
                }

                string name = line.Substring(0, equals).Trim();
                string value = line.Substring(equals + 1).Trim();
                int row = RowIndex(name);
                if (row < 0)
                {
                    return new MappingConfig();
                }

                int code;
                if (!KeyCatalog.TryParse(value, out code) || seen[row])
                {
                    return new MappingConfig();
                }

                parsed[row] = code;
                seen[row] = true;
            }

            for (int i = 0; i < RowCount; i++)
            {
                if (!seen[i])
                {
                    return new MappingConfig();
                }
            }

            for (int i = 0; i < RowCount; i++)
            {
                for (int j = i + 1; j < RowCount; j++)
                {
                    if (parsed[i] == parsed[j])
                    {
                        return new MappingConfig();
                    }
                }
            }

            Array.Copy(parsed, config.Keys, RowCount);
            return config;
        }

        public void Save(string path)
        {
            string[] lines = new string[RowCount];
            lines[0] = "Trigger=" + KeyCatalog.Token(Keys[0]);
            lines[1] = "Role1=" + KeyCatalog.Token(Keys[1]);
            lines[2] = "Role2=" + KeyCatalog.Token(Keys[2]);
            lines[3] = "Role3=" + KeyCatalog.Token(Keys[3]);
            lines[4] = "Role4=" + KeyCatalog.Token(Keys[4]);
            File.WriteAllLines(path, lines, new UTF8Encoding(false));
        }

        private static int RowIndex(string name)
        {
            if (string.Equals(name, "Trigger", StringComparison.OrdinalIgnoreCase)) return 0;
            if (string.Equals(name, "Role1", StringComparison.OrdinalIgnoreCase)) return 1;
            if (string.Equals(name, "Role2", StringComparison.OrdinalIgnoreCase)) return 2;
            if (string.Equals(name, "Role3", StringComparison.OrdinalIgnoreCase)) return 3;
            if (string.Equals(name, "Role4", StringComparison.OrdinalIgnoreCase)) return 4;
            return -1;
        }
    }

    internal sealed class MappingEngine
    {
        private const ushort ButtonA = 0x1000;
        private const ushort ButtonB = 0x2000;
        private const ushort ButtonX = 0x4000;
        private const ushort ButtonY = 0x8000;

        private VirtualPad pad;
        private readonly int[] keys = new int[MappingConfig.RowCount];
        private readonly bool[] roleOwned = new bool[4];
        private readonly HashSet<int> downKeys = new HashSet<int>();
        private bool triggerOwned;
        private bool triggerActive;
        private bool foreground;
        private ushort padButtons;
        private byte padLeftTrigger;

        public MappingEngine(VirtualPad pad)
        {
            this.pad = pad;
        }

        public void SetPad(VirtualPad newPad)
        {
            // Keep physical key history so an auto-repeat cannot replay a held trigger.
            pad = newPad;
            triggerOwned = false;
            triggerActive = false;
            Array.Clear(roleOwned, 0, roleOwned.Length);
            padButtons = 0;
            padLeftTrigger = 0;
        }

        public void SetKeys(int[] newKeys)
        {
            Array.Copy(newKeys, keys, keys.Length);
            triggerOwned = false;
            triggerActive = false;
            Array.Clear(roleOwned, 0, roleOwned.Length);
            downKeys.Clear();
            UpdatePad();
        }

        public void SetForeground(bool isForeground)
        {
            if (foreground == isForeground)
            {
                return;
            }

            foreground = isForeground;
            if (!foreground)
            {
                triggerActive = false;
                Array.Clear(roleOwned, 0, roleOwned.Length);
                UpdatePad();
            }
        }

        public bool ProcessInput(int code, bool down)
        {
            bool repeat = false;
            if (down)
            {
                if (!downKeys.Add(code))
                {
                    repeat = true;
                }
            }
            else
            {
                downKeys.Remove(code);
            }

            if (pad == null) return false;

            if (!down)
            {
                if (triggerOwned && code == keys[0])
                {
                    triggerOwned = false;
                    triggerActive = false;
                    Array.Clear(roleOwned, 0, roleOwned.Length);
                    UpdatePad();
                    return true;
                }

                if (triggerActive)
                {
                    for (int i = 0; i < roleOwned.Length; i++)
                    {
                        if (roleOwned[i] && code == keys[i + 1])
                        {
                            roleOwned[i] = false;
                            UpdatePad();
                            return true;
                        }
                    }
                }

                return false;
            }

            if (triggerOwned && code == keys[0])
            {
                return true;
            }

            if (!foreground)
            {
                return false;
            }

            if (code == keys[0])
            {
                if (repeat)
                {
                    return false;
                }
                triggerOwned = true;
                triggerActive = true;
                UpdatePad();
                return true;
            }

            if (triggerActive)
            {
                for (int i = 0; i < roleOwned.Length; i++)
                {
                    if (code == keys[i + 1])
                    {
                        if (roleOwned[i])
                        {
                            return true;
                        }
                        if (repeat)
                        {
                            return false;
                        }
                        roleOwned[i] = true;
                        UpdatePad();
                        return true;
                    }
                }
            }

            return false;
        }

        private void UpdatePad()
        {
            if (pad == null) return;
            ushort buttons = 0;
            if (triggerActive)
            {
                if (roleOwned[0]) buttons |= ButtonX;
                if (roleOwned[1]) buttons |= ButtonY;
                if (roleOwned[2]) buttons |= ButtonA;
                if (roleOwned[3]) buttons |= ButtonB;
            }

            byte leftTrigger = (byte)(triggerActive ? 255 : 0);
            if (buttons == padButtons && leftTrigger == padLeftTrigger)
            {
                return;
            }

            pad.SetState(buttons, leftTrigger);
            padButtons = buttons;
            padLeftTrigger = leftTrigger;
        }
    }
}
