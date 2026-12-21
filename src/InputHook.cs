using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace StarRailTimeStop
{
    internal sealed class InputHook : IDisposable
    {
        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        private const int WH_KEYBOARD_LL = 13;
        private const int WH_MOUSE_LL = 14;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_RBUTTONDOWN = 0x0204;
        private const int WM_RBUTTONUP = 0x0205;
        private const int WM_MBUTTONDOWN = 0x0207;
        private const int WM_MBUTTONUP = 0x0208;
        private const int WM_XBUTTONDOWN = 0x020B;
        private const int WM_XBUTTONUP = 0x020C;

        private readonly Func<int, bool, bool> handler;
        private readonly LowLevelKeyboardProc keyboardProc;
        private readonly LowLevelMouseProc mouseProc;
        private IntPtr keyboardHook;
        private IntPtr mouseHook;

        public InputHook(Func<int, bool, bool> handler)
        {
            this.handler = handler;
            keyboardProc = KeyboardHookProc;
            mouseProc = MouseHookProc;

            IntPtr module = GetModuleHandle(null);
            IntPtr keyboardPtr = Marshal.GetFunctionPointerForDelegate(keyboardProc);
            keyboardHook = SetWindowsHookEx(WH_KEYBOARD_LL, keyboardPtr, module, 0);
            if (keyboardHook == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "安装键盘钩子失败。");
            }

            IntPtr mousePtr = Marshal.GetFunctionPointerForDelegate(mouseProc);
            mouseHook = SetWindowsHookEx(WH_MOUSE_LL, mousePtr, module, 0);
            if (mouseHook == IntPtr.Zero)
            {
                int error = Marshal.GetLastWin32Error();
                UnhookWindowsHookEx(keyboardHook);
                keyboardHook = IntPtr.Zero;
                throw new Win32Exception(error, "安装鼠标钩子失败。");
            }
        }

        private IntPtr KeyboardHookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int message = wParam.ToInt32();
                bool isDown = message == WM_KEYDOWN || message == WM_SYSKEYDOWN;
                bool isUp = message == WM_KEYUP || message == WM_SYSKEYUP;
                if (isDown || isUp)
                {
                    KBDLLHOOKSTRUCT info = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                    int code = (int)info.vkCode;
                    if (handler(code, isDown))
                    {
                        return (IntPtr)1;
                    }
                }
            }
            return CallNextHookEx(keyboardHook, nCode, wParam, lParam);
        }

        private IntPtr MouseHookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int message = wParam.ToInt32();
                int code = 0;
                bool isDown = false;
                bool isButton = true;

                switch (message)
                {
                    case WM_LBUTTONDOWN:
                        code = KeyCatalog.MouseLeft;
                        isDown = true;
                        break;
                    case WM_LBUTTONUP:
                        code = KeyCatalog.MouseLeft;
                        break;
                    case WM_RBUTTONDOWN:
                        code = KeyCatalog.MouseRight;
                        isDown = true;
                        break;
                    case WM_RBUTTONUP:
                        code = KeyCatalog.MouseRight;
                        break;
                    case WM_MBUTTONDOWN:
                        code = KeyCatalog.MouseMiddle;
                        isDown = true;
                        break;
                    case WM_MBUTTONUP:
                        code = KeyCatalog.MouseMiddle;
                        break;
                    case WM_XBUTTONDOWN:
                    case WM_XBUTTONUP:
                        {
                            MSLLHOOKSTRUCT info = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));
                            int button = (int)((info.mouseData >> 16) & 0xFFFF);
                            if (button == 1)
                            {
                                code = KeyCatalog.MouseX1;
                            }
                            else if (button == 2)
                            {
                                code = KeyCatalog.MouseX2;
                            }
                            isDown = message == WM_XBUTTONDOWN;
                        }
                        break;
                    default:
                        isButton = false;
                        break;
                }

                if (isButton && code != 0 && handler(code, isDown))
                {
                    return (IntPtr)1;
                }
            }
            return CallNextHookEx(mouseHook, nCode, wParam, lParam);
        }

        public void Dispose()
        {
            if (mouseHook != IntPtr.Zero)
            {
                UnhookWindowsHookEx(mouseHook);
                mouseHook = IntPtr.Zero;
            }
            if (keyboardHook != IntPtr.Zero)
            {
                UnhookWindowsHookEx(keyboardHook);
                keyboardHook = IntPtr.Zero;
            }
        }

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode, EntryPoint = "SetWindowsHookExW")]
        private static extern IntPtr SetWindowsHookEx(int idHook, IntPtr lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll")]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetModuleHandleW")]
        private static extern IntPtr GetModuleHandle(string lpModuleName);
    }
}
