using System;
using System.Runtime.InteropServices;

namespace StarRailTimeStop
{
    internal static class ViGEmNative
    {
        private const string DllName = "ViGEmClient.dll";

        public const uint VIGEM_ERROR_NONE = 0x20000000;
        public const uint VIGEM_ERROR_BUS_NOT_FOUND = 0xE0000001;
        public const uint VIGEM_ERROR_INVALID_TARGET = 0xE0000003;
        public const uint VIGEM_ERROR_BUS_INVALID_HANDLE = 0xE0000013;

        [StructLayout(LayoutKind.Sequential)]
        public struct XUSB_REPORT
        {
            public ushort wButtons;
            public byte bLeftTrigger;
            public byte bRightTrigger;
            public short sThumbLX;
            public short sThumbLY;
            public short sThumbRX;
            public short sThumbRY;
        }

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr vigem_alloc();

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void vigem_free(IntPtr vigem);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern uint vigem_connect(IntPtr vigem);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void vigem_disconnect(IntPtr vigem);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr vigem_target_x360_alloc();

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void vigem_target_free(IntPtr target);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern uint vigem_target_add(IntPtr vigem, IntPtr target);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern uint vigem_target_remove(IntPtr vigem, IntPtr target);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern uint vigem_target_x360_update(IntPtr vigem, IntPtr target, XUSB_REPORT report);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
        public static extern uint vigem_target_x360_get_user_index(IntPtr vigem, IntPtr target, out uint index);
    }

    internal sealed class PadDisconnectedException : InvalidOperationException
    {
        internal PadDisconnectedException(uint error)
            : base("虚拟手柄连接异常（错误 0x" + error.ToString("X8") + "）。") { }
    }

    internal sealed class VirtualPad : IDisposable
    {
        private IntPtr client;
        private IntPtr target;
        private bool canQueryIndex = true;

        public VirtualPad()
        {
            client = ViGEmNative.vigem_alloc();
            if (client == IntPtr.Zero)
            {
                throw new InvalidOperationException("无法分配 ViGEm 客户端。");
            }

            uint error = ViGEmNative.vigem_connect(client);
            if (error != ViGEmNative.VIGEM_ERROR_NONE)
            {
                ViGEmNative.vigem_free(client);
                client = IntPtr.Zero;
                throw new InvalidOperationException("无法连接 ViGEmBus（错误 0x" + error.ToString("X8") + "）。请确认已安装 ViGEmBus 驱动。");
            }

            target = ViGEmNative.vigem_target_x360_alloc();
            if (target == IntPtr.Zero)
            {
                ViGEmNative.vigem_disconnect(client);
                ViGEmNative.vigem_free(client);
                client = IntPtr.Zero;
                throw new InvalidOperationException("无法分配虚拟 Xbox 360 手柄。");
            }

            error = ViGEmNative.vigem_target_add(client, target);
            if (error != ViGEmNative.VIGEM_ERROR_NONE)
            {
                ViGEmNative.vigem_target_free(target);
                target = IntPtr.Zero;
                ViGEmNative.vigem_disconnect(client);
                ViGEmNative.vigem_free(client);
                client = IntPtr.Zero;
                throw new InvalidOperationException("无法创建虚拟 Xbox 360 手柄（错误 0x" + error.ToString("X8") + "）。");
            }

            ViGEmNative.XUSB_REPORT report = new ViGEmNative.XUSB_REPORT();
            error = ViGEmNative.vigem_target_x360_update(client, target, report);
            if (error != ViGEmNative.VIGEM_ERROR_NONE)
            {
                Dispose();
                throw new InvalidOperationException("无法初始化虚拟手柄（错误 0x" + error.ToString("X8") + "）。");
            }
        }

        // Read-only probe. A missing XInput slot alone does not mean the pad disconnected.
        public void CheckConnection()
        {
            if (!canQueryIndex) return;
            try
            {
                uint index;
                uint error = ViGEmNative.vigem_target_x360_get_user_index(client, target, out index);
                if (error == ViGEmNative.VIGEM_ERROR_INVALID_TARGET ||
                    error == ViGEmNative.VIGEM_ERROR_BUS_INVALID_HANDLE ||
                    error == ViGEmNative.VIGEM_ERROR_BUS_NOT_FOUND)
                {
                    throw new PadDisconnectedException(error);
                }
            }
            catch (EntryPointNotFoundException)
            {
                canQueryIndex = false; // Older clients still report failures on SetState.
            }
        }

        public void SetState(ushort buttons, byte leftTrigger)
        {
            if (client == IntPtr.Zero || target == IntPtr.Zero)
            {
                throw new ObjectDisposedException("VirtualPad");
            }

            ViGEmNative.XUSB_REPORT report = new ViGEmNative.XUSB_REPORT();
            report.wButtons = buttons;
            report.bLeftTrigger = leftTrigger;

            uint error = ViGEmNative.vigem_target_x360_update(client, target, report);
            if (error != ViGEmNative.VIGEM_ERROR_NONE)
            {
                throw new PadDisconnectedException(error);
            }
        }

        public void Dispose()
        {
            if (target != IntPtr.Zero)
            {
                ViGEmNative.vigem_target_remove(client, target);
                ViGEmNative.vigem_target_free(target);
                target = IntPtr.Zero;
            }

            if (client != IntPtr.Zero)
            {
                ViGEmNative.vigem_disconnect(client);
                ViGEmNative.vigem_free(client);
                client = IntPtr.Zero;
            }
        }
    }
}
