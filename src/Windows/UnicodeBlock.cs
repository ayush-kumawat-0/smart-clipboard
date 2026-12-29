using System;
using System.Runtime.InteropServices;
using SmartClipboard.Core;

namespace SmartClipboard.Windows
{
    // CF_UNICODETEXT is a null-terminated UTF-16 buffer. GlobalSize may include allocator padding.
    // Never search past the supplied size or read a partial code unit.
    internal static class UnicodeBlock
    {
        internal static ClipStatus Decode(IntPtr address, ulong bytes, out string text)
        {
            text = null;
            if (address == IntPtr.Zero || bytes < 2)
                return ClipStatus.Empty;
            int length = (int)Math.Min((ulong)TextTools.MaxChars + 1, bytes / 2);
            string data = Marshal.PtrToStringUni(address, length);
            int end = data.IndexOf('\0');
            if (end < 0)
                return length > TextTools.MaxChars ? ClipStatus.TooLarge : ClipStatus.Failed;
            if (end == 0)
                return ClipStatus.Empty;
            string value = data.Substring(0, end);
            if (string.IsNullOrWhiteSpace(value))
                return ClipStatus.Empty;
            text = value;
            return ClipStatus.Ready;
        }

        internal static uint Bytes(string text) => checked((uint)((text.Length + 1) * 2));

        internal static void Encode(IntPtr address, string text)
        {
            Marshal.Copy(text.ToCharArray(), 0, address, text.Length);
            Marshal.WriteInt16(address, checked(2 * text.Length), 0);
        }
    }
}
