using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows.Forms;
using SmartClipboard.Core;
using static SmartClipboard.UI.Art;

namespace SmartClipboard.UI
{
    internal sealed class HistoryScene : Scene, IDisposable
    {
        private const int Rows = 5, Top = 126, Row = 55;
        internal readonly Board Model;
        internal int Tab { get; private set; }
        private int first, oldTab, change = -300, focus = -1;
        private SavedGroup group;
        private readonly List<int> selections = new List<int>();
        private string confirm = "", error = "";
        private int sheetStart = -300, selectedAt = -300, selectedIndex = -1;
        internal string Draft = "";
        internal bool Typing { get; private set; }
        internal bool ListSaved => Tab == 2 && group == null;
        private bool Queue => Tab == 1;
        internal bool CanPasteNext => Queue && !Typing && !saving && confirm == "";
        private IList<Clip> Contents => group != null ? (IList<Clip>)group.Items : Queue ? Model.Line : Model.Recent;
        private int Count => ListSaved ? Model.Saved.Count : Contents.Count;
        internal Clip RowAt(int i) => Contents[i];
        internal List<Clip> Picked => selections.Select(i => Contents[i]).ToList();
        internal HistoryScene(Board model, int tab = 0) : base(454, 500)
        {
            Model = model;
            Tab = oldTab = tab;
            if (Queue)
                RevealNext();
        }
        internal override string Accessible => "Clipboard. Recent, queue and saved clips. Use arrows to move, space to select and Enter to paste.";
        private void RevealNext() { first = Math.Max(0, Math.Min(Model.Position - 1, Model.Line.Count - Rows)); }
        internal void Switch(int tab)
        {
            group = null;
            oldTab = Tab;
            Tab = tab;
            focus = -1;
            first = 0;
            selections.Clear();
            Hot = "";
            error = confirm = "";
            Typing = false;
            if (Queue)
                RevealNext();
            MotionEnd = Time + 148;
            change = Time;
        }
        internal override void Scroll(int direction)
        {
            first = Math.Max(0, Math.Min(Count - Rows, first + direction));
            Hot = "";
            focus = -1;
        }
        internal override bool Character(char c)
        {
            if (saving || !Typing || char.IsControl(c))
                return false;
            if (Draft.Length < 32)
            {
                if (char.IsHighSurrogate(c) && Draft.Length == 31)
                    return true;
                if (char.IsLowSurrogate(c) && (Draft.Length == 0 || !char.IsHighSurrogate(Draft[Draft.Length - 1])))
                    return true;
                Draft += c;
                error = "";
            }
            return true;
        }
        internal override string Key(Keys k)
        {
            if (saving)
                return k == Keys.Escape ? "close" : "";
            if (Typing)
            {
                if (k == Keys.Escape)
                    return "cancel";
                if (k == Keys.Back && Draft.Length > 0)
                {
                    int skip = Draft.Length >= 2 && char.IsSurrogatePair(Draft, Draft.Length - 2) ? 2 : 1;
                    Draft = Draft.Substring(0, Draft.Length - skip);
                }
                return k == Keys.Enter ? "store" : "";
            }
            if (confirm != "")
                return k == Keys.Escape ? "cancel" : k == Keys.Enter ? "yes" : base.Key(k);
            if (k == Keys.Escape && group != null)
                return "tab2";
            if (k == Keys.Left || k == Keys.Right)
                return "tab" + ((Tab + (k == Keys.Right ? 1 : 2)) % 3);
            if ((k == Keys.Down || k == Keys.Up) && Count > 0)
            {
                focus = focus < 0 ? first : Math.Min(Count - 1, Math.Max(0, focus + (k == Keys.Up ? -1 : 1)));
                first = Math.Max(focus - Rows + 1, Math.Min(first, focus));
                Hover("row" + focus, Time);
                return "";
            }
            if (k == Keys.Enter && Hot.StartsWith("row", StringComparison.Ordinal) && !ListSaved)
                return "go" + Hot.Substring(3);
            return base.Key(k);
        }
        internal Func<List<SavedGroup>, bool> Persist { get; set; }
        internal Func<List<SavedGroup>, Task<bool>> WriteGroups;
        private bool saving;
        private async void Commit(List<SavedGroup> updated)
        {
            saving = true;
            bool ok;
            try
            { ok = await WriteGroups(updated); }
            catch (Exception) { ok = false; }
            saving = false;
            // The window might have closed while the write was pending.
            if (ok)
            { Model.Saved.Clear(); Model.Saved.AddRange(updated); Switch(2); }
            else
                error = "Save failed. Check space and the 32 MB limit.";
            if (!disposed)
                Invalidate?.Invoke();
        }
        internal Action LifetimeChanged;
        private bool Save(List<SavedGroup> newGroups)
        {
            if (WriteGroups != null)
            { Commit(newGroups); return false; }
            if (Persist == null || !Persist(newGroups))
            { error = "Cannot save. Check free space and the 32 MB limit."; return false; }
            Model.Saved.Clear();
            Model.Saved.AddRange(newGroups);
            return true;
        }
        // Never act on a row index from before an expiry. A change in a
        // different tab should not dismiss a group or interrupt a name edit.
        internal bool RefreshExpired(int oldRecent, int oldQueue)
        {
            if (saving || !(Tab == 0 && oldRecent != Model.Recent.Count ||
                Queue && oldQueue != Model.Line.Count))
                return false;
            Switch(Tab);
            if (!Queue || Model.Line.Count > 0)
                error = Queue ? "Queue updated. Check the next item." : "Recent clips updated. Select again.";
            return true;
        }
        internal override bool Activate(string key)
        {
            if (saving)
                return true;
            int oldRecent = Model.Recent.Count, oldQueue = Model.Line.Count;
            if (Model.Expire(DateTime.UtcNow) && RefreshExpired(oldRecent, oldQueue))
                return true;
            error = "";
            if (key == "cancel")
            { Typing = false; confirm = ""; Hot = ""; MotionEnd = Time + 148; change = Time; oldTab = Tab; return true; }
            if (key == "yes")
            {
                string task = confirm;
                confirm = "";
                if (task == "delete")
                {
                    var next = Model.Saved.ToList();
                    next.Remove(group);
                    if (Save(next))
                        Switch(2);
                }
                else if (task == "clear" && Queue)
                { Model.Reset(); Switch(1); }
                else if (task == "clear")
                { Model.ClearHistory(); Switch(0); }
                return true;
            }
            if (Typing)
            {
                if (key == "store")
                {
                    if (Draft.Trim().Length == 0)
                    { error = "Enter a name first."; return true; }
                    var list = Model.Saved.ToList();
                    if (list.Any(c => string.Equals(c.Name, Draft.Trim(), StringComparison.OrdinalIgnoreCase)))
                    { error = "That name is already in use."; return true; }
                    list.Insert(0, new SavedGroup(Queue, Draft, Queue ? Model.Line : Picked));
                    if (Save(list))
                        Switch(2);
                }
                return true;
            }
            if (confirm != "")
                return true;
            if (key.StartsWith("tab", StringComparison.Ordinal))
            { Switch(key[3] - '0'); return true; }
            if (key == "delete" || key == "clear")
            { confirm = key; Hot = ""; sheetStart = Time; MotionEnd = Time + 230; return true; }
            if (key == "save" && (Queue ? Model.Line.Count > 0 : selections.Count > 0))
            { Typing = true; Draft = ""; Hot = ""; sheetStart = Time; MotionEnd = Time + 230; return true; }
            if (key == "restart")
            { Model.Restart(); RevealNext(); return true; }
            if (key == "skip")
            { Model.Advance(Model.Next); RevealNext(); return true; }
            if (key == "life")
            {
                int i = Array.IndexOf(Board.HistoryMinutes, (int)Model.Lifetime.TotalMinutes);
                Model.Lifetime = TimeSpan.FromMinutes(Board.HistoryMinutes[(i + 1) % Board.HistoryMinutes.Length]);
                Model.Expire(DateTime.UtcNow);
                LifetimeChanged?.Invoke();
                Switch(0);
                return true;
            }
            if (key == "make" || key == "load")
            {
                if (!Model.Load(key == "make" ? (IEnumerable<Clip>)Picked : group.Items))
                    error = "The queue is too large.";
                else
                    Switch(1);
                return true;
            }
            if (key == "combine" && Board.Combine(Picked) == null)
            { error = "Select text only, up to 250,000 characters."; return true; }
            if (key.StartsWith("row", StringComparison.Ordinal))
            {
                int i = int.Parse(key.Substring(3));
                focus = i;
                if (ListSaved)
                {
                    group = Model.Saved[i];
                    focus = -1;
                    Hot = "";
                    first = 0;
                    MotionEnd = Time + 148;
                    change = Time;
                    oldTab = Tab;
                }
                else if (Queue)
                { focus = i; }
                else if (!selections.Remove(i))
                { selections.Add(i); selectedIndex = i; selectedAt = Time; MotionEnd = Time + 130; }
                return true;
            }
            if (key.StartsWith("up", StringComparison.Ordinal) || key.StartsWith("dn", StringComparison.Ordinal))
            {
                int i = int.Parse(key.Substring(2)), delta = key[0] == 'u' ? -1 : 1;
                Model.Move(i, delta);
                focus = i + delta;
                first = Math.Max(focus - Rows + 1, Math.Min(first, focus));
                return true;
            }
            return false;
        }
        private readonly Dictionary<Clip, Bitmap> images = new Dictionary<Clip, Bitmap>();
        internal Action Invalidate;
        internal string NextKey = "Ctrl + Alt + V", AddKey = "Ctrl + Shift + C", IdleLabel = "2 min";
        private bool disposed;
        private static readonly System.Threading.SemaphoreSlim decoder = new System.Threading.SemaphoreSlim(1);
        private async void StartThumbnail(Clip item)
        {
            Bitmap b = null;
            await decoder.WaitAsync();
            try
            {
                if (disposed)
                    return;
                b = await Task.Run(() => Images.Thumbnail(item));
            }
            catch (Exception) { /* Keep the image icon when a codec cannot read this format. */ }
            finally { decoder.Release(); }
            if (disposed)
            { b?.Dispose(); return; }
            images[item] = b;
            Invalidate?.Invoke();
        }
        public void Dispose()
        {
            disposed = true;
            Invalidate = null;
            foreach (var b in images.Values)
                b?.Dispose();
            images.Clear();
        }
        private bool DrawMiniature(Graphics g, Clip c, float y)
        {
            if (c == null || c.Kind != Kind.Image)
                return false;
            if (!images.TryGetValue(c, out Bitmap mini))
            {
                images[c] = null;
                if (Invalidate != null)
                    StartThumbnail(c);
            }
            if (mini == null)
                return false;
            float w = mini.Width * .45f, h = mini.Height * .45f;
            var state = g.Save();
            using (var shape = Round(39, y + 9, 33, 33, 10))
                g.SetClip(shape);
            g.DrawImage(mini, 55.5f - w / 2, y + 25.5f - h / 2, w, h);
            g.Restore(state);
            return true;
        }
        private static string Age(DateTime since)
        {
            int minutes = (int)(DateTime.UtcNow - since).TotalMinutes;
            return minutes < 1 ? "Now" : minutes < 60 ? minutes + "m" : minutes < 1440 ? minutes / 60 + "h" : minutes / 1440 + "d";
        }
        // A pointing device should feel attached to a row. Entrance, tab
        // switches and selections still animate, hover needs just one paint.
        internal override void Hover(string key, int time)
        {
            Hot = key;
            HoverStart = time - 150;
        }
        private int HoverRow(string key)
        {
            if (key.Length == 0)
                return -1;
            int prefix = key.StartsWith("row", StringComparison.Ordinal) ? 3 :
                key.StartsWith("go", StringComparison.Ordinal) || key.StartsWith("up", StringComparison.Ordinal)
                || key.StartsWith("dn", StringComparison.Ordinal) ? 2 : 0;
            if (prefix == 0 || !int.TryParse(key.Substring(prefix), out int index)
                || index < first || index >= first + Rows || index >= Count)
                return -2;
            return index;
        }
        internal bool PaintHover(Graphics g, string previous)
        {
            // Only patch a settled frame. The footer may share a "go" id
            // with a selected row, so use the full paint on that transition.
            if (Typing || saving || confirm != "" || error != "" || Pressed != "" || FrameDelay != 0)
                return false;
            int oldRow = HoverRow(previous), newRow = HoverRow(Hot);
            if (oldRow == -2 || newRow == -2 || (oldRow < 0 && newRow < 0) ||
                (selections.Count == 1 && (previous == "go" + selections[0] || Hot == "go" + selections[0])))
                return false;
            float scale;
            using (var transform = g.Transform)
                scale = transform.Elements[0];
            if (scale < 1)
                return false;
            int original = Areas.Count;
            try
            {
                if (oldRow >= 0)
                    RepaintRow(g, oldRow, scale);
                if (newRow >= 0 && newRow != oldRow)
                    RepaintRow(g, newRow, scale);
            }
            finally
            {
                // Layout and keyboard order have not changed.
                Areas.RemoveRange(original, Areas.Count - original);
            }
            return true;
        }
        private void RepaintRow(Graphics g, int i, float scale)
        {
            int y = Top + (i - first) * Row;
            // Fractional Windows scaling can leave a partially blended
            // border on a previous hover. Clear complete device pixels.
            int x1 = (int)Math.Floor(27 * scale), x2 = (int)Math.Ceiling(427 * scale);
            int y1 = (int)Math.Floor((y - 1) * scale), y2 = (int)Math.Ceiling((y + 53) * scale);
            var state = g.Save();
            g.ResetTransform();
            g.SmoothingMode = SmoothingMode.None;
            using (var brush = new SolidBrush(Paper))
                g.FillRectangle(brush, x1, y1, x2 - x1, y2 - y1);
            g.Restore(state);
            RowButton(g, i, y, 0);
        }
        private static Color Accent(string icon)
        {
            switch (icon)
            {
                case "Link": return C(0x91D9BB);
                case "Code": return C(0xCEB6EB);
                case "Files": return C(0xE6C881);
                case "Image": return C(0xF0AC9A);
                case "queue": return Clay;
                default: return C(0xDDDAD3);
            }
        }
        private void RowButton(Graphics g, int i, float y, float shift)
        {
            string row = "row" + i;
            bool over = Hot == row || Hot == "go" + i;
            bool hovered = over || Hot == "up" + i || Hot == "dn" + i;
            bool marked = selections.Contains(i);
            bool next = Queue && i == Model.Position;
            float active = marked && selectedIndex == i ? Progress(selectedAt, 120) : 1;
            Color bg = marked || next ? (hovered ? Mix(Peach, Orange, .09f) : Peach)
                : hovered || i == focus ? C(0x353431) : Paper;
            var state = g.Save();
            g.TranslateTransform(shift + 3 * (1 - active), 0);
            if (bg != Paper)
                Box(g, 29, y, 396, 51, 12, Mix(Paper, bg, active),
                    hovered ? Mix(bg, marked || next ? Orange : Dim, .20f) : (Color?)null);
            else if (i < Count - 1)
                Stroke(g, 84, y + 52, 411, y + 52, C(0x353532));
            Area(row, 29, y, 396, 51);
            var item = ListSaved ? null : Contents[i];
            var saved = ListSaved ? Model.Saved[i] : null;
            string icon = ListSaved ? (saved.Queue ? "queue" : "Files") : item.Kind.ToString();
            Color accent = Queue ? Ink : Accent(icon);
            Box(g, 39, y + 9, 33, 33, 10, marked || next ? Orange : Mix(Paper, accent, hovered ? .16f : .09f));
            if (marked)
                Label(g, (selections.IndexOf(i) + 1).ToString(), 55.5f, y + 25, 14, Deep, true);
            else if (Queue)
                Label(g, (i + 1).ToString("00"), 55.5f, y + 25, 12, next ? Deep : Ink, true);
            else if (!DrawMiniature(g, item, y))
                Icon(g, icon, 55.5f, y + 25, 18, accent);
            string title = ListSaved ? saved.Name : item.Summary;
            string meta = ListSaved ? (saved.Queue ? "Queue" : "Collection") + "    ·    " + saved.Items.Length + " items" :
                (next ? "Next   ·   " : Queue && i < Model.Position ? "Done   ·   " : "") + item.Kind +
                (item.Rich ? "   ·   Formatted" : "") + "   ·   " + Age(Queue ? Model.AddedAt(i) : item.Created);
            Label(g, title, 84, y + 16, 13.4f, Ink, true, Queue ? 215 : 281);
            Label(g, meta, 84, y + 35, 11.5f, next ? Clay : Dim, false, Queue ? 215 : 280);
            if (Queue)
            {
                if (i > 0)
                    Button(g, "up" + i, "", 305, y + 9, 32, 33, false, false, "up");
                if (i < Count - 1)
                    Button(g, "dn" + i, "", 342, y + 9, 32, 33, false, false, "down");
            }
            if (!ListSaved)
                Button(g, "go" + i, "", 379, y + 9, 34, 33, over, false, "paste");
            else
                Icon(g, "right", 395, y + 25, 17, Dim);
            g.Restore(state);
        }

