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

        internal static bool Offer(bool text, bool image, bool files, bool excluded) =>
            text && !image && !files && !excluded;

        internal static string Explain(ClipStatus status)
        {
            switch (status)
            {
                case ClipStatus.Busy:
                    return "Clipboard is busy. Try again.";
                case ClipStatus.Changed:
                    return "Clipboard changed. Copy again.";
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
