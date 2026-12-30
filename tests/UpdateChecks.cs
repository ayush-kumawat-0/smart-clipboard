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
            void English(string input, string output)
            {
                Check("English / " + input, () => Same(output, Writing.Correct(input)));
            }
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
                board.Record(new Clip("A"));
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
                board.Remember(new Clip("review only"));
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
                    Same("save", panel.Hit(309, 506));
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