        protected override void Paint(Graphics g)
        {
            if (saving)
            {
                Card(g, 16, 14, 422, 466, 23);
                Mark(g, 227, 215, 30);
                Label(g, "Saving…", 227, 263, 16, Ink, true);
                return;
            }

            Card(g, 16, 14, 422, 466, 22);
            // A single soft top light. The list itself stays opaque and flat
            // so that rows can be refreshed independently at any display scale.
            using (var surface = Round(17, 15, 420, 464, 21))
            using (var light = new LinearGradientBrush(new PointF(0, 15), new PointF(0, 112), C(0x2E2D2B), Paper))
            {
                var header = g.Save();
                g.SetClip(surface);
                g.FillRectangle(light, 17, 15, 420, 97);
                g.Restore(header);
            }
            Mark(g, 49, 48, 24);
            Label(g, "Clipboard", 71, 47, 20, Ink, true, 161);
            Button(g, "close", "", 387, 31, 31, 31, false, false, "close");
            if (Queue && !Typing && confirm == "")
            {
                Dot(g, 244, 47, 3.5f, Orange);
                Label(g, IdleLabel + " idle limit", 255, 46, 12.2f, Dim, true, 126);
            }
            if (Typing || confirm != "")
            {
                // Keep the current rows under a quiet scrim so the dialog has context.
                for (int row = 0; row < Rows && row + first < Count; row++)
                    RowButton(g, first + row, Top + row * Row, 0);
                Areas.Clear();
                Area("close", 387, 31, 31, 31);
                Box(g, 17, 73, 420, 405, 21, Color.FromArgb(186, 21, 20, 18));
                float rise = (1 - Progress(sheetStart, 205)) * 20;
                var state = g.Save();
                g.TranslateTransform(0, rise);
                int top = Typing ? 137 : 166;
                Card(g, 43, top, 368, Typing ? 222 : 172, 19);
                Label(g, Typing ? (Queue ? "Save queue" : "Save collection") : confirm == "delete" ? "Delete saved group?" : Queue ? "Start a fresh queue?" : "Clear recent clips?", 65, top + 34, 19.5f, Ink, true, 328);
                if (Typing)
                {
                    Box(g, 64, top + 58, 326, 44, 11, Soft, Orange);
                    string shown = Draft.Length == 0 ? "Type a name…" : Draft + "│";
                    if (Draft.Length > 22)
                    {
                        int start = Draft.Length - 22;
                        if (char.IsLowSurrogate(Draft[start]))
                            start++;
                        shown = "…" + Draft.Substring(start) + "│";
                    }
                    Label(g, shown, 76, top + 80, 14.5f, Draft == "" ? Dim : Ink, false, 301);
                    Label(g, error == "" ? "Only saved groups stay on this PC after you quit." : error, 65, top + 123, 11.7f, error == "" ? Dim : Clay, false, 330);
                }
                else
                    Label(g, confirm == "delete" ? "Removes this group from Saved." : Queue ? "Recent clips and saved groups stay." : "Queue and saved groups stay.", 65, top + 69, 12.5f, Dim, false, 331);
                int by = top + (Typing ? 158 : 108);
                Button(g, "cancel", "Cancel", 64, by, 128, 40);
                Button(g, Typing ? "store" : "yes", Typing ? "Save" : confirm == "delete" ? "Delete" : "Clear", 201, by, 189, 40, true);
                g.Restore(state);
                return;
            }
            float t = Progress(change, 136);
            if (group == null)
            {
                Stroke(g, 34, 114, 420, 114, Quiet);
                Box(g, 45 + 126 * (oldTab + (Tab - oldTab) * t), 112, 112, 2.5f, 1.25f, Orange);
                for (int j = 0; j < 3; j++)
                {
                    string key = "tab" + j;
                    float x = 101 + j * 126;
                    Area(key, x - 63, 74, 126, 41);
                    if (Hot == key && Tab != j)
                        Box(g, x - 56, 76, 112, 32, 10, Soft);
                    string name = j == 0 ? "Recent" : j == 1 ? "Queue" : "Saved";
                    int amount = j == 0 ? Model.Recent.Count : j == 1 ? Math.Max(0, Model.Line.Count - Model.Position) : Model.Saved.Count;
                    Color fg = Tab == j ? Clay : Hot == key ? Ink : Dim;
                    Label(g, name, x - 15, 91, 13.2f, fg, true);
                    Box(g, x + 17, 82, 26, 19, 7, Tab == j ? Peach : Soft);
                    Label(g, amount > 99 ? "99+" : amount.ToString(), x + 30, 91, 11.5f, fg, true);
                }
            }
            else
            {
                Button(g, "tab2", "", 34, 78, 34, 34, false, false, "back");
                Label(g, group.Name, 80, 94, 14, Ink, true, 227);
                Button(g, "delete", "Delete", 338, 78, 80, 34);
            }
            if (Count == 0)
            {
                Dot(g, 227, 223, 29, Soft);
                Icon(g, ListSaved ? "Files" : Queue ? "queue" : "copy", 227, 223, 25, Orange);
                Label(g, ListSaved ? "No saved groups" : Queue ? "Ready for a new queue" : "No recent clips", 227, 280, 19, Ink, true);
                Label(g, ListSaved ? "Select clips in Recent to save a collection." : Queue ? "Add with " + AddKey + ". Paste with " + NextKey + "." : "Copy text, images or files to get started.", 227, 309, 13, Dim);
            }
            for (int row = 0; row < Rows && row + first < Count; row++)
                RowButton(g, first + row, Top + row * Row, (1 - Progress(change + row * 6, 116)) * 5 * (Tab < oldTab ? -1 : 1));
            if (Count > Rows)
                Box(g, 429, Top + 270f * first / Count, 2, 270f * Rows / Count, 1, C(0xBFAC95));
            Stroke(g, 34, 413, 420, 413, Quiet);
            if (error != "")
            { Label(g, error, 36, 446, 11.6f, Clay, true, 345); Button(g, "cancel", "", 385, 430, 30, 30, false, false, "close"); return; }
            if (Queue)
            {
                if (Count > 0)
                {
                    Button(g, "clear", "Clear", 33, 427, 58, 36);
                    Button(g, "restart", "Restart", 97, 427, 73, 36);
                    Button(g, "save", "Save", 176, 427, 62, 36);
                    if (Model.Next != null)
                    {
                        Button(g, "skip", "Skip", 244, 427, 55, 36);
                        Button(g, "next", "Paste next", 305, 427, 116, 36, true);
                    }
                    else
                        Label(g, "Queue finished", 334, 445, 12.5f, Dim, true);
                }
                else
                    Label(g, "Only items you add will appear here", 227, 445, 12.5f, Dim);
            }
            else if (ListSaved)
                Label(g, "Saved collections and reusable queues", 227, 445, 12.5f, Dim);
            else if (selections.Count != 0)
            {
                Button(g, "save", "Save", 34, 427, 67, 36);
                Button(g, "make", "Queue", 107, 427, 75, 36);
                if (selections.Count == 1)
                {
                    Button(g, "copy-one", "Copy", 188, 427, 86, 36);
                    Button(g, "go" + selections[0], "Paste", 280, 427, 140, 36, true, false, "paste");
                }
                else
                {
                    Label(g, selections.Count + " chosen", 232, 445, 11.5f, Dim);
                    Button(g, "combine", "Combine & paste", 282, 427, 139, 36, true);
                }
            }
            else if (group != null)
                Button(g, "load", "Load as queue", 34, 427, 386, 36, true);
            else
            {
                string keep = Model.Lifetime.TotalHours < 1 ? Model.Lifetime.TotalMinutes + " min" : Model.Lifetime.TotalHours + " h";
                Button(g, "life", "Keep for " + keep, 34, 427, 125, 36);
                Label(g, "Click rows to select", 250, 445, 11.7f, Dim);
                if (Count > 0)
                    Button(g, "clear", "Clear", 344, 427, 74, 36);
            }
        }
    }
}
