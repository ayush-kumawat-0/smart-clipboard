using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Forms;

[assembly: InternalsVisibleTo("SmartClipboard.Tests")]

namespace SmartClipboard
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            bool startup = Array.Exists(args, a => a.Equals("--startup", StringComparison.OrdinalIgnoreCase));
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);

            if (Array.Exists(args, a => a.Equals("--check", StringComparison.OrdinalIgnoreCase)))
            { SetupCheck.Show(); return; }
            using (var instance = new Mutex(false, @"Local\SmartClipboard.Ayush.v1", out bool first))
            {
                if (!first)
                {
                    if (!startup)
                        MessageBox.Show("Smart Clipboard is already running. Look for the orange clipboard in the system tray.",
                        "Smart Clipboard", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                try
                {
                    using (var context = new TrayApp(startup))
                        Application.Run(context);
                }
                catch (Exception e)
                {
                    // Report the error category without ever logging clipboard contents.
                    string id = e is Win32Exception win ? "Windows error " + win.NativeErrorCode : e.GetType().Name;
                    MessageBox.Show("Smart Clipboard stopped. Close any open preview and restart the app.\n\n" + id,
                        "Smart Clipboard", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
