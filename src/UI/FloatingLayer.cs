using System;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using SmartClipboard.Windows;
using SmartClipboard.Core;

namespace SmartClipboard.UI
{
    internal sealed class FloatingLayer : Form
    {
        internal readonly Scene Page;
        private readonly float scale;
        private readonly Timer frames = new Timer();
        private readonly Stopwatch clock = new Stopwatch();
        private LayerBuffer buffer;
        private bool ready, pressing, movable, dragging;
        private Point origin, grip, resting;
        private readonly bool panel;
        private bool entering, reuseOpening;
        private const int EntranceMs = 182;
        private readonly Action<string> execute;
        private int Now => (int)Math.Min(clock.ElapsedMilliseconds, int.MaxValue);
        internal FloatingLayer(Point point, Scene page, Action<string> execute, bool animate = true)
        {
            this.execute = execute;
            Page = page;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            ShowInTaskbar = false;
            Text = "Smart Clipboard";
            AccessibleName = page.Accessible;
            Bounds = DisplayInfo.At(point).Locate(point, page.Width, page.Height, page.Passive, out scale);
            if (page is HistoryScene h)
                h.Invalidate = Redraw;
            page.Reduced = !animate || !PasteTarget.Animations || SystemInformation.HighContrast;
            panel = !Page.Passive && !(Page is ToolWheel);
            frames.Tick += (s, e) => Render(true);
        }
        protected override bool ShowWithoutActivation => Page != null && Page.Passive;
        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x80000 | 0x80; if (ShowWithoutActivation) cp.ExStyle |= 0x08000000; return cp; }
        }
        protected override void WndProc(ref Message m)
        {
            if (ShowWithoutActivation && m.Msg == 0x21)
            { m.Result = new IntPtr(3); return; }
            base.WndProc(ref m);
        }
        internal void Redraw() => Render(false);
        private void Render(bool tick)
        {
            if (buffer == null || IsDisposed || Disposing)
                return;
            int now = Now;
            // The host can move and fade an unchanged panel from its existing
            // surface. Repaint immediately on real input or an asynchronous edit.
            if (tick && reuseOpening)
                Page.Time = now;
            else
            {
                reuseOpening = false;
                buffer.Draw(g => { Art.Prepare(g, scale); Page.Draw(g, now, panel); });
            }
            if (Page.Done)
            { Close(); return; }
            float opacity = Page.Opacity;
            if (Page is CopyPill pill)
                opacity *= pill.Fade;
            Point at = Location;
            if (entering)
            {
                if (!(pressing && movable))
                {
                    at = resting;
                    at.Y += (int)Math.Round(8 * scale * (1 - Art.Ease(now / (float)EntranceMs)));
                }
                if (now >= EntranceMs || pressing && movable)
                    entering = reuseOpening = false;
            }
            buffer.Present(Handle, at, (byte)Math.Round(Math.Min(1, opacity) * 255));
            int delay = Page.FrameDelay;
            if (delay == 0)
                frames.Stop();
            else
            { frames.Interval = delay; frames.Start(); }
        }
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            buffer = new LayerBuffer(Size);
            if (panel && !Page.Reduced)
            {
                resting = Location;
                Page.MotionEnd = EntranceMs;
                buffer.Draw(g => { Art.Prepare(g, scale); Page.Draw(g, 0, true); });
                entering = reuseOpening = true;
            }
            clock.Start();
            Render(true);
        }
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ready = true;
            if (!Page.Passive)
                Activate();
        }
        protected override void OnFormClosing(FormClosingEventArgs e) { ready = false; base.OnFormClosing(e); }
        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (!Page.Passive && ready && !IsDisposed && !Disposing && Visible)
            { ready = false; Close(); }
        }
        private string At(MouseEventArgs e) => Page.Hit(e.X / scale, e.Y / scale);
        private void Hover(string id)
        {
            if (Page.Hot == id || IsDisposed || Disposing)
                return;
            Page.Hover(id, Now);
            Cursor = id == "" ? Cursors.Default : Cursors.Hand;
            Redraw();
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (pressing && movable)
            {
                var point = Cursor.Position;
                if (!dragging && !Geometry.StartedDrag(origin, point, SystemInformation.DragSize))
                    return;
                dragging = true;
                Page.Pressed = "";
                Cursor = Cursors.Hand;
                Location = Geometry.MoveWindow(Screen.FromPoint(point).WorkingArea, point, grip, Size);
                return;
            }
            string key = At(e);
            Hover(key);
            var pointer = key != "" || Page.CanDrag(e.X / scale, e.Y / scale) ? Cursors.Hand : Cursors.Default;
            if (Cursor != pointer)
                Cursor = pointer;
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (Visible && !pressing)
                Hover("");
        }
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture && pressing && MouseButtons != MouseButtons.None && !Disposing && !IsDisposed)
            {
                pressing = dragging = movable = false;
                Page.Pressed = "";
                if (Page is CopyPill pill)
                    pill.Resume(Now);
                Redraw();
            }
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
            { Close(); return; }
            pressing = true;
            dragging = false;
            movable = Page.CanDrag(e.X / scale, e.Y / scale);
            origin = Cursor.Position;
            grip = e.Location;
            if (movable && Page is CopyPill pill)
                pill.Pause(Now);
            Capture = true;
            Page.Pressed = At(e);
            Redraw();
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!pressing || IsDisposed)
                return;
            pressing = false;
            Capture = false;
            var key = At(e);
            if (Page is CopyPill pill && key != "open")
                pill.Resume(Now);
            if (dragging)
            {
                dragging = movable = false;
                Page.Pressed = "";
                Page.Hover(key, Now);
                Cursor = Cursors.Hand;
                Redraw();
                return;
            }
            var initial = Page.Pressed;
            Page.Pressed = "";
            if (!ClientRectangle.Contains(e.Location) || (Page is ToolWheel && key == ""))
            { Close(); return; }
            if (Page is ToolWheel || initial == key)
                Act(key);
            else
                Redraw();
        }
        protected override void OnMouseWheel(MouseEventArgs e) { Page.Scroll(e.Delta > 0 ? -1 : 1); Redraw(); }
        private void Act(string key)
        {
            Page.Time = Now;
            if (key == "close")
            { Close(); return; }
            if (key != "" && !Page.Activate(key))
                execute(key);
            if (!IsDisposed)
                Redraw();
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            if (key == Keys.Enter || key == Keys.Space || key == Keys.Escape || key == Keys.Tab || key == (Keys.Tab | Keys.Shift)
              || key == Keys.Left || key == Keys.Up || key == Keys.Down || key == Keys.Right || key == Keys.Back || key == (Keys.Control | Keys.Enter))
            {
                if (Page is HistoryScene h && h.Typing && key == Keys.Space)
                { Page.Character(' '); Redraw(); return true; }
                Page.Time = Now;
                Act(Page.Key(key));
                return true;
            }
            return base.ProcessCmdKey(ref msg, key);
        }
        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            if (Page.Character(e.KeyChar))
            { e.Handled = true; Redraw(); }
            else
                base.OnKeyPress(e);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            { frames.Dispose(); buffer?.Dispose(); buffer = null; (Page as IDisposable)?.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
