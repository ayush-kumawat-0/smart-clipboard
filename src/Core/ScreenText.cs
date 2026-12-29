using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace SmartClipboard.Core
{
    internal sealed class ScreenText
    {
        internal readonly string Text;
        // Offsets refer to LF-normalized text, as used by the Windows RichEdit control.
        internal readonly List<(int Start, int Length)> Doubts = new List<(int, int)>();
        internal readonly bool Original;
        internal ScreenText(string text, bool original = true) { Text = text.Replace("\r\n", "\n").Replace('\r', '\n'); Original = original; }
        internal static string ForWindows(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", "\r\n");
        private sealed class Token
        {
            internal string Word;
            internal int Left, Width, Top, Height;
            internal double Confidence;
        }
        internal static ScreenText ReadTsv(string data)
        {
            var lines = new List<List<Token>>();
            var glyphs = new List<double>();
            int minX = int.MaxValue;
            string previous = null;
            using (var input = new StringReader(data))
            {
                for (string line = input.ReadLine(); line != null; line = input.ReadLine())
                {
                    if (!line.StartsWith("5\t", StringComparison.Ordinal))
                        continue;
                    var p = line.Split(new[] { '\t' }, 12);
                    if (p.Length != 12 || string.IsNullOrWhiteSpace(p[11]) || p[11].Contains("\0"))
                        continue;
                    if (!int.TryParse(p[6], out int x) || !int.TryParse(p[7], out int y) ||
                       !int.TryParse(p[8], out int width) || !int.TryParse(p[9], out int height) ||
                       !double.TryParse(p[10], NumberStyles.Float, CultureInfo.InvariantCulture, out double c)
                        || x < 0 || y < 0 || width < 1 || height < 1 || x > 100000 || y > 100000 || width > 100000 || height > 100000)
                        continue;
                    var id = string.Join(" ", p, 1, 4);
                    if (previous != id)
                    { lines.Add(new List<Token>()); previous = id; }
                    string word = p[11].Trim();
                    lines[lines.Count - 1].Add(new Token { Left = x, Top = y, Width = width, Height = height, Confidence = c, Word = word });
                    minX = Math.Min(minX, x);
                    if (word.Length > 1)
                        glyphs.Add((double)width / word.Length);
                    if (lines.Count > 5000 || glyphs.Count > 50000)
                        throw new InvalidDataException();
                }
            }
            if (lines.Count == 0)
                return new ScreenText("", false);
            glyphs.Sort();
            double cell = Math.Max(2, glyphs.Count == 0 ? lines[0][0].Height * .55 : glyphs[glyphs.Count / 2]);
            var s = new StringBuilder();
            var ranges = new List<(int, int)>();
            int bottom = -1;
            foreach (var row in lines)
            {
                if (s.Length > 0)
                    s.Append('\n');
                if (bottom >= 0 && row[0].Top - bottom > cell * 2.6)
                    s.Append('\n');
                bottom = row.Max(t => t.Top + t.Height);
                int indent = (int)Math.Round((row[0].Left - minX) / cell);
                if (indent >= 2)
                    s.Append(' ', Math.Min(100, indent));
                Token prev = null;
                foreach (var t in row)
                {
                    if (prev != null)
                    {
                        double gap = (t.Left - prev.Left - prev.Width) / cell;
                        if (gap >= 3.5)
                            s.Append('\t');
                        else if (gap > .21 || gap > 0 && char.IsLetterOrDigit(t.Word[0]) && char.IsLetterOrDigit(prev.Word[prev.Word.Length - 1]))
                            s.Append(' ');
                    }
                    if (!(t.Confidence >= 76) || (t.Confidence < 86 && t.Word.IndexOfAny(new[] { '0', 'O', '1', 'l', 'I', '|', '~', '<', '>', '{', '}' }) >= 0))
                        ranges.Add((s.Length, t.Word.Length));
                    s.Append(t.Word);
                    prev = t;
                    if (s.Length > TextTools.MaxChars)
                        throw new InvalidDataException();
                }
            }
            var result = new ScreenText(s.ToString(), false);
            result.Doubts.AddRange(ranges);
            return result;
        }
    }
}
