# Progress

Last updated: 24 Dec 2026, 06:35 IST

## Current status

The Hartwell study was drawing colored blocks because the project had no location images. The case file and save library were loading. The missing piece was room art.

Study, corridor, and terrace images are now in the project and loaded onto the location screen. Clue marks sit on the matching objects. The new Android APK includes those images.

Phase 2 and Phase 3 investigation systems remain in place. Interviews, the evidence board, the timeline, and the final accusation are still later phases.

## Verification

| Check | Result |
|---|---|
| Edit Mode tests | 17 passed, 0 failed |
| Play Mode tests | 4 passed, 0 failed, including study image load |
| Android APK | Built, debug-signed, ARM64, version code 3 |
| Location images inside APK | study, corridor, and terrace, about 308 KB each |

## Cause of the blocky study

- No location image files were in the project.
- The location screen painted placeholder rectangles instead of loading art.
- The case library itself was loading. The study name and clue labels came from the case file.

## Phone install

Download:
https://github.com/anch456/anch456/raw/cursor/phase23-complete-f6d4/Builds/DetectiveFiles-HiddenTruth.apk

Uninstall the previous test build first if Android says the package conflicts. Then install this APK.

## Test in the new build

1. Open **The Missing Blue Diamond** and enter the study.
2. Confirm the room shows the study image, with the safe, fireplace, and window.
3. Tap the safe, zoom in for the carpet mark, and check the corridor and terrace images.
4. Open **Devices** and extract a record.
