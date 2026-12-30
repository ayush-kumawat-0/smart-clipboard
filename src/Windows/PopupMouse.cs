using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace SmartClipboard.Windows
{
    // A non-activating copy button cannot rely on focus loss to detect a
    // click in the same editor. Subscribe only for its lifetime. No capture,
    // input suppression, hooks, keystrokes or pointer history.
    internal static class PopupMouse
    {
        internal const int Input = 0x00FF;
        private const uint InputSink = 0x100, Remove = 1, ReadInput = 0x10000003;
        private static readonly uint HeaderBytes = (uint)(8 + 2 * IntPtr.Size);
        private static readonly uint PacketBytes = (uint)Marshal.SizeOf(typeof(Packet));

        [StructLayout(LayoutKind.Sequential)]
        private struct Device
        {
            internal ushort UsagePage, Usage;
            internal uint Flags;
            internal IntPtr Target;
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct Packet
        {
            internal uint Type, Size;
            internal IntPtr Device, Param;
            // RAWMOUSE's button union is aligned to 4 bytes.
            internal ushort Flags, Padding, Buttons, Data;
            internal uint RawButtons;
            internal int X, Y;
            internal uint Extra;
        }

        internal static bool Listen(IntPtr window)
        {
            var d = new Device { UsagePage = 1, Usage = 2, Target = window,
                Flags = window == IntPtr.Zero ? Remove : InputSink };
            return RegisterRawInputDevices(ref d, 1, (uint)Marshal.SizeOf(typeof(Device)));
        }
        internal static bool ButtonDown(uint type, ushort buttons) =>
            type == 0 && (buttons & 0x0155) != 0; // Left, right, middle, X1 or X2 down.
        internal static Point ScreenPoint(uint packed) =>
            new Point(unchecked((short)packed), unchecked((short)(packed >> 16)));
        internal static bool TryPress(IntPtr input, out Point point)
        {
            point = Point.Empty;
            uint length = PacketBytes;
            uint read = GetRawInputData(input, ReadInput, out Packet message, ref length, HeaderBytes);
            if (read == uint.MaxValue || read < HeaderBytes + 8 || !ButtonDown(message.Type, message.Buttons))
                return false;
            point = ScreenPoint(GetMessagePos());
            return true;
        }
        [DllImport("user32.dll")] private static extern bool RegisterRawInputDevices(ref Device device, uint count, uint bytes);
        [DllImport("user32.dll")] private static extern uint GetRawInputData(IntPtr handle, uint command, out Packet buffer, ref uint count, uint header);
        [DllImport("user32.dll")] private static extern uint GetMessagePos();
    }
}
