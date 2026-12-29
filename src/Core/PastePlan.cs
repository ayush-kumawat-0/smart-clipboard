namespace SmartClipboard.Core
{
    internal enum HotAction { History = 1, Next, Plain, Original, Screen }
    internal enum PasteMode { Original, Plain, Selected, Folder, Blocked }
    internal static class PastePlan
    {
        internal static PasteMode Choose(Clip clip, bool current, bool richRequested, bool folder)
        {
            if (clip == null)
                return PasteMode.Blocked;
            if (clip.Kind == Kind.Image && folder)
                return PasteMode.Folder;
            if (!current)
                return PasteMode.Selected;
            if (clip.IsText && clip.Rich && !richRequested)
                return PasteMode.Plain;
            return PasteMode.Original;
        }
        internal static bool RestoreAllowed(uint written, uint actual, bool stillOwner) =>
            stillOwner && ClipboardRules.CanUse(written, actual);
    }
}
