using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;
using System.Threading.Tasks;
using Microsoft.Win32;
using SmartClipboard.Core;
using SmartClipboard.UI;
using SmartClipboard.Windows;

namespace SmartClipboard
{
    internal sealed partial class TrayApp : ApplicationContext
    {
        private readonly Board board = new Board();
        private readonly NativeClipboard clipboard = new NativeClipboard();
        private readonly ClipboardRules revisions;
        private readonly NotifyIcon tray;
        private readonly Icon icon;
        private readonly Stream iconStream;
        private readonly ContextMenuStrip menu = new ContextMenuStrip();
        private readonly Timer settle = new Timer { Interval = 15 }, expiry = new Timer { Interval = 5000 }, dispatch = new Timer { Interval = 16 }, restore = new Timer { Interval = 680 }, rebind = new Timer { Interval = 65 };
        private FloatingLayer popup;
        private readonly System.Diagnostics.Stopwatch sinceCopy = new System.Diagnostics.Stopwatch();
        private Clip current, backup;
        private uint version, restoreAt;
        private int retries, restoreAttempts;
        private bool closed, shelfUnavailable, bindWarning, shortcutWarning, capturing, savingImage, savingGroups, checkingSelection;
        private PasteTarget copiedFrom, lastTarget, historyTarget;
        private bool writing, dispatching;
        private Job job;
        private readonly System.Diagnostics.Stopwatch sinceQueuePaste = new System.Diagnostics.Stopwatch();
        private bool startingQueue;
        private int startingTaps;
        private PasteTarget startingTarget;
        private const int QueueGapMs = 110;
        private sealed class Job
        {
            internal Clip Item;
            internal bool Current, Rich, Queue;
            internal string Selection;
            internal PasteTarget Target;
            internal uint Expected;
            internal int Wait, Extra;
            internal bool Delivered;
            internal uint SentVersion;
        }

