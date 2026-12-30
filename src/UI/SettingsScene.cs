using System;
using System.Drawing;
using System.Windows.Forms;
using SmartClipboard.Core;
using static SmartClipboard.UI.Art;

namespace SmartClipboard.UI
{
    internal sealed class SettingsScene : Scene
    {
        internal Preferences Draft;
        internal string Error;
        private static readonly string[] Titles = { "Show button after copying", "Animate menus", "Smart paste with Ctrl + V" };
        private static readonly string[] Shortcuts = { "Clipboard history", "Paste next in queue", "Copy screen text", "Keep formatting", "Copy to queue" };
        private int switching = -1, switched = -500;
        internal SettingsScene(Preferences p) : base(438, 656) { Draft = Preferences.Parse(p.Encode()); }
        internal override string Accessible => "Smart Clipboard settings. Select a shortcut to cycle through options. Save or Escape to cancel.";
        internal override bool Activate(string key)
        {
            Error = null;
            if (key == "reset")
            { Draft = new Preferences(); switching = -1; return true; }
            if (key == "timeout")
            { Draft.TimeoutIndex = (Draft.TimeoutIndex + 1) % Preferences.QueueSeconds.Length; return true; }
            if (key == "language")
            { Draft.Language = (Draft.Language + 1) % Preferences.Models.Length; return true; }
            if (key.StartsWith("key", StringComparison.Ordinal))
            {
                var action = Preferences.Choices[key[3] - '0'];
                Draft.Rotate(action);
                if (action == HotAction.Enqueue && !Draft.QueueKey)
                    Draft.Button = true;
                return true;
            }
            if (!key.StartsWith("pref", StringComparison.Ordinal))
                return false;
            switching = key[4] - '0';
            switched = Time;
            MotionEnd = Time + 155;
            if (switching == 0)
                Draft.Button = !Draft.Button;
            if (switching == 1)
                Draft.Motion = !Draft.Motion;
            if (switching == 2)
                Draft.Plain = !Draft.Plain;
            return true;
        }
        protected override void Paint(Graphics g)
        {
            Card(g, 16, 14, 406, 620, 23);
            Mark(g, 48, 49, 22, 1);
            Label(g, "Settings", 70, 48, 20, Ink, true, 250);
            Button(g, "close", "", 362, 33, 34, 31, false, false, "close");
            for (int i = 0; i < 3; i++)
            {
                int y = 94 + i * 37;
                bool on = i == 0 ? Draft.Button : i == 1 ? Draft.Motion : Draft.Plain;
                var key = "pref" + i;
                Area(key, 35, y - 16, 367, 32);
                Label(g, Titles[i], 43, y, 13.3f, Hot == key ? Clay : Ink, false, 284);
                float t = i == switching ? Progress(switched, 125) : 1;
                if (!on)
                    t = 1 - t;
                Box(g, 351, y - 10, 42, 22, 11, Mix(Quiet, Orange, t), Hot == key ? Clay : (Color?)null);
                Dot(g, 362 + 20 * t, y + 1, 7.6f, Mix(Ink, Deep, t));
            }
            Label(g, Draft.Plain ? "Plain text first. Paste screenshots into folders." :
                "Windows controls paste. The queue still works.", 43, 192, 12, Dim, false, 356);
            Label(g, "Screen text language", 43, 238, 13.3f, Ink, false, 187);
            Button(g, "language", Preferences.Languages[Draft.Language], 244, 221, 150, 34, false, true);
            Stroke(g, 43, 274, 394, 274, Quiet);
            Label(g, "Shortcuts", 43, 297, 14.5f, Ink, true, 125);
            Label(g, "Click a key to change it", 300, 297, 11.8f, Dim);
            for (int i = 0; i < Shortcuts.Length; i++)
            {
                int y = 333 + i * 39;
                Label(g, Shortcuts[i], 43, y, 13.2f, Ink, false, 183);
                if (i == 3 && !Draft.Plain)
                    Label(g, "Windows default", 319, y, 12, Dim, true);
                else
                    Button(g, "key" + i, Draft.Key(Preferences.Choices[i]), 244, y - 16, 150, 32);
            }
            Label(g, "Clear inactive queue after", 43, 532, 13.2f, Ink, false, 193);
            Button(g, "timeout", Preferences.QueueLabels[Draft.TimeoutIndex], 244, 516, 150, 32, false, true);
            Label(g, Error ?? "Each queued item lasts up to 5 min. Saved groups stay.", 43, 566, 11.6f, Error == null ? Dim : Clay, Error != null, 355);
            Button(g, "reset", "Reset defaults", 43, 583, 139, 35);
            Button(g, "save", "Save settings", 245, 583, 149, 35, true);
        }
    }
    internal sealed class TrayRenderer : ToolStripProfessionalRenderer
    {
        public TrayRenderer() { RoundedEdges = false; }
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) => e.Graphics.Clear(Paper);
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (var p = new Pen(Quiet))
                e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Selected && e.Item.Enabled)
                Box(e.Graphics, 3, 1, e.Item.Width - 6, e.Item.Height - 2, 6, Peach);
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = !e.Item.Enabled ? Dim : e.Item.Selected ? Clay : Ink;
            base.OnRenderItemText(e);
        }
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e) => Stroke(e.Graphics, 10, e.Item.Height / 2, e.Item.Width - 10, e.Item.Height / 2, Quiet);
        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Dot(e.Graphics, e.ImageRectangle.Left + e.ImageRectangle.Width / 2, e.Item.Height / 2, 4, Orange);
        }
    }
}
