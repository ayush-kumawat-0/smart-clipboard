using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Security.Cryptography;
using System.Windows.Forms;
using SmartClipboard.Core;
using SmartClipboard.UI;
using SmartClipboard.Windows;

namespace SmartClipboard
{
    // --check runs on request. No clipboard reads, writes, screen grabs or paste events.
    internal static class SetupCheck
    {
        internal static string Run(bool native, out bool ok)
        {
            var notes = new List<string>();
            bool passed = true;
            void Test(string name, Func<bool> test, string advice)
            {
                try
                {
                    if (test())
                    { notes.Add("OK     " + name); return; }
                }
                catch (DllNotFoundException) { advice = "Check Visual C++ x64 and the installed OCR files."; }
                catch (Exception) { /* Show a fix without copying error details or system paths. */ }
                passed = false;
                notes.Add("Check    " + name + " — " + advice);
            }
            Test("64-bit process", () => Environment.Is64BitProcess, "Use 64-bit Windows.");
            Test("English tools", () => Writing.Correct("i didnt recieve teh file") == "I didn't receive the file."
                && Writing.Correct("this is a the file") == "This is the file."
                && Writing.Rewrite("Can you send me the file?", false).StartsWith("Could you please", StringComparison.Ordinal), "Check the app version.");
            Test("Queue keeps repeated entries", () =>
            {
                var b = new Board();
                b.Record(new Clip("ordinary copy"));
                if (b.Next != null)
                    return false;
                foreach (char ch in "ABA")
                    b.Enqueue(new Clip(ch.ToString()));
                string result = "";
                for (int i = 0; i < 3; i++)
                { result += b.Next.Text; b.Advance(b.Next); }
                return result == "ABA" && b.Next == null;
            }, "Reinstall the app.");
            Test("Clipboard release and version tracking", () =>
            {
                uint version = 4;
                var result = ClipboardRules.Commit(4, () => true, () => true, () => { ++version; return true; },
                    () => version, () => true, out uint stamp);
                return result == ClipStatus.Ready && stamp == 5;
            }, "Check the installed version.");
            Test("Paste modes", () =>
            {
                var rich = new Clip("sample", html: new byte[] { 1 });
                return !PastePlan.Intercept(HotAction.Plain, false, rich) &&
                    !PastePlan.Intercept(HotAction.Original, false, rich) && PastePlan.Intercept(HotAction.Plain, true, rich);
            }, "Check the installed version.");
            Test("Wheel and full hover colour", () =>
            {
                using var wheel = new ToolWheel(3);
                using (var b = new Bitmap(wheel.Width, wheel.Height))
                using (var g = Graphics.FromImage(b))
                {
                    Art.Prepare(g, 1);
                    wheel.Hover("tool0", 10);
                    wheel.Draw(g, 250);
                    return b.GetPixel(167, 44).R > 200 && wheel.Hit(167, 44) == "tool0";
                }
            }, "Check Windows display settings.");
            Test("Offline OCR and language data", () =>
            {
                using (var b = new Bitmap(508, 87))
                {
                    using (var g = Graphics.FromImage(b))
                    using (var f = new Font("Arial", 31, FontStyle.Regular, GraphicsUnit.Pixel))
                    { g.Clear(Color.White); g.DrawString("Server ready 2048", f, Brushes.Black, 12, 14); }
                    return Recognition.Read(b, 1).Text.Contains("2048");
                }
            }, "Repair the installation and check the OCR files.");
            if (native)
            {
                Test("Windows clipboard listener", () => { using (var n = new NativeClipboard()) return n.Handle != IntPtr.Zero; }, "Restart Windows and retry.");
                Test("Popup display and dismissal", () =>
                {
                    using (var host = new FloatingLayer(Cursor.Position, new CopyPill(), s => { }, false))
                    {
                        host.Show();
                        Application.DoEvents();
                        if (!host.Visible || host.IsDisposed)
                            return false;
                        host.ObserveClick(new Point(host.Left + host.Width / 2, host.Top + host.Height / 2));
                        if (!host.Visible)
                            return false;
                        host.ObserveClick(new Point(host.Left - 5, host.Top));
                        return !host.Visible;
                    }
                }, "Retry on a local desktop without clicking during the check.");
                Test("Screen review editor", () =>
                {
                    var location = Cursor.Position;
                    using (var review = new ScreenReview(new ScreenText("Test 2048"), location, DisplayInfo.At(location)))
                    {
                        review.Show();
                        Application.DoEvents();
                        bool ready = review.Visible && review.Result == "Test 2048";
                        review.Close();
                        return ready;
                    }
                }, "Check Windows display settings and RichEdit.");
                Test("Saved group protection", () =>
                {
                    byte[] sample = { 12, 34, 56, 78 };
                    var encrypted = ProtectedData.Protect(sample, null, DataProtectionScope.CurrentUser);
                    return ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser).SequenceEqual(sample);
                }, "Check your Windows user profile.");
            }
            ok = passed;
            return string.Join(Environment.NewLine, notes);
        }
        internal static void Show()
        {
            string report = Run(true, out bool ok);
            Environment.ExitCode = ok ? 0 : 1;
            MessageBox.Show(report + "\r\n\r\nUse ordinary sample text to check live copying and paste shortcuts.",
                "Smart Clipboard 1.0.4   ·   " + (ok ? "Setup checks passed" : "Review setup"), MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
    }
}
