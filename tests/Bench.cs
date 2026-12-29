using System;
using System.Drawing;
using System.Diagnostics;
using System.Linq;
using SmartClipboard.Core;
using SmartClipboard.UI;
namespace SmartClipboard.Tests
{
    internal static class Bench
    {
        internal static void Run()
        {
            var clip = new Clip(string.Join(" ", Enumerable.Range(0, 16000).Select(i => "paragraph" + i)));
            Console.WriteLine("Selection chars " + clip.Text.Length);
            foreach (var page in new Scene[] { new CopyPill(), new ToolWheel(124), new HistoryScene(Demo.Data()) })
            {
                using (var b = new Bitmap(page.Width, page.Height))
                using (var g = Graphics.FromImage(b))
                {
                    Art.Prepare(g, 1);
                    page.Hover("tool1", 500);
                    page.Draw(g, 510);
                    var timer = Stopwatch.StartNew();
                    for (int n = 0; n < 50; n++)
                    { g.Clear(Color.Transparent); page.Draw(g, 520 + n * 2); }
                    Console.WriteLine(page.GetType().Name + " average draw (ms) " + (timer.Elapsed.TotalMilliseconds / 50).ToString("F2"));
                }
            }
            var watch = Stopwatch.StartNew();
            var p = new Preview(clip, Tool.OneLine);
            using (var b = Demo.Paint(p, 1, 450))
                Console.WriteLine("Long preview (ms) " + watch.Elapsed.TotalMilliseconds.ToString("F2"));
        }
    }
}
