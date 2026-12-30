# Smart Clipboard 1.0.4 verification

## Automated checks

The Windows x64 application and test runner compiled in Release mode with zero warnings and errors. The [automated suite](TestResults.txt) passed 300 checks on Linux with Mono and a graphical test display. The suite covers ordinary copies, explicit queue order, duplicate values, restoring modifiers after interrupted input, settings migration, queue and history expiry, saved groups, editing, OCR and UI rendering at 100%, 125%, 150% and 200% scaling.

A separate exercise ran the app with simulated Windows clipboard, window and input APIs. All 77 checks passed. Scenarios included A, B, A with an ordinary copy in between, holding Ctrl+Alt across rapid V taps, queuing with the button, an empty selection, an unrelated clipboard owner, focus changes, blocked input, an expired queue and a paste arriving before copy completed. The popup checks cover rapid copying, cancellation during the pause, another monitor, different mouse buttons, a drag, a denied registration, release on expiry and repeated pointer movement. The simulator provides mouse packets, clipboard and window functions and substitutes the native window parent for the test display. It does not ship in the installer.

Additional UI tests compare each partially redrawn Recent and Queue frame against a fresh full render at 100%, 125%, 150%, 175%, 200% and 225% scaling. Run the test executable with --ui --bench to compare full panel and row drawing times. The figures measure painting in the test process. They exclude desktop input and compositor latency.

The OCR checks exercised actual recognition using the Linux Tesseract 5 runtime and the bundled traineddata. The production installer contains x64 Windows DLLs. There is no Linux library mapping in the installed app. Both light and dark test images were read. Blank light and dark crops were rejected. A Hindi model test checked digits in a short sample. These examples do not estimate accuracy on other images or languages.

The installer was checked using msitools. The ten extracted files matched the build by SHA-256. The MSI targets the current user and creates a Start menu entry. The package tables include the uninstall actions. The native DLLs expose the required API names. The package has no custom installer actions.

## Windows checks

A real Windows desktop is still required to verify the MSI upgrade, shortcut delivery across applications, the Windows dictionary, real clipboard contention, Explorer, display changes and sign-in. The native listener and layered-window test groups were skipped on Linux. The MSI upgrade table targets earlier versions with the same UpgradeCode and a new ProductCode.

After installation run the [Windows setup check](Guide.md#troubleshooting-and-removal) or open [Check Windows.cmd](../packaging/Check%20Windows.cmd). It runs eleven local checks, including synthetic queue, clipboard version, paste mode and OCR examples. The popup check feeds an inside and outside point to the dismissal logic. Verify actual mouse delivery with the steps below. It opens test windows and checks Windows user protection. It leaves the actual clipboard and documents untouched. Check keyboard shortcuts separately with ordinary text.

### One manual run

1. Quit any earlier portable copy. Install the MSI. Open Smart Clipboard from Start and confirm the tray menu shows 1.0.4. Launch again to check the single-instance message.
2. Use the [example message](Guide.md#the-text-wheel). Confirm keyboard focus stays in Notepad after Ctrl+C. Hover each of the five sectors and try both tones, all cases, More and the Original comparison. Drag the copy button and the preview header. Check Esc and click outside. Try a large multi-line selection.
   - Copy text, then click a different line in the same window. Expect the button to close and the first click to position the caret. Drag to select another phrase. A right-click outside should still show the editor menu.
   - Copy A, B and A rapidly with Ctrl+C. Only the last button should remain after the pause. Check all three in Recent. Try + Queue on the final button and verify that only A was added. Try an outside click during the pause and check that the button stays hidden.
   - Move between rows, their paste buttons and the tabs. Check that the highlight follows the pointer without leaving marks. Try another display scale and repeat with Animate menus turned off.
3. Test Replace on a still-selected phrase. Where the editor cannot confirm its selection, expect a Copy result option instead. Copy a different phrase during a preview and ensure the older preview cannot overwrite it.
4. Copy bold text from a browser and paste in a rich-text editor. Compare Ctrl+V with Ctrl+Shift+V. Try both immediate and delayed pastes. Toggle **Use Windows paste**, repeat in the same editor and check Ctrl+Alt+V. Return to Smart paste before testing screenshots. Test ordinary file paste and a screenshot in an Explorer folder. Repeat to confirm unique PNG filenames.
5. Clear Queue, copy an ordinary phrase with Ctrl+C, then press Ctrl+Alt+V in Notepad. Expect no paste. Add A with Ctrl+Shift+C, copy an unrelated phrase normally, add B with the **+ Queue** button and add A with Ctrl+Shift+C. Hold Ctrl+Alt and tap V three times. Expect ABA. Repeat with full phrases, Ctrl+Alt+X and Button only. Test the ordinary copy and paste keys again. Try saved groups and reordering.
   - Set the idle time to 30 seconds. Queue one sample, copy ordinary text at 20 seconds and try Ctrl+Alt+V after 35 seconds. Expect no paste. Verify Recent still contains the samples. Repeat with a sleep and wake cycle.
   - Restore the default timer. Check that another app can use its normal Ctrl+Shift+C binding when Button only is selected.
6. Use Ctrl+Alt+C around an image of text, then paste. Try the review button, reopen **Review last scan** from the tray, check the editing highlights and cancel a new selection with Esc while dragging. Press Esc in the editor and confirm that it discards your edits. Make a fresh copy during recognition to ensure it wins.
7. Open **More → Shortcut guide** and check the Windows clipboard settings button. Test Win+V independently with Windows clipboard history enabled. Change a shortcut, check the new key in the guide, turn off animations and restart. Verify settings and saved groups persist. Recent clips should be gone. Try another display if available.
8. For an uninstall check, disable start at sign-in, quit and remove the app in Windows Settings. Check that the program and Start menu entry are gone. Preferences and saved groups are retained by design.

Use ordinary sample content. Avoid testing paste in a terminal with commands that can execute immediately.
