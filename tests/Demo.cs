using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using SmartClipboard.Core;
using SmartClipboard.UI;
namespace SmartClipboard.Tests
{
    internal static class Demo
    {
        internal static Clip Sample => new Clip("I copied these lines from a PDF.\nThey should read as one paragraph\nwhen I paste them into my notes.");
        internal static Board Data()
        {
            var m = new Board();
            void Add(string t, int mins)
            { m.Record(new Clip(t, created: DateTime.UtcNow.AddMinutes(-mins))); }
            Add("Notes from the weekly review", 13);
            Add("sudo systemctl status nginx", 9);
            Add("https://docs.aws.amazon.com", 6);
            Add("Ship the latest build on Friday.", 1);
            Add("Follow up with the design team", 0);
            m.Load(new[] { m.Recent[2], m.Recent[1], m.Recent[0] });
            return m;
        }
        internal static Bitmap Paint(Scene page, float scale, int time)
        {
            var b = new Bitmap((int)Math.Round(page.Width * scale), (int)Math.Round(page.Height * scale), PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(b))
            { Art.Prepare(g, scale); page.Draw(g, time); }
            return b;
        }
    }
}
