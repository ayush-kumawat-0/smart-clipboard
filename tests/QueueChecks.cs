using System;
using SmartClipboard.Core;
using SmartClipboard.UI;

namespace SmartClipboard.Tests
{
    internal static partial class Program
    {
        private static void QueueChecks()
        {
            var now = DateTime.UtcNow;
            var a = new Clip("A", created: now);
            var b = new Clip("B", created: now);
            Check("Ctrl+C alone, including older copies, never supplies a queue item", () =>
            {
                var board = new Board();
                board.Record(new Clip("private note", created: now.AddMinutes(-15)));
                board.Record(a);
                board.Record(b);
                Same(null, board.Next);
                board.Expire(now);
                Same(2, board.Recent.Count);
                Same(null, board.Next);
            });
            Check("Explicit A B A ignores ordinary copies between taps", () =>
            {
                var board = new Board();
                foreach (var clip in new[] { a, b, a })
                {
                    board.Record(clip);
                    Require(board.Enqueue(clip, now));
                    board.Record(new Clip("ordinary"));
                }
                Same(6, board.Recent.Count);
                Same(3, board.Line.Count);
                foreach (var expected in new[] { a, b, a })
                {
                    Same(expected, board.Next);
                    board.Advance(expected, now);
                }
                board.Record(new Clip("unrelated"));
                Same(null, board.Next);
                Require(board.Enqueue(b, now));
                Same(1, board.Line.Count);
                Same(b, board.Next);
            });
            Check("A history clip shows queue age from its explicit addition", () =>
            {
                var board = new Board();
                var old = new Clip("prior copy", created: now.AddMinutes(-10));
                board.Record(old);
                board.Load(new[] { old }, now);
                Same(now, board.AddedAt(0));
                Same(now.AddMinutes(-10), board.Recent[0].Created);
            });
            Check("Expiring an inactive queue leaves a Recent save in progress", () =>
            {
                var board = new Board();
                board.Record(a);
                board.Enqueue(b, now);
                using (var page = new HistoryScene(board))
                {
                    page.Activate("row0");
                    page.Activate("save");
                    page.Draft = "Still editing";
                    board.Expire(now.AddMinutes(3));
                    Require(!page.RefreshExpired(1, 1));
                    Require(page.Typing);
                    Same("Still editing", page.Draft);
                }
            });
            Check("A stale queue click after sleep cannot paste a row", () =>
            {
                var board = new Board();
                board.Enqueue(a, now.AddMinutes(-15));
                using (var page = new HistoryScene(board, 1))
                {
                    Require(page.Activate("go0"));
                    Same(0, board.Line.Count);
                    Same(null, board.Next);
                }
            });
            Check("A normal copy never extends queue lifetime", () =>
            {
                var board = new Board();
                board.Enqueue(a, now);
                board.Expire(now.AddSeconds(119));
                Same(a, board.Next);
                board.Record(b);
                board.Expire(now.AddSeconds(120));
                Same(null, board.Next);
                Same(b, board.Recent[0]);
            });
            Check("New queue action after idle drops the earlier batch", () =>
            {
                var board = new Board();
                board.Enqueue(a, now);
                board.Enqueue(b, now.AddMinutes(15));
                Same(1, board.Line.Count);
                Same(b, board.Next);
            });
            Check("Successful paste extends idle time without extending the item cap", () =>
            {
                var board = new Board();
                board.Enqueue(a, now);
                board.Enqueue(b, now);
                board.Advance(a, now.AddSeconds(100));
                board.Expire(now.AddSeconds(190));
                Same(b, board.Next);
                board.Enqueue(a, now.AddSeconds(210));
                board.Expire(now.AddSeconds(300));
                Same(1, board.Line.Count);
                Same(a, board.Next);
            });
            Check("A failed paste cannot extend idle time", () =>
            {
                var board = new Board();
                board.Enqueue(a, now);
                board.Advance(b, now.AddSeconds(115));
                Require(board.ExpireQueue(now.AddMinutes(2)));
                Same(null, board.Next);
            });
            Check("Moving entries retains their original expiry", () =>
            {
                var board = new Board { QueueIdle = TimeSpan.FromMinutes(5) };
                board.Enqueue(a, now);
                board.Enqueue(b, now.AddMinutes(3));
                board.Move(1, -1);
                board.ExpireQueue(now.AddMinutes(5));
                Same(1, board.Line.Count);
                Same(b, board.Next);
            });
            Check("Saved items start a fresh queue session when loaded", () =>
            {
                var old = new Clip("saved", created: now.AddDays(-4));
                var board = new Board();
                board.Record(old);
                board.Load(new[] { old }, now);
                board.Expire(now);
                Same(old, board.Next);
                Same(0, board.Recent.Count);
                board.Expire(now.AddHours(3));
                Same(null, board.Next);
            });
            Check("Clock moving backwards does not revive stale items", () =>
            {
                var board = new Board();
                board.Enqueue(a, now);
                board.Expire(now.AddHours(-1));
                Same(null, board.Next);
            });
            Check("Full queue refuses another item without losing the first", () =>
            {
                var board = new Board();
                for (int i = 0; i < Board.Limit; ++i)
                    Require(board.Enqueue(a, now));
                Require(!board.Enqueue(b, now));
                Same(a, board.Next);
                Same(Board.Limit, board.Line.Count);
            });
            Check("Existing settings migrate without changing remapped shortcuts", () =>
            {
                var prefs = Preferences.Parse("01021121");
                Same("0102112102", prefs.Encode());
                Same("Ctrl + Shift + C", prefs.Key(HotAction.Enqueue));
                Same("Ctrl + Alt + N", prefs.Key(HotAction.Next));
                Same(0x4006u, prefs.Modifiers(HotAction.Enqueue));
                Require(!prefs.Plain && prefs.Motion && !prefs.Button);
                prefs.Rotate(HotAction.Enqueue);
                Same(0x4003u, prefs.Modifiers(HotAction.Enqueue));
                prefs.Rotate(HotAction.Enqueue);
                Require(!Preferences.Parse(prefs.Encode()).QueueKey);
            });
            Check("History and queue settings cover the advertised time limits", () =>
            {
                var board = new Board();
                using (var page = new HistoryScene(board))
                {
                    foreach (int mins in new[] { 30, 60, 5, 15 })
                    { page.Activate("life"); Same(TimeSpan.FromMinutes(mins), board.Lifetime); }
                }
                foreach (int seconds in Preferences.QueueSeconds)
                {
                    board.QueueIdle = TimeSpan.FromSeconds(seconds);
                    board.Enqueue(a, now);
                    Require(!board.ExpireQueue(now.AddSeconds(seconds - 1)));
                    Require(board.ExpireQueue(now.AddSeconds(seconds)));
                }
            });
            for (int i = 0; i < 32; ++i)
            {
                int mask = i;
                Check("Queue copy key state " + mask + " and all partial input lengths", () =>
                {
                    var keys = PasteKey.Copy((mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0,
                        (mask & 8) != 0, (mask & 16) != 0);
                    for (int sent = 0; sent <= keys.Length; ++sent)
                    {
                        int down = mask, copies = 0;
                        void Apply(PasteKey k)
                        {
                            int bit = k.Code == PasteKey.Ctrl ? 1 : k.Code == PasteKey.LeftAlt ? 2 :
                                k.Code == PasteKey.RightAlt ? 4 : k.Code == PasteKey.LeftShift ? 8 :
                                k.Code == PasteKey.RightShift ? 16 : k.Code == PasteKey.Insert ? 32 : 0;
                            Require(bit != 0 && ((down & bit) != 0) == k.Up);
                            Same((k.Up ? 2u : 0u) | (bit == 4 || bit == 32 ? 1u : 0u), k.Flags);
                            if (bit == 32 && !k.Up)
                            { Same(1, down); ++copies; }
                            down ^= bit;
                        }
                        for (int n = 0; n < sent; ++n)
                            Apply(keys[n]);
                        foreach (var k in PasteKey.Cleanup(keys, sent))
                        { Require(k.Code != PasteKey.Insert || k.Up); Apply(k); }
                        Same(mask, down);
                        Require(copies <= 1);
                        if (sent == keys.Length)
                            Same(1, copies);
                    }
                });
            }
        }
    }
}
