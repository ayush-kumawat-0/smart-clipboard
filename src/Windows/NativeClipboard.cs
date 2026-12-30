using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using SmartClipboard.Core;

namespace SmartClipboard.Windows
{
    internal sealed class NativeClipboard : NativeWindow, IDisposable
    {
        private const uint Text = 13, Drop = 15;
        private readonly uint exclude = Format("ExcludeClipboardContentFromMonitorProcessing");
        private readonly uint history = Format("CanIncludeInClipboardHistory");
        private readonly uint cloud = Format("CanUploadToCloudClipboard");
        private readonly uint ignore = Format("Clipboard Viewer Ignore");
        private readonly uint sensitive = Format("ClipboardHistoryDisabled");
        private readonly uint png = Format("PNG"), image = Format("image/png");
        private readonly uint fileList = Format("FileGroupDescriptorW");
        private readonly uint html = Format("HTML Format"), rtf = Format("Rich Text Format");
        private readonly HashSet<HotAction> active = new HashSet<HotAction>();
        internal event Action Changed;
        internal event Action<HotAction> Command;
        internal uint Version => GetClipboardSequenceNumber();
        internal IntPtr Owner => GetClipboardOwner();
        internal bool OwnsContent => Owner == Handle;

        internal NativeClipboard()
        {
            CreateHandle(new CreateParams { Caption = "Smart Clipboard listener", Parent = new IntPtr(-3) });
            if (!AddClipboardFormatListener(Handle))
            {
                int code = Marshal.GetLastWin32Error();
                DestroyHandle();
                throw new Win32Exception(code);
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x031D)
                Changed?.Invoke();
            else if (m.Msg == 0x0312)
            {
                var action = (HotAction)(int)m.WParam;
                if (active.Contains(action))
                    Command?.Invoke(action);
            }
            base.WndProc(ref m);
        }
        internal Preferences Options = new Preferences();
        internal bool Bind(HotAction command, bool enabled)
        {
            if (active.Contains(command) == enabled)
                return true;
            int id = (int)command;
            if (!enabled)
            {
                if (!UnregisterHotKey(Handle, id))
                    return false;
                active.Remove(command);
            }
            else
            {
                if (!RegisterHotKey(Handle, id, Options.Modifiers(command), Options.Letter(command)))
                    return false;
                active.Add(command);
            }
            return true;
        }

        private static byte[] Bytes(uint f, int max = 48 * Clip.MB)
        {
            if (f == 0 || !Has(f))
                return null;
            IntPtr block = GetClipboardData(f);
            if (block == IntPtr.Zero)
                return null;
            ulong size = GlobalSize(block).ToUInt64();
            if (size == 0 || size > (ulong)max)
                return null;
            IntPtr mem = GlobalLock(block);
            if (mem == IntPtr.Zero)
                return null;
            try
            { var bytes = new byte[(int)size]; Marshal.Copy(mem, bytes, 0, bytes.Length); return bytes; }
            finally { GlobalUnlock(block); }
        }
        private static bool Denied(uint flag)
        {
            if (!Has(flag))
                return false;
            var b = Bytes(flag, 256);
            return b == null || b.Length < 4 || BitConverter.ToInt32(b, 0) != 1;
        }
        private static string[] Paths()
        {
            IntPtr data = GetClipboardData(Drop);
            if (data == IntPtr.Zero)
                return null;
            uint count = DragQueryFileW(data, uint.MaxValue, null, 0);
            if (count < 1 || count > 128)
                return null;
            var paths = new string[count];
            for (uint i = 0; i < count; i++)
            {
                uint n = DragQueryFileW(data, i, null, 0);
                if (n == 0 || n > 32767)
                    return null;
                var b = new StringBuilder((int)n + 1);
                if (DragQueryFileW(data, i, b, n + 1) != n)
                    return null;
                paths[i] = b.ToString();
            }
            return paths;
        }

        internal ClipStatus Read(uint expected, out Clip item, out uint actual)
        {
            item = null;
            actual = expected;
            if (!OpenClipboard(IntPtr.Zero))
                return ClipStatus.Busy;
            try
            {
                if (!ClipboardRules.CanUse(expected, Version))
                    return ClipStatus.Changed;
                if (Has(exclude) || Has(ignore) || Has(sensitive) || Denied(history) || Denied(cloud))
                    return ClipStatus.Skipped;
                if (Has(Drop))
                {
                    var paths = Paths();
                    if (paths == null)
                        return ClipStatus.Skipped;
                    item = new Clip(paths: paths);
                }
                else if (Has(fileList))
                    return ClipStatus.Skipped;
                else if (Has(2) || Has(8) || Has(17) || Has(png) || Has(image))
                {
                    var p = Bytes(png) ?? Bytes(image);
                    if (!Images.Valid(p, null))
                        p = null;
                    var dib = Bytes(8) ?? Bytes(17);
                    if (!Images.Valid(null, dib))
                        dib = null;
                    if (dib == null && p == null)
                        return ClipStatus.Skipped;
                    if (dib != null && p != null && dib.Length + p.Length > 47 * Clip.MB)
                        p = null;
                    item = new Clip(png: p, dib: dib);
                }
                else if (Has(Text))
                {
                    var block = GetClipboardData(Text);
                    if (block == IntPtr.Zero)
                        return ClipStatus.Skipped;
                    var mem = GlobalLock(block);
                    if (mem == IntPtr.Zero)
                        return ClipStatus.Failed;
                    string text;
                    try
                    {
                        var status = UnicodeBlock.Decode(mem, GlobalSize(block).ToUInt64(), out text);
                        if (status != ClipStatus.Ready)
                            return status;
                    }
                    finally { GlobalUnlock(block); }
                    var h = Bytes(html, 4 * Clip.MB);
                    var r = Bytes(rtf, 4 * Clip.MB);
                    if ((Has(html) && h == null) || (Has(rtf) && r == null))
                        return ClipStatus.TooLarge;
                    item = new Clip(text, h, r);
                }
                else
                    return ClipStatus.Skipped;
                actual = Version;
                return ClipStatus.Ready;
            }
            catch (InvalidDataException) { return ClipStatus.Skipped; }
            finally { CloseClipboard(); }
        }

