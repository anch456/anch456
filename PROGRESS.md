# Progress

Last updated: 29 Dec 2026, 08:50 IST

## Current status

Phase 7 now has a full Blue Diamond walkthrough in Edit Mode, a Boot-to-Results Play Mode smoke, and a phone QA sheet (`PLAYTEST_BLUE_DIAMOND.md`). The first playable case still runs Title → Briefing → Desk → rooms, devices, interviews, board, timeline → Final Deduction → Results. Lead/Replay from the previous pass stay in place.

The Missing Blue Diamond is a complete 15–25 minute offline case. Marcus Hale remains the culprit (hidden debt). Vault PIN 1847 is on the burned note. Encrypted letter code 7304 is on the study blotter.

## Phase 7 tests

- Edit Mode `Phase7FullCaseTests`: S-rank path from a blank file scores 100 / S; wrong culprit, red-herring motive, evidence dump, unverified timeline, and extra wrongs cannot reach S; hints never name the culprit or `motive_debt`; Replay keeps `bestScore` / `bestRating`.
- Play Mode `Phase7PlaythroughPlayModeTests`: Boot → Briefing → Desk → study latch → extract location history → Marcus contradiction → board link → timeline verify → Final Deduction → Results → reload Resume → Replay/Reset.
- Phone sheet: `PLAYTEST_BLUE_DIAMOND.md` (landscape ergonomics, copy, resume, Phase 8 audio/blank flags).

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
| Edit Mode | **71 of 71 passed** (4 new full-case tests). Ran 29 Dec 2026, 08:48 IST via `unity test --mode EditMode`. |
| Play Mode | **12 of 12 passed** (1 new smoke walkthrough). Ran 29 Dec 2026, 08:49 IST via `unity test --mode PlayMode`. |
| Save compatibility | Schema still version 1. Missing `hintsUsedCount` loads as 0. Reset keeps `bestScore` / `bestRating`. |
| Android APK | Rebuilt. Version code **7**. Size **33.0 MB** (34,611,441 bytes). Written 29 Dec 2026, **08:50 IST**. Path `Builds/DetectiveFiles-HiddenTruth.apk`. |

## Test on the phone

Use `PLAYTEST_BLUE_DIAMOND.md`. Short version:

1. Airplane mode. Landscape. Open Briefing, then the desk. Confirm chips, Lead, Final Deduction.
2. Walk study / corridor / terrace, vault 1847, blotter 7304, interviews, board, timeline, accuse Marcus / Hidden Debt.
3. Force-close and Resume. Replay Case. Best score stays.
