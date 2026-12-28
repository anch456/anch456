# Progress

Last updated: 28 Dec 2026, 06:40 IST

## Current status

The Devices tab is now a smartphone and a Hartwell security computer, not a plain record list.

The smartphone has Messages, Calls, Emails, Gallery, Location History, and a Locked Vault. The vault opens with PIN `1847`, which is written on the burned note in the study ash. The security computer has CCTV Logs, Financial & Access Records, and Encrypted Documents. Extract Evidence adds a record to the inventory once and then shows EXTRACTED. Conflicting phone and camera times are marked in amber, including the 21:18 call, the 21:22 location change, the 21:31 terrace photo, and the east-camera gap from 21:20 to 21:36.

Crime scenes still use brass pins and the object inspector. Interviews, the evidence board, the timeline, and the final accusation are still later phases.

## Verification

| Check | Result |
|---|---|
| Edit Mode tests | Not run on this machine. Unity has no active license. |
| Play Mode tests | Not run on this machine. Unity has no active license. |
| Case file JSON | Valid |
| Boot scene | `Boot.unity` still has GameBootstrap, the detective theme, and the panel settings |
| Android APK | Previous Phase 2 and Phase 3 build. This device interface is not in that APK. |

## Test in the editor

1. Open **The Missing Blue Diamond** and enter **Devices**.
2. Switch between **Smartphone** and **Hartwell Security Computer**.
3. Open **Calls**, extract the 21:18 call, and confirm the badge reads EXTRACTED.
4. Open **Locked Vault**, try a wrong PIN, then enter `1847` from the burned note.
5. On the computer, open **CCTV Logs** and compare the amber gap with the phone times.
