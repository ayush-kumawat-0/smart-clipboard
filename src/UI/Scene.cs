using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using SmartClipboard.Core;
using static SmartClipboard.UI.Art;

namespace SmartClipboard.UI
{
    // The Windows host and the motion-preview tests drive the same time-based surfaces.
    internal abstract class Scene
    {
        internal readonly int Width, Height;
        internal string Hot = "", Pressed = "";
        internal bool Reduced;
        internal int Time;
        internal int MotionEnd = 265;
        internal virtual bool CanDrag(float x, float y) =>
            !(this is ToolWheel) && x >= 16 && x <= Width - 16 && y >= 14 && y <= 68 && Hit(x, y) == "";
        internal float Opacity => Reduced ? 1 : .075f + .925f * Smooth(Time / 168f);
        protected int HoverStart = -500;
        protected readonly List<KeyValuePair<string, RectangleF>> Areas = new List<KeyValuePair<string, RectangleF>>();
        protected Scene(int w, int h) { Width = w; Height = h; }
        internal virtual bool Passive => false;
        internal virtual bool Done => false;
        internal virtual int FrameDelay => !Reduced && Time < MotionEnd ? 15 : 0;
        internal virtual string Accessible => "Smart Clipboard";
        internal virtual string Hit(float x, float y)
        {
            for (int i = Areas.Count - 1; i >= 0; --i)
                if (Areas[i].Value.Contains(x, y))
                    return Areas[i].Key;
            return "";
        }
        internal void Area(string key, float x, float y, float w, float h) { Areas.Add(new KeyValuePair<string, RectangleF>(key, new RectangleF(x, y, w, h))); }
        internal virtual void Hover(string key, int time)
        {
            if (Hot == key)
                return;
            Hot = key;
            HoverStart = time;
            MotionEnd = Math.Max(MotionEnd, time + 145);
        }
        protected float Progress(int start, float interval) => Reduced ? 1 : Ease((Time - start) / interval);
        internal virtual string Key(Keys k)
        {
            if (k == Keys.Escape)
                return "close";
            if (k == Keys.Enter || k == Keys.Space)
                return Hot;
            if (k == Keys.Tab || k == (Keys.Tab | Keys.Shift) || k == Keys.Down || k == Keys.Up || k == Keys.Left || k == Keys.Right)
            {
                int delta = k == Keys.Up || k == Keys.Left || k == (Keys.Tab | Keys.Shift) ? -1 : 1;
                int idx = Areas.FindIndex(a => a.Key == Hot);
                if (Areas.Count > 0)
                    Hover(Areas[((idx < 0 && delta < 0 ? 0 : idx) + delta + Areas.Count) % Areas.Count].Key, Time);
            }
            return "";
        }
        internal virtual void Scroll(int direction) { }
        internal virtual bool Character(char c) => false;
        internal virtual bool Activate(string key) => false;
        internal virtual bool Animating(int time) => time < MotionEnd && !Reduced;
        internal void Draw(Graphics g, int time)
        {
            Time = time;
            Areas.Clear();
            var state = g.Save();
            try
            {
                if (!Reduced)
                {
                    bool wheel = this is ToolWheel;
                    float rest = 1 - Ease(time / 255f);
                    float scale = 1 - (wheel ? .088f : .027f) * rest;
                    g.TranslateTransform(0, wheel ? 0 : rest * (Passive ? 6 : 11));
                    Zoom(g, Width / 2f, Height / 2f, scale);
                }
                Paint(g);
                if (!(this is ToolWheel) && !Passive)
                    Box(g, Width / 2f - 18, 21, 36, 3, 1.5f, Mix(Quiet, Dim, .24f));
            }
            finally { g.Restore(state); }
        }
        protected abstract void Paint(Graphics g);
        protected void Button(Graphics g, string id, string label, float x, float y, float w, float h, bool primary = false, bool on = false, string icon = null)
        {
            Area(id, x, y, w, h);
            float t = Hot == id ? Progress(HoverStart, 138) : 0;
            Color bg = on ? Peach : primary ? Orange : Soft;
            Color fg = on ? Clay : primary ? Deep : Ink;
            var state = g.Save();
            Zoom(g, x + w / 2, y + h / 2, Pressed == id ? .964f : 1 + t * .016f);
            Box(g, x, y, w, h, Math.Min(h * .39f, 12), Mix(bg, primary ? Clay : Quiet, t), t > .1 ? Orange : (Color?)null);
            if (icon != null)
                Icon(g, icon, x + (label == "" ? w / 2 : 18), y + h / 2, 17, fg);
            if (label != "")
                Label(g, label, x + w / 2 + (icon == null ? 0 : 10), y + h / 2 - 0.5f, 12.4f, fg, true);
            g.Restore(state);
        }
    }

