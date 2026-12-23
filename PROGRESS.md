# Progress

Last updated: 23 Dec 2026, 09:45 IST

## Current status

Phase 1 is implemented and tested. The project compiles on Unity 6000.7.1f1. Edit Mode tests passed 10/10. The Play Mode boot test passed 1/1.

Later phases are not implemented.

## Environment

| Check | Result |
|---|---|
| Unity Editor | 6000.7.1f1 installed |
| License | Unity Personal active |
| Cloud link | Off. The project was created with `--no-cloud`. |
| Android module | Not installed yet. Needed for the Phase 10 APK. |

## Phase tracker

| Phase | Status | Verified |
|---|---|---|
| 1. Architecture, navigation, mobile UI, save | Implemented | Edit Mode 10/10, Play Mode 1/1 |
| 2. Crime scene and evidence | Not started | No |
| 3. Digital investigation | Not started | No |
| 4. Interrogation | Not started | No |
| 5. Evidence board | Not started | No |
| 6. Timeline and deduction | Not started | No |
| 7. The Missing Blue Diamond | Not started | No |
| 8. Visual polish, sound, animation | Not started | No |
| 9. Progression, daily cases, monetization architecture | Not started | No |
| 10. Testing, performance, Android APK | Not started | No |

## Phase 1 contents

- URP project, landscape player settings, offline catalog.
- Case data contracts and validator.
- Title, menu, case files, briefing shell, investigation hub shell, and settings.
- Local versioned save and settings.
- Boot scene: `Assets/DetectiveFiles/Scenes/Boot.unity`.

The case catalog is empty on purpose. The Missing Blue Diamond is not playable yet. Investigation tools on the hub are locked.

## Test instructions

1. Open this folder in Unity 6000.7.1f1.
2. Open `Assets/DetectiveFiles/Scenes/Boot.unity`.
3. Press Play. The Game view should be landscape and show the title screen.
4. Choose **Open the desk**. **Continue** stays disabled until a case has been started. No full case is installed yet, so **Case files** reports that none are available.
5. Open **Settings**, change a slider, save, stop Play, and play again to confirm the preference remains.
6. Run Edit Mode and Play Mode tests from the Test Runner, or:
   - `unity test . --mode EditMode`
   - `unity test . --mode PlayMode`

## Not done

Crime scenes, devices, interrogation, the evidence board, timeline scoring, the first case, progression content, and an Android APK are not in this build.
