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
        internal int MotionEnd = 247;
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
        internal void Draw(Graphics g, int time, bool hostMovesPanel = false)
        {
            Time = time;
            Areas.Clear();
            var state = g.Save();
            try
            {
                if (!Reduced && !hostMovesPanel)
                {
                    bool wheel = this is ToolWheel;
                    float rest = 1 - Ease(time / 212f);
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
        internal int QuietMs { get; private set; }
        internal CopyPill AfterCopy(long sinceLastMs)
        {
            // Only presentation waits for a pause. The caller has already
            // recorded the clip and updated all paste shortcuts.
            QuietMs = sinceLastMs >= 0 && sinceLastMs < 800 ? 260 : 0;
            return this;
        }
        internal readonly bool Invokable;
        internal readonly string Message;
        private readonly int lifetime, index, count;
        private int paused = -1, held;
        private int Life => (paused >= 0 ? paused : Time) - held;
        internal CopyPill(string message = null, int duration = 2350, bool action = false) : base(message == null ? 257 : Math.Min(486, Math.Max(182, 114 + message.Length * 8)), 76)
        { Message = message; Tools = message == null; Invokable = Tools || action; lifetime = duration; }
        internal CopyPill(int position, int total) : this(
            position == total ? "Done   ·   " + total + " / " + total : "Queue   ·   " + position + " / " + total, 1460)
        {
            index = position;
            count = total;
        }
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
        internal override string Accessible => Tools ? "Copied. Open text tools or add this copy to the queue" : Message;
        internal override bool Done => Life >= lifetime;
        internal override int FrameDelay
        {
            get
            {
                if (base.FrameDelay > 0)
                    return 15;
                if (paused >= 0)
                    return 0;
                int left = lifetime - Life;
                if (Reduced)
                    return Math.Max(1, left);
                // A static status can sleep right up to the fade. Only the
                // interactive copy shortcut has a running countdown line.
                return left <= 175 ? 15 : Tools ? 65 : left - 170;
            }
        }
        internal override void Hover(string id, int time)
        {
            if (Invokable && (id == "open" || id == "enqueue"))
                Pause(time);
            else
                Resume(time);
            base.Hover(id, time);
        }
        internal override string Hit(float x, float y)
        {
            if (!Invokable || x < 13 || x > Width - 13 || y <= 13 || y >= 56)
                return "";
            return Tools && x >= 129 && x <= 219 ? "enqueue" : "open";
        }
        internal float Fade => Reduced ? 1 : Smooth((lifetime - Life) / 170f);
        protected override void Paint(Graphics g)
        {
            float t = Progress(0, 225);
            float h = Hot == "open" ? Progress(HoverStart, 125) : 0;
            float w = (Width - 27) * (.84f + .16f * t);
            for (int i = 9; i > 0; i -= 3)
                Box(g, 14 - i, 17 - i, w + i * 2, 40 + i * 2, 15 + i, Color.FromArgb(4 + (9 - i) * 3, 0, 0, 0));
            Box(g, 14, 13, w, 42, 15, Mix(Paper, Soft, h), Mix(C(0x59544D), Orange, h));
            if (count > 0)
            {
                float progress = (index - 1 + Progress(0, 180)) / count;
                Arc(g, 36, 34, 10, 0, 360, Quiet, 2.2f);
                if (progress > 0)
                    Arc(g, 36, 34, 10, -90, 360 * progress, Orange, 2.2f);
                if (index == count)
                    Icon(g, "check", 36, 34, 12, Clay);
                else
                    Dot(g, 36, 34, 2.4f, Clay);
            }
            else
                Mark(g, 36, 34, 21, Reduced ? 1 : Pop(Time / 218f));
            if (t > .50f)
            {
                Color colour = Mix(Paper, Ink, Progress(45, 144));
                for (int r = -1; r <= 1; r++)
                    for (int c = 0; c <= 1; c++)
                        Dot(g, 14 + w - 17 + c * 4, 34 + 4 * r, .96f, Mix(Quiet, Dim, .58f + .42f * h));
                if (Tools)
                {
                    Label(g, Hot == "open" ? "Tools" : "Copied", 79, 33, 13, colour, true);
                    Icon(g, "right", 114 + 2 * h, 34, 14, Mix(Orange, Clay, h));
                    float q = Hot == "enqueue" ? Progress(HoverStart, 125) : 0;
                    var state = g.Save();
                    Zoom(g, 174, 34, Pressed == "enqueue" ? .96f : 1 + q * .024f);
                    Box(g, 132, 19, 84, 30, 10, Mix(Paper, Mix(Peach, Orange, q), t));
                    Label(g, "+ Queue", 174, 33, 12.5f, Mix(Paper, Mix(Clay, Deep, q), t), true);
                    g.Restore(state);
                    if (!Reduced)
                        Stroke(g, 29, 52, 29 + (w - 31) * Math.Max(0, 1 - (float)Life / lifetime), 52, Orange, 1.7f);
                }
                else
                    Label(g, Message, 55, 33, 12.5f, colour, true, Width - 94);
            }
        }
    }

    internal sealed class ToolWheel : Scene, IDisposable
    {
        private readonly int words;
        private Bitmap face;
        private float faceScale;
        public void Dispose()
        {
            face?.Dispose();
            face = null;
        }
        private static readonly string[] Labels = { "Fix English", "Rewrite", "Change case", "More", "History" };
        private static readonly string[] Icons = { "writing", "tone", "LetterCase", "more", "history" };
        private static readonly string[] Clues = { "Spelling\n& grammar", "Formal\nor casual", "Upper or\nlowercase", "Cleanup\n& guide", "Recent\n& queued" };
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
        private static void Base(Graphics g)
        {
            const float m = Geometry.Mid;
            for (int i = 4; i > 0; --i)
                Dot(g, m, m + 4, 149 + 3.5f * i, Color.FromArgb(53 - i * 11, 0, 0, 0));
            Dot(g, m, m, 149, C(0x514E48));
            Dot(g, m, m, 147.9f, Deep);
        }

        private void Sector(Graphics g, int i, bool active, float fill, float lift, float t)
        {
            const float m = Geometry.Mid;
            float angle = i * 72 - 90;
            Color top = Mix(C(0x393733), Pressed == Hot && active ? Orange : C(0xFFB67B), fill);
            Color bottom = Mix(C(0x282623), C(0xF98C4B), fill);
            using (var b = new LinearGradientBrush(new PointF(0, 0), new PointF(298, 323), top, bottom))
                g.FillPath(b, slices[i]);
            var at = Geometry.Polar(i == 0 ? 98 : i == 2 || i == 3 ? 96 : 100, angle);
            float x = at.X + (at.X - m) * .026f * lift;
            float y = at.Y + (at.Y - m) * .026f * lift;
            if (i == 2)
                x += 1;
            Color color = active ? Deep : Mix(Dim, Ink, t);
            Icon(g, Icons[i], x, y - 11 + 3 * (1 - t), 22 + 1.8f * lift, color);
            Label(g, Labels[i], x, y + 14 + 3 * (1 - t), i == 2 ? 11.6f : 12.2f, color, true);
        }

        // Once the wheel is open, reuse the unselected face at the actual display
        // scale. Only the old and new wedges, pointer and hub change on hover.
        private bool DrawFace(Graphics g)
        {
            if (Reduced || Time < 245)
                return false;
            float scale;
            using (var transform = g.Transform)
            {
                var m = transform.Elements;
                scale = m[0];
                if (scale <= 0 || scale > 2.5f || m[3] != scale || m[1] != 0 || m[2] != 0 ||
                    Math.Abs(m[4]) > .001 || Math.Abs(m[5]) > .001)
                    return false;
            }
            if (face == null || faceScale != scale)
            {
                Dispose();
                faceScale = scale;
                int size = (int)Math.Ceiling(Width * scale);
                face = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using (var background = Graphics.FromImage(face))
                {
                    Prepare(background, scale);
                    Base(background);
                    for (int i = 0; i < 5; i++)
                        Sector(background, i, false, 0, 0, 1);
                }
            }
            var state = g.Save();
            g.ResetTransform();
            g.DrawImageUnscaled(face, Point.Empty);
            g.Restore(state);
            return true;
        }
        protected override void Paint(Graphics g)
        {
            const float m = Geometry.Mid;
            int chosen = Index(Hot);
            float hover = Progress(HoverStart, 135);
            bool cached = DrawFace(g);
            if (!cached)
                Base(g);
            for (int i = 0; i < 5; i++)
            {
                bool active = i == chosen;
                float fill = active ? .64f + .36f * hover : i == former ? .56f * (1 - hover) : 0;
                if (cached && fill <= 0)
                    continue;
                float lift = active ? hover : i == former ? .5f * (1 - hover) : 0;
                Sector(g, i, active, fill, lift, Progress(14 * i, 187));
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
        internal MoreScene(Clip item) : base(436, 416)
        {
            hints = new[]{item.Rich?"Keep text and line breaks, drop fonts and links.":"This copy is already plain text.",
                "Keep tabs and line breaks intact.","Reconnect wrapped lines. Keep paragraphs.","Replace all line breaks and tabs with spaces."};
        }
        internal override string Accessible => "More text tools and shortcut guide.";
        internal override string Key(Keys k) => k == Keys.Back ? "back" : base.Key(k);
        protected override void Paint(Graphics g)
        {
            Card(g, 16, 14, 404, 382, 22);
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
            Button(g, "guide", "Shortcut guide", 33, 334, 370, 42, false, true);
            Icon(g, "right", 386, 355, 16, Clay);
        }
    }
}
