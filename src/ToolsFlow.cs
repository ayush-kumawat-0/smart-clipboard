using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using SmartClipboard.Core;
using SmartClipboard.UI;
using SmartClipboard.Windows;
namespace SmartClipboard
{
    internal sealed partial class TrayApp
    {
        private Preferences options = Preferences.Load();
        private bool modal, readingScreen;
        private int checkingAccess, spellingActive;
        private Clip scan;
        private ScreenText lastScan;
        private static readonly HotAction[] primary = { HotAction.History, HotAction.Next, HotAction.Screen, HotAction.Enqueue };
        private string busyKey;
        private bool RegisterKeys()
        {
            clipboard.Options = options;
            busyKey = null;
            foreach (var key in primary)
                if (!clipboard.Bind(key, key != HotAction.Enqueue || options.QueueKey) && busyKey == null)
                    busyKey = options.Key(key);
            shortcutWarning = busyKey != null;
            return !shortcutWarning;
        }
        private void Settings()
        {
            var panel = new SettingsScene(options);
            Show(panel, Cursor.Position, key =>
            {
                if (key != "save")
                    return;
                if (!panel.Draft.Button && !panel.Draft.QueueKey)
                { panel.Error = "Enable the copy button or choose a queue shortcut."; return; }
                var previous = options;
                bool Release()
                {
                    bool released = true;
                    foreach (var action in Preferences.Choices)
                        released &= clipboard.Bind(action, false);
                    return released;
                }
                if (!Release())
                {
                    RegisterKeys();
                    BindPaste();
                    panel.Error = "Could not release a shortcut. Try again.";
                    return;
                }
                options = panel.Draft;
                if (!RegisterKeys() || (options.Plain && !clipboard.Bind(HotAction.Original, true)))
                {
                    string conflict = busyKey ?? options.Key(HotAction.Original);
                    Release();
                    options = previous;
                    RegisterKeys();
                    BindPaste();
                    panel.Error = conflict + " is busy. Pick another shortcut.";
                    return;
                }
                Expire();
                board.QueueIdle = TimeSpan.FromSeconds(Preferences.QueueSeconds[options.TimeoutIndex]);
                Expire();
                if (!options.Plain && backup != null)
                    Restore();
                BindPaste();
                Notify(options.Store() ? "Settings saved" : "Settings apply until you quit.");
            });
        }
        private void Wheel(Clip item, uint id, PasteTarget target, Point at)
        {
            if (!ClipboardRules.CanUse(id, clipboard.Version))
            { Notify("Copy changed. Open tools again."); return; }
            Show(new ToolWheel(TextTools.WordCount(item.Text)), at, key =>
            {
                switch (key)
                {
                    case "tool0":
                        Review(item, id, target, at, Tool.English, false);
                        break;
                    case "tool1":
                        Review(item, id, target, at, Tool.Rewrite, false);
                        break;
                    case "tool2":
                        Review(item, id, target, at, Tool.LetterCase, false);
                        break;
                    case "tool3":
                        More(item, id, target, at);
                        break;
                    case "tool4":
                        History(0, target);
                        break;
                }
            });
        }
        private void More(Clip item, uint id, PasteTarget target, Point at)
        {
            Show(new MoreScene(item), at, key =>
            {
                if (key == "back")
                { Wheel(item, id, target, at); return; }
                if (key == "guide")
                { Shortcuts(() => More(item, id, target, at)); return; }
                if (key.StartsWith("action", StringComparison.Ordinal))
                    Review(item, id, target, at, MoreScene.Actions[key[6] - '0'], true);
            });
        }
        private void Shortcuts(Action back = null)
        {
            Show(new ShortcutScene(options, back != null), Cursor.Position, key =>
            {
                if (key == "back")
                    back?.Invoke();
                else if (key == "configure")
                    Settings();
                else if (key == "windows")
                {
                    Clear();
                    try
                    {
                        using (System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:clipboard")
                            { UseShellExecute = true })) { }
                    }
                    catch (Exception) { Notify("Open Settings  ›  System  ›  Clipboard", 4800); }
                }
            });
        }
        internal static string[] Prepare(string text, Tool tool, bool useSpelling = true)
        {
            string clean;
            if (useSpelling)
            {
                using (var spell = new EnglishSpelling())
                    clean = Writing.Correct(text, spell.Check);
            }
            else
                clean = Writing.Correct(text);
            return tool == Tool.English ? new[] { clean } : new[] { Writing.Rewrite(clean, false), Writing.Rewrite(clean, true) };
        }
        private async Task<string[]> Suggestions(string text, Tool tool)
        {
            // A missing or unresponsive Windows dictionary must never block the editor.
            if (text.Length <= 4000 && Interlocked.CompareExchange(ref spellingActive, 1, 0) == 0)
            {
                var check = Task.Run(() =>
                {
                    try { return Prepare(text, tool); }
                    catch (Exception) { return null; }
                    finally { Interlocked.Exchange(ref spellingActive, 0); }
                });
                if (await Task.WhenAny(check, Task.Delay(560)) == check && check.Result != null)
                    return check.Result;
            }
            return await Task.Run(() => Prepare(text, tool, false));
        }
        private async void Review(Clip item, uint id, PasteTarget target, Point at, Tool tool, bool more)
        {
            string[] results = null;
            if (tool == Tool.Rewrite || tool == Tool.English)
            {
                if (item.Text.Length > Writing.Limit)
                { Notify("Select up to 12,000 characters for English."); return; }
                var pending = popup;
                var request = Suggestions(item.Text, tool);
                try
                {
                    if (await Task.WhenAny(request, Task.Delay(130)) != request && !closed && pending == popup)
                    {
                        Notify("Checking English…", 11000);
                        pending = popup;
                    }
                    results = await request;
                }
                catch (Exception)
                {
                    if (!closed && pending == popup)
                        Notify("Try a shorter English passage.");
                    return;
                }
                if (closed || pending != popup)
                    return;
                if (id != clipboard.Version)
                { Notify("New copy detected. Open tools again."); return; }
            }
            var preview = new Preview(item, tool, target != null, results);
            Show(preview, at, a =>
            {
                if (a == "back")
                { if (more) More(item, id, target, at); else Wheel(item, id, target, at); return; }
                if (string.IsNullOrEmpty(preview.Result) || preview.Result.Length > TextTools.MaxChars)
                { Notify("Choose a shorter, non-empty selection."); return; }
                var result = new Clip(preview.Result);
                if (a == "copy")
                    Copy(result, id);
                else if (a == "replace" && target != null)
                    Begin(new Job { Target = target, Expected = id, Item = result, Selection = item.Text }, true);
            });
        }
        private async Task<ScreenText> ReadArea(Bitmap pixels, Rectangle bounds, int language)
        {
            // Some third-party accessibility providers do not respond. Do not queue up stuck calls.
            if (Interlocked.CompareExchange(ref checkingAccess, 1, 0) == 0)
            {
                var source = Task.Run(() =>
                {
                    try
                    { return ScreenAccess.Read(bounds); }
                    catch (Exception) { return null; }
                    finally { Interlocked.Exchange(ref checkingAccess, 0); }
                });
                if (await Task.WhenAny(source, Task.Delay(260)) == source && source.Result != null)
                    return source.Result;
            }
            return await Task.Run(() => Recognition.Read(pixels, language));
        }
        private async void CopyScreen()
        {
            if (readingScreen || modal || closed || job != null || writing || dispatching)
                return;
            readingScreen = true;
            Clear();
            FloatingLayer progress = null;
            AreaPicker picker = null;
            bool cancelled = false;
            // Only observe Escape during this one user-requested capture. No
            // keyboard hooks or permanent Escape registration in other apps.
            var escape = new System.Windows.Forms.Timer { Interval = 24 };
            escape.Tick += (s, e) =>
            {
                if (closed || cancelled || !PasteTarget.EscapeDown)
                    return;
                cancelled = true;
                escape.Stop();
                picker?.CancelPick();
                if (progress != null && progress == popup)
                    Clear();
            };
            escape.Start();
            try
            {
                await Task.Delay(145);
                if (closed || cancelled || (popup != null && !popup.Page.Passive))
                    return;
                if (popup != null)
                { Clear(); await Task.Delay(50); }
                if (closed || cancelled || popup != null)
                    return;
                if (backup != null)
                    Restore();
                uint stamp = clipboard.Version;
                int language = options.Language;
                modal = true;
                BindPaste();
                using (var pixels = AreaPicker.Pick(out var bounds, form => picker = form))
                {
                    modal = false;
                    BindPaste();
                    if (closed || cancelled || pixels == null)
                        return;
                    // Wait for DWM to remove the picker before querying the original control.
                    await Task.Delay(60);
                    if (closed || cancelled || (popup != null && !popup.Page.Passive))
                        return;
                    var task = ReadArea(pixels, bounds, language);
                    if (await Task.WhenAny(task, Task.Delay(335)) != task && !closed && !cancelled && clipboard.Version == stamp && popup == null)
                    {
                        Notify("Reading screen text   ·   Esc to cancel", 30000);
                        progress = popup;
                    }
                    var result = await task;
                    if (closed || cancelled || (popup != null && !popup.Page.Passive))
                        return;
                    if (string.IsNullOrWhiteSpace(result.Text))
                    { Notify("No text detected. Try a closer crop.", 4000); return; }
                    var text = ScreenText.ForWindows(result.Text);
                    if (text.Length > TextTools.MaxChars)
                    { Notify("Select a smaller area."); return; }
                    var item = new Clip(text);
                    var status = await TryWrite(item, stamp, true,
                        () => !cancelled && !PasteTarget.EscapeDown && (popup == progress || popup == null));
                    if (closed || cancelled || (status != ClipStatus.Ready && PasteTarget.EscapeDown))
                    {
                        if (progress != null && progress == popup)
                            Clear();
                        return;
                    }
                    // Keep a result for review even if a second copy won the race.
                    // Review is tied to the history entry, never to a clipboard number.
                    bool copied = status == ClipStatus.Ready;
                    scan = item;
                    lastScan = result;
                    board.Record(item);
                    if (copied)
                        copiedFrom = null;
                    UpdateTip();
                    if (popup != null && !popup.Page.Passive)
                        return;
                    string message = !copied ? "Scan ready   ·   Review to copy  ›" :
                        result.Doubts.Count == 0 ? "Text copied   ·   Review  ›" :
                        "Copied   ·   Check " + result.Doubts.Count + (result.Doubts.Count == 1 ? " word  ›" : " words  ›");
                    Show(new CopyPill(message, 9000, true), Cursor.Position, k => ReviewScan());
                }
            }
            catch (Exception) when (cancelled) { /* Ignore a cancelled recognition result. */ }
            catch (DllNotFoundException) { Notify("OCR needs Visual C++ x64. See the guide.", 6000); }
            catch (System.IO.FileNotFoundException) { Notify("OCR data missing. Repair the installation.", 5500); }
            catch (System.IO.InvalidDataException) { Notify("Try a smaller screen selection.", 4200); }
            catch (Exception) { Notify("Screen text unavailable. Try a closer crop.", 4200); }
            finally { escape.Dispose(); modal = false; readingScreen = false; BindPaste(); }
        }
        private async void ReviewScan()
        {
            if (closed || modal)
                return;
            Clear();
            var item = scan;
            var source = lastScan;
            if (item == null || source == null)
            { Notify("Scan expired. Select the text again."); return; }
            modal = true;
            try
            {
                // Let the original mouse-up and tray menu close before showing a dialog.
                await Task.Yield();
                if (closed)
                    return;
                if (backup != null)
                    Restore();
                BindPaste();
                uint stamp = clipboard.Version;
                bool copied = current == item && stamp == version && item.Text == ScreenText.ForWindows(source.Text);
                string text;
                var point = Cursor.Position;
                using (var review = new ScreenReview(source, point, DisplayInfo.At(point), copied, options.Motion))
                {
                    if (review.ShowDialog() != DialogResult.OK || closed)
                        return;
                    text = review.Result;
                }
                if (string.IsNullOrWhiteSpace(text) || text.Length > TextTools.MaxChars || text.Contains("\0"))
                { Notify("Enter some text within the size limit."); return; }
                if (text == item.Text && copied && stamp == clipboard.Version)
                { Notify("Already copied"); return; }
                var updated = new Clip(text);
                var status = await TryWrite(updated, stamp, true, () => true);
                if (closed)
                    return;
                if (status == ClipStatus.Ready)
                {
                    board.Revise(item, updated);
                    scan = updated;
                    lastScan = new ScreenText(text, false);
                    UpdateTip();
                    copiedFrom = null;
                    Notify("Text copied", 1650);
                }
                else
                {
                    if (item == scan)
                        lastScan = new ScreenText(text, false);
                    Notify("Copy cancelled. Use Review last scan.", 4300);
                }
            }
            catch (Exception) { Notify("Review unavailable. Try copying again."); }
            finally { modal = false; BindPaste(); }
        }
    }
}
