# Progress

Last updated: 28 Dec 2026, 06:30 IST

## Current status

Crime scenes now use small brass pins instead of labeled rectangles. Each pin has a larger touch target, a checkmark after the clue is collected, and hidden clues stay unseen until the view passes their zoom threshold.

The location screen has a floating HUD: Back to Desk, the room name, and an `X/Y` clue count at the top left, with `+`, `-`, `Reset`, and `Scan` at the bottom right. Scan briefly highlights uncollected pins.

Tapping a pin opens the object inspector. The object can be dragged to turn, the Magnifier / UV Light control reveals a forensic note when the case file has one, and Collect as Evidence writes the clue into the saved investigation and shows a LOGGED stamp.

Title, menu, case files, briefing, and the investigation desk keep the earlier dossier layout. Interviews, the evidence board, the timeline, and the final accusation are still later phases.

## Verification

| Check | Result |
|---|---|
| Edit Mode tests | Not run on this machine. Unity has no active license. |
| Play Mode tests | Not run on this machine. Unity has no active license. |
| Case file JSON | Valid |
| Android APK | Previous Phase 2 and Phase 3 build. This pin and inspector change is not in that APK. |

## Test in the editor

1. Open **The Missing Blue Diamond** and enter the study.
2. Confirm the room shows small pins, not labeled boxes.
3. Zoom in until the carpet pin appears, then tap the window latch.
4. Turn on **Magnifier / UV Light**, read the forensic note, and tap **Collect as Evidence**.
5. Confirm the pin shows a checkmark and the clue count increases.