    internal sealed class CopyPill : Scene
    {
        internal readonly bool Tools;
        internal readonly bool Invokable;
        internal readonly string Message;
        private readonly int lifetime;
        private int paused = -1, held;
        private int Life => (paused >= 0 ? paused : Time) - held;
        internal CopyPill(string message = null, int duration = 3300, bool action = false) : base(message == null ? 180 : Math.Min(486, Math.Max(182, 114 + message.Length * 8)), 76)
        { Message = message; Tools = message == null; Invokable = Tools || action; lifetime = duration; }
        internal override bool Passive => true;
        internal override bool CanDrag(float x, float y) => x >= 13 && x <= Width - 13 && y >= 13 && y < 56;
        internal void Pause(int now)
        {
            if (paused < 0)
                paused = now;
        }
        internal void Resume(int now)
        {
            if (paused < 0)
                return;
            held += now - paused;
            paused = -1;
        }
        internal override string Accessible => Tools ? "Copied. Open text tools" : Message;
        internal override bool Done => Life >= lifetime;
        internal override int FrameDelay => base.FrameDelay > 0 || (Life > lifetime - 175 && paused < 0) ? 15 : paused >= 0 ? 0 : Reduced ? Math.Max(30, lifetime - Life) : 75;
        internal override void Hover(string id, int time)
        {
            if (Invokable && id == "open")
                Pause(time);
            else
                Resume(time);
            base.Hover(id, time);
        }
        internal override string Hit(float x, float y) => Invokable && x >= 13 && x <= Width - 13 && y > 13 && y < 56 ? "open" : "";
        internal float Fade => Reduced ? 1 : Smooth((lifetime - Life) / 170f);
        protected override void Paint(Graphics g)
        {
            float t = Progress(0, 225);
            float h = Hot == "open" ? Progress(HoverStart, 125) : 0;
            float w = (Width - 27) * (.84f + .16f * t);
            for (int i = 9; i > 0; i -= 3)
                Box(g, 14 - i, 17 - i, w + i * 2, 40 + i * 2, 15 + i, Color.FromArgb(4 + (9 - i) * 3, 0, 0, 0));
            Box(g, 14, 13, w, 42, 15, Mix(Paper, Soft, h), Mix(C(0x59544D), Orange, h));
            Mark(g, 36, 34, 21, Reduced ? 1 : Pop(Time / 238f));
            if (t > .50f)
            {
                Color colour = Mix(Paper, Ink, Progress(45, 144));
                for (int r = -1; r <= 1; r++)
                    for (int c = 0; c <= 1; c++)
                        Dot(g, 14 + w - 17 + c * 4, 34 + 4 * r, .96f, Mix(Quiet, Dim, .58f + .42f * h));
                if (Tools)
                {
                    Label(g, h > 0 ? "Tools" : "Copied", 85, 33, 13, colour, true);
                    Icon(g, "right", 129 + 2 * h, 34, 15, Mix(Orange, Clay, h));
                    if (!Reduced)
                        Stroke(g, 29, 52, 29 + (w - 31) * Math.Max(0, 1 - (float)Life / lifetime), 52, Orange, 1.7f);
                }
                else
                    Label(g, Message, 55, 33, 12.5f, colour, true, Width - 94);
            }
        }
    }

