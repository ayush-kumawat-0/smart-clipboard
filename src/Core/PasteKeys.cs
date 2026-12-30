using System.Collections.Generic;

namespace SmartClipboard.Core
{
    // A single SendInput batch must leave every modifier as it was found.
    internal readonly struct PasteKey
    {
        internal const ushort Ctrl = 0x11, V = 0x56, LeftAlt = 0xA4, RightAlt = 0xA5;
        internal const ushort Insert = 0x2D, LeftShift = 0xA0, RightShift = 0xA1;
        internal readonly ushort Code;
        internal readonly bool Up;
        internal uint Flags => (Up ? 2u : 0u) | (Code == RightAlt || Code == Insert ? 1u : 0u);
        internal PasteKey(ushort code, bool up = false) { Code = code; Up = up; }

        internal static PasteKey[] Chord(bool ctrl, bool left, bool right) =>
            Stroke(V, ctrl, left, right, false, false);

        // Ctrl+Insert requests Copy without sending an interrupt to a console.
        internal static PasteKey[] Copy(bool ctrl, bool left, bool right, bool leftShift, bool rightShift) =>
            Stroke(Insert, ctrl, left, right, leftShift, rightShift);

        private static PasteKey[] Stroke(ushort key, bool ctrl, bool left, bool right, bool leftShift, bool rightShift)
        {
            var keys = new List<PasteKey>(12);
            if (leftShift)
                keys.Add(new PasteKey(LeftShift, true));
            if (rightShift)
                keys.Add(new PasteKey(RightShift, true));
            if (left)
                keys.Add(new PasteKey(LeftAlt, true));
            if (right)
                keys.Add(new PasteKey(RightAlt, true));
            if (!ctrl)
                keys.Add(new PasteKey(Ctrl));
            keys.Add(new PasteKey(key));
            keys.Add(new PasteKey(key, true));
            if (!ctrl)
                keys.Add(new PasteKey(Ctrl, true));
            if (right)
                keys.Add(new PasteKey(RightAlt));
            if (left)
                keys.Add(new PasteKey(LeftAlt));
            if (rightShift)
                keys.Add(new PasteKey(RightShift));
            if (leftShift)
                keys.Add(new PasteKey(LeftShift));
            return keys.ToArray();
        }

        // In the unlikely event of partial input, undo only unmatched events.
        // Never repeat the copy or paste key-down.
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
