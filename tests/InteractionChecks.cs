using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using SmartClipboard.UI;
using SmartClipboard.Windows;

namespace SmartClipboard.Tests
{
    internal static partial class Program
    {
        private static void PopupChecks()
        {
            Check("Single copies are immediate, bursts wait for a pause", () =>
            {
                Same(0, new CopyPill().AfterCopy(-1).QuietMs);
                Same(260, new CopyPill().AfterCopy(0).QuietMs);
                Same(260, new CopyPill("Queued", 2100, true).AfterCopy(799).QuietMs);
                Same(0, new CopyPill().AfterCopy(800).QuietMs);
            });
            Check("The copied chip sleeps on hover and expires after 2350 active ms", () =>
            {
                var c = new CopyPill();
                c.Hover("enqueue", 300);
                c.Time = 6000;
                Require(!c.Done && c.FrameDelay == 0);
                c.Hover("", 6000);
                c.Time = 8049;
                Require(!c.Done);
                c.Time++;
                Require(c.Done);
            });
            Check("Only mouse button presses count for outside dismissal", () =>
            {
                foreach (ushort button in new ushort[] { 1, 4, 16, 64, 256, 0x0401 })
                    Require(PopupMouse.ButtonDown(0, button));
                foreach (ushort flag in new ushort[] { 0, 2, 8, 32, 128, 512, 0x400, 0x800 })
                    Require(!PopupMouse.ButtonDown(0, flag));
                Require(!PopupMouse.ButtonDown(1, 1) && !PopupMouse.ButtonDown(2, 4));
            });
            Check("Outside presses use signed monitor coordinates", () =>
            {
                Same(new Point(-100, -2), PopupMouse.ScreenPoint(0xfffeff9c));
                Same(new Point(1600, 768), PopupMouse.ScreenPoint(0x03000640));
            });
        }

        private static byte[] FramePixels(Bitmap b)
        {
            var data = b.LockBits(new Rectangle(Point.Empty, b.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try
            {
                var bytes = new byte[data.Stride * b.Height];
                Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
                return bytes;
            }
            finally { b.UnlockBits(data); }
        }

        private static void HistoryHoverChecks()
        {
            Check("History hover stays idle after the pointer settles", () =>
            {
                using (var h = new HistoryScene(Demo.Data()))
                {
                    h.Time = 500;
                    h.Hover("row0", 500);
                    Same(0, h.FrameDelay);
                    h.Switch(1);
                    Require(h.FrameDelay > 0);
                    h.Time = 650;
                    Same(0, h.FrameDelay);
                }
            });
            Check("Tab, footer and confirmation changes require a full paint", () =>
            {
                using (var h = new HistoryScene(Demo.Data()))
                using (var b = Demo.Paint(h, 1, 500))
                using (var g = Graphics.FromImage(b))
                {
                    h.Hover("row0", 500);
                    Require(!h.PaintHover(g, "tab1") && !h.PaintHover(g, "clear"));
                    h.Activate("row0");
                    h.Time = 800;
                    h.Hover("go0", 800);
                    Require(!h.PaintHover(g, "row0"));
                    h.Activate("clear");
                    h.Time = 1100;
                    h.Hover("row1", 1100);
                    Require(!h.PaintHover(g, "row0"));
                }
            });
            foreach (float scale in new[] { 1f, 1.25f, 1.5f, 1.75f, 2f, 2.25f })
            foreach (int tab in new[] { 0, 1 })
            {
                Check($"History hover matches fresh pixels at {scale * 100}% on tab {tab}", () =>
                {
                    using (var h = new HistoryScene(Demo.Data(), tab))
                    using (var frame = Demo.Paint(h, scale, 500))
                    {
                        string[] targets = tab == 0 ? new[] { "row4", "go4", "row0", "row3", "row1", "" }
                            : new[] { "row0", "dn0", "up2", "row1", "go1", "go0", "" };
                        foreach (string id in targets)
                        {
                            var prev = h.Hot;
                            h.Hover(id, 500);
                            using (var g = Graphics.FromImage(frame))
                            {
                                Art.Prepare(g, scale);
                                Require(h.PaintHover(g, prev), "Missing partial paint for " + id);
                            }
                            using (var fresh = Demo.Paint(h, scale, 500))
                            {
                                var a = FramePixels(frame);
                                var b = FramePixels(fresh);
                                if (!a.SequenceEqual(b))
                                {
                                    int pos = 0;
                                    while (a[pos] == b[pos]) ++pos;
                                    throw new Exception($"Diff after {prev} to {id} at {pos / 4 % frame.Width},{pos / 4 / frame.Width}");
                                }
                            }
                        }
                    }
                });
            }
        }
    }
}
