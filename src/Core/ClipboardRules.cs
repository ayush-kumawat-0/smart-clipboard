using System;

namespace SmartClipboard.Core
{
    internal enum ClipStatus { Ready, Busy, Changed, Skipped, TooLarge, Empty, Failed }

    // A revision belongs to the Windows clipboard, not to a particular string.
    // Copying identical text twice is still two separate clipboard operations.
    internal sealed class ClipboardRules
    {
        private uint lastHandled;
        internal ClipboardRules(uint initial) { lastHandled = initial; }
        internal bool IsNew(uint version) => version != 0 && version != lastHandled;
        internal void Handled(uint version) { lastHandled = version; }

        internal static bool CanUse(uint expected, uint actual) => expected != 0 && expected == actual;

        // Never publish over a newer copy. Windows may synthesize formats during
        // CloseClipboard, so the stamp belongs to the committed, unlocked clipboard.
        internal static ClipStatus Commit(uint expected, Func<bool> open, Func<bool> publish,
            Func<bool> close, Func<uint> version, Func<bool> owns, out uint stamp)
        {
            stamp = 0;
            if (!open())
                return ClipStatus.Busy;
            bool released;
            try
            {
                if (!CanUse(expected, version()))
                    return ClipStatus.Changed;
                if (!publish())
                    return ClipStatus.Failed;
            }
            finally { released = close(); }
            if (!released)
                return ClipStatus.Failed;
            uint observed = version();
            if (!owns() || !CanUse(observed, version()))
                return ClipStatus.Changed;
            stamp = observed;
            return ClipStatus.Ready;
        }

        internal static bool Offer(bool text, bool image, bool files, bool excluded) =>
            text && !image && !files && !excluded;

        internal static string Explain(ClipStatus status)
        {
            switch (status)
            {
                case ClipStatus.Busy:
                    return "Clipboard still locked. Retry in a moment.";
                case ClipStatus.Changed:
                    return "New copy detected. Action cancelled.";
                case ClipStatus.TooLarge:
                    return "Select up to 250,000 characters.";
                case ClipStatus.Skipped:
                    return "Copy ordinary text to begin.";
                case ClipStatus.Empty:
                    return "Copy some text first.";
                default:
                    return "Clipboard unavailable. Try again.";
            }
        }
    }
}