    internal sealed class ToolWheel : Scene
    {
        private readonly int words;
        private static readonly string[] Labels = { "Fix English", "Rewrite", "Change case", "More", "History" };
        private static readonly string[] Icons = { "writing", "tone", "LetterCase", "more", "history" };
        private static readonly string[] Clues = { "Spelling\n& grammar", "Formal\nor casual", "Upper or\nlowercase", "Text\ncleanup", "Recent\n& queued" };
        private float from = -90, to = -90;
        private int former = -1;
        internal ToolWheel(int words) : base(Geometry.Side, Geometry.Side) { this.words = words; }
        internal override string Accessible => "Text tools. Fix English, Rewrite, Change case, More, History. Arrow keys and Enter.";
        internal override string Hit(float x, float y)
        {
            int hit = Geometry.Hit(x, y);
            return hit == Geometry.Centre ? "close" : hit < 0 ? "" : "tool" + hit;
        }
        private static int Index(string key) => key.Length == 5 && key.StartsWith("tool", StringComparison.Ordinal) ? key[4] - '0' : -1;
        private float Angle(int time) => from + (to - from) * (Reduced ? 1 : Ease((time - HoverStart) / 140f));
        internal override void Hover(string key, int time)
        {
            if (key == Hot)
                return;
            former = Index(Hot);
            from = Angle(time);
            int next = Index(key);
            if (next >= 0)
            {
                float target = next * 72 - 90;
                to = target + 360 * (float)Math.Round((from - target) / 360);
            }
            else
                to = from;
            base.Hover(key, time);
        }
        internal override string Key(Keys k)
        {
            if (k == Keys.Enter || k == Keys.Space)
                return Hot;
            if (k == Keys.Escape)
                return "close";
            if (k == Keys.Right || k == Keys.Down || k == Keys.Tab || k == Keys.Up || k == Keys.Left || k == (Keys.Tab | Keys.Shift))
            {
                bool next = k == Keys.Right || k == Keys.Down || k == Keys.Tab;
                int n = Index(Hot);
                if (n < 0 && !next)
                    n = 0;
                Hover("tool" + (n + (next ? 1 : 4)) % 5, Time);
            }
            return "";
        }
        // Rounded sectors share the same angular boundaries as the pointer hit test.
        private static GraphicsPath Slice(int i)
        {
            float a = Geometry.Start + i * Geometry.Sweep, b = a + Geometry.Sweep, m = Geometry.Mid;
            var path = new GraphicsPath();
            path.AddArc(m - 139, m - 139, 278, 278, a + 5, 62);
            PointF P(float r, float angle) => Geometry.Polar(r, angle);
            path.AddBezier(P(139, b - 5), P(139, b - 2), P(136, b - 1), P(129, b - 1));
            path.AddLine(P(129, b - 1), P(61, b - 2));
            path.AddBezier(P(61, b - 2), P(54, b - 2), P(54, b - 6), P(54, b - 10));
            path.AddArc(m - 54, m - 54, 108, 108, b - 10, -52);
            path.AddBezier(P(54, a + 10), P(54, a + 6), P(54, a + 2), P(61, a + 2));
            path.AddLine(P(61, a + 2), P(129, a + 1));
            path.AddBezier(P(129, a + 1), P(136, a + 1), P(139, a + 2), P(139, a + 5));
            path.CloseFigure();
            return path;
        }
        private static readonly GraphicsPath[] slices = { Slice(0), Slice(1), Slice(2), Slice(3), Slice(4) };
        protected override void Paint(Graphics g)
        {
            const float m = Geometry.Mid;
            int chosen = Index(Hot);
            float hover = Progress(HoverStart, 145);
            for (int i = 4; i > 0; --i)
                Dot(g, m, m + 4, 149 + 3.5f * i, Color.FromArgb(53 - i * 11, 0, 0, 0));
            Dot(g, m, m, 149, C(0x514E48));
            Dot(g, m, m, 147.9f, Deep);
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 72 - 90;
                bool active = i == chosen;
                float fill = active ? .78f + .22f * hover : i == former ? .55f * (1 - hover) : 0;
                Color top = Mix(C(0x393733), Pressed == Hot && active ? Orange : C(0xFFB67B), fill);
                Color bottom = Mix(C(0x282623), C(0xF98C4B), fill);
                using (var b = new LinearGradientBrush(new PointF(0, 0), new PointF(298, 323), top, bottom))
                    g.FillPath(b, slices[i]);
                var at = Geometry.Polar(i == 0 ? 98 : i == 2 || i == 3 ? 96 : 100, angle);
                float x = at.X, y = at.Y;
                float t = Progress(14 * i, 187);
                if (i == 2)
                    x += 1;
                Color color = active ? Deep : Mix(Dim, Ink, t);
                Icon(g, Icons[i], x, y - 11 + 3 * (1 - t) - (active ? 1.8f * hover : 0), active ? 23.8f : 22, color);
                Label(g, Labels[i], x, y + 14 + 3 * (1 - t), i == 2 ? 11.6f : 12.2f, color, true);
            }
            if (chosen >= 0)
                Arc(g, m, m, 143.7f, Angle(Time) - 16, 32, Orange, 2.4f);
            Dot(g, m, m, 48.5f, Quiet);
            Dot(g, m, m, 47.5f, Paper);
            if (chosen < 0)
            {
                string count = words.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
                Label(g, count, m, m - 9, count.Length >= 6 ? 17 : count.Length >= 4 ? 23 : 30, Ink, false, 0, true);
                Label(g, words == 1 ? "W O R D" : "W O R D S", m, m + 15, 9.2f, Clay, true);
            }
            else
            {
                var clue = Clues[chosen].Split('\n');
                Label(g, clue[0], m, m - 9, 12.3f, Ink, true);
                Label(g, clue[1], m, m + 9, 11.6f, Clay, true);
            }
        }
    }

    internal sealed class MoreScene : Scene
    {
        private static readonly string[] names = { "Remove formatting", "Remove extra spaces", "Join lines from a PDF", "Make a single line" };
        internal static readonly Tool[] Actions = { Tool.Plain, Tool.Spacing, Tool.Paragraphs, Tool.OneLine };
        private readonly string[] hints;
        internal MoreScene(Clip item) : base(436, 363)
        {
            hints = new[]{item.Rich?"Keep text and line breaks, drop fonts and links.":"This copy is already plain text.",
                "Keep tabs and line breaks intact.","Reconnect wrapped lines. Keep paragraphs.","Replace all line breaks and tabs with spaces."};
        }
        internal override string Accessible => "More text tools. Choose an action to review its result.";
        internal override string Key(Keys k) => k == Keys.Back ? "back" : base.Key(k);
        protected override void Paint(Graphics g)
        {
            Card(g, 16, 14, 404, 329, 22);
            Button(g, "back", "", 35, 33, 31, 30, false, false, "back");
            Label(g, "More text tools", 78, 48, 17, Ink, true, 250);
            Button(g, "close", "", 376, 33, 28, 30, false, false, "close");
            for (int i = 0; i < 4; i++)
            {
                string id = "action" + i;
                int y = 79 + 62 * i;
                bool on = Hot == id;
                Area(id, 33, y, 370, 58);
                float hot = on ? Progress(HoverStart, 140) : 0;
                Box(g, 33, y, 370, 58, 13, Mix(Soft, Peach, hot), on ? Mix(Soft, Orange, hot) : (Color?)null);
                Icon(g, Actions[i].ToString(), 58, y + 28, 20, Orange);
                Label(g, names[i], 81, y + 18, 13.6f, Ink, true, 290);
                Label(g, hints[i], 81, y + 38, 11.6f, Dim, false, 292);
                Icon(g, "right", 386, y + 29, 15, on ? Orange : Dim);
            }
        }
    }
}
