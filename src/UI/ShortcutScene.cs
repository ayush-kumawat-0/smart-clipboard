using System.Drawing;
using System.Windows.Forms;
using SmartClipboard.Core;
using static SmartClipboard.UI.Art;

namespace SmartClipboard.UI
{
    internal sealed class ShortcutScene : Scene
    {
        private readonly bool back;
        internal readonly string[] Chords, Actions;
        internal readonly string Tip;
        internal ShortcutScene(Preferences preferences, bool back) : base(475, 608)
        {
            this.back = back;
            Chords = new[] {
                "Ctrl + C", "Ctrl + V",
                preferences.Plain ? preferences.Key(HotAction.Original) : "Ctrl + Shift + V",
                preferences.Key(HotAction.Enqueue), preferences.Key(HotAction.Next), preferences.Key(HotAction.History),
                preferences.Key(HotAction.Screen), "Win + Shift + S", "Win + V",
                "Arrows / Enter", "Tab / Shift + Tab", "Space", "Ctrl + Enter", "Backspace", "Esc"
            };
            Actions = new[] {
                preferences.Button ? "Copy without queuing" : "Normal copy, button hidden",
                preferences.Plain ? "Paste plain text by default" : "Paste using the current app",
                preferences.Plain ? "Keep original formatting" : "Current app’s shortcut",
                preferences.QueueKey ? "Copy selection to queue" : "Add via + Queue or History", "Paste next queued item", "Recent, Queue and Saved", "Select screen text",
                preferences.Plain ? "Take a snip, paste in a folder" : "Take a Windows snip",
                "Windows clipboard history", "Navigate and choose", "Move between buttons",
                "Select a clip in History", "Copy preview or edited scan",
                "Go back in previews", "Close or cancel a scan"
            };
            Tip = "Hold Ctrl + Alt. Tap " + preferences.Letter(HotAction.Next) + " once per item.";
        }

        internal override string Accessible => "Shortcut guide. " + Tip + " Escape to close.";
        internal override string Key(Keys key) => back && key == Keys.Back ? "back" : base.Key(key);
        protected override void Paint(Graphics g)
        {
            Card(g, 16, 14, 443, 574, 23);
            if (back)
                Button(g, "back", "", 35, 33, 31, 30, false, false, "back");
            else
                Mark(g, 50, 48, 23);
            Label(g, "Shortcut guide", 78, 47, 19, Ink, true, 290);
            Button(g, "close", "", 402, 33, 33, 30, false, false, "close");
            Box(g, 34, 75, 407, 40, 12, Peach);
            Icon(g, "queue", 56, 95, 19, Orange);
            Label(g, Tip, 77, 94, 13, Clay, true, 346);

            for (int i = 0; i < Chords.Length; i++)
            {
                int y = 136 + i * 25 + (i >= 9 ? 11 : 0);
                if (i == 9)
                    Stroke(g, 45, y - 20, 429, y - 20, Quiet);
                Label(g, Actions[i], 45, y, 12.7f, i == 3 || i == 4 ? Clay : Ink, i == 3 || i == 4, 233);
                Box(g, 282, y - 11, 148, 22, 7, i == 3 || i == 4 ? Peach : Soft);
                Label(g, Chords[i], 356, y - .4f, 11.8f, i == 3 || i == 4 ? Clay : Ink, true);
            }
            Label(g, "Win + V needs Clipboard history in Windows Settings.", 43, 518, 12, Dim, false, 394);
            Button(g, "windows", "Windows clipboard settings", 36, 534, 231, 35);
            Button(g, "configure", "Edit shortcuts", 277, 534, 161, 35, true);
        }
    }
}
