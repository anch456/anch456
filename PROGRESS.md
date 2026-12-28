# Progress

Last updated: 28 Dec 2026, 17:54 IST

## Current status

The Suspects tab on the investigation desk is open. It leads to a roster of the four Blue Diamond suspects, then to a landscape interview.

Each dossier card shows the portrait, name, role, a short alibi, an interview status, and how many contradictions have been exposed. The interview keeps the portrait and expression on the left, with a Profile & Alibi drawer. The right side shows the current statement, branching questions, and Present Evidence. A clue-gated question stays disabled until that clue is collected. The wrong clue gets an in-character dismissal and raises the wrong-confrontation count. The matching clue shows CONTRADICTION EXPOSED and moves to the confession line. Interview progress is saved.

The evidence board, the timeline, and the final accusation are still later phases.

## Verification

| Check | Result |
|---|---|
| Edit Mode tests | 32 of 32 passed. |
| Play Mode tests | 9 of 9 passed. |
| Interrogation Play Mode test | Passed. It opens the Suspects tab, loads Marcus's portrait, checks a wrong clue and the matching location history, and confirms the saved contradiction. |
| Android APK | Built: `Builds/DetectiveFiles-HiddenTruth.apk`, ARM64 debug. Not yet tried on a phone. |

This APK is signed with a different debug key from the previous one. Uninstall the old app before installing it, which also removes its saved progress.

## Test in the editor

1. Open the investigation desk and choose Suspects.
2. Open Marcus Hale and move to the billiard-room alibi.
3. Present a collected clue that does not match, then present the phone location history.
4. Confirm the contradiction banner, the confession line, and the saved progress.
