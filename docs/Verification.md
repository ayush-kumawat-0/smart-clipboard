# Smart Clipboard 1.0.1 verification

## Automated checks

The Windows x64 application and test runner compiled in Release mode with zero warnings and errors. The [test run](TestResults.txt) passed 202 checks using Mono and a graphical test display on Linux. Coverage includes the post-close clipboard version, temporary and persistent locks, cancellation on a newer copy, Windows paste mode, editing rules and fallback, reordering, drag regions, motion timing, OCR and UI rendering at 100%, 125%, 150% and 200% scaling.

A separate integration exercise ran the Windows Forms logic with simulated clipboard, input and window APIs. It reproduced the missed queue paste in 1.0.0 when the simulated clipboard version advanced on close. The 1.0.1 simulation passed 21 checks, including ABA after temporary locks, interrupted retries, plain and rich paste, restoration, OCR review and the English preview. The simulation used a test-only window parent for the Linux display. No simulated API or modified window host ships in the installer.

The OCR checks exercised actual recognition using the Linux Tesseract 5 runtime and the bundled traineddata. The production installer contains x64 Windows DLLs. There is no Linux library mapping in the installed app. Both light and dark test images were read. Blank light and dark crops were rejected. A Hindi model test checked digits in a short sample. These examples do not estimate accuracy on other images or languages.

The installer was checked using msitools. The ten extracted files matched the build by SHA-256. The MSI targets the current user and creates a Start menu entry. The package tables include the uninstall actions. The native DLLs expose the required API names. The package has no custom installer actions.

## Windows checks

A real Windows desktop is still required to verify the MSI upgrade, shortcut delivery across applications, the Windows dictionary, real clipboard contention, Explorer, display changes and sign-in. The native listener and layered-window test groups were skipped on Linux. The MSI upgrade table targets earlier versions with the same UpgradeCode and a new ProductCode.

After installation run the [Windows setup check](Guide.md#troubleshooting-and-removal) or open [Check Windows.cmd](../packaging/Check%20Windows.cmd). It runs eleven local checks, including synthetic queue, clipboard version, paste mode and OCR examples. It opens test windows and checks Windows user protection. It leaves the actual clipboard and documents untouched. Check keyboard shortcuts separately with ordinary text.

### One manual run

1. Quit any earlier portable copy. Install the MSI. Open Smart Clipboard from Start and confirm the tray menu shows 1.0.1. Launch again to check the single-instance message.
2. Use the [example message](Guide.md#the-text-wheel). Confirm keyboard focus stays in Notepad after Ctrl+C. Hover each of the five sectors and try both tones, all cases, More and the Original comparison. Drag the copy button and the preview header. Check Esc and click outside. Try a large multi-line selection.
3. Test Replace on a still-selected phrase. Where the editor cannot confirm its selection, expect a Copy result option instead. Copy a different phrase during a preview and ensure the older preview cannot overwrite it.
4. Copy bold text from a browser and paste in a rich-text editor. Compare Ctrl+V with Ctrl+Shift+V. Try both immediate and delayed pastes. Toggle **Use Windows paste**, repeat in the same editor and check Ctrl+Alt+V. Return to Smart paste before testing screenshots. Test ordinary file paste and a screenshot in an Explorer folder. Repeat to confirm unique PNG filenames.
5. Open Queue, clear it and copy A, B, A individually. Paste three times with Ctrl+Alt+V in a blank document. Look for ABA. Try skip, restart, reorder, a saved group and combining two recent clips.
6. Use Ctrl+Alt+C around an image of text, then paste. Try the review button, reopen **Review last scan** from the tray, check the editing highlights and cancel a new selection with Esc. Make a fresh copy during recognition to ensure it wins.
7. Change a shortcut, turn off animations and restart. Verify settings and saved groups persist. Recent clips should be gone. Try another display if available.
8. For an uninstall check, disable start at sign-in, quit and remove the app in Windows Settings. Check that the program and Start menu entry are gone. Preferences and saved groups are retained by design.

Use ordinary sample content. Avoid testing paste in a terminal with commands that can execute immediately.
