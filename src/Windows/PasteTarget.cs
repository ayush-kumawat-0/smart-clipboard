using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using SmartClipboard.Core;

namespace SmartClipboard.Windows
{
    // Capture a destination when the user invokes an action. Refuse to type into a different control.
    internal sealed class PasteTarget
    {
        private readonly IntPtr root, focus;
        private readonly uint pid;
        internal PasteTarget()
        {
            root = GetForegroundWindow();
            if (root == IntPtr.Zero)
                return;
            string name = Class(root);
            if (name == "Shell_TrayWnd" || name == "Shell_SecondaryTrayWnd" || name == "NotifyIconOverflowWindow" || name == "#32768")
                return;
            focus = Focus(root);
            GetWindowThreadProcessId(root, out pid);
        }
        internal bool Current
        {
            get
            {
                if (root == IntPtr.Zero || root != GetForegroundWindow() || pid == 0 || pid == GetCurrentProcessId())
                    return false;
                GetWindowThreadProcessId(root, out var active);
                return active == pid && (focus == IntPtr.Zero || Focus(root) == focus);
            }
        }
        internal bool ReturnFocus()
        {
            if (root == IntPtr.Zero || pid == GetCurrentProcessId())
                return false;
            GetWindowThreadProcessId(root, out var active);
            return pid != 0 && active == pid && (GetForegroundWindow() == root || SetForegroundWindow(root));
        }
        private static IntPtr Focus(IntPtr win)
        {
            var info = new ThreadInfo { cbSize = (uint)Marshal.SizeOf(typeof(ThreadInfo)) };
            uint id = GetWindowThreadProcessId(win, out _);
            return id != 0 && GetGUIThreadInfo(id, ref info) ? info.hwndFocus : IntPtr.Zero;
        }
        private static string Class(IntPtr wnd) { var b = new StringBuilder(128); GetClassNameW(wnd, b, 128); return b.ToString(); }
        internal bool FolderView
        {
            get
            {
                string c = Class(root), f = Class(focus);
                return (c == "CabinetWClass" || c == "ExploreWClass" || c == "Progman" || c == "WorkerW")
                    && (f == "DirectUIHWND" || f == "SysListView32" || f == "SHELLDLL_DefView");
            }
        }
        public static bool Animations => !SystemParametersInfo(0x1042, 0, out bool value, 0) || value;
        private static object Com(object o, string key, params object[] args)
            => o.GetType().InvokeMember(key, BindingFlags.InvokeMethod | BindingFlags.GetProperty, null, o, args);
        private static void Release(object o) { if (o != null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o); }
        internal string Folder()
        {
            if (!Current || !FolderView)
                return null;
            if (Class(root) == "Progman" || Class(root) == "WorkerW")
                return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            object shell = null, windows = null;
            string folder = null;
            try
            {
                shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true));
                windows = Com(shell, "Windows");
                int count = Convert.ToInt32(Com(windows, "Count"));
                for (int i = 0; i < count; i++)
                {
                    object window = null;
                    try
                    {
                        window = Com(windows, "Item", i);
                        if (window == null || Convert.ToInt64(Com(window, "HWND")) != root.ToInt64())
                            continue;
                        if (folder != null)
                            return null; // Multiple tabs. Let the user select the folder.
                        string url = Convert.ToString(Com(window, "LocationURL"));
                        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || !uri.IsFile || uri.IsUnc)
                            return null;
                        folder = uri.LocalPath;
                    }
                    finally { Release(window); }
                }
                return !string.IsNullOrEmpty(folder) && Directory.Exists(folder) ? folder : null;
            }
            catch (Exception) { return null; }
            finally { Release(windows); Release(shell); }
        }

        // Called only for an explicit Replace click. Require matching editable text and skip password fields.
        internal bool SelectionEquals(string original)
        {
            try
            {
                if (!Current || focus == IntPtr.Zero)
                    return false;
                var el = AutomationElement.FocusedElement;
                if (el == null || el.Current.IsPassword || !el.Current.IsEnabled || el.Current.ProcessId != pid ||
                    !el.TryGetCurrentPattern(TextPattern.Pattern, out var pattern))
                    return false;
                var ranges = ((TextPattern)pattern).GetSelection();
                if (ranges.Length != 1)
                    return false;
                var range = ranges[0];
                object attribute = range.GetAttributeValue(TextPattern.IsReadOnlyAttribute);
                if (attribute is bool flag && flag)
                    return false;
                if (el.TryGetCurrentPattern(ValuePattern.Pattern, out var value))
                { if (((ValuePattern)value).Current.IsReadOnly) return false; }
                else if (!(attribute is bool))
                    return false;
                string Norm(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n');
                return Norm(range.GetText(original.Length * 2 + 1)) == Norm(original) && Current;
            }
            catch (Exception) { return false; }
        }

        // No global keyboard hook. Check only the keys needed during a user action.
        private static bool Held(int key) => (GetAsyncKeyState(key) & 0x8000) != 0;
        internal static bool EscapeDown => Held(0x1B);
        internal static bool OtherModifiers => Held(0x10) || Held(0x5B) || Held(0x5C);
        internal static bool WaitingFor(bool queue, char trigger) =>
            OtherModifiers || Held(PasteKey.V) || (queue ? trigger != 'V' && Held(trigger) : Held(0x12));
        internal static bool Waiting => WaitingFor(false, 'V');
        internal static int InputSize => Marshal.SizeOf(typeof(Input));

        private static uint Send(PasteKey[] keys)
        {
            var events = new Input[keys.Length];
            for (int i = 0; i < events.Length; i++)
            {
                events[i].type = 1;
                events[i].data.key.vk = keys[i].Code;
                events[i].data.key.flags = keys[i].Flags;
            }
            return SendInput((uint)events.Length, events, InputSize);
        }
        internal bool SendPaste(bool queue, char trigger)
        {
            if (!Current || WaitingFor(queue, trigger))
                return false;
            bool left = queue && Held(PasteKey.LeftAlt), right = queue && Held(PasteKey.RightAlt);
            // An unknown Alt state must never cause the queue chord to trigger itself.
            if (Held(0x12) && !left && !right)
                return false;
            return SendOnce(PasteKey.Chord(Held(PasteKey.Ctrl), left, right));
        }

        internal static bool TriggerDown(char trigger) => Held(trigger);
        internal static bool NewCopyGesture => Held('C') || Held('X') || Held(0x01) || Held(0x02) || EscapeDown;
        internal bool ProducedCopy(IntPtr owner)
        {
            if (owner == IntPtr.Zero || !Current)
                return false;
            GetWindowThreadProcessId(owner, out uint source);
            return source != 0 && source == pid;
        }
        internal bool CopySelection()
        {
            if (!Current || NewCopyGesture || Held(0x5B) || Held(0x5C) || Held(PasteKey.Insert))
                return false;
            bool left = Held(PasteKey.LeftAlt), right = Held(PasteKey.RightAlt);
            bool ls = Held(PasteKey.LeftShift), rs = Held(PasteKey.RightShift);
            if (Held(0x12) && !left && !right || Held(0x10) && !ls && !rs)
                return false;
            return SendOnce(PasteKey.Copy(Held(PasteKey.Ctrl), left, right, ls, rs));
        }
        private static bool SendOnce(PasteKey[] keys)
        {
            uint sent = Send(keys);
            if (sent != 0 && sent < keys.Length)
            {
                var cleanup = PasteKey.Cleanup(keys, (int)sent);
                if (cleanup.Length > 0)
                    Send(cleanup);
            }
            return sent == keys.Length;
        }
        [StructLayout(LayoutKind.Sequential)] private struct Input { public uint type; public Data data; }
        [StructLayout(LayoutKind.Explicit)] private struct Data { [FieldOffset(0)] public Keyboard key; [FieldOffset(0)] public Mouse mouse; }
        [StructLayout(LayoutKind.Sequential)] private struct Keyboard { public ushort vk, scan; public uint flags, time; public UIntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] private struct Mouse { public int x, y; public uint data, flags, time; public UIntPtr extra; }
        [StructLayout(LayoutKind.Sequential)]
        private struct ThreadInfo
        { public uint cbSize, flags; public IntPtr hwndActive, hwndFocus, capture, menu, moving, caret; public int l, t, r, b; }
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr handle);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr handle, out uint pid);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentProcessId();
        [DllImport("user32.dll")] private static extern bool GetGUIThreadInfo(uint id, ref ThreadInfo info);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)] private static extern int GetClassNameW(IntPtr h, StringBuilder b, int size);
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] private static extern uint SendInput(uint count, Input[] input, int size);
        [DllImport("user32.dll")] private static extern bool SystemParametersInfo(uint type, uint value, out bool result, uint flags);
    }
}
