using System.Collections.Generic;

namespace SmartClipboard.Core
{
    // A single SendInput batch must leave every modifier as it was found.
    internal readonly struct PasteKey
    {
        internal const ushort Ctrl = 0x11, V = 0x56, LeftAlt = 0xA4, RightAlt = 0xA5;
        internal readonly ushort Code;
        internal readonly bool Up;
        internal uint Flags => (Up ? 2u : 0u) | (Code == RightAlt ? 1u : 0u);
        internal PasteKey(ushort code, bool up = false) { Code = code; Up = up; }

        internal static PasteKey[] Chord(bool ctrl, bool left, bool right)
        {
            var keys = new List<PasteKey>(8);
            if (left)
                keys.Add(new PasteKey(LeftAlt, true));
            if (right)
                keys.Add(new PasteKey(RightAlt, true));
            if (!ctrl)
                keys.Add(new PasteKey(Ctrl));
            keys.Add(new PasteKey(V));
            keys.Add(new PasteKey(V, true));
            if (!ctrl)
                keys.Add(new PasteKey(Ctrl, true));
            if (right)
                keys.Add(new PasteKey(RightAlt));
            if (left)
                keys.Add(new PasteKey(LeftAlt));
            return keys.ToArray();
        }

        // In the unlikely event of partial input, undo only unmatched events.
        // Never replay a V key-down or a complete paste.
        internal static PasteKey[] Cleanup(PasteKey[] keys, int sent)
        {
            var pending = new List<PasteKey>();
            for (int i = 0; i < sent; i++)
            {
                var k = keys[i];
                if (pending.Count > 0 && pending[pending.Count - 1].Code == k.Code)
                    pending.RemoveAt(pending.Count - 1);
                else
                    pending.Add(new PasteKey(k.Code, !k.Up));
            }
            pending.Reverse();
            return pending.ToArray();
        }
    }
}
