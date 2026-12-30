# Smart Clipboard user guide

[Back to the overview](../README.md) · [Install](../README.md#install) · [Build from source](Development.md)

## The text wheel

Select text and press **Ctrl+C**. The **Copied** button has two areas. Click **Copied** to open text tools, or **+ Queue** to add just this copy to the paste queue. Click anywhere outside the button to dismiss it, including elsewhere in the same editor. You can start the next selection with that click. The button disappears after about 2.35 seconds on its own. Hover to keep it open or drag it to move it.

**When copying quickly**, the first confirmation appears straight away. If another copy follows within 800 ms, the previous confirmation closes and the next one waits for a 260 ms pause. A click during that pause cancels the pending popup. If you have started dragging a selection or your pointer is already over the intended spot, the app skips the popup. These rules affect feedback only. Check **Ctrl+Alt+H** for the items that were captured. Choose **Text tools** from the tray to use your current copy at any time. To hide the ordinary copy shortcut permanently, turn off **Show button after copying** in Settings. Queue feedback and errors can still appear.

A hand cursor marks the draggable button and the top bar of each rectangular panel. The wheel itself stays in place while you select an action. Click it and move to a sector. The entire sector turns orange and the centre explains its purpose. Click to choose, or hold the left button and drag across sectors before releasing. Click the centre, release outside the wheel or press Esc to cancel.

| Action | When to use it |
| --- | --- |
| **Fix English** | Review common spelling, grammar, capitalisation and punctuation mistakes before sending a message. |
| **Rewrite** | Compare a professional and a casual version of a short English request. |
| **Change case** | Choose UPPERCASE, lowercase or Title Case. |
| **History** | Get something you copied earlier or build a queue. |
| **More** | Open the shortcut guide or one of four text cleanup tools. |

**Try this message**

> hey can u send me teh updated report by friday

**Rewrite → Professional** can produce “Hello, could you please send me the updated report by Friday?” **Casual** can give “Hey, can you send me the updated report by Friday?”

**Original** shows the source wording in plain text. Click **Show result** to switch back. Scroll a long preview. **Copy** puts the full result on your clipboard. **Replace** sends a paste only after the app can match the original text to an editable selection. Keep the original highlighted. If an editor cannot confirm that selection, click **Copy result** in the floating message and paste manually.

English edits use offline rules and, when available, the Windows English spell checker. Try “this is a the file” with **Fix English**. Expect “This is the file.” It also catches mistakes like “did you made a mistake” and suggests “Did you make a mistake?” If the Windows spelling provider takes too long, the preview falls back to the built-in rules. They handle common message patterns, up to 12,000 characters. A general paraphrase, perfect grammar and meaning preservation are not guaranteed. Technical content is handled conservatively. Check names, commands and identifiers before using a suggestion. An unchanged result comes with a reason.

### What More does

| Tool | Example |
| --- | --- |
| Remove formatting | Keep the words and line breaks from a website, drop fonts, colours and embedded hyperlinks. |
| Remove extra spaces | Clean up double spaces while keeping tabs and separate lines. Avoid using it on indented code. |
| Join lines from a PDF | Turn wrapped sentences into paragraphs while keeping blank lines and common list markers. |
| Make a single line | Flatten a multiline address to paste into a one-line form field. |

## Everyday shortcuts

Click **Copied → More → Shortcut guide** or right-click the tray icon and choose **Shortcut guide**. The guide shows the keys you currently use. Select **Edit shortcuts** to change them.

| Default | What happens |
| --- | --- |
| Ctrl+C | Normal copy. You can click **+ Queue** to add that text separately. |
| Ctrl+Shift+C | Copy the selection into the temporary queue. Wait for **Queued**. |
| Ctrl+V | Paste supported rich text as plain text by default. Paste images and files normally. |
| Ctrl+Shift+V | Use original HTML or RTF formatting when both applications support it. |
| Ctrl+Alt+C | Drag a rectangle around visible text on the monitor under your pointer. Release to copy. |
| Ctrl+Alt+H | Open Recent, Queue and Saved. Open this from the destination for direct pasting. |
| Ctrl+Alt+V | Hold Ctrl+Alt and tap V once for each queued item. |
| Win+V | Open the separate Windows clipboard history. |
| Arrow keys and Enter | Navigate and choose. In History, left and right change tabs. |
| Tab and Shift+Tab | Move forward and back through the controls. |
| Space | Select a clip in History. |
| Ctrl+Enter | Copy a result in preview or review. |
| Backspace | Return from an edit preview or the guide opened through More. |
| Esc | Cancel a screen selection, pending scan or uncommitted review edits. |

Right-click the tray icon and open **Settings**. Click a shortcut to choose one of three combinations. **Save settings** checks for registration conflicts. Reset defaults restores all settings on that panel after you save. You can also disable the copy button, turn off motion or leave normal Ctrl+V behaviour to Windows. Use **Text tools** from the tray to reopen the wheel after the copy button disappears.

### Copy to queue

Select an item and press **Ctrl+Shift+C**. Lift the letter after each press. Look for **Queued** and the number of pending items after a pause. Check **Ctrl+Alt+H → Queue** if you dismissed the button. The app requests one fresh system copy using Ctrl+Insert. This also changes the current Windows clipboard, just like an ordinary copy. An empty selection can behave differently in editors that copy the entire line.

If the source app does not support Ctrl+Insert, does not identify itself as the clipboard owner, blocks synthetic input or takes too long to respond, the shortcut can fail. Try ordinary **Ctrl+C → + Queue** for text. For other supported clips, open **Ctrl+Alt+H → Recent**, select items in order and choose **Queue**. This replaces the temporary batch. **Queue** also accepts an explicitly loaded saved group. Ordinary copies, automatic scans and edits never refill it.

**Ctrl+Shift+C is a global shortcut while the app is running.** It can take over another program's shortcut, such as Inspect in Chrome. In **Settings**, click **Copy to queue** to cycle through **Ctrl+Shift+C**, **Ctrl+Alt+X** and **Button only**. Save the setting to apply it. Button only releases the shortcut and enables the floating copy button. One click adds one clip. The next Ctrl+C is still a normal copy.

**Try a mixed sequence.** Queue A with Ctrl+Shift+C. Copy a phrase using Ctrl+C and leave it alone. Copy B with Ctrl+C and click **+ Queue**. Queue A again with the shortcut. Click a blank line, hold Ctrl+Alt and tap V three times. Expect **ABA**. If the queue is empty, the shortcut shows a hint and sends nothing. A new copy or changing windows during a burst stops pending pastes. Wait for the previous paste to appear before changing fields.

**Timeouts.** In **Settings → Clear inactive queue after**, choose 30 seconds, 1 minute, 2 minutes (default) or 5 minutes. Adding to the queue, loading, advancing or restarting it refreshes the idle timer. Plain Ctrl+C leaves the timer alone. Each temporary item also has a five-minute limit from the time you added it. The app checks expiry before queue operations and periodically while open. A saved group remains available. Loading it starts a fresh timer.

### Switch between Smart paste and Windows paste

By default **Smart paste with Ctrl + V** is enabled. Ordinary plain text and files use the normal application shortcut. Smart Clipboard registers paste shortcuts for supported formatted text, and Ctrl+V for images. It briefly releases Ctrl+V when sending a paste to avoid catching its own keystrokes.

Right-click the tray icon and tick **Use Windows paste** if a destination app has its own shortcuts, if you need its original clipboard formats, or if right-click Paste works while Ctrl+V fails. This switches off both Smart paste shortcuts and automatic screenshot saving in Explorer. The copy button, screen text, history and queue stay active. An explicit queue or history paste can still change the clipboard. Win+V remains a Windows shortcut. Untick the option to return to Smart paste. The same choice appears in Settings as the inverse switch **Smart paste with Ctrl + V**.

### Windows clipboard history

**Win+V** belongs to Windows. **Use Windows paste** controls how Ctrl+V works. The two settings are independent. Smart Clipboard leaves Win+V unregistered.

If you want Windows to keep its own copy history, open **Shortcut guide → Windows clipboard settings** and enable **Clipboard history**, or press **Win+V** and select **Turn on**. Then copy a short phrase in Notepad and retry. If nothing opens, save any queue you need, quit Smart Clipboard and try **Win+V** again. Test **Win+R** as well to check the Windows key. A managed PC may restrict clipboard history. See [Microsoft's clipboard instructions](https://support.microsoft.com/en-us/windows/apps/using-the-clipboard).

### Copy text from a screen

Press **Ctrl+Alt+C** on a photo, scanned document, paused video, website or error dialog. Draw closely around the text. For a good match the app tries visible text supplied by Windows accessibility. Otherwise it recognises the pixels using bundled Tesseract language data. English is the default. Click **Screen text language** in Settings for Hindi or mixed English and Hindi. This changes recognition, with no translation.

Press **Esc** before releasing the mouse to cancel selection. While recognition is running, Esc discards the pending result. The worker can take a moment to finish. In the review editor Esc discards unsaved edits. Any scan already copied stays on the clipboard.

The app attempts to copy the result automatically. Click the review message or choose **Review last scan** in the tray while the item is still in Recent. If a newer copy or a lock prevents automatic copying, choose **Copy text** in review when ready. That action intentionally replaces the clipboard. A new copy made while the editor is open cancels the pending write. Words with lower recognition confidence are highlighted, up to 300. Correct any errors and click **Copy changes**. If another copy occurred, the newer clipboard wins. Review symbols, numbers, code and table alignment before pasting. Indentation is estimated and wide gaps can become tabs for spreadsheets. OCR can misread even unmarked text. For dense tables, code or tiny labels, zoom in and select a smaller block. A single scan is limited to 12 million pixels. A blank or protected screen may give no usable result.

### Recent, Queue and Saved

The tab counts show recent clips, remaining queue items and named groups. Select a row to mark it or use the paste icon on the right to paste it directly. In Queue, the numbered amber row is next. Use the up and down buttons to change the order.

- **Recent** shows up to 60 supported clips within an 80 MB budget. Use **Keep for** to choose 5, 15, 30 or 60 minutes. New installations default to 15 minutes. Earlier 8-hour or 24-hour preferences now use 1 hour. Select items in order to combine text, make a queue or save a collection.
- **Queue** holds up to 60 explicitly added items and 80 MB. It shows time since each item entered the queue. Reorder, skip, restart or save the batch. Adding after the last item starts a new batch. **Clear** in Queue clears only the temporary queue.
- **Saved** keeps groups you explicitly name. Open a group to use it, load it as a queue or delete it. Clearing Recent leaves queued items and saved groups intact. To remove an item everywhere, check each of these locations and Windows clipboard history separately.
- **Images** paste into compatible applications. In a local Explorer folder Ctrl+V saves a copied screenshot as a new PNG with a unique name. If the folder is ambiguous the app asks you to select it. Ordinary file copies keep their usual Windows behaviour. Saved file entries refer to the original paths, so moving those files can break a later paste.

## Local data and limits

Recent clips and the temporary queue are held in memory. Named collections and queues use Windows user protection in `%LOCALAPPDATA%\Ayush\SmartClipboard\saved.bin`. The limit is 40 groups and 32 MB total before protection. Preferences are in `HKCU\Software\Ayush\SmartClipboard`. Optional sign-in uses the `SmartClipboard.Ayush` value in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.

The app performs recognition locally and does not save screenshots from screen selection. It skips several Windows clipboard exclusion markers. Some programs may still copy sensitive information without marking it. Quit before handling secrets and clear unwanted clips or groups. Windows clipboard history and other clipboard apps are independent.

Large text tools accept up to 250,000 characters. Oversize, protected or unsupported clipboard formats may be skipped. Plain paste temporarily writes plain text and attempts to restore the original supported rich formats only if the clipboard is still unchanged. Source-specific formats may be lost. Apps running as administrator, some remote sessions and protected fields can block pasting or replacement.

## Troubleshooting and removal

**If nothing opened**, check the hidden icons near the clock. One instance runs per Windows session. If an old portable build is there, quit it before launching the installed version.

**If a shortcut is busy**, open tray settings, click the shortcut to cycle to another option, then save. If plain paste conflicts with another utility, switch off plain paste in Settings. A desktop shortcut can conflict with another program's own shortcut.

**If a word seems missing**, look at the item in **Ctrl+Alt+H → Queue** before restarting. If the item already has a missing word, copy it again or review the scan. A clipboard app cannot recover content that was overwritten before it could be read. If Queue shows the full phrase, try pasting it into Notepad and compare with the original destination. Check whether the problem follows a particular application.

**If the clipboard stays locked**, let the source app finish copying, focus the target again and retry once. Short locks are retried automatically. Check the next item in Queue before repeating a paste. A message saying the copy changed means a different clipboard revision was detected. The previous action was cancelled to protect it. If the destination refuses synthetic input, try **Use Windows paste** and paste the copied text manually. The app can confirm sending the keys, but cannot confirm that every editor accepted them.

**If screen capture fails**, run this local check in PowerShell after installing the MSI. It uses a sample image and leaves your clipboard alone.

~~~powershell
& "$env:LOCALAPPDATA\Programs\Smart Clipboard\SmartClipboard.exe" --check
~~~

If a runtime is missing, install Microsoft's [Visual C++ x64 Redistributable](https://aka.ms/vc14/vc_redist.x64.exe) and restart Smart Clipboard. If files are missing, reinstall the MSI. Keep the two DLLs and tessdata folder beside the application.

**To remove the app**, delete any unwanted saved groups first. Turn off Start at sign-in and choose Quit, then use Windows Settings → Apps → Smart Clipboard → Uninstall. The installer preserves preferences and saved groups. For a portable build, Quit before deleting its extracted folder. If the folder is locked, close Explorer previews and any terminal or editor using that folder.
