using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SmartClipboard.Core;
using SmartClipboard.UI;
using SmartClipboard.Windows;

namespace SmartClipboard.Tests
{
    internal static partial class Program
    {
        private static int pass, fail;
        private static void Check(string name, Action test)
        {
            try
            { test(); ++pass; Console.WriteLine("PASS  " + name); }
            catch (Exception e) { ++fail; Console.Error.WriteLine("FAIL  " + name + "   " + e); }
        }
        private static void Require(bool condition, string message = "Assertion failed")
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
        private static void Same<T>(T expected, T actual)
        {
            Require(EqualityComparer<T>.Default.Equals(expected, actual), $"Expected {expected}, got {actual}");
        }

        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Contains("--benchmark-only"))
            { Bench.Run(); return 0; }
            RunTextChecks();
            RunClipboardChecks();
            RunMemoryChecks();
            RunGeometryChecks();
            PopupChecks();
            PartTwo();
            FinalChecks();
            if (args.Contains("--ui"))
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                string dir = args.Contains("--render") ? Path.GetFullPath("rendered") : null;
                if (dir != null)
                    Directory.CreateDirectory(dir);
                Visuals(dir);
                HistoryHoverChecks();
                FinalUi(args.Contains("--ocr"));
                if (dir != null)
                    Extras.Screens(dir);
                if (args.Contains("--bench"))
                    Bench.Run();
                if (Environment.OSVersion.Platform == PlatformID.Win32NT)
                    RunWindowsChecks();
                else
                    Console.WriteLine("SKIP  Windows native listener and layered surfaces");
            }
            Console.WriteLine($"PASS {pass}   FAIL {fail}");
            return fail == 0 ? 0 : 1;
        }

        private static void RunTextChecks()
        {
            void Turn(string name, string text, string result, Tool tool, LetterStyle style = LetterStyle.Upper)
                => Check(name, () => Same(result, TextTools.Convert(text, tool, style)));
            string raw = " \tA = 1;\r\n  ईमेल  • 🧭\n<em>text</em>\r ";
            Turn("plain text preserves every character", raw, raw, Tool.Plain);
            Turn("flat paragraph", "  Good   notes \n cut\t down\r\n on wasted  time.\n", "Good notes cut down on wasted time.", Tool.OneLine);
            Turn("Unicode spaces", "a\u00a0b\u2028\t c\u3000d", "a b c d", Tool.OneLine);
            Turn("only whitespace", "\t\r\n ", "", Tool.OneLine);
            Turn("space cleanup with columns", "\t  Name   &  address  \t Age \r\n  A  B\t 21  ", "\tName & address\tAge\r\nA B\t21", Tool.Spacing);
            Turn("blank lines kept", "one \n  \n two   here ", "one\n\ntwo here", Tool.Spacing);
            Turn("plain newlines unchanged", "\r\n\r\n\n", "\r\n\r\n\n", Tool.Spacing);
            Turn("case upper", "Linux ssh 22 ✨", "LINUX SSH 22 ✨", Tool.LetterCase);
            Turn("case lower", "PS D:\\DEV\nÉTÉ", "ps d:\\dev\nété", Tool.LetterCase, LetterStyle.Lower);
            Turn("all caps to title case", "LINUX SERVER", "Linux Server", Tool.LetterCase, LetterStyle.Title);
            Turn("title case and acronym", "learn AWS basics", "Learn AWS Basics", Tool.LetterCase, LetterStyle.Title);
            Turn("newlines and paragraphs", "  Line one\n line two. \r\n\r\n\r\nParagraph\rtwo.\n", "Line one line two.\r\n\r\nParagraph two.", Tool.Paragraphs);
            Turn("headings and list", "Steps:\n1. First\nwrapped item\n2) Next\n• Test\n- Finish", "Steps:\r\n1. First wrapped item\r\n2) Next\r\n• Test\r\n- Finish", Tool.Paragraphs);
            Turn("only discretionary hyphens removed", "inter\u00ad\nnational and long-\nterm", "international and long-term", Tool.Paragraphs);
            Turn("Unicode paragraph break", "Hello\u2029World", "Hello\r\n\r\nWorld", Tool.Paragraphs);
            Turn("do not split on decimal numbers", "cost is\n2.50 USD", "cost is 2.50 USD", Tool.Paragraphs);
            Turn("empty input", "", "", Tool.Paragraphs);
            Check("word count ignores spaces", () => Same(3, TextTools.WordCount(" a\t\t 🧭\u00a0शब्द\n")));
            Check("blank word count", () => Same(0, TextTools.WordCount("\r \u00a0\n")));
            Check("long input", () => Same("A B", TextTools.Convert("A" + new string(' ', TextTools.MaxChars - 2) + "B", Tool.OneLine)));
            Check("whitespace transformations are stable across 500 random samples", () =>
            {
                const string pool = "  abcdÇé  औ  \u00a0\n\r\t";
                var rng = new Random(4096);
                for (int i = 0; i < 500; i++)
                {
                    var value = new string(Enumerable.Range(0, 130).Select(_ => pool[rng.Next(pool.Length)]).ToArray());
                    string flat = TextTools.Convert(value, Tool.OneLine);
                    Same(string.Join(" ", value.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)), flat);
                    var reduced = TextTools.Convert(value, Tool.Spacing);
                    Same(reduced, TextTools.Convert(reduced, Tool.Spacing));
                    Same(flat, TextTools.Convert(reduced, Tool.OneLine));
                }
            });
        }

        private static void RunClipboardChecks()
        {
            Check("ignore startup clipboard", () => Require(!new ClipboardRules(145).IsNew(145)));
            Check("own write produces no feedback", () => { var c = new ClipboardRules(1); c.Handled(3); Require(!c.IsNew(3)); });
            Check("repeated copy gets a fresh revision", () => Require(new ClipboardRules(83).IsNew(84)));
            Check("reject stale preview", () => Require(!ClipboardRules.CanUse(87, 88)));
            Check("reject unknown revision", () => Require(!ClipboardRules.CanUse(0, 0)));
            Check("accept matching revision", () => Require(ClipboardRules.CanUse(109, 109)));
            Check("all 16 format combinations", () =>
            {
                for (int bits = 0; bits < 16; bits++)
                    Same(bits == 1, ClipboardRules.Offer((bits & 1) > 0, (bits & 2) > 0, (bits & 4) > 0, (bits & 8) > 0));
            });
        }

        private static void RunMemoryChecks()
        {
            void RoundTrip(string name, string input, ClipStatus status, int extraBytes = 0)
            {
                Check(name, () =>
                {
                    int bytes = (int)UnicodeBlock.Bytes(input);
                    var address = Marshal.AllocHGlobal(bytes + 8);
                    try
                    {
                        for (int i = bytes - 2; i < bytes + 8; i++)
                            Marshal.WriteByte(address, i, 0x21);
                        UnicodeBlock.Encode(address, input);
                        Same((byte)0x21, Marshal.ReadByte(address, bytes));
                        Same(status, UnicodeBlock.Decode(address, (ulong)(bytes + extraBytes), out var output));
                        Same(status == ClipStatus.Ready ? input : null, output);
                    }
                    finally { Marshal.FreeHGlobal(address); }
                });
            }
            RoundTrip("UTF-16 with emoji, Hindi and code", "नमस्ते 🐧\test\file\n  # AWS", ClipStatus.Ready);
            RoundTrip("padding ignored", "A", ClipStatus.Ready, 7);
            RoundTrip("blank native buffer", "", ClipStatus.Empty);
            RoundTrip("whitespace native buffer", "  \t ", ClipStatus.Empty);
            RoundTrip("truncated native buffer", "Hello", ClipStatus.Failed, -1);
            RoundTrip("native text at exact limit", new string('x', TextTools.MaxChars), ClipStatus.Ready, 6);
            RoundTrip("oversized native text", new string('x', TextTools.MaxChars + 1), ClipStatus.TooLarge);
            Check("null data", () => Same(ClipStatus.Empty, UnicodeBlock.Decode(IntPtr.Zero, 0, out _)));
        }

        private static void RunGeometryChecks()
        {
            Check("all five sectors", () =>
            {
                for (int i = 0; i < 5; i++)
                {
                    var p = Geometry.Polar(114, -90 + i * 72);
                    Same(i, Geometry.Hit(p.X, p.Y));
                }
            });
            Check("cancel targets", () =>
            {
                Same(Geometry.Centre, Geometry.Hit(169, 169));
                Same(Geometry.Outside, Geometry.Hit(10, 10));
                var p = Geometry.Polar(116, Geometry.Start);
                Require(Geometry.Hit(p.X, p.Y) >= 0);
                Same(Geometry.Outside, Geometry.Hit(169, 120));
            });
            Check("hit map across ring", () =>
            {
                for (int a = 0; a < 360; a++)
                    for (int r = 0; r < 190; r++)
                    {
                        var pt = Geometry.Polar(r, a);
                        int hit = Geometry.Hit(pt.X, pt.Y);
                        if (r < 45)
                            Same(Geometry.Centre, hit);
                        if (r > 150)
                            Same(Geometry.Outside, hit);
                        if (hit >= 0)
                            Require(hit < 5 && r >= 51 && r <= 149);
                    }
            });
            Check("work areas, DPI and negative monitor coordinates", () =>
            {
                foreach (var area in new[] { new Rectangle(0, 0, 1920, 1040), new Rectangle(-1366, -240, 1366, 728), new Rectangle(0, 0, 320, 260) })
                    foreach (float scale in new[] { 1f, 1.25f, 1.5f, 2f, 3f })
                        foreach (int x in new[] { area.Left, area.Right - 1, area.Left + area.Width / 2 })
                            foreach (int y in new[] { area.Top, area.Bottom - 1, area.Top + area.Height / 2 })
                                foreach (var size in new[] { new Size(338, 338), new Size(436, 358), new Size(165, 76), new Size(454, 500) })
                                {
                                    var b = new DisplayInfo(area, scale).Locate(new Point(x, y), size.Width, size.Height, size.Height == 68, out var s);
                                    Require(s > 0 && s <= scale && area.Contains(b), b.ToString());
                                }
            });
            Check("chip beside pointer", () =>
            {
                var p = new Point(1918, 1039);
                var b = Geometry.Place(new Rectangle(0, 0, 1920, 1040), p, new Size(158, 68), true, 10);
                Require(b.Right < p.X && b.Bottom < p.Y);
            });
        }

        private static void PartTwo()
        {
            var a = new Clip("A");
            var b = new Clip("B");
            var repeat = new Clip("A");
            Board Setup()
            {
                var m = new Board();
                foreach (var item in new[] { a, b, repeat })
                { m.Record(item); m.Enqueue(item); }
                return m;
            }
            Check("duplicate FIFO and most recent first", () =>
            {
                var m = Setup();
                Same(repeat, m.Recent[0]);
                Same(a, m.Next);
                m.Advance(a);
                Same(b, m.Next);
                m.Advance(b);
                Same(repeat, m.Next);
                m.Advance(repeat);
                Same(null, m.Next);
            });
            Check("restart and skip", () => { var m = Setup(); m.Advance(a); m.Restart(); Same(a, m.Next); });
            Check("refuse to advance on wrong item", () => { var m = Setup(); m.Advance(b); Same(a, m.Next); });
            Check("copy after finishing starts fresh", () => { var m = Setup(); for (int i = 0; i < 3; i++) m.Advance(m.Next); m.Record(b); m.Enqueue(b); Same(1, m.Line.Count); Same(4, m.Recent.Count); });
            Check("reordering and invalid moves", () => { var m = Setup(); m.Move(1, -1); m.Move(0, -1); m.Move(5, 1); Same(b, m.Next); });
            Check("manual queue survives subsequent copies", () => { var m = Setup(); m.Load(new[] { b, a }); m.Record(repeat); Same(2, m.Line.Count); Same(b, m.Next); });
            Check("normal copy never restarts a cleared queue", () => { var m = Setup(); m.Load(new[] { b, a }); m.Reset(); m.Record(a); Same(0, m.Line.Count); Same(null, m.Next); });
            Check("history capacity leaves queued items intact", () => { var m = Setup(); for (int i = 0; i < Board.Limit + 12; i++) m.Record(new Clip(i.ToString())); Same(a, m.Next); Same(Board.Limit, m.Recent.Count); });
            Check("expiration honours cursor", () =>
            {
                var m = new Board { QueueIdle = TimeSpan.FromMinutes(5) };
                var now = DateTime.UtcNow;
                m.Enqueue(a, now.AddMinutes(-5));
                m.Enqueue(b, now.AddMinutes(-2));
                m.Advance(a, now.AddMinutes(-1));
                m.Expire(now);
                Same(b, m.Next);
                Same(0, m.Position);
            });
            Check("clear Recent independently of explicit queue", () => { var m = Setup(); m.ClearHistory(); Same(3, m.Line.Count); Same(0, m.Recent.Count); });
            Check("combine order and repeats", () => Same("B\r\nA\r\nB", Board.Combine(new[] { b, a, b }).Text));
            Check("combine bounds", () => Same(null, Board.Combine(new[] { a, new Clip(new string('z', TextTools.MaxChars)) })));
            Check("classify code and links", () => { Same(Kind.Link, new Clip("https://example.com").Kind); Same(Kind.Code, new Clip("sudo systemctl status nginx").Kind); });
            Check("file list payload", () =>
            {
                var bytes = NativeClipboard.DropBuffer(new[] { "a.txt", "第二.png" });
                Same(20, BitConverter.ToInt32(bytes, 0));
                Same(1, BitConverter.ToInt32(bytes, 16));
                Same("a.txt\0第二.png\0\0", System.Text.Encoding.Unicode.GetString(bytes, 20, bytes.Length - 20));
            });
            var d = new byte[56];
            d[0] = 40;
            d[4] = 2;
            d[8] = 2;
            d[12] = 1;
            d[14] = 32;
            d[42] = 255;
            var img = new Clip(dib: d);
            Check("image dimensions", () => Same("2 × 2", Images.Dimensions(null, d)));
            Check("malformed images rejected", () =>
            {
                Require(!Images.Valid(null, d.Take(49).ToArray()));
                var bad = (byte[])d.Clone();
                bad[7] = 127;
                Require(!Images.Valid(null, bad));
                Require(!Images.Valid(new byte[20], null));
            });
            Check("image pasted as unique PNG without overwriting", () =>
            {
                string dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "sc-" + Guid.NewGuid().ToString("N"))).FullName;
                try
                {
                    DateTime t = DateTime.Now;
                    var p = Images.Save(img, dir, t);
                    var other = Images.Save(img, dir, t);
                    Require(other != p && File.Exists(other));
                    using (var ok = new Bitmap(p))
                    { Same(2, ok.Width); Same(2, ok.Height); Same((byte)255, ok.GetPixel(0, 1).R); }
                    var png = new Clip(png: File.ReadAllBytes(p));
                    Same("2 × 2", Images.Dimensions(png.Png, null));
                }
                finally { Directory.Delete(dir, true); }
            });
            Check("history draws screenshots and releases thumbnails", () =>
            {
                using (var thumb = Images.Thumbnail(img))
                { Same(72, thumb.Width); Same(72, thumb.Height); }
                var m = new Board();
                m.Record(img);
                using (var panel = new HistoryScene(m))
                using (var frame = Demo.Paint(panel, 1.25f, 390))
                    Same("row0", panel.Hit(55, 150));
            });
            Check("saved group delete needs confirmation", () =>
            {
                var m = Setup();
                m.Saved.Add(new SavedGroup(false, "Three", m.Line));
                var p = new HistoryScene(m, 2);
                p.Persist = list => true;
                p.Activate("row0");
                p.Activate("delete");
                p.Activate("cancel");
                Same(1, m.Saved.Count);
                p.Activate("delete");
                p.Activate("yes");
                Same(0, m.Saved.Count);
            });
            Check("sleep expires temporary queue and Recent but retains the saved group", () =>
            {
                var m = Setup();
                var group = new SavedGroup(true, "Test", new[] { a, b });
                m.Saved.Add(group);
                m.Load(group.Items);
                m.Expire(DateTime.UtcNow.AddHours(2));
                Same(0, m.Recent.Count);
                Same(0, m.Line.Count);
                Same(null, m.Next);
                Same(1, m.Saved.Count);
                Same(a, m.Saved[0].Items[0]);
            });
            Check("combine blocks nontext", () => Same(null, Board.Combine(new[] { a, img })));
            var rich = new Clip("bold", new byte[] { 10, 20, 0 }, new byte[] { 1, 30, 0 });
            Check("rich and plain routing", () =>
            {
                Same(PasteMode.Plain, PastePlan.Choose(rich, true, false, false));
                Same(PasteMode.Original, PastePlan.Choose(rich, true, true, false));
                Same(PasteMode.Original, PastePlan.Choose(a, true, false, false));
                Same(PasteMode.Selected, PastePlan.Choose(b, false, false, false));
            });
            Check("image folder vs site", () => { Same(PasteMode.Folder, PastePlan.Choose(img, true, false, true)); Same(PasteMode.Original, PastePlan.Choose(img, true, false, false)); });
            Check("no stale delayed restore", () => { Require(!PastePlan.RestoreAllowed(5, 6, true)); Require(!PastePlan.RestoreAllowed(5, 5, false)); Require(PastePlan.RestoreAllowed(5, 5, true)); });
            Check("correct Windows INPUT struct width", () => Same(IntPtr.Size == 8 ? 40 : 28, PasteTarget.InputSize));
            Check("saved group round trip", () =>
            {
                var path = Path.GetFullPath("local.txt");
                var stored = Shelf.Pack(new[] { new SavedGroup(true, "First", new[] { a, b, repeat }), new SavedGroup(false, "Examples", new[] { rich, img, new Clip(paths: new[] { path }) }) });
                var list = Shelf.Unpack(stored);
                Same(2, list.Count);
                Same("A", list[0].Items[2].Text);
                Same(path, list[1].Items[2].Paths[0]);
                Require(list[1].Items[0].Html.SequenceEqual(rich.Html) && list[1].Items[0].Rtf.SequenceEqual(rich.Rtf));
                Require(list[1].Items[1].Dib.SequenceEqual(d));
                Require(list[0].Queue && !list[1].Queue);
            });
            Check("invalid saved records rejected", () =>
            {
                var data = Shelf.Pack(new[] { new SavedGroup(true, "One", new[] { a }) });
                foreach (var invalid in new[] { new byte[8], data.Take(data.Length - 3).ToArray(), data.Concat(new byte[] { 0 }).ToArray() })
                {
                    bool failed = false;
                    try
                    { Shelf.Unpack(invalid); }
                    catch (InvalidDataException) { failed = true; }
                    catch (EndOfStreamException) { failed = true; }
                    Require(failed);
                }
            });
            Check("history selection order and saved queues", () =>
            {
                var m = Setup();
                var page = new HistoryScene(m);
                page.Activate("row0");
                page.Activate("row2");
                page.Activate("make");
                Same(1, page.Tab);
                Same(repeat, m.Next);
                Same(2, m.Line.Count);
                page.Activate("dn0");
                Same(a, m.Next);
                page.Activate("skip");
                Same(repeat, m.Next);
                page.Activate("restart");
                Same(a, m.Next);
                page.Persist = list => true;
                page.Activate("save");
                page.Character('A');
                page.Activate("store");
                Same(2, page.Tab);
                Same(1, m.Saved.Count);
                page.Activate("row0");
                page.Activate("load");
                Same(a, m.Next);
                page.Activate("clear");
                Require(m.Next != null);
                page.Activate("yes");
                Same(0, m.Line.Count);
            });
            Check("save failure preserves existing records", () =>
            {
                var m = Setup();
                var page = new HistoryScene(m);
                page.Persist = list => false;
                page.Activate("row0");
                page.Activate("save");
                page.Character('A');
                page.Activate("store");
                Same(0, m.Saved.Count);
            });
            Check("compare preserves result", () =>
            {
                var p = new Preview(new Clip("first\nline"), Tool.OneLine);
                Same("first line", p.Result);
                p.Activate("compare");
                Require(p.Original);
                Same("first line", p.Result);
                p.Activate("compare");
                Require(!p.Original);
            });
            Check("original comparison blocks paste actions", () =>
            {
                var p = new Preview(new Clip("first\nline"), Tool.OneLine);
                p.Activate("compare");
                Require(p.Activate("replace") && p.Activate("copy"));
                Same("result", p.Key(Keys.Control | Keys.Enter));
                using (var f = Demo.Paint(p, 1f, 400))
                    Same("result", p.Hit(355, p.Height - 51));
            });
            Check("wide letters and emoji wrap without content loss", () =>
            {
                var value = string.Concat(Enumerable.Repeat("WW🏔W", 50));
                var p = new Preview(new Clip(value), Tool.Plain);
                Same(value, string.Concat(p.PreviewLines));
                Require(p.PreviewLines.Length > 5);
                foreach (var line in p.PreviewLines)
                    Require(!char.IsHighSurrogate(line.Last()) && !char.IsLowSurrogate(line.First()));
            });
            Check("maximum text wraps and scrolls", () =>
            {
                var value = new string('W', TextTools.MaxChars);
                var p = new Preview(new Clip(value), Tool.Plain);
                Same(value, string.Concat(p.PreviewLines));
                p.Scroll(1);
                using (var f = Demo.Paint(p, 1f, 380))
                    Same("more", p.Hit(394, 234));
            });
            Check("queue finished has no second paste action", () =>
            {
                var m = Setup();
                var h = new HistoryScene(m, 1);
                h.Activate("skip");
                h.Activate("skip");
                h.Activate("skip");
                using (var f = Demo.Paint(h, 1, 400))
                    Require(h.Hit(358, 442) != "next");
                h.Activate("restart");
                using (var f = Demo.Paint(h, 1, 640))
                    Same("next", h.Hit(358, 442));
            });
            Check("name accepts spaces and backspace handles a surrogate pair", () =>
            {
                var m = Setup();
                var h = new HistoryScene(m, 1);
                h.Activate("save");
                foreach (char ch in "My work 🚀")
                    h.Character(ch);
                h.Key(Keys.Back);
                Same("My work ", h.Draft);
                h.Activate("cancel");
                Require(!h.Typing);
            });
            Check("wheel keyboard opening and dismissal", () => { var p = new ToolWheel(10); p.Key(Keys.Right); Same("tool0", p.Key(Keys.Enter)); Same("close", p.Key(Keys.Escape)); });
            Check("pill pause and timeout", () => { var p = new CopyPill(); p.Hover("open", 105); p.Time = 4000; Require(!p.Done); p.Hover("", 4000); p.Time = 8000; Require(p.Done); });
            Check("motion endpoints", () => { Same(0f, Art.Ease(-1)); Same(1f, Art.Pop(1)); Same(1f, Art.Ease(2)); });
        }

        private static void Visuals(string dir)
        {
            Check("tray icon decodes", () =>
            {
                using (var stream = typeof(Art).Assembly.GetManifestResourceStream("Tray.ico"))
                using (var icon = new Icon(stream, 16, 16))
                    Require(icon.Width > 0);
            });
            foreach (float scale in new[] { 1f, 1.25f, 1.5f, 2f })
            {
                Check("chip, dial and history panel at " + scale * 100 + "%", () =>
                {
                    var menu = new ToolWheel(23);
                    menu.Hover("tool3", 200);
                    var p = new CopyPill();
                    var board = Demo.Data();
                    var h = new HistoryScene(board);
                    foreach (var page in new Scene[] { p, menu, h })
                    {
                        using (var b = Demo.Paint(page, scale, 540))
                        {
                            Require(b.GetPixel(0, 0).A == 0 && b.GetPixel(b.Width / 2, b.Height / 2).A > 200);
                            if (dir != null)
                                b.Save(Path.Combine(dir, $"{page.GetType().Name}-{scale * 100}.png"));
                        }
                    }
                    Same("tab1", h.Hit(210, 93));
                    Same("row0", h.Hit(176, 146));
                    Same("go0", h.Hit(390, 146));
                    if (dir != null && scale == 1)
                    {
                        h.Activate("tab1");
                        using (var b = Demo.Paint(h, scale, 870))
                            b.Save(Path.Combine(dir, "Queue.png"));
                        h.Activate("save");
                        using (var b = Demo.Paint(h, scale, 990))
                            b.Save(Path.Combine(dir, "Save.png"));
                    }
                });
                foreach (Tool tool in Enum.GetValues(typeof(Tool)))
                    Check(tool + " preview, copy and bounds at " + scale * 100 + "%", () =>
                    {
                        var preview = new Preview(Demo.Sample, tool);
                        if (tool == Tool.LetterCase)
                            preview.Activate("style1");
                        using (var b = Demo.Paint(preview, scale, 510))
                        {
                            if (dir != null)
                                b.Save(Path.Combine(dir, tool + "-" + scale * 100 + ".png"));
                            int accent = 0;
                            for (int x = (int)(312 * scale); x < 390 * scale; x++)
                                for (int y = (int)((preview.Height - 67) * scale); y < (preview.Height - 44) * scale; y++)
                                    if (b.GetPixel(x, y).R > 206 && b.GetPixel(x, y).B < 166)
                                        accent++;
                            Require(accent > 750 * scale * scale, "Copy action obscured");
                            Same("copy", preview.Hit(355, preview.Height - 51));
                            Same("replace", preview.Hit(245, preview.Height - 51));
                        }
                        if (tool == Tool.LetterCase)
                            Same(Demo.Sample.Text.ToLowerInvariant(), preview.Result);
                    });
            }
            Check("reduced motion at first frame", () =>
            {
                var p = new ToolWheel(9) { Reduced = true };
                using (var first = Demo.Paint(p, 1, 0))
                using (var last = Demo.Paint(p, 1, 600))
                    for (int x = 0; x < 338; x += 7)
                        for (int y = 0; y < 338; y += 9)
                            Same(first.GetPixel(x, y), last.GetPixel(x, y));
            });
        }

        private static void RunWindowsChecks()
        {
            Check("Win32 listener lifecycle", () => { using (var c = new NativeClipboard()) Require(c.Handle != IntPtr.Zero); });
            Check("Win32 layered surfaces", () =>
            {
                foreach (var page in new Scene[] { new CopyPill(), new ToolWheel(9), new Preview(Demo.Sample, Tool.Plain), new HistoryScene(Demo.Data()) })
                    using (var host = new FloatingLayer(Cursor.Position, page, _ => { }))
                    { host.Show(); Application.DoEvents(); Require(host.Visible); host.Close(); }
            });
        }
    }
}
