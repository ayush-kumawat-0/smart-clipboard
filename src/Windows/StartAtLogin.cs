using System;
using System.IO;
using System.Security;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SmartClipboard.Windows
{
    internal static class StartAtLogin
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string Name = "SmartClipboard.Ayush";
        private static string Command => "\"" + Application.ExecutablePath + "\" --startup";

        // Enabled only from a deliberate click on the tray menu. No machine-wide changes.
        internal static bool TryRead(out bool enabled)
        {
            enabled = false;
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
                    enabled = string.Equals(key?.GetValue(Name) as string, Command, StringComparison.OrdinalIgnoreCase);
                return true;
            }
            catch (Exception e) when (Unavailable(e)) { return false; }
        }

        internal static bool TryChange(bool enable)
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (key == null)
                        return false;
                    if (enable)
                        key.SetValue(Name, Command, RegistryValueKind.String);
                    else if (string.Equals(key.GetValue(Name) as string, Command, StringComparison.OrdinalIgnoreCase))
                        key.DeleteValue(Name, false);
                }
                return TryRead(out var actual) && enable == actual;
            }
            catch (Exception e) when (Unavailable(e)) { return false; }
        }

        private static bool Unavailable(Exception e) =>
            e is IOException || e is UnauthorizedAccessException || e is SecurityException;
    }
}