        internal TrayApp(bool startup)
        {
            revisions = new ClipboardRules(clipboard.Version);
            version = clipboard.Version;
            board.QueueIdle = TimeSpan.FromSeconds(Preferences.QueueSeconds[options.TimeoutIndex]);
            try
            {
                int minutes = Convert.ToInt32(Registry.GetValue(Pref, "Minutes", 15));
                if (Board.HistoryMinutes.Contains(minutes))
                    board.Lifetime = TimeSpan.FromMinutes(minutes);
                else if (minutes > 60)
                    board.Lifetime = TimeSpan.FromHours(1);
            }
            catch (Exception) { /* Session settings still work. */ }
            iconStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Tray.ico");
            icon = new Icon(iconStream, SystemInformation.SmallIconSize);
            tray = new NotifyIcon { Icon = icon, Text = "Smart Clipboard", ContextMenuStrip = menu };
            tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) History(0, new PasteTarget()); };
            SetupMenu();
            settle.Tick += (s, e) => Capture();
            dispatch.Tick += (s, e) => Dispatch();
            expiry.Tick += (s, e) => Expire();
            restore.Tick += (s, e) => Restore();
            rebind.Tick += (s, e) => { rebind.Stop(); BindPaste(); };
            clipboard.Changed += Notice;
            clipboard.Command += Command;
            RegisterKeys();
            UpdateTip();
            tray.Visible = true;
            expiry.Start();
            var saved = Task.Run(() => Shelf.Load().ToArray());
            loading.Tick += (s, e) =>
            {
                if (saved == null || !saved.IsCompleted)
                    return;
                loading.Stop();
                if (saved.Status == TaskStatus.RanToCompletion)
                {
                    board.Saved.AddRange(saved.Result);
                    if (popup?.Page is HistoryScene)
                        popup.Redraw();
                }
                else
                {
                    _ = saved.Exception;
                    shelfUnavailable = true;
                    if (popup == null || popup.Page.Passive)
                        Notify("Saved groups could not be unlocked.", 4100);
                }
                saved = null;
            };
            loading.Start();
            if (shortcutWarning)
                Notify(busyKey + " is busy. Open tray settings.", 4200);
            else if (!startup)
                Notify("Ready   ·   " + options.Key(HotAction.History) + " for history", 3800);
        }

        private readonly Timer loading = new Timer { Interval = 145 };
        private const string Pref = Preferences.Path;
        private void SetupMenu()
        {
            menu.Renderer = new TrayRenderer();
            menu.BackColor = Art.Paper;
            menu.ForeColor = Art.Ink;
            var login = new ToolStripMenuItem("Start at sign-in");
            var state = new ToolStripMenuItem("Smart Clipboard  ·  1.0.4") { Enabled = false };
            menu.Items.Add(state);
            var history = menu.Items.Add("Clipboard history", null, (s, e) => History(0, lastTarget));
            menu.Items.Add("Paste queue", null, (s, e) => History(1, lastTarget));
            menu.Items.Add("Text tools", null, (s, e) => OpenCurrent());
            var screen = menu.Items.Add("Copy screen text", null, (s, e) => CopyScreen());
            var review = menu.Items.Add("Review last scan", null, (s, e) => ReviewScan());
            menu.Items.Add(new ToolStripSeparator());
            var windows = new ToolStripMenuItem("Use Windows paste");
            windows.Click += (s, e) =>
            {
                options.Plain = !options.Plain;
                if (!options.Plain && backup != null)
                    Restore();
                BindPaste();
                string message = options.Plain ? "Smart paste on   ·   Plain text first" : "Windows handles Ctrl + V";
                Notify(bindWarning ? "Check paste shortcuts in Settings." :
                    options.Store() ? message : "Mode changed until you quit.");
            };
            menu.Items.Add(windows);
            menu.Items.Add("Shortcut guide", null, (s, e) => Shortcuts());
            menu.Items.Add("Settings", null, (s, e) => Settings());
            menu.Items.Add(login);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Quit", null, (s, e) => { if (savingImage || savingGroups) Notify("Finishing a save. Quit again in a moment."); else ExitThread(); });
            foreach (ToolStripItem item in menu.Items)
                if (item is ToolStripMenuItem)
                    item.Padding = new Padding(4, 5, 8, 5);
            menu.Opening += (s, e) =>
            {
                if (modal)
                { e.Cancel = true; return; }
                lastTarget = new PasteTarget();
                Clear();
                history.Text = "Clipboard history       " + options.Key(HotAction.History);
                screen.Text = "Copy screen text       " + options.Key(HotAction.Screen);
                Expire();
                review.Enabled = scan != null && !readingScreen && !writing;
                windows.Checked = !options.Plain;
                windows.Enabled = !writing && job == null && !dispatching;
                login.Enabled = StartAtLogin.TryRead(out bool enabled);
                login.Checked = enabled;
                state.Text = bindWarning || shortcutWarning ? "Shortcut in use by another app" : shelfUnavailable ? "Saved groups unavailable" : "Smart Clipboard  ·  1.0.4";
            };
            login.Click += (s, e) =>
            {
                if (!StartAtLogin.TryChange(!login.Checked))
                    Notify("Cannot change startup");
                else
                    Notify(login.Checked ? "Start at sign-in off" : "Start at sign-in on");
            };
        }

        private void UpdateTip()
        {
            if (scan != null && !board.Recent.Contains(scan))
            { scan = null; lastScan = null; }
            var tip = "Smart Clipboard   ·   " + board.Recent.Count + " recent   ·   " + (board.Line.Count - board.Position) + " queued";
            if (tray.Text != tip)
                tray.Text = tip;
        }
        private void Expire()
        {
            int beforeRecent = board.Recent.Count, beforeQueue = board.Line.Count;
            if (!board.Expire(DateTime.UtcNow))
                return;
            if (popup?.Page is HistoryScene panel)
            {
                panel.RefreshExpired(beforeRecent, beforeQueue);
                popup.Redraw();
            }
            UpdateTip();
        }
        private async Task<bool> Save(List<SavedGroup> groups)
        {
            if (shelfUnavailable || loading.Enabled || savingGroups || closed)
                return false;
            savingGroups = true;
            try
            {
                await Task.Run(() => Shelf.Store(groups));
                return !closed;
            }
            catch (Exception) { return false; }
            finally { savingGroups = false; }
        }

        private void Notice()
        {
            if (closed)
                return;
            // A new clipboard owner may have copied a file or a protected field.
            // Release the previous copy's paste shortcuts while we find out.
            if (!clipboard.OwnsContent && clipboard.Version != version)
            {
                clipboard.Bind(HotAction.Plain, false);
                clipboard.Bind(HotAction.Original, false);
                // Begin the off-thread snapshot now, before another quick copy
                // can replace it. Retain the timer for contention and coalescing.
                if (!capturing && !writing && !dispatching && revisions.IsNew(clipboard.Version))
                {
                    retries = 0;
                    Capture();
                    return;
                }
            }
            retries = 0;
            settle.Interval = 15;
            if (!settle.Enabled)
                settle.Start();
        }
        private async void Capture()
        {
            settle.Stop();
            if (capturing || closed || adding != null)
                return;
            uint seq = clipboard.Version;
            if (!revisions.IsNew(seq))
                return;
            if (clipboard.OwnsContent)
            {
                // A synthesized format may advance the sequence for our own data.
                if (backup != null && restoreAt == version)
                    restoreAt = seq;
                revisions.Handled(seq);
                version = seq;
                return;
            }
            restore.Stop();
            backup = null;
            // Delayed clipboard providers may take a while to render large images.
            // Only one read is in flight. Do not apply stale content to a new copy.
            capturing = true;
            var source = new PasteTarget();
            Clip clip = null;
            uint actual = seq;
            ClipStatus status;
            try
            { status = await Task.Run(() => clipboard.Read(seq, out clip, out actual)); }
            catch (Exception) { status = ClipStatus.Failed; }
            finally { capturing = false; }
            if (closed)
                return;
            if (clipboard.Version != actual || !revisions.IsNew(actual))
            {
                // A newer Ctrl+C can arrive while a completed read is returning to
                // the UI. Retain that completed copy without promoting it to current.
                if (status == ClipStatus.Ready && actual == seq && version != actual &&
                    revisions.IsNew(actual) && !clipboard.OwnsContent)
                {
                    if (popup?.Page is HistoryScene)
                        Clear();
                    board.Record(clip);
                    revisions.Handled(actual);
                    UpdateTip();
                }
                Notice();
                return;
            }
            if ((status == ClipStatus.Busy || status == ClipStatus.Changed) && ++retries < 10)
            {
                settle.Interval = Math.Min(125, 12 * retries);
                settle.Start();
                return;
            }
            settle.Interval = 15;
            version = actual;
            revisions.Handled(actual);
            current = status == ClipStatus.Ready ? clip : null;
            copiedFrom = source;
            Clear();
            BindPaste();
            if (current == null)
                return;
            board.Record(current);
            UpdateTip();
            if (current.IsText && options.Button && !modal && !menu.Visible)
            {
                var held = current;
                var id = version;
                var target = copiedFrom;
                ShowCopy(new CopyPill(), Cursor.Position, key =>
                {
                    if (key == "enqueue")
                    { AddCurrent(held, id, target); return; }
                    if (key == "open")
                        Wheel(held, id, target, Cursor.Position);
                });
            }
        }
        private void BindPaste()
        {
            if (closed)
                return;
            bool smart = options.Plain && !modal && clipboard.Version == version;
            bool standard = clipboard.Bind(HotAction.Plain, !rebind.Enabled && PastePlan.Intercept(HotAction.Plain, smart, current));
            bool original = clipboard.Bind(HotAction.Original, PastePlan.Intercept(HotAction.Original, smart, current));
            if ((!standard || !original) && !bindWarning)
                Notify("Paste shortcut in use. Check tray.", 3500);
            bindWarning = !standard || !original;
        }
        private async void OpenCurrent()
        {
            if (current != null && current.IsText && version == clipboard.Version)
            { Wheel(current, version, copiedFrom, Cursor.Position); return; }
            uint expected = clipboard.Version, id = expected;
            Clip item = null;
            var status = await PastePlan.Retry(() => clipboard.Read(expected, out item, out id),
                () => !closed && popup == null && clipboard.Version == expected);
            if (closed || popup != null)
                return;
            if (status == ClipStatus.Ready && item.IsText)
                Wheel(item, id, copiedFrom, Cursor.Position);
            else
                Notify(ClipboardRules.Explain(status == ClipStatus.Ready ? ClipStatus.Skipped : status));
        }
        private void History(int tab, PasteTarget target)
        {
            if (modal || closed)
                return;
            Expire();
            if (popup?.Page is HistoryScene)
            { Clear(); return; }
            historyTarget = target;
            var panel = new HistoryScene(board, tab);
            panel.WriteGroups = Save;
            panel.NextKey = options.Key(HotAction.Next);
            panel.AddKey = options.QueueKey ? options.Key(HotAction.Enqueue) : "+ Queue";
            panel.IdleLabel = Preferences.QueueLabels[options.TimeoutIndex];
            panel.LifetimeChanged = () =>
            {
                try
                { Registry.SetValue(Pref, "Minutes", (int)board.Lifetime.TotalMinutes); }
                catch (Exception) { Notify("Timer set for this session only."); }
            };
            Show(panel, Cursor.Position, key =>
            {
                if (key == "copy-one")
                { Copy(panel.Picked.Single(), clipboard.Version); return; }
                if (key == "next")
                { PasteNext(target, true); return; }
                Clip item = key == "combine" ? Board.Combine(panel.Picked) : key.StartsWith("go", StringComparison.Ordinal) ? panel.RowAt(int.Parse(key.Substring(2))) : null;
                if (item != null)
                    Begin(new Job { Target = target, Expected = clipboard.Version, Item = item }, true);
            });
        }

        private async void Copy(Clip item, uint expected)
        {
            Clear();
            var status = await TryWrite(item, expected, true, () => popup == null);
            if (closed || popup != null)
                return;
            if (status == ClipStatus.Ready)
            { copiedFrom = null; Notify("Copied", 1250); }
            else
                Notify(ClipboardRules.Explain(status));
        }
        private async Task<ClipStatus> TryWrite(Clip item, uint expected, bool rich, Func<bool> allowed)
        {
            if (writing || closed)
                return ClipStatus.Changed;
            writing = true;
            try
            {
                return await PastePlan.Retry(() => Write(item, expected, rich),
                    () => !closed && expected == clipboard.Version && allowed());
            }
            finally { writing = false; }
        }
        private ClipStatus Write(Clip item, uint expected, bool rich)
        {
            var result = clipboard.Write(expected, item, rich, out uint seq);
            if (result == ClipStatus.Ready)
            {
                restore.Stop();
                backup = null;
                current = item;
                version = seq;
                revisions.Handled(seq);
                BindPaste();
            }
            else if (result == ClipStatus.Failed)
            {
                // A partial SetClipboardData failure invalidates the cached formats.
                current = backup = null;
                restore.Stop();
                BindPaste();
            }
            return result;
        }
        private void Restore()
        {
            restore.Stop();
            if (!closed && (job != null || writing || dispatching || adding != null))
            { restore.Start(); return; }
            var item = backup;
            if (item != null && PastePlan.RestoreAllowed(restoreAt, clipboard.Version, clipboard.OwnsContent))
            {
                var status = Write(item, restoreAt, true);
                if (status == ClipStatus.Busy && !closed && ++restoreAttempts < 4)
                { restore.Start(); return; }
                if (status != ClipStatus.Ready && version == clipboard.Version && clipboard.OwnsContent)
                {
                    current = new Clip(item.Text);
                    BindPaste();
                }
            }
            backup = null;
        }
        private async void Command(HotAction key)
        {
            if (closed || modal)
                return;
            if (adding != null)
            {
                if (key != HotAction.Next)
                    return;
                var destination = new PasteTarget();
                if (!await adding.Task || closed || modal || !destination.Current)
                    return;
            }
            if (key == HotAction.Next && job != null && job.Queue)
            {
                if (!savingImage && job.Target.Current && job.Extra + 1 < board.Line.Count - board.Position)
                    ++job.Extra;
                return;
            }
            if (startingQueue)
            {
                if (key == HotAction.Next && startingTarget.Current && startingTaps < Board.Limit - 1)
                    ++startingTaps;
                return;
            }
            if (writing || dispatching || job != null)
                return;
            if (key == HotAction.Enqueue)
            { CopyToQueue(); return; }
            if (key == HotAction.Screen)
            { CopyScreen(); return; }
            if (key == HotAction.Next && popup?.Page is HistoryScene panel && panel.CanPasteNext)
            { PasteNext(historyTarget, true); return; }
            var target = new PasteTarget();
            uint requested = clipboard.Version;
            int extra = 0;
            if (requested != version)
            {
                bool next = key == HotAction.Next;
                if (next)
                {
                    startingTarget = target;
                    startingQueue = true;
                    startingTaps = 0;
                }
                try
                {
                    Capture();
                    for (int n = 0; n < 55 && !closed && version != requested && clipboard.Version == requested; n++)
                        await Task.Delay(15);
                    if (closed || modal || !target.Current)
                        return;
                    if (requested != clipboard.Version || version != requested)
                    { Notify("Clipboard changed. Try again."); return; }
                    if (next)
                        extra = startingTaps;
                }
                finally
                {
                    if (next)
                    { startingTarget = null; startingQueue = false; }
                }
            }
            if (key == HotAction.History)
            { History(0, target); return; }
            if (popup != null && !popup.Page.Passive)
                return;
            if (key == HotAction.Next)
            { PasteNext(target, false, extra); return; }
            if (key != HotAction.Original && key != HotAction.Plain)
                return;
            if (current == null || version != clipboard.Version)
            { Notify("Clipboard changed. Paste again."); return; }
            Begin(new Job { Target = target, Expected = version, Current = true, Item = current, Rich = key == HotAction.Original }, false);
        }
        private void PasteNext(PasteTarget target, bool returnFocus, int extra = 0)
        {
            Expire();
            if (board.Next == null)
            { Notify(board.Line.Count == 0 ? EmptyHint : "Queue complete. Restart in Queue."); return; }
            Begin(new Job { Target = target, Expected = clipboard.Version, Item = board.Next, Queue = true, Extra = Math.Min(extra, board.Line.Count - board.Position - 1) }, returnFocus);
        }
        private void OfferCopy(Job request)
        {
            if (closed)
                return;
            if (request.Expected != clipboard.Version)
            { Notify("New copy detected. Paste cancelled."); return; }
            if (request.Current)
            { Notify("Focus the destination and try again."); return; }
            string message = request.Selection == null ? "No editor focused   ·   Copy instead  ›" :
                "Can't replace here   ·   Copy result  ›";
            Show(new CopyPill(message, 7800, true), Cursor.Position, key => Copy(request.Item, request.Expected));
        }
        private void Begin(Job request, bool returnFocus)
        {
            if (job != null || checkingSelection || savingImage || writing || dispatching)
                return;
            Clear();
            if (returnFocus && (request.Target == null || !request.Target.ReturnFocus()))
            { OfferCopy(request); return; }
            job = request;
            dispatch.Start();
        }
        private async void Dispatch()
        {
            var j = job;
            if (j == null)
            { dispatch.Stop(); return; }
            if (dispatching)
                return;
            if (j.Queue && sinceQueuePaste.IsRunning && sinceQueuePaste.ElapsedMilliseconds < QueueGapMs)
                return;
            if (++j.Wait < 125 && (WaitingFor(j) || (j.Wait < 6 && !j.Target.Current)))
                return;
            dispatch.Stop();
            dispatching = true;
            try { await DispatchReady(j); }
            finally
            {
                dispatching = false;
                job = null;
                // A press arriving while the clipboard was locked is still one
                // explicit request. Never forward pending taps to another window.
                if (!closed && !modal && j.Queue && j.Delivered && j.Extra > 0 && board.Next != null &&
                    j.Target.Current && clipboard.Version == j.SentVersion)
                    PasteNext(j.Target, false, j.Extra - 1);
            }
        }
        private bool WaitingFor(Job j) => PasteTarget.WaitingFor(j.Queue, options.Letter(HotAction.Next));
        private async Task DispatchReady(Job j)
        {
            if (WaitingFor(j))
            { Notify(j.Queue ? "Lift " + options.Letter(HotAction.Next) + " between taps." : "Release the keys and try again."); return; }
            if (!j.Target.Current)
            { OfferCopy(j); return; }
            if (j.Expected != clipboard.Version)
            { Notify("Copy changed. Paste cancelled."); return; }
            if (j.Queue && (board.ExpireQueue(DateTime.UtcNow) || board.Next != j.Item))
            { UpdateTip(); Notify("Queue changed. Check Queue."); return; }
            if (j.Selection != null)
            {
                checkingSelection = true;
                var check = Task.Run(() => j.Target.SelectionEquals(j.Selection));
                bool valid;
                try
                { valid = await Task.WhenAny(check, Task.Delay(1100)) == check && check.Result; }
                catch (Exception) { valid = false; }
                finally { checkingSelection = false; }
                if (closed)
                    return;
                if (!valid || j.Expected != clipboard.Version || !j.Target.Current || PasteTarget.Waiting)
                { OfferCopy(j); return; }
            }
            var mode = PastePlan.Choose(j.Item, j.Current, j.Rich, j.Target.FolderView);
            if (mode == PasteMode.Folder)
            {
                string path = j.Target.Folder();
                if (path == null)
                {
                    using (var choose = new FolderBrowserDialog { Description = "Choose where to paste this image" })
                    {
                        if (choose.ShowDialog() != DialogResult.OK)
                            return;
                        path = choose.SelectedPath;
                    }
                }
                if (j.Expected != clipboard.Version)
                { Notify("Copy changed. Paste cancelled."); return; }
                if (j.Queue && board.Next != j.Item)
                { Notify("Queue changed. Try again."); return; }
                savingImage = true;
                try
                {
                    await Task.Run(() => Images.Save(j.Item, path, DateTime.Now));
                    if (!closed)
                        Finish(j, "PNG saved");
                }
                catch (Exception) { Notify("Could not save the image here."); }
                finally { savingImage = false; }
                return;
            }
            if (!j.Target.Current)
            { Notify("Focus changed. Paste cancelled."); return; }
            uint expected = j.Expected;
            // Direct plain-text and image pastes need no clipboard rewrite.
            bool needsWrite = mode == PasteMode.Plain ? backup == null :
                mode == PasteMode.Selected ? current != j.Item || j.Item.Rich || expected != version :
                j.Rich && backup != null;
            if (needsWrite)
            {
                var status = await TryWrite(j.Item, expected, j.Rich, () =>
                    j.Target.Current && (j.Queue ? !PasteTarget.OtherModifiers && !board.ExpireQueue(DateTime.UtcNow) && board.Next == j.Item : !PasteTarget.Waiting));
                if (closed)
                    return;
                if (status != ClipStatus.Ready)
                {
                    if (!j.Target.Current || WaitingFor(j))
                        Notify("Focus changed. Paste cancelled.");
                    else if (j.Queue && board.Next != j.Item)
                        Notify("Queue changed. Try again.");
                    else
                        Notify(ClipboardRules.Explain(status));
                    return;
                }
                expected = version;
                if (mode == PasteMode.Plain)
                {
                    backup = j.Item;
                    restoreAt = version;
                    restoreAttempts = 0;
                }
                else if (!j.Current && j.Item.Rich)
                { current = new Clip(j.Item.Text); BindPaste(); }
                if (!j.Current)
                    copiedFrom = null;
            }
            if (backup != null)
            { restore.Stop(); restore.Start(); }
            if (expected != clipboard.Version)
            { Notify("Copy changed. Paste cancelled."); return; }
            if (j.Queue && (board.ExpireQueue(DateTime.UtcNow) || board.Next != j.Item))
            { UpdateTip(); Notify("Queue changed. Check Queue."); return; }
            // Another hotkey may still be down after a delayed clipboard write.
            if (j.Queue)
            {
                for (int i = 0; i < 100 && !closed && j.Target.Current && expected == clipboard.Version && WaitingFor(j); ++i)
                    await Task.Delay(12);
                if (closed)
                    return;
                if (!j.Target.Current || board.ExpireQueue(DateTime.UtcNow) || board.Next != j.Item || expected != clipboard.Version || WaitingFor(j))
                { Notify("Queue paused. Check the destination."); return; }
            }
            if (!clipboard.Bind(HotAction.Plain, false))
            { Notify("Can't release Ctrl + V. Try Windows paste."); return; }
            // Do not intercept the one paste we generate. Never retry SendInput.
            rebind.Stop();
            rebind.Start();
            if (expected != clipboard.Version)
            { Notify("Copy changed. Paste cancelled."); return; }
            if (!j.Target.SendPaste(j.Queue, options.Letter(HotAction.Next)))
            {
                Notify(j.Queue ? "Paste blocked. Queue position kept." :
                    "Paste blocked. Try right-click Paste.", 3900);
                return;
            }
            if (j.Queue)
            {
                j.SentVersion = expected;
                j.Delivered = true;
                sinceQueuePaste.Restart();
            }
            Finish(j, j.Selection == null ? null : "Replacement sent");
        }
        private void Finish(Job j, string message)
        {
            if (j.Queue)
            {
                board.Advance(j.Item);
                UpdateTip();
                if (j.Extra > 0 && board.Next != null && j.Delivered)
                    return;
                if (board.Position > 0 && (popup == null || popup.Page.Passive))
                    Show(new CopyPill(board.Position, board.Line.Count), Cursor.Position, key => Clear());
                return;
            }
            if (message != null && (popup == null || popup.Page.Passive))
                Notify(message, 1350);
        }

        private void ShowCopy(CopyPill pill, Point at, Action<string> action)
        {
            long gap = sinceCopy.IsRunning ? sinceCopy.ElapsedMilliseconds : -1;
            sinceCopy.Restart();
            // A slow clipboard provider may return during the next selection.
            if (Control.MouseButtons != MouseButtons.None)
            { Clear(); return; }
            Show(pill.AfterCopy(gap), at, action);
        }
        private void Show(Scene page, Point at, Action<string> action)
        {
            Clear();
            var next = new FloatingLayer(at, page, action, options.Motion);
            popup = next;
            next.FormClosed += (s, e) => { if (popup == next) popup = null; UpdateTip(); };
            next.Show();
        }
        private void Notify(string message, int duration = 2600)
        {
            if (!closed)
                Show(new CopyPill(message, duration), Cursor.Position, key => Clear());
        }
        private void Clear()
        {
            var old = popup;
            popup = null;
            if (old != null && !old.IsDisposed)
                old.Close();
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing && !closed)
            {
                closed = true;
                Clear();
                Restore();
                tray.Visible = false;
                clipboard.Dispose();
                foreach (var timer in new[] { settle, expiry, dispatch, restore, rebind, loading })
                    timer.Dispose();
                menu.Dispose();
                tray.Dispose();
                icon.Dispose();
                iconStream.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
