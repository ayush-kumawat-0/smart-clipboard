// Generate the Windows icon from the same vector glyph used by the popup.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using SmartClipboard.UI;
internal static class MakeIcon
{
    private static byte[] Encode(int side)
    {
        using (var b = new Bitmap(side, side, PixelFormat.Format32bppArgb))
        using (var stream = new MemoryStream())
        using (var w = new BinaryWriter(stream))
        {
            using (var g = Graphics.FromImage(b))
                Art.AppIcon(g, side);
            if (side >= 128)
                b.Save(stream, ImageFormat.Png);
            else
            {
                // Smaller sizes use classic BGRA icon resources with 32-bit aligned transparency masks.
                int stride = ((side + 31) / 32) * 4;
                w.Write(40);
                w.Write(side);
                w.Write(side * 2);
                w.Write((short)1);
                w.Write((short)32);
                w.Write(0);
                w.Write(4 * side * side);
                w.Write(0);
                w.Write(0);
                w.Write(0);
                w.Write(0);
                byte[] mask = new byte[stride * side];
                for (int row = 0; row < side; row++)
                    for (int x = 0; x < side; x++)
                    {
                        Color pixel = b.GetPixel(x, side - 1 - row);
                        w.Write(pixel.ToArgb());
                        if (pixel.A == 0)
                            mask[row * stride + x / 8] |= (byte)(0x80 >> (x % 8));
                    }
                w.Write(mask);
            }
            return stream.ToArray();
        }
    }

    public static void Main(string[] args)
    {
        Write(Path.Combine(args[0], "SmartClipboard.ico"), new[] { 16, 20, 24, 32, 40, 48, 64, 128, 256 });
        Write(Path.Combine(args[0], "Tray.ico"), new[] { 16, 20, 24, 32, 40, 48, 64 });
    }

    private static void Write(string path, int[] sizes)
    {
        using (var w = new BinaryWriter(File.Create(path)))
        {
            w.Write((short)0);
            w.Write((short)1);
            w.Write((short)sizes.Length);
            var data = Array.ConvertAll(sizes, Encode);
            int offset = 6 + 16 * sizes.Length;
            for (int n = 0; n < sizes.Length; n++)
            {
                w.Write((byte)sizes[n]);
                w.Write((byte)sizes[n]);
                w.Write((short)0);
                w.Write((short)1);
                w.Write((short)32);
                w.Write(data[n].Length);
                w.Write(offset);
                offset += data[n].Length;
            }
            foreach (var bytes in data)
                w.Write(bytes);
        }
    }
}
