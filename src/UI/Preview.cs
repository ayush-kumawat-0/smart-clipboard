using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using SmartClipboard.Core;
using static SmartClipboard.UI.Art;

namespace SmartClipboard.UI
{
    // Wrap only the visible part. The original, copied and replaced text is never truncated.
    internal sealed class Preview : Scene
    {
        internal readonly Clip Source;
        internal readonly Tool Action;
        internal string Result { get; private set; }
        internal bool Original { get; private set; }
        private readonly bool replace;
        private readonly int visible;
        private readonly string[] prepared;
        private readonly List<string> lines = new List<string>();
        private int offset, changed = -800, before, style, cursor;
        private string raw;
        private bool hasMore;
        private bool Choice => Action == Tool.LetterCase || Action == Tool.Rewrite;
        private static int Rows(string s)
        {
            int n = 1, count = 0;
            foreach (char c in s)
            {
                if (c == '\n' || ++count > 40)
                { count = 0; if (++n == 7) break; }
            }
            return Math.Max(2, n);
        }
        internal Preview(Clip clip, Tool tool, bool replace = true, string[] suggestions = null)
            : base(436, 206 + (tool == Tool.LetterCase || tool == Tool.Rewrite ? 42 : 0) + 21 * Rows(clip.Text))
        {
            Source = clip;
            Action = tool;
            this.replace = replace;
            visible = Rows(clip.Text);
            prepared = suggestions;
            if (tool == Tool.LetterCase && clip.Text == clip.Text.ToUpperInvariant())
                style = 1;
            Update();
        }
        private void Update()
        {
            if (!Original)
                Result = prepared != null ? prepared[style] : Action == Tool.Rewrite ?
                    Writing.Rewrite(Writing.Correct(Source.Text), style == 1) : TextTools.Convert(Source.Text, Action, (LetterStyle)style);
            raw = (Original ? Source.Text : Result).Replace("\r\n", "\n").Replace('\r', '\n')
                .Replace('\u2028', '\n').Replace('\u2029', '\n').Replace('\u0085', '\n').Replace("\t", "    ");
            lines.Clear();
            offset = cursor = 0;
            hasMore = true;
            Ensure(visible + 1);
        }
        private void Ensure(int count)
        {
            if (!hasMore || lines.Count >= count)
                return;
            using (var bitmap = new Bitmap(1, 1))
            using (var g = Graphics.FromImage(bitmap))
            using (var font = Face(14.2f))
            using (var fmt = StringFormat.GenericTypographic)
            {
                Prepare(g, 1);
                fmt.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
                var measured = new Dictionary<string, int>(StringComparer.Ordinal);
                while (hasMore && lines.Count < count)
                {
                    int high = Math.Min(96, raw.Length - cursor);
                    int nl = raw.IndexOf('\n', cursor, high);
                    if (nl >= 0)
                        high = nl - cursor;
                    if (high == 0)
                    {
                        lines.Add("");
                        if (nl >= 0)
                            cursor++;
                        else
                            hasMore = false;
                        continue;
                    }
                    string block = raw.Substring(cursor, high);
                    if (!measured.TryGetValue(block, out int take))
                    {
                        int low = 1;
                        while (low < high)
                        {
                            int mid = (high + low + 1) / 2, length = mid;
                            if (cursor + mid < raw.Length && char.IsSurrogatePair(raw, cursor + mid - 1))
                                length++;
                            float width = g.MeasureString(raw.Substring(cursor, length), font, 4096, fmt).Width;
                            if (width > 317)
                                high = mid - 1;
                            else
                                low = mid;
                        }
                        take = low;
                        if (measured.Count < 256)
                            measured[block] = low;
                    }
                    int end = cursor + take;
                    if (end < raw.Length && raw[end] != '\n')
                    {
                        int space = raw.LastIndexOf(' ', end - 1, take);
                        if (space > cursor)
                            end = space + 1;
                        if (char.IsSurrogatePair(raw, end - 1))
                            end += end - cursor == 1 ? 1 : -1;
                    }
                    lines.Add(raw.Substring(cursor, end - cursor));
                    cursor = end;
                    if (cursor == raw.Length)
                        hasMore = false;
                    else if (raw[cursor] == '\n')
                        cursor++;
                }
            }
        }
        internal int MeasuredRows => lines.Count;
        internal string[] PreviewLines { get { Ensure(int.MaxValue); return lines.ToArray(); } }
        internal override string Accessible => TextTools.Titles[(int)Action] + ". " + TextTools.Hints[(int)Action];
        internal override void Scroll(int step)
        {
            int wanted = offset + 2 * step;
            Ensure(wanted + visible + 1);
            offset = Math.Max(0, Math.Min(lines.Count - visible, wanted));
        }
        internal override bool Activate(string key)
        {
            before = style;
            if (key == "compare" || key == "result")
            { Original = !Original; Hot = ""; }
            else if (Original && (key == "copy" || key == "replace"))
                return true;
            else if (key.StartsWith("style", StringComparison.Ordinal))
            { Original = false; style = key[5] - '0'; }
            else if (key == "more" || key == "less")
            { Scroll(key == "more" ? 1 : -1); return true; }
            else
                return false;
            changed = Time;
            MotionEnd = Time + 156;
            Update();
            return true;
        }
        internal override string Key(Keys k)
        {
            if (k == Keys.Back)
                return "back";
            if (k == Keys.Up || k == Keys.Down)
            { Scroll(k == Keys.Up ? -1 : 1); return ""; }
            if (k == (Keys.Control | Keys.Enter) || (k == Keys.Enter && Hot == ""))
                return Original ? "result" : "copy";
            return base.Key(k);
        }
        internal string Hint
        {
            get
            {
                if (Original)
                    return "Original wording. Formatting is hidden in this preview.";
                if (Action == Tool.English && Result != Source.Text)
                    return "Suggested correction. Click Original to compare.";
                if (Result != Source.Text || (Source.Rich && Action == Tool.Plain))
                    return TextTools.Hints[(int)Action];
                switch (Action)
                {
                    case Tool.English:
                        return "No local rule matched. Check the wording manually.";
                    case Tool.Rewrite:
                        return "No matching tone changes. Try a different sentence.";
                    case Tool.Plain:
                        return "Already plain text. There is no styling to remove.";
                    case Tool.LetterCase:
                        return "Already in this case. Choose a different style.";
                    case Tool.Paragraphs:
                        return "No wrapped lines to join in this selection.";
                    case Tool.OneLine:
                        return "Already on one line with single spaces.";
                    default:
                        return "No extra spaces found.";
                }
            }
        }
        protected override void Paint(Graphics g)
        {
            Card(g, 16, 14, 404, Height - 34, 22);
            Button(g, "back", "", 35, 33, 31, 30, false, false, "back");
            Label(g, TextTools.Titles[(int)Action], 78, 48, 17, Ink, true, 208);
            if (!Original)
                Button(g, "compare", "Original", 293, 33, 76, 30);
            else
                Label(g, "Original", 331, 48, 12, Clay, true);
            Button(g, "close", "", 376, 33, 28, 30, false, false, "close");
            Label(g, Hint, 36, 82, 12, Dim, false, 369);
            float motion = Progress(changed, 145);
            int y = 99;
            if (Choice)
            {
                var options = Action == Tool.Rewrite ? new[] { "Professional", "Casual" } : new[] { "UPPERCASE", "lowercase", "Title Case" };
                int w = 360 / options.Length;
                Box(g, 35, y, 366, 34, 11, Deep);
                Box(g, 38 + w * (before + (style - before) * motion), y + 3, w, 28, 9, Quiet);
                for (int j = 0; j < options.Length; j++)
                {
                    string id = "style" + j;
                    Area(id, 38 + j * w, y + 3, w, 28);
                    Label(g, options[j], 38 + w / 2 + j * w, y + 16, 12.2f, j == style ? Clay : Hot == id ? Ink : Dim, j == style);
                }
                y += 42;
            }
            int h = visible * 21 + 27;
            Box(g, 35, y, 366, h, 12, Original ? Deep : Soft);
            for (int i = 0; i < visible && i + offset < lines.Count; i++)
                Label(g, lines[offset + i], 48, y + 23 + i * 21 + (1 - motion) * 3, 14.2f, Mix(Dim, Ink, motion), false, 344);
            if (lines.Count > visible)
            {
                float total = hasMore ? Math.Max(lines.Count, lines.Count * ((float)raw.Length / Math.Max(cursor, 1))) : lines.Count;
                float min = Math.Max(12, (h - 18f) * visible / total);
                Box(g, 395, y + 9 + (h - 18 - min) * offset / (total - visible), 2, min, 1, Dim);
                Area("less", 386, y, 15, h / 2);
                Area("more", 386, y + h / 2, 15, h / 2);
            }
            string text = Original ? Source.Text : Result;
            Dot(g, 41, y + h + 29, 3.1f, Original ? Dim : Orange);
            Label(g, (Original ? "Original" : "Result") + "   ·   " + text.Length.ToString("N0") + " chars", 51, y + h + 29, 11.4f, Dim, true, 164);
            if (Original)
                Button(g, "result", "Show result", 260, y + h + 12, 141, 35, true);
            else
            {
                if (replace)
                    Button(g, "replace", "Replace", 217, y + h + 12, 81, 35);
                Button(g, "copy", "Copy", 305, y + h + 12, 96, 35, true, false, "copy");
            }
        }
    }
}
