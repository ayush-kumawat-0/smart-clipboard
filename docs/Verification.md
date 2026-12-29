# Smart Clipboard 1.0.0 verification

## Automated checks

The x64 .NET Framework 4.8 app, icon builder and test runner compiled in Release mode. The app and test projects treat warnings as errors. The test run passed 152 checks on Linux with Mono and a graphical test display. It covered the wheel, previews at different display scales, text rules and case selection, shortcut combinations, image output, paste decisions, saved-group data, queue order including repeated copies, and OCR. See [TestResults.txt](TestResults.txt).

The OCR checks exercised actual recognition using the Linux Tesseract 5 runtime and the bundled traineddata. The production installer contains x64 Windows DLLs. There is no Linux library mapping in the installed app. Both light and dark test images were read. Blank light and dark crops were rejected. A Hindi model test checked digits in a short sample. These examples do not estimate accuracy on other images or languages.

The installer was checked using msitools. The ten extracted files matched the build by SHA-256. The MSI targets the current user and creates a Start menu entry. The package tables include the uninstall actions. The native DLLs expose the required API names. The package has no custom installer actions.

## Rendering timings

Five fresh process pairs ran the same benchmark on the earlier Part 2 build and the version 1.0 implementation under Mono. Times below are medians in milliseconds. The three draw tests average 50 frames within each process. The preview test includes creating the preview and its first draw for 228,889 characters.

| Work | Part 2 | Version 1.0 |
| --- | ---: | ---: |
| Copy notification, per frame | 0.78 | 0.25 |
| Wheel, per frame | 3.31 | 2.99 |
| History, per frame | 4.13 | 1.91 |
| Large preview, first render | 693.88 | 25.79 |

Run the test executable with --benchmark-only to repeat a rendering sample. This measures the drawing code. Actual startup, input latency and performance on a Windows laptop still need a local check. The preview wraps only the visible lines at first. Reading the clipboard, loading and saving groups, generating thumbnails, checking English and recognising screen text use background work.

## Windows checks

This build environment could not run an interactive Windows session. A compatibility-layer attempt also failed before starting the app. Native Windows installer behaviour, clipboard delivery between real apps, UI Automation, Explorer, DPI changes, sign-in and hotkey conflicts need an actual PC. The two Windows-specific test groups were skipped here.

After installing the MSI, run the [Windows setup check](Guide.md#troubleshooting-and-removal) or open [Check Windows.cmd](../packaging/Check%20Windows.cmd). This runs eight local checks with generated samples, including OCR, the clipboard listener, a transparent popup and user data protection. It does not read the actual clipboard or replace a document. It does not test keyboard shortcuts or use real screen content.

### One manual run

1. Quit any earlier portable copy. Install the MSI. Open Smart Clipboard from Start and find the orange tray icon. Launch again to check the single-instance message.
2. Use the [example message](Guide.md#the-text-wheel). Confirm keyboard focus stays in Notepad after Ctrl+C. Hover each of the five sectors and try both tones, all cases, More and the Original comparison. Check Esc and click outside. Try a large multi-line selection.
3. Test Replace on a still-selected phrase. Where the editor cannot confirm its selection, expect a Copy result option instead. Copy a different phrase during a preview and ensure the older preview cannot overwrite it.
4. Copy bold text from a browser and paste in a rich-text editor. Compare Ctrl+V with Ctrl+Shift+V. Wait one second between attempts. Test ordinary file paste and a screenshot in an Explorer folder. Repeat to confirm unique PNG filenames.
5. Open Queue, clear it and copy A, B, A individually. Paste three times with Ctrl+Alt+V in a blank document. Look for ABA. Try skip, restart, reorder, a saved group and combining two recent clips.
6. Use Ctrl+Alt+C around an image of text, then paste. Try the review button, check the editing highlights and cancel a new selection with Esc. Make a fresh copy during recognition to ensure it wins.
7. Change a shortcut, turn off animations and restart. Verify settings and saved groups persist. Recent clips should be gone. Try another display if available.
8. For an uninstall check, disable start at sign-in, quit and remove the app in Windows Settings. Check that the program and Start menu entry are gone. Preferences and saved groups are retained by design.

Use ordinary sample content. Avoid testing paste in a terminal with commands that can execute immediately.
