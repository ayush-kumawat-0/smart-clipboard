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
        internal bool Live { get; private set; } = true;
        internal int Position { get; private set; }
        internal Clip Next => Position < Line.Count ? Line[Position] : null;
        internal TimeSpan Lifetime = TimeSpan.FromHours(1);

        internal void Record(Clip clip) => Remember(clip, true);
        internal void Remember(Clip clip, bool queue = false)
        {
            Recent.Insert(0, clip);
            if (Live && queue)
            {
                if (Next == null)
                    Reset();
                Line.Add(clip);
            }
            long used = Recent.Sum(c => c.Bytes);
            while (Recent.Count > Limit || used > MaxBytes)
            {
                var old = Recent.Last();
                used -= old.Bytes;
                Recent.RemoveAt(Recent.Count - 1);
                if (Live)
                    Remove(old);
            }
        }

        internal void Revise(Clip item, Clip updated)
        {
            int i = Recent.IndexOf(item);
            if (i < 0)
            { Record(updated); return; }
            Recent[i] = updated;
            int pos = Line.IndexOf(item);
            if (Live && pos >= 0)
                Line[pos] = updated;
            while (Recent.Sum(c => c.Bytes) > MaxBytes)
            {
                var old = Recent.Last();
                Recent.RemoveAt(Recent.Count - 1);
                if (Live)
                    Remove(old);
            }
        }

        internal bool Expire(DateTime now)
        {
            int count = Recent.RemoveAll(c => now - c.Created >= Lifetime);
            if (Live)
                for (int i = Line.Count - 1; i >= 0; i--)
                    if (now - Line[i].Created >= Lifetime)
                    { Drop(i); count++; }
            return count > 0;
        }
        internal void ClearHistory()
        {
            Recent.Clear();
            if (Live)
                Reset();
        }
        internal void Reset()
        {
            Line.Clear();
            Live = true;
            Position = 0;
        }
        internal bool Load(IEnumerable<Clip> clips)
        {
            var items = clips.ToList();
            if (items.Count == 0 || items.Count > Limit || items.Sum(c => c.Bytes) > MaxBytes)
                return false;
            Line.Clear();
            Line.AddRange(items);
            Position = 0;
            Live = false;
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
        }
        internal void Advance(Clip expected)
        {
            if (Next != null && ReferenceEquals(Next, expected))
                Position++;
        }
        internal void Restart() { Position = 0; }
        internal void Drop(int index)
        {
            if (index < 0 || index >= Line.Count)
                return;
            Line.RemoveAt(index);
            if (index < Position)
                Position--;
            if (Line.Count == 0)
                Reset();
        }
        private void Remove(Clip old) => Drop(Line.IndexOf(old));

        internal static Clip Combine(IList<Clip> parts)
        {
            if (parts.Count < 2 || parts.Any(c => !c.IsText) || parts.Sum(c => c.Text.Length + 2) - 2 > TextTools.MaxChars)
                return null;
            return new Clip(string.Join("\r\n", parts.Select(c => c.Text)));
        }
    }
}
