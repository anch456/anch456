# Progress

Last updated: 28 Dec 2026, 22:40 IST

## Current status

Phase 6 data is in. Cases can describe timeline cards, motive options, scoring rules, and a written solution without replacing the Phase 1–5 field names.

`TimelineDeductionService` unlocks timeline cards as clues, contradictions, and board strings are found. It checks a submitted order, counts how many hours sit in the right place, and scores a final accusation across suspect, motive, evidence (precision and recall), timeline, and contradictions. Wrong guesses from interviews, the board, the timeline, and the accusation cut the score. A clean run can still reach 100 (S).

The timeline table and the accusation screen are not on the desk yet.

## Verification

| Check | Result |
|---|---|
| Edit Mode tests | 54 of 54 passed. |
| Play Mode tests | 10 of 10 passed. |
| Android APK | Not rebuilt on this branch. |

## Test in the editor

1. Open the investigation desk and choose Board.
2. Confirm the four suspects are on the cork board.
3. Collect location history, return to Board, turn on Connect Mode, and tap Marcus then Elena. The dismissal should appear.
4. Tap Marcus then Location history. The string, banner, and saved count should appear.
