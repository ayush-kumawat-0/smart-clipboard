using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace SmartClipboard.Core
{
    internal enum Kind { Text, Link, Code, Image, Files }
    internal sealed class Clip
    {
        internal const int MB = 1024 * 1024;
        internal readonly string Text;
        internal readonly byte[] Html, Rtf, Png, Dib;
        internal readonly string[] Paths;
        internal readonly DateTime Created;
        internal readonly Kind Kind;
        internal readonly string Summary;
        internal bool Rich => Html != null || Rtf != null;
        internal bool IsText => Text != null;
        internal long Bytes => (Text?.Length ?? 0) * 2L + (Png?.Length ?? 0) + (Dib?.Length ?? 0)
            + (Rtf?.Length ?? 0) + (Html?.Length ?? 0) + (Paths?.Sum(p => p.Length * 2) ?? 0) + 100;

        internal Clip(string text = null, byte[] html = null, byte[] rtf = null, byte[] png = null, byte[] dib = null, string[] paths = null, DateTime? created = null)
        {
            Created = created ?? DateTime.UtcNow;
            if ((text == null ? 0 : 1) + (paths == null ? 0 : 1) + (png == null && dib == null ? 0 : 1) != 1)
                throw new InvalidDataException();
            if (text != null)
            {
                if (text.Length == 0 || text.Length > TextTools.MaxChars || text.Contains("\0"))
                    throw new InvalidDataException();
                Text = text;
                Html = html;
                Rtf = rtf;
                string head = text.Substring(0, Math.Min(240, text.Length));
                Summary = TextTools.Convert(head, Tool.OneLine);
                if (string.IsNullOrEmpty(Summary))
                    Summary = "Text";
                Kind = head.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || head.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ? Kind.Link :
                    head.Contains("=>") || head.Contains("();") || head.Contains("#!/") || head.Contains("def ") ||
                    head.Contains("import ") || head.Contains("function ") || head.Contains("sudo ") || head.Contains(" && ") ||
                    (head.Contains("{") && head.Contains("\n")) ? Kind.Code : Kind.Text;
            }
            else if (paths != null)
            {
                if (paths.Length == 0 || paths.Length > 128 || paths.Any(p => string.IsNullOrEmpty(p) || p.Length > 32767 || p.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || !Path.IsPathRooted(p)))
                    throw new InvalidDataException();
                Paths = paths;
                Kind = Kind.Files;
                string title = paths[0].TrimEnd('\\', '/');
                Summary = title.Substring(Math.Max(title.LastIndexOf('\\'), title.LastIndexOf('/')) + 1)
                    + (paths.Length == 1 ? "" : "  +" + (paths.Length - 1));
            }
            else
            {
                if (!Images.Valid(png, dib))
                    throw new InvalidDataException();
                Png = png;
                Dib = dib;
                Kind = Kind.Image;
                Summary = "Image    " + Images.Dimensions(png, dib);
            }
            if (Bytes > 48L * MB)
                throw new InvalidDataException();
        }
    }

    internal sealed class SavedGroup
    {
        internal readonly bool Queue;
        internal readonly string Name;
        internal readonly Clip[] Items;
        internal SavedGroup(bool queue, string name, IEnumerable<Clip> items)
        {
            Name = name.Trim();
            Queue = queue;
            Items = items.ToArray();
            if (Name.Length < 1 || Name.Length > 32 || Name.Any(char.IsControl) || Items.Length < 1 || Items.Length > Board.Limit)
                throw new InvalidDataException();
        }
    }

    internal sealed class Board
    {
        internal const int Limit = 60;
        internal const long MaxBytes = 80L * Clip.MB;
        internal readonly List<Clip> Recent = new List<Clip>();
        internal readonly List<Clip> Line = new List<Clip>();
        internal readonly List<SavedGroup> Saved = new List<SavedGroup>();
        internal int Position { get; private set; }
        internal Clip Next => Position < Line.Count ? Line[Position] : null;
        internal TimeSpan Lifetime = TimeSpan.FromMinutes(15);
        internal TimeSpan QueueIdle = TimeSpan.FromMinutes(2);
        private static readonly TimeSpan QueueLimit = TimeSpan.FromMinutes(5);
        private readonly List<DateTime> queuedAt = new List<DateTime>();
        private DateTime lastAction;
        internal DateTime AddedAt(int index) => queuedAt[index];
        internal static readonly int[] HistoryMinutes = { 5, 15, 30, 60 };

        // Recording a copy has no effect on the paste order. A queue entry
        // requires the shortcut, the button, or explicitly loading a selection.
        internal void Record(Clip clip)
        {
            Recent.Insert(0, clip);
            TrimRecent();
        }
        private void TrimRecent()
        {
            long used = Recent.Sum(c => c.Bytes);
            while (Recent.Count > Limit || used > MaxBytes)
            {
                used -= Recent.Last().Bytes;
                Recent.RemoveAt(Recent.Count - 1);
            }
        }
        internal void Revise(Clip item, Clip updated)
        {
            int i = Recent.IndexOf(item);
            if (i < 0)
            { Record(updated); return; }
            Recent[i] = updated;
            // The queue holds the exact snapshot that the user chose.
            TrimRecent();
        }

        internal bool Enqueue(Clip clip, DateTime? when = null)
        {
            DateTime now = when ?? DateTime.UtcNow;
            ExpireQueue(now);
            if (clip == null || clip.Bytes > MaxBytes)
                return false;
            if (Next == null)
                Reset();
            if (Line.Count >= Limit || Line.Sum(c => c.Bytes) + clip.Bytes > MaxBytes)
                return false;
            Line.Add(clip);
            queuedAt.Add(now);
            lastAction = now;
            return true;
        }

        internal bool ExpireQueue(DateTime now)
        {
            if (Line.Count == 0)
                return false;
            if (now < lastAction || now - lastAction >= QueueIdle)
            { Reset(); return true; }
            int before = Line.Count;
            for (int i = before - 1; i >= 0; --i)
                if (now - queuedAt[i] >= QueueLimit)
                    Drop(i);
            return Line.Count != before;
        }
        internal bool Expire(DateTime now)
        {
            bool queueChanged = ExpireQueue(now);
            return Recent.RemoveAll(c => now - c.Created >= Lifetime || c.Created > now) > 0 || queueChanged;
        }
        internal void ClearHistory() => Recent.Clear();
        internal void Reset()
        {
            Line.Clear();
            queuedAt.Clear();
            Position = 0;
            lastAction = default;
        }
        internal bool Load(IEnumerable<Clip> clips, DateTime? when = null)
        {
            var items = clips.ToList();
            if (items.Count == 0 || items.Count > Limit || items.Sum(c => c.Bytes) > MaxBytes)
                return false;
            Reset();
            lastAction = when ?? DateTime.UtcNow;
            Line.AddRange(items);
            queuedAt.AddRange(Enumerable.Repeat(lastAction, items.Count));
            return true;
        }
        // Position is a cursor into the order. Rearranging entries never silently restarts pasting.
        internal void Move(int i, int delta)
        {
            int other = i + delta;
            if (i < 0 || other < 0 || i >= Line.Count || other >= Line.Count)
                return;
            var temp = Line[i];
            Line[i] = Line[other];
            Line[other] = temp;
            DateTime time = queuedAt[i];
            queuedAt[i] = queuedAt[other];
            queuedAt[other] = time;
        }
        internal void Advance(Clip expected, DateTime? when = null)
        {
            if (Next == null || !ReferenceEquals(Next, expected))
                return;
            Position++;
            lastAction = when ?? DateTime.UtcNow;
        }
        internal void Restart() { Position = 0; lastAction = DateTime.UtcNow; }
        internal void Drop(int index)
        {
            if (index < 0 || index >= Line.Count)
                return;
            Line.RemoveAt(index);
            queuedAt.RemoveAt(index);
            if (index < Position)
                Position--;
            if (Line.Count == 0)
                Reset();
        }

        internal static Clip Combine(IList<Clip> parts)
        {
            if (parts.Count < 2 || parts.Any(c => !c.IsText) || parts.Sum(c => c.Text.Length + 2) - 2 > TextTools.MaxChars)
                return null;
            return new Clip(string.Join("\r\n", parts.Select(c => c.Text)));
        }
    }
}
