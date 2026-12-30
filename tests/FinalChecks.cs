using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SmartClipboard.Core;
using SmartClipboard.UI;
using SmartClipboard.Windows;
namespace SmartClipboard.Tests
{
    internal static partial class Program
    {
        private const string Sample = "hey can u send me teh updated report by friday";
        private const string Tsv = "5\t1\t1\t1\t1\t1\t10\t10\t40\t18\t95.12\tHost\n5\t1\t1\t1\t1\t2\t140\t10\t40\t18\t68.91\tPort\n5\t1\t1\t1\t2\t1\t10\t38\t20\t18\t96\tdb\n5\t1\t1\t1\t2\t2\t140\t38\t40\t18\t98\t3306\n";
        private static void FinalChecks()
        {
            UpdateChecks();
            Check("English corrections and polite question", () => Same("Hey, can you send me the updated report by Friday?", Writing.Correct(Sample)));
            Check("Professional rewrite", () => Same("Hello, could you please send me the updated report by Friday?", Writing.Rewrite(Writing.Correct(Sample), false)));
            Check("Casual alternative", () => Same("Hey, can you send me the report?", Writing.Rewrite("Hello, could you please send me the report?", true)));
            Check("Two prepared tones differ", () => { var a = TrayApp.Prepare(Sample, Tool.Rewrite); Same(2, a.Length); Require(a[0] != a[1]); });
            Check("Agreement and contractions", () => Same("It doesn't work.", Writing.Correct("it dont work")));
            Check("Common past tense mistake", () => Same("I didn't receive the file.", Writing.Correct("i didnt received teh file")));
            Check("Common spelling", () => Same("She has a meeting tomorrow.", Writing.Correct("she have a metting tommorow")));
            Check("No edits on a terminal command", () => Same("sudo systemctl restart teh", Writing.Correct("sudo systemctl restart teh")));
            Check("Exact URL and technical values", () => { string s = Writing.Correct("plz see https://github.com/teh/me and user@teh.net on 10.1.1.2"); Require(s.Contains("https://github.com/teh/me") && s.Contains("user@teh.net") && s.Contains("10.1.1.2")); });
            Check("Spelling suggestion limits", () => { Require(EnglishSpelling.CloseEnough("recieve", "receive")); Require(!EnglishSpelling.CloseEnough("linux", "linus")); Require(!EnglishSpelling.CloseEnough("SmartClipboard", "clipboard")); });
            Check("Large message bypasses English rules", () => { var s = new string('h', Writing.Limit + 5); Same(s, Writing.Correct(s)); });
            Check("No gratuitous changes to code fences", () => { string s = new string((char)96, 3) + "\r\nthis is teh code\r\n" + new string((char)96, 3); Same(s, Writing.Correct(s)); });
            Check("Default shortcut values", () => { var p = new Preferences(); Same('C', p.Letter(HotAction.Screen)); Same(0x4003u, p.Modifiers(HotAction.Next)); Same(0x4002u, p.Modifiers(HotAction.Plain)); Same(0x4006u, p.Modifiers(HotAction.Original)); Same("Ctrl + Alt + H", p.Key(HotAction.History)); });
            Check("All 243 shortcut presets avoid overlap", () => { for (int i = 0; i < 243; i++) { var p = new Preferences(); int n = i; foreach (var item in Preferences.Choices) { for (int j = 0; j < n % 3; j++) p.Rotate(item); n /= 3; } Same(6, Preferences.Choices.Concat(new[] { HotAction.Plain }).Select(p.Key).Distinct().Count()); Same(p.Encode(), Preferences.Parse(p.Encode()).Encode()); } });
            Check("Bad settings recover to defaults", () => { foreach (var value in new[] { null, "", "------", "99999999", "11100003" }) Same("1110000002", Preferences.Parse(value).Encode()); });
            Check("Settings cancellation leaves live keys unchanged", () => { var p = new Preferences(); var panel = new SettingsScene(p); panel.Activate("pref1"); panel.Activate("key2"); panel.Activate("language"); Same("1110000002", p.Encode()); Same('R', panel.Draft.Letter(HotAction.Screen)); Require(!panel.Draft.Motion); Same(1, panel.Draft.Language); panel.Activate("reset"); Same(p.Encode(), panel.Draft.Encode()); });
            Check("Screen selection works in either direction", () => Same(new Rectangle(7, 10, 93, 20), AreaPicker.FromPoints(new Point(7, 30), new Point(180, 10), new Size(100, 80))));
            Check("Accessibility bounds refuse adjacent text", () => { var box = new Rectangle(-245, 40, 210, 64); Require(ScreenAccess.Fits(box, new Rectangle(-241, 42, 190, 60))); Require(!ScreenAccess.Fits(box, new Rectangle(-245, 20, 210, 70))); Require(!ScreenAccess.Fits(box, new Rectangle(-245, 42, 26, 18))); });
            Check("OCR TSV to Excel columns", () => Same("Host\tPort\r\ndb\t3306", ScreenText.ForWindows(ScreenText.ReadTsv(Tsv).Text)));
            Check("Uncertain OCR word aligned with preview", () => { var result = ScreenText.ReadTsv(Tsv); Same(1, result.Doubts.Count); var d = result.Doubts[0]; Same("Port", result.Text.Substring(d.Start, d.Length)); });
            Check("TSV keeps code indentation and operators", () => Same("if x:\n    run()", ScreenText.ReadTsv("5\t1\t1\t1\t1\t1\t0\t0\t20\t19\t92\tif\n5\t1\t1\t1\t1\t2\t30\t0\t20\t17\t96\tx:\n5\t1\t1\t1\t2\t1\t40\t28\t50\t19\t91\trun()").Text));
            Check("OCR ignores broken rows and layout nodes", () => Same("", ScreenText.ReadTsv("5\tbad row\n1\t1\t1\t1\t1\t1\t10\t10\t40\t18\t95.12\tNo").Text));
            Check("Hindi OCR text passes through", () => Same("नमस्ते", ScreenText.ReadTsv("5\t1\t1\t1\t1\t1\t10\t10\t40\t18\t99\tनमस्ते").Text));
            Check("Review edits remain outside the queue", () => { var board = new Board(); Clip a = new Clip("x"), b = new Clip("y"); board.Record(a); board.Revise(a, b); Same(1, board.Recent.Count); Same(b, board.Recent[0]); Same(null, board.Next); });
            Check("Quick copy toast opens review", () => { var page = new CopyPill("Text copied", 4000, true); Same("open", page.Hit(60, 34)); Require(page.Passive); Same("", new CopyPill("Done").Hit(60, 34)); });
        }
        private static void FinalUi(bool ocr)
        {
            UpdateUiChecks();
            Check("Hover lights most of the whole wedge", () =>
            {
                for (int i = 0; i < 5; i++)
                {
                    var page = new ToolWheel(20);
                    page.Hover("tool" + i, 130);
                    using (var bmp = Demo.Paint(page, 1, 440))
                    {
                        int hot = 0, cold = 0;
                        for (int x = 0; x < page.Width; x += 3)
                            for (int y = 0; y < page.Height; y += 3)
                            {
                                int zone = Geometry.Hit(x, y);
                                if (zone < 0)
                                    continue;
                                var c = bmp.GetPixel(x, y);
                                if (c.R > 195 && c.R - c.B > 65)
                                { if (i == zone) hot++; else cold++; }
                            }
                        Require(hot > 900 && cold < 140, "warm/cold " + hot + "/" + cold);
                    }
                }
            });
            Check("More button targets explain four actions", () => { var more = new MoreScene(new Clip(Sample)); using (var b = Demo.Paint(more, 1, 600)) for (int i = 0; i < 4; i++) Same("action" + i, more.Hit(188, 104 + 62 * i)); Same(Tool.Paragraphs, MoreScene.Actions[2]); });
            Check("Style switch updates prepared result", () => { var a = new Preview(new Clip(Sample), Tool.Rewrite, true, new[] { "First", "Second" }); Same("First", a.Result); a.Activate("style1"); Same("Second", a.Result); a.Activate("compare"); Require(a.Original); a.Activate("result"); Same("Second", a.Result); });
            Check("No-op previews explain why", () => { Require(new Preview(new Clip("One line"), Tool.OneLine).Hint.StartsWith("Already")); Require(new Preview(new Clip("one"), Tool.Plain).Hint.Contains("plain")); Require(new Preview(new Clip("ok"), Tool.Spacing).Hint.Contains("No extra")); });
            Check("Large previews calculate a single screen then scroll", () => { var text = string.Join("\n", Enumerable.Range(0, 16000).Select(i => "Paragraph " + i)); var p = new Preview(new Clip(text), Tool.Plain); Require(p.MeasuredRows <= 8); p.Scroll(1); Require(p.MeasuredRows <= 10); Same(text, p.Result); });
            Check("Settings and more panels at four display scales", () => { foreach (float scale in new[] { 1, 1.25f, 1.5f, 2 }) foreach (var p in new Scene[] { new SettingsScene(new Preferences()), new MoreScene(new Clip(Sample)) }) using (var b = Demo.Paint(p, scale, 420)) { Same("close", p.Hit(383, 47)); } });
            Check("Screen review returns Windows line breaks", () => { using (var r = new ScreenReview(ScreenText.ReadTsv(Tsv), new Point(420, 330), new DisplayInfo(new Rectangle(0, 0, 960, 680), 1))) Same("Host\tPort\r\ndb\t3306", r.Result); });
            Check("Async group save keeps existing groups on failure", () =>
            {
                var model = Demo.Data();
                var panel = new HistoryScene(model);
                panel.WriteGroups = list => System.Threading.Tasks.Task.FromResult(false);
                panel.Activate("row0");
                panel.Activate("save");
                panel.Draft = "Example";
                panel.Activate("store");
                Same(0, model.Saved.Count);
                panel.WriteGroups = list => System.Threading.Tasks.Task.FromResult(true);
                panel.Activate("store");
                Same(1, model.Saved.Count);
                Same(2, panel.Tab);
            });
            if (!ocr)
                return;
            Check("Setup checker including its own OCR sample", () => { var report = SetupCheck.Run(false, out bool ok); Require(ok, report); });
            foreach (var dark in new[] { false, true })
            {
                Check("Real OCR on " + (dark ? "dark" : "light") + " text sample", () =>
                {
                    using (var b = new Bitmap(482, 80))
                    {
                        using (var g = Graphics.FromImage(b))
                        using (var f = Art.Face(29, true))
                        { g.Clear(dark ? Color.FromArgb(22, 24, 27) : Color.White); g.DrawString("Server ready 2048", f, dark ? Brushes.White : Brushes.Black, 17, 19); }
                        var got = Recognition.Read(b, dark ? 1 : 0);
                        Same("Server ready 2048", got.Text.Trim());
                    }
                });
            }
            Check("Real Hindi model opens and recognises digits", () =>
            {
                using (var b = new Bitmap(525, 105))
                {
                    using (var g = Graphics.FromImage(b))
                    using (var f = new Font("Noto Sans Devanagari", 35, FontStyle.Regular, GraphicsUnit.Pixel))
                    {
                        g.Clear(Color.White);
                        g.DrawString("भारत 2026", f, Brushes.Black, 15, 16);
                    }
                    var got = Recognition.Read(b, 2);
                    Require(got.Text.Contains("2026") || got.Text.Contains("२०२६"), "Read " + got.Text);
                }
            });
            Check("Blank dark crop", () => { using (var b = new Bitmap(129, 74)) { using (var g = Graphics.FromImage(b)) g.Clear(Color.FromArgb(17, 18, 21)); Same("", Recognition.Read(b, 1).Text); } });
            Check("Blank OCR scan does not invent text", () => { using (var b = new Bitmap(210, 55)) { using (var g = Graphics.FromImage(b)) g.Clear(Color.White); Same("", Recognition.Read(b, 2).Text); } });
        }
    }
}
