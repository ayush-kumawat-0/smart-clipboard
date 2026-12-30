using System;
using Microsoft.Win32;

namespace SmartClipboard.Core
{
    // One registry value, one schema, fixed non-overlapping combinations. No keystroke hooks.
    internal sealed class Preferences
    {
        internal const string Path = @"HKEY_CURRENT_USER\Software\Ayush\SmartClipboard";
        internal static readonly HotAction[] Choices = { HotAction.History, HotAction.Next, HotAction.Screen, HotAction.Original, HotAction.Enqueue };
        private static readonly string[] Letters = { "", "HJB", "VNQ", "V", "VFP", "CRT", "CX-" };
        internal static readonly int[] QueueSeconds = { 30, 60, 120, 300 };
        internal static readonly string[] QueueLabels = { "30 sec", "1 min", "2 min", "5 min" };
        internal int TimeoutIndex = 2;
        internal bool QueueKey => Letter(HotAction.Enqueue) != '-';
        internal static readonly string[] Models = { "eng", "eng+hin", "hin" };
        internal static readonly string[] Languages = { "English", "English + Hindi", "Hindi" };
        private readonly int[] indices = new int[Letters.Length];
        internal bool Button = true, Motion = true, Plain = true;
        internal int Language;
        internal void Rotate(HotAction action) { int i = (int)action; indices[i] = (indices[i] + 1) % Letters[i].Length; }
        internal char Letter(HotAction action) => Letters[(int)action][indices[(int)action]];
        internal bool Shifted(HotAction action) => action == HotAction.Original && Letter(action) == 'V'
            || action == HotAction.Enqueue && Letter(action) == 'C';
        internal string Key(HotAction action) => action == HotAction.Enqueue && !QueueKey ? "Button only" : (action == HotAction.Plain ? "Ctrl + " : Shifted(action) ? "Ctrl + Shift + " : "Ctrl + Alt + ") + Letter(action);
        internal uint Modifiers(HotAction action) => 0x4002u | (Shifted(action) ? 4u : action == HotAction.Plain ? 0u : 1u);
        internal string Encode()
        {
            var s = (Button ? "1" : "0") + (Motion ? "1" : "0") + (Plain ? "1" : "0") + Language;
            foreach (var action in Choices)
                s += indices[(int)action];
            return s + TimeoutIndex;
        }
        internal static Preferences Parse(string text)
        {
            // 1.0.2 stored four key choices without a queue key or timer.
            if (text?.Length == 8)
                text += "02";
            if (text == null || text.Length != 5 + Choices.Length)
                return new Preferences();
            for (int i = 0; i < text.Length; i++)
                if (text[i] < '0' || text[i] > (i < 3 ? '1' : i == text.Length - 1 ? '3' : '2'))
                    return new Preferences();
            var p = new Preferences { Button = text[0] == '1', Motion = text[1] == '1', Plain = text[2] == '1', Language = text[3] - '0' };
            for (int i = 0; i < Choices.Length; i++)
                p.indices[(int)Choices[i]] = text[4 + i] - '0';
            p.TimeoutIndex = text[text.Length - 1] - '0';
            return p;
        }
        internal static Preferences Load()
        {
            try
            { return Parse(Registry.GetValue(Path, "Preferences1", "") as string); }
            catch (Exception) { return new Preferences(); }
        }
        internal bool Store()
        {
            try
            { Registry.SetValue(Path, "Preferences1", Encode()); return true; }
            catch (Exception) { return false; }
        }
    }
}
