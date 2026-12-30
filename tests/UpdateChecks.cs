using System;
using System.Drawing;
using System.Threading.Tasks;
using SmartClipboard.Core;
using SmartClipboard.UI;

namespace SmartClipboard.Tests
{
    internal static partial class Program
    {
        private static void UpdateChecks()
        {
            QueueChecks();
            void English(string input, string output)
            {
                Check("English / " + input, () => Same(output, Writing.Correct(input)));
            }
            English("this is a the file", "This is the file.");
            English("this is an the file.", "This is the file.");
            English("this is the a file", "This is the file.");
            English("this is a an error", "This is an error.");
            English("the A team won", "The A team won.");
            English("my the file is ready", "My file is ready.");
            English("this is a my document", "This is my document.");
            English("one of the file is missing", "One of the files is missing.");
            English("one of my friends is here", "One of my friends is here.");
            English("this files are ready", "These files are ready.");
            English("the shortcut are broken", "The shortcut is broken.");
            English("did you made a mistake", "Did you make a mistake?");
            English("did she wrote this", "Did she write this?");
            English("he did not understood me", "He did not understand me.");
            English("this is a files", "These are files.");
            English("a URL is missing", "A URL is missing.");
            English("an SSH connection", "An SSH connection.");
            English("one workd is missing", "One word is missing.");
            English("git commit -m \"this is a the file\"", "git commit -m \"this is a the file\"");
            English("why it is not working", "Why is it not working?");
            English("why my clipbaord is not workign", "Why is my clipboard not working?");
            English("why is it not working", "Why is it not working?");
            English("i am not understand this", "I do not understand this.");
            English("he dont likes apples", "He doesn't like apples.");
            English("she go to school everyday", "She goes to school every day.");
            English("he play cricket everyday", "He plays cricket every day.");
            English("she have went home", "She has gone home.");
            English("i has a apple", "I have an apple.");
            English("i am go to office yesterday", "I went to the office yesterday.");
            English("he did not went to school", "He did not go to school.");
            English("did you received my email", "Did you receive my email?");
            English("does she works here", "Does she work here?");
            English("there is manny issue with teh app", "There are many issues with the app.");
            English("Manny is my friend", "Manny is my friend.");
            English("my clipboard not working", "My clipboard is not working.");
            English("i am having issue", "I am having an issue.");
            English("the features is not working", "The features are not working.");
            English("they was unable to login", "They were unable to log in.");
            English("she study english", "She studies English.");
            English("he goes to school. she play cricket", "He goes to school. She plays cricket.");
            English("i have two file names", "I have two file names.");
            English("i know why it is important", "I know why it is important.");
            English("she can go to school", "She can go to school.");
            English("the grammer is wrong", "The grammar is wrong.");
            English("git commit -m \"teh\"", "git commit -m \"teh\"");
            English("my server is at 10.0.0.2", "My server is at 10.0.0.2");
            Check("English rules without a dictionary", () =>
                Same("It doesn't work.", TrayApp.Prepare("it dont work", Tool.English, false)[0]));
            Check("English fallback when provider throws", () =>
                Same("She goes to school.", Writing.Correct("she go to school", _ => throw new InvalidOperationException())));
            Check("English preserves long uninterrupted identifiers", () =>
            {
                string s = new string('x', Writing.Limit);
                Same(s, Writing.Correct(s).ToLowerInvariant());
            });
            Check("Commit records the stamp after delayed format synthesis", () =>
            {
                uint version = 7;
                var result = ClipboardRules.Commit(7, () => true, () => { version = 8; return true; },
                    () => { version = 11; return true; }, () => version, () => true, out uint stamp);
                Same(ClipStatus.Ready, result);
                Same(11u, stamp);
            });
            Check("Commit never adopts an external copy after close", () =>
            {
                uint v = 5;
                Same(ClipStatus.Changed, ClipboardRules.Commit(v, () => true, () => true,
                    () => { v++; return true; }, () => v, () => false, out uint id));
                Same(0u, id);
            });
            Check("Newer revision between owner and stamp checks cancels", () =>
            {
                uint v = 3;
                Same(ClipStatus.Changed, ClipboardRules.Commit(v, () => true, () => true, () => true,
                    () => v, () => { v++; return true; }, out _));
            });
            Check("New copy while opening is preserved and lock released", () =>
            {
                bool closed = false;
                Same(ClipStatus.Changed, ClipboardRules.Commit(1, () => true, () => throw new Exception(),
                    () => closed = true, () => 2, () => true, out _));
                Require(closed);
            });
            Check("Partial write releases lock without reporting busy", () =>
            {
                int close = 0;
                Same(ClipStatus.Failed, ClipboardRules.Commit(5, () => true, () => false,
                    () => ++close == 1, () => 5, () => true, out uint id));
                Same(1, close);
                Same(0u, id);
            });
            Check("Release failure invalidates the stamp", () =>
                Same(ClipStatus.Failed, ClipboardRules.Commit(2, () => true, () => true, () => false,
                    () => 2, () => true, out _)));
            Check("Temporary contention retries before committing exactly once", () =>
            {
                int opens = 0, writes = 0, closes = 0;
                var status = PastePlan.Retry(() => ClipboardRules.Commit(3, () => ++opens >= 4,
                    () => ++writes == 1, () => ++closes == 1, () => 3, () => true, out _),
                    () => true, _ => Task.CompletedTask).GetAwaiter().GetResult();
                Same(ClipStatus.Ready, status);
                Same(4, opens);
                Same(1, writes);
                Same(1, closes);
            });
            Check("Permanent contention is bounded and leaves queue in place", () =>
            {
                int attempts = 0, delay = 0;
                var board = new Board();
                board.Enqueue(new Clip("A"));
                var status = PastePlan.Retry(() => { attempts++; return ClipStatus.Busy; }, () => true,
                    ms => { delay += ms; return Task.CompletedTask; }).GetAwaiter().GetResult();
                Same(ClipStatus.Busy, status);
                Require(attempts > 2 && attempts <= 10 && delay < 800);
                Same("A", board.Next.Text);
            });
            Check("Changed focus or clipboard cancels during retry", () =>
            {
                bool allowed = true;
                int calls = 0;
                var status = PastePlan.Retry(() => { calls++; return ClipStatus.Busy; }, () => allowed,
                    ms => { allowed = false; return Task.CompletedTask; }).GetAwaiter().GetResult();
                Same(ClipStatus.Changed, status);
                Same(1, calls);
            });
            Check("A non-lock error is never retried", () =>
            {
                foreach (var reason in new[] { ClipStatus.Failed, ClipStatus.Changed, ClipStatus.Ready, ClipStatus.Skipped })
                    Same(reason, PastePlan.Retry(() => reason, () => true, ms => throw new Exception()).Result);
            });
            Check("All hotkey choices leave Win+V to Windows and disable key repeat", () =>
            {
                var p = new Preferences();
                Same(0x4002u, p.Modifiers(HotAction.Plain));
                foreach (var key in Preferences.Choices)
                {
                    for (int i = 0; i < 3; ++i)
                    {
                        Require((p.Modifiers(key) & 0x4008u) == 0x4000u);
                        if (key == HotAction.Next)
                            Same(0x4003u, p.Modifiers(key));
                        p.Rotate(key);
                    }
                }
            });
            for (int n = 0; n < 8; ++n)
            {
                int mask = n;
                Check("Held modifier mask " + mask + " and every interrupted paste", () =>
                {
                    var keys = PasteKey.Chord((mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0);
                    for (int sent = 0; sent <= keys.Length; ++sent)
                    {
                        int down = mask, pasted = 0;
                        void Apply(PasteKey k)
                        {
                            int bit = k.Code == PasteKey.Ctrl ? 1 : k.Code == PasteKey.LeftAlt ? 2 :
                                k.Code == PasteKey.RightAlt ? 4 : k.Code == PasteKey.V ? 8 : 0;
                            Require(bit != 0 && ((down & bit) != 0) == k.Up);
                            Same((k.Up ? 2u : 0u) | (bit == 4 ? 1u : 0u), k.Flags);
                            if (bit == 8 && !k.Up)
                            {
                                Same(1, down); // Only Ctrl is active at the paste.
                                ++pasted;
                            }
                            down ^= bit;
                        }
                        for (int i = 0; i < sent; ++i)
                            Apply(keys[i]);
                        foreach (var k in PasteKey.Cleanup(keys, sent))
                        {
                            Require(k.Code != PasteKey.V || k.Up);
                            Apply(k);
                        }
                        Same(mask, down);
                        Require(pasted <= 1);
                        if (sent == keys.Length)
                            Same(1, pasted);
                    }
                });
            }
            Check("Windows mode does not intercept either paste chord", () =>
            {
                var rich = new Clip("sample", html: new byte[] { 1 });
                foreach (var key in new[] { HotAction.Plain, HotAction.Original })
                {
                    Require(!PastePlan.Intercept(key, false, rich));
                    Require(!PastePlan.Intercept(key, true, new Clip("A")));
                    Require(!PastePlan.Intercept(key, true, null));
                    Require(PastePlan.Intercept(key, true, rich));
                }
                var settings = new Preferences { Plain = false };
                var restored = Preferences.Parse(settings.Encode());
                Require(!restored.Plain);
                Same("Ctrl + Alt + V", restored.Key(HotAction.Next));
            });
            Check("An uncommitted scan cannot change the live queue", () =>
            {
                var board = new Board();
                var first = new Clip("A");
                board.Record(first);
                board.Enqueue(first);
                board.Record(new Clip("review only"));
                Same(first, board.Next);
                Same(2, board.Recent.Count);
                Same(1, board.Line.Count);
            });
            Check("Drag stays on a monitor left of the main display", () =>
            {
                var area = new Rectangle(-1400, -120, 1400, 810);
                Same(new Point(-1400, -120), Geometry.MoveWindow(area, area.Location, new Point(100, 14), new Size(436, 320)));
                Same(new Point(-436, 370), Geometry.MoveWindow(area, new Point(-1, 680), Point.Empty, new Size(436, 320)));
            });
            Check("Pointer jitter is a click, intentional movement a drag", () =>
            {
                Require(!Geometry.StartedDrag(new Point(30, 30), new Point(31, 29), new Size(4, 4)));
                Require(Geometry.StartedDrag(new Point(30, 30), new Point(38, 30), new Size(4, 4)));
            });
        }

        private static void UpdateUiChecks()
        {
            Check("Copy pill gives Queue its own button and drag still works", () =>
            {
                var p = new CopyPill();
                Same("open", p.Hit(66, 38));
                Same("enqueue", p.Hit(172, 38));
                Require(p.CanDrag(165, 30));
                p.Hover("enqueue", 200);
                p.Time = 4100;
                Require(!p.Done);
                p.Hover("", 4100);
                p.Time = 7300;
                Require(p.Done);
            });
            Check("Queue shortcut, button-only mode and timer are editable", () =>
            {
                var p = new SettingsScene(new Preferences());
                using (var b = Demo.Paint(p, 1, 500))
                {
                    Same("key4", p.Hit(300, 488));
                    Same("timeout", p.Hit(300, 532));
                    Same("save", p.Hit(300, 600));
                }
                p.Activate("key4");
                Same("Ctrl + Alt + X", p.Draft.Key(HotAction.Enqueue));
                p.Activate("pref0");
                Require(!p.Draft.Button);
                p.Activate("key4");
                Require(!p.Draft.QueueKey && p.Draft.Button);
                p.Activate("timeout");
                Same(3, Preferences.Parse(p.Draft.Encode()).TimeoutIndex);
                Same("Button only", new ShortcutScene(p.Draft, false).Chords[3]);
            });
            Check("Cached wheel clears the old selection across scale changes", () =>
            {
                using (var wheel = new ToolWheel(12))
                {
                    foreach (float scale in new[] { 1f, 1.25f, 1.5f, 2f, 1f })
                    {
                        wheel.Hover("tool0", 300);
                        using (var on = Demo.Paint(wheel, scale, 510))
                        {
                            int x = (int)(167 * scale), y = (int)(44 * scale);
                            Require(on.GetPixel(x, y).R > 200);
                            wheel.Hover("tool3", 530);
                            using (var off = Demo.Paint(wheel, scale, 840))
                                Require(off.GetPixel(x, y).R < 140);
                        }
                    }
                }
            });
            Check("Guide opens from More and shows remapped shortcuts at every scale", () =>
            {
                var prefs = new Preferences();
                foreach (var key in Preferences.Choices)
                    prefs.Rotate(key);
                var guide = new ShortcutScene(prefs, true);
                Same("Ctrl + Alt + N", guide.Chords[4]);
                Same("Ctrl + Alt + J", guide.Chords[5]);
                Same("Ctrl + Alt + R", guide.Chords[6]);
                Same("Ctrl + Alt + F", guide.Chords[2]);
                Require(guide.Tip.Contains("Tap N"));
                Same("back", guide.Key(System.Windows.Forms.Keys.Back));
                Same("close", guide.Key(System.Windows.Forms.Keys.Escape));
                var more = new MoreScene(new Clip("text"));
                foreach (float scale in new[] { 1f, 1.25f, 1.5f, 2f })
                {
                    using (var a = Demo.Paint(more, scale, 600))
                    using (var b = Demo.Paint(guide, scale, 600))
                    {
                        Same("guide", more.Hit(210, 355));
                        Same("windows", guide.Hit(120, 548));
                        Same("configure", guide.Hit(330, 548));
                        Require(guide.CanDrag(200, 22));
                        Require(!guide.CanDrag(413, 45));
                    }
                }
                prefs.Plain = false;
                var native = new ShortcutScene(prefs, false);
                Same("Win + V", native.Chords[8]);
                Same("Ctrl + Shift + V", native.Chords[2]);
                Same("", native.Key(System.Windows.Forms.Keys.Back));
                Same("Ctrl + Alt + N", native.Chords[4]);
            });
            Check("Progress feedback sleeps while static and respects reduced motion", () =>
            {
                var p = new CopyPill(2, 3) { Time = 310 };
                Require(p.Message.Contains("2 / 3"));
                Require(!p.Invokable && p.FrameDelay >= 900);
                p.Time = 1390;
                Require(p.Fade < 1 && p.FrameDelay == 15);
                p.Reduced = true;
                Same(70, p.FrameDelay);
                Same(1f, p.Fade);
                p.Time = 1460;
                Require(p.Done);
                Require(new CopyPill(3, 3).Message.Contains("Done"));
            });
            Check("Draggable regions leave the wheel and buttons alone", () =>
            {
                foreach (var page in new Scene[] { new Preview(new Clip("Hi"), Tool.English),
                    new MoreScene(new Clip("Hello")), new SettingsScene(new Preferences()), new HistoryScene(new Board()) })
                {
                    using (var b = Demo.Paint(page, 1, 300))
                    {
                        Require(page.CanDrag(page.Width / 2, 22));
                        Require(!page.CanDrag(page.Width / 2, 94));
                        Require(!page.CanDrag(page.Width - 48, 46));
                    }
                }
                Require(!new ToolWheel(5).CanDrag(169, 22));
                Require(new CopyPill().CanDrag(60, 30));
            });
            Check("Animation settles to opaque and stops scheduling idle frames", () =>
            {
                var panel = new SettingsScene(new Preferences());
                float before = panel.Opacity;
                panel.Time = 90;
                Require(panel.Opacity > before && panel.Opacity < 1);
                panel.Time = 350;
                Same(1f, panel.Opacity);
                Same(0, panel.FrameDelay);
                panel.Time = 0;
                panel.Reduced = true;
                Same(1f, panel.Opacity);
                Same(0, panel.FrameDelay);
            });
            Check("Windows mode in settings leaves the queue shortcut available", () =>
            {
                var panel = new SettingsScene(new Preferences());
                panel.Activate("pref2");
                using (var b = Demo.Paint(panel, 1, 460))
                {
                    Same("key1", panel.Hit(304, 372));
                    Same("", panel.Hit(304, 450));
                    Same("save", panel.Hit(309, 600));
                }
            });
            Check("Queue panel permits hotkey except in confirmation", () =>
            {
                using (var h = new HistoryScene(Demo.Data(), 1))
                {
                    Require(h.CanPasteNext);
                    h.Activate("clear");
                    Require(!h.CanPasteNext);
                }
            });
            Check("Neutral warm backgrounds and readable text", () =>
            {
                foreach (var colour in new[] { Art.Paper, Art.Soft, Art.Deep, Art.Quiet })
                    Require(colour.R >= colour.G && colour.G >= colour.B && colour.B >= 20);
                Require(Art.Ink.R - Art.Paper.R > 170);
            });
            Check("Moving a passive status pauses timeout", () =>
            {
                var p = new CopyPill("Scan ready", 1450, true);
                p.Pause(142);
                p.Time = 5200;
                Require(!p.Done);
                p.Resume(5200);
                p.Time = 6700;
                Require(p.Done);
            });
        }
    }
}
