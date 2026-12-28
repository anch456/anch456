# Progress

Last updated: 28 Dec 2026, 18:10 IST

## Current status

Phase 5 data is in. Cases can now describe an evidence board: card types, default positions, clue or contradiction gates, and the strings that may connect two cards.

`EvidenceBoardService` decides which cards are visible, checks a pin in either order, records a verified string without duplicating it, and counts a wrong pin for later scoring. Card positions and verified strings save with the investigation. Older saves still load.

The board is not on screen yet. The timeline and the final accusation are still later phases.

## Verification

| Check | Result |
|---|---|
| Edit Mode tests | 41 of 41 passed. |
| Play Mode tests | 9 of 9 passed. |
| Android APK | Previous APK still has the interrogation screen. This branch does not rebuild it. |

## Test in the editor

1. Open the investigation desk and choose Suspects.
2. Open Marcus Hale and move to the billiard-room alibi.
3. Present a collected clue that does not match, then present the phone location history.
4. Confirm the contradiction banner, the confession line, and the saved progress.
