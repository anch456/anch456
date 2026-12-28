# Progress

Last updated: 28 Dec 2026, 06:45 IST

## Current status

Phase 4 interrogation data is in place. Suspects, dialogue nodes, choices, and contradictions can carry the new interview fields, and older case files still load through the Phase 1–3 names.

`InterrogationService` unlocks a dialogue choice when its required clue is collected, records a matching confrontation once, and moves to the reward node. A wrong confrontation raises `wrongConfrontationCount` and returns a dismissal that does not name the correct clue. Saves keep interrogated suspects, visited nodes, discovered contradictions, and the wrong-confrontation count. Older saves that lack those fields load with empty lists and a zero count.

The Devices tab, scene pins, and object inspector from the previous branches remain. Interviews are not on screen yet. The evidence board, the timeline, and the final accusation are still later phases.

## Verification

| Check | Result |
|---|---|
| Edit Mode tests | Not run on this machine. Unity has no active license. |
| Play Mode tests | Not run on this machine. Unity has no active license. |
| Phase 4 Edit Mode tests | Added for validator links, clue-gated choices, confrontations, and save round-trip |
| Android APK | Previous Phase 2 and Phase 3 build. Phase 4 is not in that APK. |

## Test in the editor

1. Run the Edit Mode tests, including `Phase4Tests`.
2. Confirm a correct confrontation records the contradiction once and returns the reward node.
3. Confirm a wrong confrontation increases the penalty and does not unlock the contradiction.
4. Confirm an older save still loads.
