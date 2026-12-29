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
        private int checkingAccess;
        private static readonly HotAction[] primary = { HotAction.History, HotAction.Next, HotAction.Screen };
        private string busyKey;
        private bool RegisterKeys()
        {
            clipboard.Options = options;
            busyKey = null;
            foreach (var key in primary)
                if (!clipboard.Bind(key, true) && busyKey == null)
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
                if (!RegisterKeys() || !clipboard.Bind(HotAction.Original, true))
                {
                    string conflict = busyKey ?? options.Key(HotAction.Original);
                    Release();
                    options = previous;
                    RegisterKeys();
                    BindPaste();
                    panel.Error = conflict + " is busy. Pick another shortcut.";
                    return;
                }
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
                if (key.StartsWith("action", StringComparison.Ordinal))
                    Review(item, id, target, at, MoreScene.Actions[key[6] - '0'], true);
            });
        }
        internal static string[] Prepare(string text, Tool tool)
        {
            string clean;
            using (var spell = new EnglishSpelling())
                clean = Writing.Correct(text, spell.Check);
            return tool == Tool.English ? new[] { clean } : new[] { Writing.Rewrite(clean, false), Writing.Rewrite(clean, true) };
        }
        private async void Review(Clip item, uint id, PasteTarget target, Point at, Tool tool, bool more)
        {
            string[] results = null;
            if (tool == Tool.Rewrite || tool == Tool.English)
            {
                if (item.Text.Length > Writing.Limit)
                { Notify("Select up to 12,000 characters for English."); return; }
                var pending = popup;
                var request = Task.Run(() => Prepare(item.Text, tool));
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
                if (closed || pending != popup || id != clipboard.Version)
                    return;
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
            if (readingScreen || modal || closed || job != null)
                return;
            readingScreen = true;
            Clear();
            FloatingLayer progress = null;
            try
            {
                await Task.Delay(145);
                if (closed || popup != null)
                    return;
                if (backup != null)
                    Restore();
                uint stamp = clipboard.Version;
                int language = options.Language;
                modal = true;
                using (var pixels = AreaPicker.Pick(out var bounds))
                {
                    modal = false;
                    if (closed || pixels == null || clipboard.Version != stamp)
                        return;
                    // Wait for DWM to remove the picker before querying the original control.
                    await Task.Delay(60);
                    if (closed || clipboard.Version != stamp || popup != null)
                        return;
                    var task = ReadArea(pixels, bounds, language);
                    if (await Task.WhenAny(task, Task.Delay(335)) != task && !closed && clipboard.Version == stamp && popup == null)
                    {
                        Notify("Reading screen text…", 30000);
                        progress = popup;
                    }
                    var result = await task;
                    if (closed || clipboard.Version != stamp || popup != progress)
                        return;
                    if (string.IsNullOrWhiteSpace(result.Text))
                    { Notify("No text detected. Try a closer crop.", 4000); return; }
                    var text = ScreenText.ForWindows(result.Text);
                    if (text.Length > TextTools.MaxChars)
                    { Notify("Select a smaller area."); return; }
                    var item = new Clip(text);
                    ClipStatus status = Write(item, stamp, true);
                    for (int i = 0; status == ClipStatus.Busy && i < 5; i++)
                    {
                        await Task.Delay(35);
                        if (closed || clipboard.Version != stamp || popup != progress)
                            return;
                        status = Write(item, stamp, true);
                    }
                    if (status != ClipStatus.Ready)
                    { Notify(ClipboardRules.Explain(status)); return; }
                    board.Record(item);
                    copiedFrom = null;
                    UpdateTip();
                    uint id = version;
                    string message = result.Doubts.Count == 0 ? "Text copied   ·   Review  ›" :
                        "Copied   ·   Check " + result.Doubts.Count + (result.Doubts.Count == 1 ? " word  ›" : " words  ›");
                    Show(new CopyPill(message, result.Doubts.Count > 0 ? 9500 : 4500, true), Cursor.Position, k => ReviewScan(result, id, item));
                }
            }
            catch (DllNotFoundException) { Notify("OCR needs Visual C++ x64. See Start Here.", 6000); }
            catch (System.IO.FileNotFoundException) { Notify("OCR data missing. Repair the installation.", 5500); }
            catch (System.IO.InvalidDataException) { Notify("Try a smaller screen selection.", 4200); }
            catch (Exception) { Notify("Screen text unavailable. Try a closer crop.", 4200); }
            finally { modal = false; readingScreen = false; }
        }
        private void ReviewScan(ScreenText result, uint id, Clip item)
        {
            Clear();
            if (closed || modal || id != clipboard.Version)
                return;
            modal = true;
            try
            {
                using (var review = new ScreenReview(result, Cursor.Position, DisplayInfo.At(Cursor.Position)))
                {
                    if (review.ShowDialog() != DialogResult.OK || closed)
                        return;
                    var text = review.Result;
                    if (string.IsNullOrWhiteSpace(text) || text.Length > TextTools.MaxChars || text.Contains("\0"))
                        return;
                    if (text == item.Text)
                    { Notify("Already copied"); return; }
                    var updated = new Clip(text);
                    var status = Write(updated, id, true);
                    if (status == ClipStatus.Ready)
                    {
                        board.Revise(item, updated);
                        UpdateTip();
                        copiedFrom = null;
                        Notify("Changes copied", 1650);
                    }
                    else
                        Notify(ClipboardRules.Explain(status));
                }
            }
            catch (Exception) { Notify("Review unavailable. Try copying again."); }
            finally { modal = false; }
        }
    }
}
