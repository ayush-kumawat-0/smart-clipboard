# Smart Clipboard 1.0.2 verification

## Automated checks

The Windows x64 application and test runner compiled in Release mode with zero warnings and errors. The [test run](TestResults.txt) passed 233 checks using Mono and a graphical test display on Linux. They cover the English examples, interrupted key sequences, clipboard versions, temporary and persistent locks, queue order, the shortcut guide, motion timing, OCR and rendering at 100%, 125%, 150% and 200% scaling.

A separate exercise ran the application logic with simulated Windows clipboard, input and window APIs. All 39 checks passed. They included rapid taps with either Alt key held during a temporary clipboard lock, a remapped queue key, multi-word entries, focus loss, plain and formatted paste, Esc during selection, discarding review edits and navigating from More to the shortcut guide. The simulator uses a test-only window parent for the Linux display. It is separate from the release files.

The wheel reuses the idle artwork while the selection moves. A simulated panel needed one paint for the entire opening animation without user interaction. An explicit edit triggered a fresh paint. Hardware, display scaling and the destination app affect responsiveness on Windows.

The OCR checks exercised actual recognition using the Linux Tesseract 5 runtime and the bundled traineddata. The production installer contains x64 Windows DLLs. There is no Linux library mapping in the installed app. Both light and dark test images were read. Blank light and dark crops were rejected. A Hindi model test checked digits in a short sample. These examples do not estimate accuracy on other images or languages.

The installer was checked using msitools. The ten extracted files matched the build by SHA-256. The MSI targets the current user and creates a Start menu entry. The package tables include the uninstall actions. The native DLLs expose the required API names. The package has no custom installer actions.

## Windows checks

A real Windows desktop is still required to verify the MSI upgrade, shortcut delivery across applications, the Windows dictionary, real clipboard contention, Explorer, display changes and sign-in. The native listener and layered-window test groups were skipped on Linux. The MSI upgrade table targets earlier versions with the same UpgradeCode and a new ProductCode.

After installation run the [Windows setup check](Guide.md#troubleshooting-and-removal) or open [Check Windows.cmd](../packaging/Check%20Windows.cmd). It runs eleven local checks, including synthetic queue, clipboard version, paste mode and OCR examples. It opens test windows and checks Windows user protection. It leaves the actual clipboard and documents untouched. Check keyboard shortcuts separately with ordinary text.

### One manual run

1. Quit any earlier portable copy. Install the MSI. Open Smart Clipboard from Start and confirm the tray menu shows 1.0.2. Launch again to check the single-instance message.
2. Use the [example message](Guide.md#the-text-wheel). Confirm keyboard focus stays in Notepad after Ctrl+C. Hover each of the five sectors and try both tones, all cases, More and the Original comparison. Drag the copy button and the preview header. Check Esc and click outside. Try a large multi-line selection.
3. Test Replace on a still-selected phrase. Where the editor cannot confirm its selection, expect a Copy result option instead. Copy a different phrase during a preview and ensure the older preview cannot overwrite it.
4. Copy bold text from a browser and paste in a rich-text editor. Compare Ctrl+V with Ctrl+Shift+V. Try both immediate and delayed pastes. Toggle **Use Windows paste**, repeat in the same editor and check Ctrl+Alt+V. Return to Smart paste before testing screenshots. Test ordinary file paste and a screenshot in an Explorer folder. Repeat to confirm unique PNG filenames.
5. Open Queue, clear it and copy A, B, A individually. Hold Ctrl+Alt and tap V three times in a blank document. Look for ABA. Repeat with phrases and a remapped shortcut. The correct text must appear once per tap, in copy order. Try skip, restart, reorder, a saved group and combining two recent clips.
6. Use Ctrl+Alt+C around an image of text, then paste. Try the review button, reopen **Review last scan** from the tray, check the editing highlights and cancel a new selection with Esc while dragging. Press Esc in the editor and confirm that it discards your edits. Make a fresh copy during recognition to ensure it wins.
7. Open **More → Shortcut guide** and check the Windows clipboard settings button. Test Win+V independently with Windows clipboard history enabled. Change a shortcut, check the new key in the guide, turn off animations and restart. Verify settings and saved groups persist. Recent clips should be gone. Try another display if available.
8. For an uninstall check, disable start at sign-in, quit and remove the app in Windows Settings. Check that the program and Start menu entry are gone. Preferences and saved groups are retained by design.

Use ordinary sample content. Avoid testing paste in a terminal with commands that can execute immediately.
