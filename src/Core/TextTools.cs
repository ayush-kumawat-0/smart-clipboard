using System;
using System.Globalization;
using System.Text;

namespace SmartClipboard.Core
{
    // Preserve stable identifiers for transformation previews.
    internal enum Tool { Plain, LetterCase, OneLine, Paragraphs, Spacing, English, Rewrite }
    internal enum LetterStyle { Upper, Lower, Title }

    internal static class TextTools
    {
        internal const int MaxChars = 250000;
        internal static readonly string[] Titles = {
            "Remove formatting", "Change case", "Make a single line", "Join PDF lines", "Clean up spaces", "Fix English", "Rewrite"
        };
        internal static readonly string[] Hints = {
            "Copy removes fonts, colours and hyperlinks.",
            "Choose how to capitalise the text.",
            "Replaces line breaks and tabs with spaces.",
            "Joins wrapped lines. Check lists and paragraphs.",
            "Trims extra spaces and keeps tabs and line breaks.",
            "Review spelling, grammar and punctuation.",
            "Choose a tone and check the wording before copying."
        };

        internal static int WordCount(string text)
        {
            int words = 0;
            bool previous = false;
            foreach (char c in text)
            {
                bool current = !char.IsWhiteSpace(c);
                if (current && !previous)
                    ++words;
                previous = current;
            }
            return words;
        }

        internal static string Convert(string text, Tool tool, LetterStyle style = LetterStyle.Upper)
        {
            if (text == null)
                throw new ArgumentNullException(nameof(text));
            switch (tool)
            {
                case Tool.English:
                    return Writing.Correct(text);
                case Tool.Rewrite:
                    return Writing.Rewrite(Writing.Correct(text), false);
                case Tool.Plain:
                    return text;
                case Tool.OneLine:
                    return Collapse(text, true);
                case Tool.Spacing:
                    return Collapse(text, false);
                case Tool.Paragraphs:
                    return Paragraphs(text);
                case Tool.LetterCase:
                    switch (style)
                    {
                        case LetterStyle.Upper:
                            return text.ToUpperInvariant();
                        case LetterStyle.Lower:
                            return text.ToLowerInvariant();
                        case LetterStyle.Title:
                            // Keep embedded acronyms such as AWS, but allow all-caps headings to change.
                            string input = text == text.ToUpperInvariant() ? text.ToLowerInvariant() : text;
                            return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(input);
                        default:
                            throw new ArgumentOutOfRangeException(nameof(style));
                    }
                default:
                    throw new ArgumentOutOfRangeException(nameof(tool));
            }
        }

        private static bool Break(char c) => c == '\r' || c == '\n' || c == '\u2028' || c == '\u2029' || c == '\u0085';

        // A single pass keeps this linear, even for long runs of spaces or pasted logs.
        private static string Collapse(string text, bool flatten)
        {
            var output = new StringBuilder(text.Length);
            bool space = false, canSeparate = false;
            foreach (char c in text)
            {
                if (!flatten && (Break(c) || c == '\t'))
                {
                    output.Append(c);
                    canSeparate = space = false;
                }
                else if (char.IsWhiteSpace(c))
                    space = canSeparate;
                else
                {
                    if (space)
                        output.Append(' ');
                    output.Append(c);
                    canSeparate = true;
                    space = false;
                }
            }
            return output.ToString();
        }

        private static bool IsListItem(string line)
        {
            if (line.Length < 2)
                return false;
            if ("•●▪◦‣".IndexOf(line[0]) >= 0)
                return true;
            if ("*-+–—".IndexOf(line[0]) >= 0 && char.IsWhiteSpace(line[1]))
                return true;
            int i = 0;
            while (i < line.Length && char.IsDigit(line[i]))
                ++i;
            return i > 0 && i + 1 < line.Length && (line[i] == '.' || line[i] == ')')
                && char.IsWhiteSpace(line[i + 1]);
        }

        private static string Paragraphs(string text)
        {
            var output = new StringBuilder(text.Length);
            bool blank = false;
            for (int start = 0, end = 0; start < text.Length; start = end)
            {
                while (end < text.Length && !Break(text[end]))
                    ++end;
                string line = text.Substring(start, end - start).Trim();
                bool paragraphEnd = end < text.Length && text[end] == '\u2029';
                if (end < text.Length)
                {
                    char sep = text[end++];
                    if (sep == '\r' && end < text.Length && text[end] == '\n')
                        ++end;
                }
                if (line.Length == 0)
                { blank = true; continue; }

                if (output.Length != 0)
                {
                    char last = output[output.Length - 1];
                    if (blank)
                        output.Append("\r\n\r\n");
                    else if (IsListItem(line) || last == ':' || line.Contains("\t"))
                        output.Append("\r\n");
                    // Remove discretionary hyphens only. A real hyphen may belong to a compound word.
                    else if (last == '\u00ad')
                        --output.Length;
                    else if (last != '-' && last != '\u2010')
                        output.Append(' ');
                }
                output.Append(line);
                blank = paragraphEnd;
            }
            return output.ToString();
        }
    }
}
