using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SmartClipboard.Core;

namespace SmartClipboard.Windows
{
    internal struct DisplayInfo
    {
        internal readonly Rectangle Work;
        internal readonly float Scale;
        internal DisplayInfo(Rectangle work, float scale) { Work = work; Scale = scale; }

        internal static DisplayInfo At(Point pt)
        {
            Rectangle work = Screen.FromPoint(pt).WorkingArea;
            IntPtr monitor = MonitorFromPoint(pt, 2);
            float scale = 1;
            if (monitor != IntPtr.Zero && GetDpiForMonitor(monitor, 0, out uint dpi, out _) == 0 && dpi > 0)
                scale = dpi / 96f;
            return new DisplayInfo(work, scale);
        }

        internal Rectangle Locate(Point pt, int width, int height, bool beside, out float scale)
        {
            scale = Geometry.Fit(Scale, Work, width, height);
            var size = new Size((int)Math.Round(width * scale), (int)Math.Round(height * scale));
            return Geometry.Place(Work, pt, size, beside, (int)Math.Round(10 * scale));
        }

        [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(Point point, int flags);
        [DllImport("shcore.dll")] private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);
    }
}
