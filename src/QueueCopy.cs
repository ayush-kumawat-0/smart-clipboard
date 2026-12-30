using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using SmartClipboard.Core;
using SmartClipboard.UI;
using SmartClipboard.Windows;

namespace SmartClipboard
{
    internal sealed partial class TrayApp
    {
        private TaskCompletionSource<bool> adding;
        private string EmptyHint => options.QueueKey
            ? "Queue empty   ·   Add with " + options.Key(HotAction.Enqueue)
            : "Queue empty   ·   Choose + Queue after copying";

        // A click is tied to the exact clip shown, even if the clipboard
        // changes between mouse-down and mouse-up.
        private bool AddCurrent(Clip item, uint id, PasteTarget source)
        {
            if (closed)
                return false;
            if (item == null || current != item || id != version || clipboard.Version != id || job != null)
            { Notify("Copy changed. Select the item again."); return false; }
            if (!board.Enqueue(item))
            { Notify("Queue full. Save or clear it first."); return false; }
            UpdateTip();
            int pending = board.Line.Count - board.Position;
            ShowCopy(new CopyPill("Queued   ·   " + pending + " ready   ›", 2100, true),
                Cursor.Position, key => History(1, source));
            return true;
        }

        // The global shortcut requests exactly one fresh system copy. No
        // permanent copy mode, clipboard clearing, or fallback to old content.
        private async void CopyToQueue()
        {
            if (!options.QueueKey || adding != null || readingScreen || savingImage || checkingSelection ||
                menu.Visible || popup != null && !popup.Page.Passive)
                return;
            var source = new PasteTarget();
            if (!source.Current)
            { Notify("Select something in the source app first."); return; }
            var attempt = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            adding = attempt;
            Clear();
            bool added = false;
            try
            {
                char trigger = options.Letter(HotAction.Enqueue);
                uint initial = clipboard.Version;
                // Lift only the letter. Ctrl and Shift may stay down.
                for (int n = 0; n < 120 && (capturing || PasteTarget.TriggerDown(trigger)); ++n)
                {
                    if (closed || !source.Current || PasteTarget.EscapeDown || clipboard.Version != initial)
                        return;
                    await Task.Delay(12);
                }
                if (closed || modal || !source.Current || PasteTarget.EscapeDown)
                    return;
                if (capturing || clipboard.Version != initial || !source.CopySelection())
                { Notify("Copy unavailable. Try Ctrl + C, then + Queue."); return; }

                // Keep this window short. A later Ctrl+C must never satisfy a
                // failed request. Other applications' clipboard writes are ignored.
                var wait = System.Diagnostics.Stopwatch.StartNew();
                while (!closed && clipboard.Version == initial && wait.ElapsedMilliseconds < 550)
                {
                    if (!source.Current || PasteTarget.NewCopyGesture)
                        return;
                    await Task.Delay(12);
                }
                if (closed || modal || !source.Current || PasteTarget.NewCopyGesture)
                    return;
                uint fresh = clipboard.Version;
                if (fresh == initial || fresh == 0 || wait.ElapsedMilliseconds > 700 ||
                    !source.ProducedCopy(clipboard.Owner))
                { Notify("Nothing queued. Select text or use Ctrl + C, then + Queue.", 3900); return; }

                Clip item = null;
                uint actual = fresh;
                bool ValidSource() => !closed && !modal && !PasteTarget.NewCopyGesture &&
                    clipboard.Version == fresh && source.ProducedCopy(clipboard.Owner);
                ClipStatus status = ClipStatus.Busy;
                for (int i = 0; i < 8 && ValidSource(); ++i)
                {
                    status = await Task.Run(() => clipboard.Read(fresh, out item, out actual));
                    if (status != ClipStatus.Busy)
                        break;
                    await Task.Delay(12 + 9 * i);
                }
                if (closed)
                    return;
                if (status != ClipStatus.Ready || item == null || actual != clipboard.Version ||
                    !source.ProducedCopy(clipboard.Owner) || PasteTarget.NewCopyGesture || modal)
                {
                    if (source.Current && !PasteTarget.EscapeDown)
                        Notify("Nothing queued. Check your selection or use + Queue.");
                    return;
                }

                restore.Stop();
                backup = null;
                current = item;
                version = actual;
                copiedFrom = source;
                revisions.Handled(actual);
                board.Record(item);
                UpdateTip();
                added = AddCurrent(item, actual, source);
            }
            catch (Exception)
            {
                if (!closed)
                    Notify("Could not queue this copy. Try + Queue.");
            }
            finally
            {
                adding = null;
                if (!closed)
                {
                    BindPaste();
                    if (clipboard.Version != version)
                        Notice();
                }
                attempt.TrySetResult(added);
            }
        }
    }
}
