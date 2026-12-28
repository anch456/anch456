# Progress

Last updated: 28 Dec 2026, 01:01 IST

## Current status

Phase 4 now has interview content for The Missing Blue Diamond, plus placeholder portraits for the four suspects.

Each suspect has six dialogue nodes. Questions unlock from clues already in the case, including the phone location history, the 21:18 call, the terrace photo, the window latch, the carpet heel, the key cabinet, the delivery log, the east-camera gap, and Jonah's operator note. Five contradictions can be broken by presenting the matching clue on the lying line:

- Marcus Hale's billiard-room alibi breaks on the phone location history.
- The claim that nobody crossed the study breaks on the carpet heel.
- Jonah Reed's claim that the east camera never dropped breaks on the camera gap.
- Elena Voss's claim that she left the window clean breaks on the wet soil at the latch.
- Priya Shah's claim that the study spare stayed on its hook breaks on the key cabinet.

The solution still rests on Marcus, the debt, the location history, and the camera gap. The earring, cigarette case, and torn glove remain red herrings.

Portraits live in `Assets/DetectiveFiles/Resources/Portraits`. The editor menu `Detective Files/Generate Suspect Portraits` writes any missing file and leaves an existing portrait in place. Interviews are still not on screen. The evidence board, the timeline, and the final accusation are later phases.

## Verification

| Check | Result |
|---|---|
| Edit Mode tests | Not run on this machine. Unity has no active license. |
| Play Mode tests | Not run on this machine. Unity has no active license. |
| Phase 4 case test | Added. It loads the real Blue Diamond file, runs the validator, loads the four portraits, and checks each contradiction against its clue. |
| Android APK | Previous Phase 2 and Phase 3 build. This interview content is not in that APK. |

## Test in the editor

1. Run the Edit Mode tests, including `BlueDiamondCase_HasPortraitsAndSolvableContradictions`.
2. Confirm `Resources/Portraits` contains elena, marcus, priya, and jonah.
3. Confirm presenting the matching clue on each lying line unlocks that suspect's confession node.
