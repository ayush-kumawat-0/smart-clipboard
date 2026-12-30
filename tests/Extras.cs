using System;
using System.IO;
using System.Drawing;
using SmartClipboard.Core;
using SmartClipboard.UI;
namespace SmartClipboard.Tests
{
    internal static class Extras
    {
        internal static void Screens(string dir)
        {
            void Shot(Scene page, string name)
            { using (var b = Demo.Paint(page, 1.5f, 600)) b.Save(Path.Combine(dir, name + ".png")); }
            for (int i = 0; i < 5; i++)
            using (var p = new ToolWheel(19)) { p.Hover("tool" + i, 160); Shot(p, "dial" + i); }
            var clip = new Clip("hey can u send me teh updated report by friday");
            Shot(new Preview(clip, Tool.Rewrite), "tone");
            Shot(new MoreScene(clip), "more");
            Shot(new ShortcutScene(new Preferences(), true), "guide");
            Shot(new CopyPill(2, 3), "progress");
            Shot(new CopyPill(3, 3), "done");
            Shot(new SettingsScene(new Preferences()), "settings");
        }
    }
}