        internal static byte[] DropBuffer(string[] paths)
        {
            // DROPFILES header followed by a double-NUL-terminated list of wide strings.
            var body = Encoding.Unicode.GetBytes(string.Join("\0", paths) + "\0\0");
            byte[] result = new byte[20 + body.Length];
            result[0] = 20;
            result[16] = 1;
            Buffer.BlockCopy(body, 0, result, 20, body.Length);
            return result;
        }
        private sealed class Block : IDisposable
        {
            internal uint FormatId;
            internal IntPtr Handle;
            internal Block(uint id, byte[] bytes)
            {
                FormatId = id;
                Handle = GlobalAlloc(0x42, (UIntPtr)(uint)bytes.Length);
                if (Handle == IntPtr.Zero)
                    throw new Win32Exception();
                var p = GlobalLock(Handle);
                if (p == IntPtr.Zero)
                { Dispose(); throw new Win32Exception(); }
                try
                { Marshal.Copy(bytes, 0, p, bytes.Length); }
                finally { GlobalUnlock(Handle); }
            }
            public void Dispose() { if (Handle != IntPtr.Zero) GlobalFree(Handle); Handle = IntPtr.Zero; }
        }
        internal ClipStatus Write(uint expected, Clip item, bool rich, out uint newVersion)
        {
            newVersion = 0;
            var buffers = new List<Block>();
            try
            {
                void Add(uint id, byte[] data)
                { if (id != 0 && data != null) buffers.Add(new Block(id, data)); }
                if (item.IsText)
                {
                    if (rich)
                    { Add(html, item.Html); Add(rtf, item.Rtf); }
                    Add(Text, Encoding.Unicode.GetBytes(item.Text + "\0"));
                }
                else if (item.Kind == Kind.Files)
                    Add(Drop, DropBuffer(item.Paths));
                else
                { Add(png, item.Png); Add(8, item.Dib); }
                if (buffers.Count == 0)
                    return ClipStatus.Skipped;
                bool Publish()
                {
                    if (!EmptyClipboard())
                        return false;
                    bool ok = true;
                    foreach (var block in buffers)
                    {
                        if (SetClipboardData(block.FormatId, block.Handle) == IntPtr.Zero)
                            ok = false;
                        else
                            block.Handle = IntPtr.Zero; // Windows owns the block after success.
                    }
                    return ok;
                }
                return ClipboardRules.Commit(expected, () => OpenClipboard(Handle), Publish,
                    CloseClipboard, () => Version, () => OwnsContent, out newVersion);
            }
            catch (Win32Exception) { return ClipStatus.Failed; }
            finally { foreach (var block in buffers) block.Dispose(); }
        }
        public void Dispose()
        {
            Changed = null;
            Command = null;
            if (Handle == IntPtr.Zero)
                return;
            foreach (var key in active)
                UnregisterHotKey(Handle, (int)key);
            RemoveClipboardFormatListener(Handle);
            DestroyHandle();
        }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)] private static extern uint DragQueryFileW(IntPtr drop, uint index, StringBuilder path, uint length);
        [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hwnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hwnd, int id);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool AddClipboardFormatListener(IntPtr h);
        [DllImport("user32.dll")] private static extern bool RemoveClipboardFormatListener(IntPtr h);
        [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
        [DllImport("user32.dll")] private static extern IntPtr GetClipboardOwner();
        [DllImport("user32.dll", EntryPoint = "RegisterClipboardFormatW", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern uint Format(string name);
        [DllImport("user32.dll", EntryPoint = "IsClipboardFormatAvailable")] private static extern bool Has(uint fmt);
        [DllImport("user32.dll")] private static extern bool OpenClipboard(IntPtr owner);
        [DllImport("user32.dll")] private static extern bool CloseClipboard();
        [DllImport("user32.dll")] private static extern IntPtr GetClipboardData(uint fmt);
        [DllImport("user32.dll")] private static extern bool EmptyClipboard();
        [DllImport("user32.dll")] private static extern IntPtr SetClipboardData(uint fmt, IntPtr data);
        [DllImport("kernel32.dll")] private static extern IntPtr GlobalAlloc(uint flags, UIntPtr size);
        [DllImport("kernel32.dll")] private static extern IntPtr GlobalFree(IntPtr handle);
        [DllImport("kernel32.dll")] private static extern UIntPtr GlobalSize(IntPtr handle);
        [DllImport("kernel32.dll")] private static extern IntPtr GlobalLock(IntPtr handle);
        [DllImport("kernel32.dll")] private static extern bool GlobalUnlock(IntPtr handle);
    }
}
