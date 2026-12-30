using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using SmartClipboard.Core;
using SmartClipboard.Windows;
using static SmartClipboard.UI.Art;
namespace SmartClipboard.UI
{
    internal sealed class AreaPicker : Form
    {
        private readonly Bitmap screen;
        private readonly float scale;
        private Rectangle box;
        private Point anchor;
        private bool dragging;
        internal static Rectangle FromPoints(Point a, Point b, Size bounds)
        {
            int x = Math.Min(bounds.Width, Math.Max(0, b.X));
            int y = Math.Min(bounds.Height, Math.Max(0, b.Y));
            return Rectangle.FromLTRB(Math.Min(a.X, x), Math.Min(a.Y, y), Math.Max(a.X, x), Math.Max(a.Y, y));
        }
        internal AreaPicker(Rectangle bounds, Bitmap bitmap, float dpi)
        {
            screen = bitmap;
            scale = dpi;
            Text = "Copy screen text";
            AccessibleName = "Drag around the text to copy it. Press Escape to cancel.";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            Cursor = Cursors.Cross;
            KeyPreview = true;
            BackColor = Deep;
        }
        internal static Bitmap Pick(out Rectangle area, Action<AreaPicker> active = null)
        {
            area = Rectangle.Empty;
            var point = Cursor.Position;
            var bounds = Screen.FromPoint(point).Bounds;
            if ((long)bounds.Width * bounds.Height > 36000000)
                throw new InvalidOperationException();
            using (var snapshot = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppRgb))
            {
                using (var g = Graphics.FromImage(snapshot))
                    g.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);
                using (var form = new AreaPicker(bounds, snapshot, DisplayInfo.At(point).Scale))
                {
                    active?.Invoke(form);
                    try
                    {
                        if (form.ShowDialog() != DialogResult.OK)
                            return null;
                    }
                    finally { active?.Invoke(null); }
                    area = form.box;
                    area.Offset(bounds.Location);
                    if ((long)area.Width * area.Height > 12000000)
                        throw new System.IO.InvalidDataException();
                    return snapshot.Clone(form.box, PixelFormat.Format24bppRgb);
                }
            }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.DrawImageUnscaled(screen, Point.Empty);
            using (var dim = new SolidBrush(Color.FromArgb(120, 21, 20, 18)))
                g.FillRectangle(dim, e.ClipRectangle);
            if (box.Width > 0 && box.Height > 0)
            {
                g.DrawImage(screen, box, box, GraphicsUnit.Pixel);
                using (var p = new Pen(Orange, Math.Max(2, scale * 1.5f)))
                    g.DrawRectangle(p, box);
                foreach (int x in new[] { box.Left, box.Right })
                    foreach (int y in new[] { box.Top, box.Bottom })
                        Dot(g, x, y, 3 * scale, Clay);
            }
            else if (!dragging)
            {
                Prepare(g, scale);
                float x = ClientSize.Width / (2 * scale);
                Box(g, x - 183, 29, 366, 48, 17, Paper, Quiet);
                Mark(g, x - 158, 53, 20);
                Label(g, "Drag around text to copy", x - 38, 52, 13.4f, Ink, true);
                Box(g, x + 66, 39, 104, 28, 10, Soft);
                Label(g, "Esc to cancel", x + 118, 53, 12.1f, Clay, true);
            }
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            { DialogResult = DialogResult.Cancel; return; }
            anchor = e.Location;
            dragging = true;
            Capture = true;
            box = Rectangle.Empty;
            Invalidate();
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!dragging)
                return;
            var next = FromPoints(anchor, e.Location, ClientSize);
            var dirty = box.IsEmpty ? next : Rectangle.Union(box, next);
            dirty.Inflate(18, 18);
            box = next;
            Invalidate(dirty);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!dragging)
                return;
            dragging = false;
            Capture = false;
            box = FromPoints(anchor, e.Location, ClientSize);
            DialogResult = box.Width >= 6 && box.Height >= 6 ? DialogResult.OK : DialogResult.Cancel;
        }
        internal void CancelPick()
        {
            dragging = false;
            Capture = false;
            box = Rectangle.Empty;
            DialogResult = DialogResult.Cancel;
        }
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
            Focus();
        }
        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (Visible && DialogResult == DialogResult.None)
                CancelPick();
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if ((keyData & Keys.KeyCode) != Keys.Escape)
                return base.ProcessCmdKey(ref msg, keyData);
            CancelPick();
            return true;
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            { e.SuppressKeyPress = true; CancelPick(); }
            else
                base.OnKeyDown(e);
        }
    }

    internal sealed class ScreenReview : Form
    {
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if ((keyData & Keys.KeyCode) != Keys.Escape)
                return base.ProcessCmdKey(ref msg, keyData);
            moving = false;
            Capture = false;
            DialogResult = DialogResult.Cancel;
            return true;
        }
        private readonly RichTextBox editor;
        private readonly float scale;
        private readonly int count;
        private readonly bool original, copied;
        private readonly Timer entrance = new Timer { Interval = 15 };
        private Point grip;
        private bool moving;
        private readonly Font normal, buttonFont;
        internal string Result => ScreenText.ForWindows(editor.Text);
        internal ScreenReview(ScreenText source, Point location, DisplayInfo display, bool copied = true, bool animate = false)
        {
            this.copied = copied;
            Text = "Review screen text";
            AccessibleName = Text;
            BackColor = Paper;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            FormBorderStyle = FormBorderStyle.None;
            Bounds = display.Locate(location, 506, 355, false, out scale);
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            KeyPreview = true;
            count = source.Doubts.Count;
            original = source.Original;
            int S(int v) => (int)Math.Round(v * scale);
            normal = Face(15 * scale);
            buttonFont = Face(13 * scale, true);
            editor = new RichTextBox
            {
                Bounds = new Rectangle(S(27), S(87), S(452), S(183)),
                Font = normal,
                AccessibleName = "Recognised text",
                BorderStyle = BorderStyle.None,
                BackColor = Soft,
                ForeColor = Ink,
                DetectUrls = false,
                MaxLength = TextTools.MaxChars,
                AcceptsTab = true,
                WordWrap = false,
                Text = source.Text
            };
            Controls.Add(editor);
            // Bound formatting work even for a capture of an entire dense terminal.
            foreach (var span in source.Doubts.GetRange(0, Math.Min(count, 300)))
            {
                editor.Select(span.Start, span.Length);
                editor.SelectionBackColor = Clay;
                editor.SelectionColor = Deep;
            }
            editor.Select(0, 0);
            editor.ScrollToCaret();
            Button Add(string text, int left, int width, bool primary)
            {
                var b = new Button
                {
                    Text = text,
                    Font = buttonFont,
                    FlatStyle = FlatStyle.Flat,
                    UseVisualStyleBackColor = false,
                    BackColor = primary ? Orange : Soft,
                    ForeColor = primary ? Deep : Ink,
                    Cursor = Cursors.Hand,
                    Bounds = new Rectangle(S(left), S(299), S(width), S(36)),
                    DialogResult = primary ? DialogResult.OK : DialogResult.Cancel
                };
                b.FlatAppearance.BorderSize = 0;
                Controls.Add(b);
                return b;
            }
            CancelButton = Add("Close", 232, 91, false);
            var copy = Add(copied ? "Copy changes" : "Copy text", 333, 155, true);
            editor.TextChanged += (s, e) => copy.Enabled = !string.IsNullOrWhiteSpace(editor.Text) && Result.Length <= TextTools.MaxChars;
            KeyDown += (s, e) => { if (e.Control && e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; copy.PerformClick(); } };
            bool fade = animate && !SystemInformation.HighContrast && PasteTarget.Animations;
            if (fade)
                Opacity = .10;
            var clock = new System.Diagnostics.Stopwatch();
            entrance.Tick += (s, e) =>
            {
                float t = Smooth(clock.ElapsedMilliseconds / 180f);
                Opacity = .1 + .9 * t;
                if (t >= 1)
                    entrance.Stop();
            };
            Shown += (s, e) =>
            {
                Activate();
                editor.Focus();
                if (fade)
                { clock.Start(); entrance.Start(); }
            };
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && e.Y < 73 * scale)
            { grip = e.Location; moving = true; Capture = true; }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Cursor = moving || e.Y < 73 * scale ? Cursors.Hand : Cursors.Default;
            if (moving && Capture)
            {
                var point = Cursor.Position;
                Location = Geometry.MoveWindow(Screen.FromPoint(point).WorkingArea, point, grip, Size);
            }
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            moving = false;
            Capture = false;
            base.OnMouseUp(e);
        }
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (!Capture)
                moving = false;
            base.OnMouseCaptureChanged(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            Prepare(g, scale);
            Box(g, 1, 1, 504, 353, 1, Paper, Quiet);
            Box(g, 235, 8, 36, 3, 1.5f, Mix(Quiet, Dim, .24f));
            Mark(g, 33, 31, 22);
            Label(g, "Review screen text", 55, 31, 18, Ink, true, 340);
            string tip = original ? "Text read directly from the screen. Edit anything below." : count > 300 ? "Check spelling and symbols. First 300 uncertain words marked." : count > 0 ? "Check the highlighted words before pasting." : "Check numbers and symbols before pasting.";
            Label(g, tip, 22, 59, 12.5f, Dim, false, 462);
            Box(g, 17, 77, 472, 203, 12, Soft);
            Label(g, copied ? "Already copied" : "Review before copying", 23, 317, 12.3f, Clay, true, 195);
        }
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            { entrance?.Dispose(); normal?.Dispose(); buttonFont?.Dispose(); }
        }
    }
}
