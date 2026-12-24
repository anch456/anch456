# Progress

Last updated: 24 Dec 2026, 06:25 IST

## Current status

Phase 2 crime-scene investigation and Phase 3 digital investigation are complete for this build.

The earlier slice could open the three locations, but zoom reset on every refresh, hidden marks could not stay visible, and a device record did not open an extract action. Those gaps are fixed. The rooms now use layered placeholder art, objects can be moved and turned, forensic dusting is a surface examination, and the phone and security computer are separate device shells.

Interrogation, the evidence board, timeline reconstruction, and the final accusation remain later phases.

## Verification

| Check | Result |
|---|---|
| Edit Mode tests | 16 passed, 0 failed |
| Play Mode tests | 4 passed, 0 failed |
| Android APK | Built, debug-signed, ARM64, version code 2 |
| Case files inside APK | `assets/Cases/catalog.json` and `assets/Cases/blue_diamond/case.json` |

## What Phase 2 and Phase 3 now cover

- Three locations with pan, pinch zoom, and zoom buttons that keep the close view.
- Hidden marks that appear only after the view is close enough.
- Object inspection with drag, rotate, and a reverse-side detail.
- Inventory, red herrings, and optional latch dusting.
- Phone apps for messages, calls, mail, photos, places, money, and files.
- Security-computer CCTV and mail, including a locked debt letter.
- Record extraction into the saved inventory.
- Timestamp notes when collected records disagree with each other or with a physical clue.

## Phone install

Download:
https://github.com/anch456/anch456/raw/cursor/phase23-complete-f6d4/Builds/DetectiveFiles-HiddenTruth.apk

Uninstall the previous test build first if Android says the package conflicts. Then install this APK.

## Test in the new build

1. Open the desk and choose **Case files**.
2. Start **The Missing Blue Diamond** and open the investigation desk.
3. Enter the study, zoom in until the carpet mark appears, and turn an object to read the reverse side.
4. Dust the window latch, then collect the print.
5. Open **Devices**, switch apps, extract a call or CCTV record, and check **Inventory** for timestamp notes.
6. Confirm **Continue** restores the investigation.
