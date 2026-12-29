using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;

namespace SmartClipboard.Core
{
    internal static class Images
    {
        private static int Big(byte[] b, int i) => (b[i] << 24) | (b[i + 1] << 16) | (b[i + 2] << 8) | b[i + 3];
        private static bool Size(int w, int h) => w > 0 && h > 0 && w <= 16384 && h <= 16384 && (long)w * h <= 12000000;
        private static int Offset(byte[] b)
        {
            if (b == null || b.Length < 40)
                return -1;
            int header = BitConverter.ToInt32(b, 0), format = BitConverter.ToInt32(b, 16);
            int depth = BitConverter.ToUInt16(b, 14);
            if ((header != 40 && header != 108 && header != 124) || (format != 0 && format != 3)
              || BitConverter.ToUInt16(b, 12) != 1 || (depth != 24 && depth != 32) || BitConverter.ToInt32(b, 32) != 0)
                return -1;
            int w = BitConverter.ToInt32(b, 4), h = BitConverter.ToInt32(b, 8);
            if (h == int.MinValue || !Size(w, Math.Abs(h)))
                return -1;
            int offset = header + (format == 3 && header == 40 ? 12 : 0);
            return offset + ((w * depth + 31) / 32) * 4L * Math.Abs(h) <= b.Length ? offset : -1;
        }

        internal static bool Valid(byte[] png, byte[] dib)
        {
            if (png == null && dib == null)
                return false;
            if (png != null && (png.Length < 33 || Big(png, 0) != unchecked((int)0x89504e47) || Big(png, 4) != 0x0d0a1a0a ||
                Big(png, 8) != 13 || Big(png, 12) != 0x49484452 || !Size(Big(png, 16), Big(png, 20))))
                return false;
            return dib == null || Offset(dib) >= 0;
        }
        internal static string Dimensions(byte[] png, byte[] dib)
        {
            return png != null ? Big(png, 16) + " × " + Big(png, 20) : BitConverter.ToInt32(dib, 4) + " × " + Math.Abs(BitConverter.ToInt32(dib, 8));
        }

        private static Bitmap Decode(Clip clip)
        {
            using (var ms = new MemoryStream())
            {
                if (clip.Png != null)
                    ms.Write(clip.Png, 0, clip.Png.Length);
                else
                {
                    byte[] d = clip.Dib;
                    int offset = Offset(d);
                    if (offset < 0)
                        throw new InvalidDataException();
                    // Only copy pixel rows. Do not follow linked device profiles from a DIBV5 header.
                    using (var w = new BinaryWriter(ms, Encoding.UTF8, true))
                    {
                        w.Write((ushort)0x4D42);
                        w.Write(d.Length - offset + 54);
                        w.Write(0);
                        w.Write(54);
                        w.Write(40);
                        w.Write(d, 4, 12);
                        w.Write(new byte[24]);
                        w.Write(d, offset, d.Length - offset);
                    }
                }
                ms.Position = 0;
                using (var src = Image.FromStream(ms, false, true))
                    return new Bitmap(src);
            }
        }
        // Thumbnails are requested only for visible history rows. Preserve the aspect ratio.
        internal static Bitmap Thumbnail(Clip clip)
        {
            if (clip?.Kind != Kind.Image)
                return null;
            using (var image = Decode(clip))
            {
                double scale = 72d / Math.Max(image.Width, image.Height);
                return new Bitmap(image, Math.Max(1, (int)Math.Round(image.Width * scale)), Math.Max(1, (int)Math.Round(image.Height * scale)));
            }
        }
        internal static string Save(Clip clip, string folder, DateTime when)
        {
            if (clip.Kind != Kind.Image || !Directory.Exists(folder))
                throw new IOException();
            using (var image = Decode(clip))
            {
                string stem = "Clipboard " + when.ToString("yyyy-MM-dd HHmmss", System.Globalization.CultureInfo.InvariantCulture);
                for (int i = 0; i < 100; i++)
                {
                    string path = Path.Combine(folder, stem + (i == 0 ? "" : " (" + i + ")") + ".png");
                    FileStream file;
                    try
                    { file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None); }
                    catch (IOException) when (File.Exists(path)) { continue; }
                    try
                    { using (file) image.Save(file, ImageFormat.Png); return path; }
                    catch { try { File.Delete(path); } catch (IOException) { } throw; }
                }
            }
            throw new IOException();
        }
    }
}
