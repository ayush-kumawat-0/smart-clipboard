using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace SmartClipboard.Windows
{
    // A top-down premultiplied bitmap preserves transparent corners without a colour key.
    // Reuse the DC and surface until the popup closes.
    internal sealed class LayerBuffer : IDisposable
    {
        private IntPtr dc, handle, old;
        private Bitmap buffer;
        private readonly Size size;
        internal LayerBuffer(Size size)
        {
            this.size = size;
            try
            {
                dc = CreateCompatibleDC(IntPtr.Zero);
                if (dc == IntPtr.Zero)
                    throw new Win32Exception();
                var info = new Info
                {
                    HeaderSize = 40,
                    Width = size.Width,
                    Height = -size.Height,
                    Planes = 1,
                    Bits = 32
                };
                handle = CreateDIBSection(dc, ref info, 0, out var bits, IntPtr.Zero, 0);
                if (handle == IntPtr.Zero || bits == IntPtr.Zero)
                    throw new Win32Exception();
                old = SelectObject(dc, handle);
                if (old == IntPtr.Zero)
                    throw new Win32Exception();
                buffer = new Bitmap(size.Width, size.Height, size.Width * 4, PixelFormat.Format32bppPArgb, bits);
            }
            catch { Dispose(); throw; }
        }

        internal void Draw(Action<Graphics> paint)
        {
            using (var g = Graphics.FromImage(buffer))
            {
                g.Clear(Color.Transparent);
                paint(g);
            }
        }

        internal bool Patch(Func<Graphics, bool> paint)
        {
            using (var g = Graphics.FromImage(buffer))
                return paint(g);
        }

        internal void Present(IntPtr window, Point location, byte opacity)
        {
            Point src = Point.Empty;
            Size bounds = size;
            var blend = new Blend { Alpha = opacity, Format = 1 };
            if (!UpdateLayeredWindow(window, IntPtr.Zero, ref location, ref bounds, dc, ref src, 0, ref blend, 2))
                throw new Win32Exception();
        }

        public void Dispose()
        {
            buffer?.Dispose();
            buffer = null;
            if (dc != IntPtr.Zero && old != IntPtr.Zero)
                SelectObject(dc, old);
            if (handle != IntPtr.Zero)
                DeleteObject(handle);
            if (dc != IntPtr.Zero)
                DeleteDC(dc);
            dc = handle = old = IntPtr.Zero;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Info
        {
            public int HeaderSize, Width, Height;
            public ushort Planes, Bits;
            public int Compression, ImageSize, Horz, Vert, Used, Important, Color;
        }
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct Blend { public byte Operation, Flags, Alpha, Format; }

        [DllImport("gdi32.dll", SetLastError = true)] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll", SetLastError = true)] private static extern IntPtr CreateDIBSection(IntPtr dc, ref Info info, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("gdi32.dll", SetLastError = true)] private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(IntPtr win, IntPtr dest, ref Point location, ref Size size,
            IntPtr source, ref Point origin, uint key, ref Blend blend, uint flags);
    }
}
