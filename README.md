<p align="center">
  <img src="docs/assets/smart-clipboard.png" width="100%" alt="Smart Clipboard for Windows. The floating text wheel and a five-item paste queue.">
</p>

<p align="center">
  <strong><a href="https://github.com/ayush-kumawat-0/smart-clipboard/releases">Download for Windows</a></strong>
  &nbsp; · &nbsp; <a href="#install">Install</a>
  &nbsp; · &nbsp; <a href="#shortcuts">Shortcuts</a>
  &nbsp; · &nbsp; <a href="#uninstall">Uninstall</a>
  &nbsp; · &nbsp; <a href="docs/Development.md">Build from source</a>
</p>

**Smart Clipboard** is a Windows tray app that lets you copy a command from a paused tutorial, fill a form from several copied values, or paste a screenshot straight into a folder. Text recognition and editing run locally.

## What's new in 1.0.2

- **Hold Ctrl + Alt and tap V.** Each tap requests one queued item. A small ring shows your progress. The app buffers quick taps while another app has the clipboard open.
- **Find every shortcut.** Click **Copied → More → Shortcut guide**, or right-click the tray icon. The guide follows your custom keys and paste mode.
- **Cancel with Esc.** Stop a screen selection, discard a pending scan or close the review editor. Drag notifications and panel headers wherever you see the hand cursor.

## Try the paste queue

1. Open <kbd>Ctrl + Alt + H</kbd> → **Queue**. Save any work you want to keep, clear the queue and press <kbd>Esc</kbd>.
2. Copy **A**, **B** and **A** separately with <kbd>Ctrl + C</kbd>.
3. Click a blank line in Notepad. Keep <kbd>Ctrl + Alt</kbd> pressed. Tap and release just <kbd>V</kbd> three times. You should see **ABA**.

Moving between fields? Let each paste appear, release the modifiers, then use Tab. Changing focus stops pending taps. You can reorder, skip, restart or save a queue.

## Shortcuts

| What you need | Default shortcut | How it works |
| --- | --- | --- |
| **Text from an image** | <kbd>Ctrl + Alt + C</kbd> | Draw a box around text in an image, scanned PDF or paused video. Release to copy. Click the message to review uncertain words. |
| **Next queued item** | <kbd>Ctrl + Alt + V</kbd> | Hold Ctrl + Alt and tap V once per item, in copy order. |
| **Earlier copies** | <kbd>Ctrl + Alt + H</kbd> | Reuse text, links, files and images. Select several text clips in order and choose **Combine & paste**. |
| **Text cleanup** | <kbd>Ctrl + C</kbd> | Click **Copied** to fix common English mistakes, change tone or case, and join broken PDF lines. Preview before copying or replacing selected text. |
| **Plain text** | <kbd>Ctrl + V</kbd> | Paste without the original fonts and colours by default. |
| **Original formatting** | <kbd>Ctrl + Shift + V</kbd> | Keep formatting when both apps support it. |
| **A screenshot as a file** | <kbd>Ctrl + V</kbd> | Take a snip with <kbd>Win + Shift + S</kbd>, then paste into a local folder in File Explorer to save a PNG. |

To let the current app handle Ctrl+V and Ctrl+Shift+V, right-click the tray icon and select **Use Windows paste**. The queue stays active. [Win+V](docs/Guide.md#windows-clipboard-history) opens Windows clipboard history separately.

### Fix an English sentence

Copy “this is a the file”, then click the floating **Copied** button and choose **Fix English**. The suggestion is “This is the file.” Compare it with **Original**, return to the result and choose **Copy**. For **Replace**, keep the original text selected in a compatible editor. English corrections use local rules and optional Windows spelling. Review the suggestion before using it.

## Install

**Requirements** &nbsp; Windows 10 or 11 x64 · .NET Framework 4.8 or later

1. Quit the earlier version from the tray. Save any queue you need before quitting. If switching from a portable build, turn off its **Start at sign-in** first.
2. Open [Releases](https://github.com/ayush-kumawat-0/smart-clipboard/releases) and download **SmartClipboard-1.0.2.msi** under **Assets**. Run it from the same Windows account to install or upgrade from the 1.0.0 or 1.0.1 MSI.
3. Launch **Smart Clipboard** from Start. Right-click the orange icon near the clock for **Start at sign-in** or **Settings**. You can change shortcuts and choose English, Hindi or both for screen text.

> **Version 1.0.2 is unsigned.** See the [setup check](docs/Guide.md#troubleshooting-and-removal) and [test coverage](docs/Verification.md). Review recognised commands before running them.

## Privacy and storage

Recent clips stay in memory and expire after one hour by default. Saved collections and queues persist between sessions. Quit before copying secrets. Some apps leave sensitive text unmarked.

## Uninstall

Delete unwanted groups in **Saved** first. Turn off **Start at sign-in**, then choose **Quit** from the tray. Open **Windows Settings → Apps**, find **Smart Clipboard** and select **Uninstall**. [Preferences and saved groups](docs/Guide.md#local-data-and-limits) remain on your PC.

---

[User guide](docs/Guide.md) · [Third-party notices](runtime/notices) · © 2026 [Ayush Kumawat](https://github.com/ayush-kumawat-0)
