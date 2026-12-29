# Progress

Last updated: 30 Dec 2026, 05:27 IST

## Current status

Phase 8 polish adds Android safe-area padding, mid-range mobile import settings, landscape touch heights, and automated tests. Phase 9 offline audio and Phase 8 portraits/evidence stay in place.

The Missing Blue Diamond is a complete 15–25 minute offline case. Marcus Hale remains the culprit (hidden debt). Vault PIN 1847 is on the burned note. Encrypted letter code 7304 is on the study blotter.

## Phase 8 polish

- `SafeAreaHelper` converts `Screen.safeArea` (bottom-left pixels) into UI Toolkit padding. Punch-hole and gesture-bar insets reapply on size or safe-area change. Dossier screens pad the shell; other screens pad the root.
- Decorative overlays (fade, study backdrop, vignette, UV glow, scanlines, scan ring, portraits) keep `pickingMode = Ignore` so taps reach pins and buttons.
- `Detective Files/Optimize Mobile Assets` (also runs from the Android APK build): Locations max 1536, no mipmaps, not readable, Android `ASTC_6x6`; portraits and evidence max 512, same; `ambient_*.wav` CompressedInMemory Vorbis 0.5 mono; `sfx_*.wav` DecompressOnLoad Vorbis 0.6 mono.
- USS: primary buttons/tabs 48px min height, button labels no longer overflow, inspector/roster/worksheet/device lists scroll on 1280×720 / 2340×1080 / 2400×1080 landscape.

## Phase 9 audio

- `NoirAudioGenerator` menu `Detective Files/Generate Noir Audio` writes mono 16-bit WAVs to `Resources/Audio/` (3 looping rain beds, 13 short SFX). Vorbis on import.
- `AudioService` is a DontDestroyOnLoad mixer: two ambient sources for crossfade, one SFX one-shot. Missing clips and Edit Mode runs no-op.
- Settings persist on `GameSettings`: `ambientVolume` default 0.35, `sfxVolume` default 0.7, `isMuted`, `reducedMotion`. Settings schema 2. Older `musicVolume` JSON migrates into ambient. Case save schema stays 1.
- Cues: room beds on study/corridor/terrace (desk/menu use study), taps, inspect flip, Scan/hidden glint, collect/extract stamp, UV, keypad, vault unlock/error, contradiction, board link, timeline verify, verdict sting.

## Phase 8 visuals

- Suspect portraits: anti-aliased noir busts (rim light, gradient backdrop, vignette, grain). Menu `Detective Files/Regenerate Suspect Portraits` overwrites the four 512×512 PNGs. Frames stay `ScaleAndCrop` / top-center on interrogation, roster, board, and deduction.
- Evidence art: `Detective Files/Generate Evidence Art` writes 384×256 noir dossier PNGs to `Resources/Evidence/{id}` for every Blue Diamond evidence item. `EvidenceData.iconResourcePath` is optional; missing paths fall back to `Evidence/{id}`.
- Inspector, inventory rows, and board cards show the illustration in a brass-framed card. Magnifier/UV adds a cyan glow plus scanlines.
- `UiTransitionHelper` + USS: fade/slide on screen and modal open, pin pulse + Scan sweep ring, stamp pop on LOGGED / EXTRACTED / CONTRADICTION EXPOSED / TIMELINE VERIFIED, expression-frame fade. Reduced motion sets duration to 0.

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
| Edit Mode | **83 of 83 passed** (3 new Phase 8 polish tests: safe-area math, settings clamp/mute persist, resource load). Ran 30 Dec 2026, **05:25 IST** via `unity test --mode EditMode`. |
| Play Mode | **13 of 13 passed** (new Settings persist + Study/Corridor/Terrace inspector art/UV). Ran 30 Dec 2026, **05:25 IST** via `unity test --mode PlayMode`. |
| Asset bake | `Detective Files/Bake And Optimize Mobile Assets` regenerated portraits, evidence, audio, then applied Android import rules. |
| Save compatibility | Case schema still version 1. Settings schema 2. Older `musicVolume` JSON copies into `ambientVolume`. Missing `isMuted` loads false. |
| Android APK | **35 MB**, version code **8**. Path `Builds/DetectiveFiles-HiddenTruth.apk`. Built 30 Dec 2026, **05:27 IST**. |

Local commands:

```
unity run /agent/repos/anch456 -- -nographics -executeMethod DetectiveFiles.Editor.MobileAssetOptimizer.BakeThenOptimize
unity test /agent/repos/anch456 --mode EditMode --output /tmp/editmode-phase8.xml -- -nographics
unity test /agent/repos/anch456 --mode PlayMode --output /tmp/playmode-phase8.xml -- -nographics
unity build /agent/repos/anch456 --target Android --execute-method DetectiveFiles.Editor.AndroidPlayerBuild.PerformBuild --allow-dirty-build --android-debug-key
```

## Test on the phone

Use `PLAYTEST_BLUE_DIAMOND.md`. Short version:

1. Airplane mode. Landscape. Open Briefing, then the desk. Confirm chips, Lead, Final Deduction. Punch-hole / gesture bar should not cover tabs or Scan.
2. Walk study / corridor / terrace, vault 1847, blotter 7304, interviews, board, timeline, accuse Marcus / Hidden Debt.
3. Force-close and Resume. Replay Case. Best score stays. Settings volume / mute / reduce motion survive a restart.
