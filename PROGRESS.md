# Progress

Last updated: 29 Dec 2026, 07:30 IST

## Current status

Phase 7 wires the first playable case from Title → Briefing → Desk → rooms, devices, interviews, board, timeline → Final Deduction → Results. Locked screens show in-universe guidance instead of blank or error text. The desk header tracks Clues, Contradictions, Board Links, and Timeline, with a Lead pill and a Final Deduction button (usable early, with a warning). Replay / Reset Case Progress clears the investigation and keeps best score.

The Missing Blue Diamond is a complete 15–25 minute offline case. Marcus Hale remains the culprit (hidden debt). Vault PIN 1847 is on the burned note. Encrypted letter code 7304 is on the study blotter.

## Phase 7

- Soft-lock copy on Locations, Devices, Suspects, Board, Timeline, and Deduction (PIN vault, locked questions, empty evidence picker, locked hours).
- Offline `CaseHintService` picks the next non-spoiler nudge. Desk Lead pill opens a modal and increments `hintsUsedCount` (defaults to 0 on older saves).
- Resume keeps clues, vaults, contradictions, board pins/links, and timeline/deduction drafts. Replay on Results, Settings, and Briefing is confirmed.
- No leftover `"Coming Soon"` / `"TODO"` / `"placeholder"` copy in UI scripts or `blue_diamond/case.json`.

## Case counts

| Item | Count |
|---|---|
| Rooms | 3 |
| Physical clues | 10 |
| Hidden zoom-gated clues | 4 |
| Forensic notes / print | 7 notes, 1 dusted print |
| Digital records | 14 |
| Red herrings | 3 |
| Contradictions | 5 |
| Board rules | 8 |
| Timeline events | 6 |
| Motives | 4 |

## Verification

| Check | Result |
|---|---|
| C# compile / Edit Mode | **67 of 67 passed** (includes 5 new Phase 7 tests). Ran 29 Dec 2026, 07:28 IST via `unity test --mode EditMode`. |
| Play Mode | Not re-run this pass (no APK / scene change). |
| Save compatibility | Schema still version 1. Missing `hintsUsedCount` loads as 0. Reset keeps `bestScore` / `bestRating`. |
| Android APK | Not rebuilt (flow and save only). |

## Test on the phone

1. Open the desk and confirm Clues / Contradictions / Board Links / Timeline chips, plus Lead and Final Deduction.
2. Tap Lead. Follow the note. Close and reopen the app — clues, vault, board pins, and timeline draft should still be there.
3. Accuse early if you want. The desk should warn, not freeze.
4. On Results, Settings, or Briefing, Replay Case. Best score stays. The investigation starts clean.
