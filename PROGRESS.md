# Progress

Last updated: 23 Dec 2026, 10:56 IST

## Current status

The clipped menu labels and settings controls were fixed. Phase 2 crime-scene investigation and Phase 3 digital investigation are implemented and included in a new Android APK.

Interrogation, the evidence board, timeline reconstruction, and the final accusation are not implemented yet.

## Verification

| Check | Result |
|---|---|
| Edit Mode tests | 13 passed, 0 failed |
| Play Mode boot test | 1 passed, 0 failed |
| Android APK | Built, debug-signed, ARM64 |
| Case files inside APK | `assets/Cases/catalog.json` and `assets/Cases/blue_diamond/case.json` |

## What the new build adds

- More padding so the top labels stay on screen.
- Readable settings sliders and difficulty control.
- Three locations: study, service corridor, and terrace.
- Pan, zoom, hidden marks, object turning, inventory, and optional latch dusting.
- Phone and security-computer records, including locked files and contradictory timestamps.
- Evidence collection saved with the investigation.

Suspect interviews, the evidence board, the timeline, and the final deduction remain locked.

## Phone install

Download:
https://github.com/anch456/anch456/raw/cursor/detective-files-phase1-f6d4/Builds/DetectiveFiles-HiddenTruth.apk

Uninstall the previous test build first if Android says the package conflicts. Then install this APK.

## Test in the new build

1. Open the desk and choose **Case files**.
2. Start **The Missing Blue Diamond** and read the briefing.
3. Open the study, zoom in, and collect a hidden carpet mark.
4. Turn an object, then use optional forensic dusting on the window latch.
5. Open **Devices**, extract a phone or computer record, and check **Inventory**.
6. Confirm **Continue** restores the investigation.
