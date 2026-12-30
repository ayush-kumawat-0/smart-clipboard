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

## What's new in 1.0.1

- **Choose who handles paste.** Right-click the tray icon and select **Use Windows paste** to leave Ctrl+V and Ctrl+Shift+V to the current app. The queue, history and screen capture shortcuts stay available.
- **Recover a scan.** Click **Review** after a capture, or choose **Review last scan** from the tray while the scan is still in Recent.
- **Move a popup.** Drag the copy button or the top bar of any rectangular panel. The wheel keeps its gesture controls. The new charcoal theme uses softer transitions that can be disabled in Settings.

## Try the paste queue

Filling out a form? Copy all three values before switching tabs.

1. Press <kbd>Ctrl + Alt + H</kbd>, open **Queue**, clear any old entries and press <kbd>Esc</kbd>.
2. Copy a name, an email address and a city separately with <kbd>Ctrl + C</kbd>.
3. Click the name field and press <kbd>Ctrl + Alt + V</kbd>. Release the keys. Press <kbd>Tab</kbd> to move to the next field and repeat the paste shortcut for the email and city.

Repeated values keep their place. You can reorder, skip, restart or save the queue for another form.

## Shortcuts

| What you need | Default shortcut | How it works |
| --- | --- | --- |
| **Text from an image** | <kbd>Ctrl + Alt + C</kbd> | Draw a box around text in an image, scanned PDF or paused video. Release to copy. Click the message to review uncertain words. |
| **Next queued item** | <kbd>Ctrl + Alt + V</kbd> | Paste one item per press, in the order you copied them. |
| **Earlier copies** | <kbd>Ctrl + Alt + H</kbd> | Reuse text, links, files and images. Select several text clips in order and choose **Combine & paste**. |
| **Text cleanup** | <kbd>Ctrl + C</kbd> | Click **Copied** to fix common English mistakes, change tone or case, and join broken PDF lines. Preview before copying or replacing selected text. |
| **Plain text** | <kbd>Ctrl + V</kbd> | Paste without the original fonts and colours by default. |
| **Original formatting** | <kbd>Ctrl + Shift + V</kbd> | Keep formatting when both apps support it. |
| **A screenshot as a file** | <kbd>Ctrl + V</kbd> | Take a snip with <kbd>Win + Shift + S</kbd>, then paste into a local folder in File Explorer to save a PNG. |

### Fix an English sentence

Copy “she dont likes apples”, then click the floating **Copied** button and choose **Fix English**. The suggestion is “She doesn't like apples.” Compare it with **Original**, return to the result and choose **Copy**. For **Replace**, keep the original text selected in a compatible editor. English corrections use local rules and optional Windows spelling. Review the suggestion before using it.

## Install

**Requirements** &nbsp; Windows 10 or 11 x64 · .NET Framework 4.8 or later

1. Quit the earlier version from the tray. Save any queue you need before quitting. If switching from a portable build, turn off its **Start at sign-in** first.
2. Open [Releases](https://github.com/ayush-kumawat-0/smart-clipboard/releases) and download **SmartClipboard-1.0.1.msi** under **Assets**. Run it from the same Windows account to install or upgrade from the 1.0.0 MSI.
3. Launch **Smart Clipboard** from Start. Right-click the orange icon near the clock for **Start at sign-in** or **Settings**. You can change shortcuts and choose English, Hindi or both for screen text.

> **Version 1.0.1 is unsigned.** See the [setup check](docs/Guide.md#troubleshooting-and-removal) and [test coverage](docs/Verification.md). Review recognised commands before running them.

## Privacy and storage

Recent clips stay in memory and expire after one hour by default. Saved collections and queues persist between sessions. Quit before copying secrets. Some apps leave sensitive text unmarked.

## Uninstall

Delete unwanted groups in **Saved** first. Turn off **Start at sign-in**, then choose **Quit** from the tray. Open **Windows Settings → Apps**, find **Smart Clipboard** and select **Uninstall**. [Preferences and saved groups](docs/Guide.md#local-data-and-limits) remain on your PC.

---

[User guide](docs/Guide.md) · [Third-party notices](runtime/notices) · © 2026 [Ayush Kumawat](https://github.com/ayush-kumawat-0)
