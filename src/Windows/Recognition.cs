using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Automation;
using System.Windows.Automation.Text;
using SmartClipboard.Core;

namespace SmartClipboard.Windows
{
    internal static class ScreenAccess
    {
        internal static bool Fits(Rectangle box, Rectangle span)
        {
            var padded = box;
            padded.Inflate(3, 3);
            return padded.Contains(span) && span.Width >= box.Width * .55 && span.Height >= box.Height * .5;
        }
        // Query a single visible element after the overlay closes. Reject ranges that leak
        // outside the box. Prefer OCR to copying a hidden or off-screen part of a document.
        internal static ScreenText Read(Rectangle box)
        {
            try
            {
                var point = new System.Windows.Point(box.Left + box.Width / 2, box.Top + box.Height / 2);
                var el = AutomationElement.FromPoint(point);
                if (el == null || el.Current.IsOffscreen || el.Current.IsPassword || !el.TryGetCurrentPattern(TextPattern.Pattern, out var pat))
                    return null;
                var text = (TextPattern)pat;
                var selected = text.GetSelection();
                if (selected != null && selected.Length == 1)
                {
                    var original = Check(selected[0], box);
                    if (original != null)
                        return original;
                }
                var range = text.RangeFromPoint(new System.Windows.Point(box.Left + 1, box.Top + 1));
                var end = text.RangeFromPoint(new System.Windows.Point(box.Right - 1, box.Bottom - 1));
                if (range == null || end == null)
                    return null;
                range.MoveEndpointByRange(TextPatternRangeEndpoint.End, end, TextPatternRangeEndpoint.End);
                return Check(range, box);
            }
            catch (Exception) { return null; }
        }
        private static ScreenText Check(TextPatternRange range, Rectangle box)
        {
            var bounds = range.GetBoundingRectangles();
            if (bounds == null || bounds.Length == 0 || bounds.Length > 512)
                return null;
            Rectangle union = Rectangle.Empty;
            foreach (var b in bounds)
            {
                if (b.IsEmpty || b.Width <= 0 || b.Height <= 0)
                    return null;
                var span = Rectangle.FromLTRB((int)Math.Floor(b.Left), (int)Math.Floor(b.Top), (int)Math.Ceiling(b.Right), (int)Math.Ceiling(b.Bottom));
                union = union.IsEmpty ? span : Rectangle.Union(union, span);
            }
            if (!Fits(box, union))
                return null;
            if (!(range.GetAttributeValue(TextPattern.IsHiddenAttribute) is bool hidden) || hidden)
                return null;
            var raw = range.GetText(TextTools.MaxChars + 1);
            if (string.IsNullOrWhiteSpace(raw) || raw.Length > TextTools.MaxChars || raw.IndexOf('\0') >= 0)
                return null;
            return new ScreenText(raw);
        }
    }
    internal static class Recognition
    {
        private const string Lib = "tesseract55.dll";
        private const CallingConvention C = CallingConvention.Cdecl;
        private const DllImportSearchPath Paths = DllImportSearchPath.AssemblyDirectory | DllImportSearchPath.System32 | DllImportSearchPath.UseDllDirectoryForDependencies;
        [DefaultDllImportSearchPaths(Paths), DllImport(Lib, CallingConvention = C)] private static extern IntPtr TessBaseAPICreate();
        [DefaultDllImportSearchPaths(Paths), DllImport(Lib, CallingConvention = C)] private static extern int TessBaseAPIInit3(IntPtr api, byte[] path, [MarshalAs(UnmanagedType.LPStr)] string lang);
        [DefaultDllImportSearchPaths(Paths), DllImport(Lib, CallingConvention = C)] private static extern void TessBaseAPISetPageSegMode(IntPtr api, int mode);
        [DefaultDllImportSearchPaths(Paths), DllImport(Lib, CallingConvention = C)] private static extern void TessBaseAPISetImage(IntPtr api, byte[] gray, int width, int height, int bytesPerPixel, int stride);
        [DefaultDllImportSearchPaths(Paths), DllImport(Lib, CallingConvention = C)] private static extern void TessBaseAPISetSourceResolution(IntPtr api, int ppi);
        [DefaultDllImportSearchPaths(Paths), DllImport(Lib, CallingConvention = C)] private static extern IntPtr TessBaseAPIGetTsvText(IntPtr api, int page);
        [DefaultDllImportSearchPaths(Paths), DllImport(Lib, CallingConvention = C)] private static extern void TessDeleteText(IntPtr ptr);
        [DefaultDllImportSearchPaths(Paths), DllImport(Lib, CallingConvention = C)] private static extern void TessBaseAPIDelete(IntPtr api);
        private static byte[] Gray(Bitmap input, out int width, out int height)
        {
            long area = (long)input.Width * input.Height;
            if (area > 12000000 || input.Width > 16000 || input.Height > 16000)
                throw new InvalidDataException();
            int zoom = area < 2300000 && Math.Max(input.Width, input.Height) < 5000 ? 2 : 1;
            int w = input.Width * zoom, h = input.Height * zoom;
            width = w + 32;
            height = h + 32;
            var gray = new byte[width * height];
            int sum = 0, min = 255, max = 0;
            using (var enlarged = new Bitmap(w, h, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(enlarged))
                using (var a = new ImageAttributes())
                {
                    g.Clear(input.GetPixel(0, 0));
                    a.SetWrapMode(WrapMode.TileFlipXY);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(input, new Rectangle(0, 0, w, h), 0, 0, input.Width, input.Height, GraphicsUnit.Pixel, a);
                }
                var raw = enlarged.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                try
                {
                    var strip = new byte[w * 3];
                    for (int y = 0; y < h; y++)
                    {
                        Marshal.Copy(IntPtr.Add(raw.Scan0, y * raw.Stride), strip, 0, strip.Length);
                        for (int i = 0, j = (y + 16) * width + 16; i < strip.Length; i += 3)
                        {
                            int val = (strip[i] * 29 + strip[i + 1] * 150 + strip[i + 2] * 77) >> 8;
                            if (y >= 2 && y < h - 2 && i >= 6 && i < strip.Length - 6)
                            { if (val < min) min = val; if (val > max) max = val; }
                            sum += val >> 1;
                            gray[j++] = (byte)val;
                        }
                    }
                }
                finally { enlarged.UnlockBits(raw); }
            }
            // A flat crop can be hallucinated as a short word by some OCR models.
            // Check only the original image, before adding the synthetic white border.
            if (max - min < 12)
                return null;
            bool night = sum / (w * h) < 64;
            for (int y = 0; y < height; y++)
            {
                int edge = y * width;
                if (y < 16 || y >= height - 16)
                    for (int x = 0; x < width; x++)
                        gray[edge + x] = 255;
                else
                {
                    for (int x = 0; x < 16; x++)
                        gray[edge + x] = gray[edge + width - 1 - x] = 255;
                    if (night)
                        for (int x = 16; x < width - 16; x++)
                            gray[edge + x] = (byte)(255 - gray[edge + x]);
                }
            }
            return gray;
        }
        internal static ScreenText Read(Bitmap input, int language)
        {
            var root = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tessdata");
            string languages = Preferences.Models[language];
            foreach (string lang in languages.Split('+'))
                if (!File.Exists(Path.Combine(root, lang + ".traineddata")))
                    throw new FileNotFoundException();
            var data = Gray(input, out int width, out int height);
            if (data == null)
                return new ScreenText("", false);
            var h = TessBaseAPICreate();
            if (h == IntPtr.Zero)
                throw new InvalidOperationException();
            try
            {
                if (TessBaseAPIInit3(h, Encoding.UTF8.GetBytes(root + "\0"), languages) != 0)
                    throw new InvalidDataException();
                TessBaseAPISetPageSegMode(h, 6);
                TessBaseAPISetImage(h, data, width, height, 1, width);
                TessBaseAPISetSourceResolution(h, 300);
                var raw = TessBaseAPIGetTsvText(h, 0);
                if (raw == IntPtr.Zero)
                    return new ScreenText("", false);
                try
                {
                    int size = 0;
                    while (Marshal.ReadByte(raw, size) != 0)
                        if (++size > 8 * 1024 * 1024)
                            throw new InvalidDataException();
                    var bytes = new byte[size];
                    Marshal.Copy(raw, bytes, 0, size);
                    return ScreenText.ReadTsv(Encoding.UTF8.GetString(bytes));
                }
                finally { TessDeleteText(raw); }
            }
            finally { TessBaseAPIDelete(h); }
        }
    }
}
