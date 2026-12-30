using System;
using System.Threading.Tasks;

namespace SmartClipboard.Core
{
    internal enum HotAction { History = 1, Next, Plain, Original, Screen, Enqueue }
    internal enum PasteMode { Original, Plain, Selected, Folder, Blocked }
    internal static class PastePlan
    {
        // Retry only a refused OpenClipboard. Once a write began or a paste was
        // sent, repeating it could overwrite newer data or insert two copies.
        private static readonly int[] Backoff = { 12, 22, 38, 65, 95, 145, 200 };
        internal static async Task<ClipStatus> Retry(Func<ClipStatus> attempt, Func<bool> allowed, Func<int, Task> wait = null)
        {
            for (int i = 0; ; ++i)
            {
                if (!allowed())
                    return ClipStatus.Changed;
                var result = attempt();
                if (result != ClipStatus.Busy || i == Backoff.Length)
                    return result;
                await (wait == null ? Task.Delay(Backoff[i]) : wait(Backoff[i]));
            }
        }
        internal static bool Intercept(HotAction key, bool smart, Clip item) =>
            smart && item != null && (key == HotAction.Plain ? item.Rich || item.Kind == Kind.Image :
                key == HotAction.Original && item.Rich);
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
