# Progress

Last updated: 28 Dec 2026, 22:35 IST

## Current status

Phase 6 case data is in for The Missing Blue Diamond. The file now lists six gated timeline hours, four motive choices, five scoring rules that add to 100, and the written solution (Marcus, hidden debt).

A clean run that unlocks every gate, verifies the six hours, and names only the five decisive clues scores 100 (S). Dumping every collected clue scores lower. Naming the wrong guest, or skipping the timeline check, cannot reach S.

The timeline table and the accusation screen are not on the desk yet.

## Verification

| Check | Result |
|---|---|
| `blue_diamond/case.json` | Parses. `CaseValidator` reports zero errors. |
| Edit Mode tests | 57 of 57 passed. |
| Play Mode tests | Not rerun on this branch. |
| Android APK | Not rebuilt on this branch. |

## Test in the editor

1. Open the investigation desk and choose Board.
2. Confirm the four suspects are on the cork board.
3. Collect location history, return to Board, turn on Connect Mode, and tap Marcus then Elena. The dismissal should appear.
4. Tap Marcus then Location history. The string, banner, and saved count should appear.
