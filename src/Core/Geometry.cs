using System;
using System.Drawing;

namespace SmartClipboard.Core
{
    internal static class Geometry
    {
        internal const int Side = 338;
        internal const float Inner = 51f, Outer = 149f, Mid = Side / 2f;
        internal const float Sweep = 72f, Start = -126f;
        internal const int Outside = -1, Centre = -2;

        internal static PointF Polar(float radius, float degrees)
        {
            double angle = degrees * Math.PI / 180;
            return new PointF(Mid + radius * (float)Math.Cos(angle), Mid + radius * (float)Math.Sin(angle));
        }

        internal static int Hit(float x, float y)
        {
            double dx = x - Mid, dy = y - Mid;
            double radius = Math.Sqrt(dx * dx + dy * dy);
            if (radius <= Inner - 5)
                return Centre;
            if (radius < Inner || radius > Outer)
                return Outside;
            double a = (Math.Atan2(dy, dx) * 180 / Math.PI - Start + 360) % 360;
            return (int)(a / Sweep);
        }

        internal static Rectangle Place(Rectangle work, Point anchor, Size size, bool beside, int gap)
        {
            int x = anchor.X - size.Width / 2;
            int y = anchor.Y - size.Height / 2;
            if (beside)
            {
                x = anchor.X + gap + size.Width <= work.Right ? anchor.X + gap : anchor.X - size.Width - gap;
                y = anchor.Y + gap + size.Height <= work.Bottom ? anchor.Y + gap : anchor.Y - size.Height - gap;
            }
            return new Rectangle(Math.Max(work.Left, Math.Min(x, work.Right - size.Width)),
                Math.Max(work.Top, Math.Min(y, work.Bottom - size.Height)), size.Width, size.Height);
        }

        internal static bool StartedDrag(Point start, Point now, Size tolerance) =>
            Math.Abs(now.X - start.X) * 2 >= tolerance.Width ||
            Math.Abs(now.Y - start.Y) * 2 >= tolerance.Height;

        // Use screen coordinates so the original grab point stays under the pointer.
        // Screens on the left of the primary display have negative coordinates.
        internal static Point MoveWindow(Rectangle work, Point cursor, Point offset, Size size) =>
            new Point(Math.Max(work.Left, Math.Min(cursor.X - offset.X, work.Right - size.Width)),
                Math.Max(work.Top, Math.Min(cursor.Y - offset.Y, work.Bottom - size.Height)));

        internal static float Fit(float scale, Rectangle work, int w, int h)
            => Math.Min(scale, Math.Min((float)work.Width / w, (float)work.Height / h));
    }
}
