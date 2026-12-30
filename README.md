<p align="center">
  <img src="docs/assets/smart-clipboard.png" width="100%" alt="Smart Clipboard for Windows. The Copied button, text wheel and a five-item paste queue.">
</p>

<p align="center">
  <strong><a href="https://github.com/ayush-kumawat-0/smart-clipboard/releases">Download for Windows</a></strong>
  &nbsp; · &nbsp; <a href="#install">Install</a>
  &nbsp; · &nbsp; <a href="#shortcuts">Shortcuts</a>
  &nbsp; · &nbsp; <a href="docs/Guide.md">User guide</a>
  &nbsp; · &nbsp; <a href="docs/Development.md">Build from source</a>
  &nbsp; · &nbsp; <a href="#uninstall">Uninstall</a>
</p>

**Smart Clipboard** is a Windows tray app for copying text from the screen, cleaning it up and pasting several items in order. It works in the apps you already use. Text recognition and editing run locally.

**New in 1.0.4** &nbsp; Click outside the floating button to dismiss it and keep working. Rapid copies share one final confirmation. History has a warmer charcoal finish, live tab counts and faster row highlighting.

## Install

**Windows 10 or 11 x64** &nbsp; · &nbsp; **.NET Framework 4.8 or later**

1. If you're upgrading, save any queue you need and choose **Quit** from the tray. For an older portable copy, turn off **Start at sign-in** first.
2. Download `SmartClipboard-1.0.4.msi` from [Releases → Assets](https://github.com/ayush-kumawat-0/smart-clipboard/releases). Run it under the same Windows account as the previous installation.
3. Open **Smart Clipboard** from Start. Right-click the orange icon near the clock for **Settings**, **Shortcut guide** or **Start at sign-in**.

The installer is unsigned. Compare its SHA-256 with `SHA256SUMS.txt` from the same release. [Setup check and troubleshooting](docs/Guide.md#troubleshooting-and-removal) · [What was tested](docs/Verification.md)

## Shortcuts

| Default | What it does |
| --- | --- |
| <kbd>Ctrl + C</kbd> | Copy normally. Click **Copied** for tools or **+ Queue** to add this text to a batch. |
| <kbd>Ctrl + Shift + C</kbd> | Copy the selection straight into the queue. Repeated values keep their place. |
| <kbd>Ctrl + Alt + V</kbd> | Paste the next queued item. Hold Ctrl and Alt, then tap V for each item. |
| <kbd>Ctrl + Alt + H</kbd> | Open **Recent**, **Queue** and **Saved**. Use arrows to navigate, Space to select and Enter to paste a clip. |
| <kbd>Ctrl + Alt + C</kbd> | Draw a box around visible text in an image, scanned PDF or paused video. Release to copy. |
| <kbd>Ctrl + V</kbd> | Paste supported text without styling by default. Paste a screenshot into a local File Explorer folder to save a PNG. |
| <kbd>Ctrl + Shift + V</kbd> | Keep the original formatting when both applications support it. |
| <kbd>Esc</kbd> | Cancel screen selection or a pending scan, close a menu or discard uncommitted review edits. |

**Prefer native paste?** Choose **Use Windows paste** in the tray. This also switches off automatic screenshot saving. The queue and screen text tools stay available. <kbd>Win + V</kbd> opens Windows clipboard history when enabled.

## Try a queue in 30 seconds

Think of a form that asks for a name, an email address and a city. Collect the values first, then fill the form without switching back to your source.

1. Start with an empty **Queue**. Select each value and press **Ctrl + Shift + C**. An ordinary **Ctrl + C** in between leaves the batch alone.
2. In the first field, hold **Ctrl + Alt** and tap **V**. Move to the next field after the value appears and repeat. In one document, you can keep holding Ctrl and Alt between taps.
3. Open **Ctrl + Alt + H → Queue** to reorder, skip, restart, clear or save the batch. An empty queue pastes nothing.

If the shortcut conflicts with another app, choose **Settings → Copy to queue → Ctrl + Alt + X** or **Button only**. [Queue behaviour and limits](docs/Guide.md#copy-to-queue)

## More ways to use it

- **Edit a copy.** Click **Copied** to fix common English mistakes, rewrite a message in a professional or casual tone, or change case. Compare with **Original**, then copy the result or replace a verified selection. **More** removes formatting, trims extra spaces, joins broken PDF lines or makes a single line.
- **Read screen text.** Choose English, Hindi or both. Click the scan message or **Review last scan** to correct highlighted words. Double-check names, numbers and commands. OCR and rule-based English suggestions can make mistakes.
- **Reuse clips.** Recent supports text, links, code, images and file references. Pick several text clips in order and choose **Combine & paste**. Save a named collection or queue to reuse after restarting.
- **Keep working.** Hover over the copy button to keep it open. Drag the button or a panel's top bar to move it. Reopen **Text tools** from the tray, change shortcuts, hide the copy button or disable animations in Settings.

## Privacy and storage

Recent and Queue stay in memory. Recent defaults to **15 minutes**. The queue clears after **2 idle minutes** by default, and each temporary item has a **5-minute limit**. You can adjust the Recent and idle timers in the app. Named groups use Windows user protection and survive restarts. Saved file references still need the original files.

Quit before copying secrets. Some apps leave sensitive content unmarked. Windows history and other clipboard utilities have separate storage. [Local data and limits](docs/Guide.md#local-data-and-limits)

## Uninstall

Delete unwanted groups in **Saved**, turn off **Start at sign-in** and choose **Quit**. Open **Windows Settings → Apps → Smart Clipboard → Uninstall**. Preferences and remaining saved groups stay on your PC.

---

© 2026 [Ayush Kumawat](https://github.com/ayush-kumawat-0) &nbsp; · &nbsp; [Third-party notices](runtime/notices) &nbsp; · &nbsp; [Report a bug](https://github.com/ayush-kumawat-0/smart-clipboard/issues)
