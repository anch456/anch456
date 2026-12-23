# Detective Files: Hidden Truth — Project Plan

Working title: **Detective Files: Hidden Truth**  
First case: **The Missing Blue Diamond**  
Target session: 15–25 minutes of investigation

This plan is the implementation contract. Later phases add content and systems on top of the architecture below. New cases must be addable as data, without changing core gameplay code.

## Inspection findings

| Item | Finding |
|---|---|
| Repository | `anch456` contains only `README.md`. No Unity project, scenes, or scripts exist yet. |
| Unity Editor | Not installed on this machine. |
| Unity CLI | 1.4.0 was installed during inspection. No Editor is registered. |
| License / account | Signed out. No active Unity license. |
| Unity MCP | Not configured. Editor automation will use the Unity CLI and the Pipeline package once an Editor can open. |
| Existing functionality | None to preserve beyond the repository README. |

Unity 6.7 LTS is the current long-term support line. The project will target **Unity 6000.7.1f1** (6.7 LTS patch released 17 Dec 2026), which is the newest Unity 6 LTS build available at planning time.

## Product shape

A premium mobile detective game. The player investigates places, objects, devices, and people, then proves a deduction. The experience is spatial and interactive. Text is evidence and dialogue, not the whole game.

Primary orientation: **landscape**, because crime scenes, the evidence board, device screens, and the timeline need horizontal space. Layouts still respect notches, aspect ratios from 16:9 through tall phones in landscape, and touch targets of at least 48 dp.

Visual identity, original and replaceable:

- Style: cinematic 2.5D investigation. Layered semi-realistic rooms, cool practical light, and a dossier interface.
- Palette: charcoal `#14171C`, deep navy `#1B2838`, slate `#2C3A4A`, paper `#E6E1D6`, muted brass `#C4A574`, contradiction `#A3544C`.
- Mood: night interiors, a single warm desk lamp, rain on glass, quiet rooms after the theft.
- Final art is not available yet. Every visual uses original placeholder illustration, generated shapes, or clearly marked stand-in photographs that can be swapped without code changes.

## Technology

- Unity 6.7 LTS, C#, Universal Render Pipeline.
- Android first. Project settings keep iOS as a later build target, without iOS-only code paths in Phase 1.
- Input System for touch, mouse, and editor testing.
- UI Toolkit for runtime investigation interfaces: scalable panels, safe area, and one theme file.
- Local JSON saves. The first playable case runs fully offline.
- No ads SDK, store SDK, or API keys in the first playable version.
- URP quality tiers aimed at mid-range Android: modest shadows, limited additional lights, no expensive full-screen effects by default.

## Architecture

One boot scene owns services. Gameplay screens are UI documents and additive content roots, not a pile of independent scenes.

```
Assets/DetectiveFiles/
  Scripts/
    Core/            bootstrap, service registry, app state, logging
    Data/            case models, JSON contracts, validation results
    Cases/           case catalog and loader
    Save/            versioned save, resume, settings
    Navigation/      screen stack and transitions
    UI/              shell screens, safe area, theme binding
    Investigation/   locations, inspect, inventory          (Phase 2)
    Devices/         phone and computer interfaces          (Phase 3)
    Dialogue/        interrogation                          (Phase 4)
    Board/           evidence board                         (Phase 5)
    Timeline/        reconstruction and deduction           (Phase 6)
    Progression/     ranks, XP, hints, achievements         (Phase 9)
    Monetization/    interfaces only, no store SDKs         (Phase 9)
  Editor/            project setup, case validation menu
  UI/                UXML, USS, panel settings
  Cases/             case JSON and placeholder media
  Art/Placeholder/   swappable stand-ins
  Audio/Placeholder/ ambient beds and UI clicks
  Tests/EditMode/
  Tests/PlayMode/
```

Assembly definitions keep runtime, editor, and tests separate so a case file cannot reach into scene code.

### Data models

These contracts are defined before content is authored:

- `CaseData` — id, title, mode, difficulty, locations, suspects, rules, solution.
- `SceneData` — location id, hotspots, hidden-clue conditions, ambient cue.
- `EvidenceData` — id, kind, location, inspect text, reliability, red-herring flag.
- `SuspectData` — identity, portrait keys, history, alibi, motive, relationships.
- `DialogueNode` — lines, expression, required clues, branches, statement ids.
- `ContradictionData` — statement, conflicting evidence or statement, unlock rule.
- `TimelineEvent` — id, claimed time, verified time, required evidence.
- `DeductionRule` — required suspect, motive, evidence set, sequence, contradictions.
- `CaseSolution` — the only logically supported answer, plus scoring weights.
- `PlayerProgress` — case id, screen, inventory, dialogue flags, board, timeline, score.

Case files live under `Assets/DetectiveFiles/Cases/<case-id>/`. Adding a case means adding data and placeholder media, then passing validation.

### Case validation

A case is rejected, and cannot be started, unless:

- Every solution clue exists and is reachable from the opening state.
- The named suspect, motive, and evidence set are mutually consistent.
- Each required contradiction cites a statement and a conflicting fact that the case actually contains.
- Timeline order is unique and every required event is discoverable.
- Red herrings are marked and are not required by the solution.
- No dialogue node depends on a clue the case does not define.

Validation runs in the Editor and in Edit Mode tests. It reports errors. It does not invent missing facts.

### Runtime services

Phase 1 establishes these services. Later phases register feature services without rewriting boot.

- `GameBootstrap` — creates the service graph once.
- `AppNavigator` — pushes and pops screens, blocks input during transitions.
- `SaveService` — atomic JSON write, schema version, corrupt-save recovery.
- `SettingsService` — music, effects, difficulty, text scale, reduced motion.
- `CaseCatalog` — lists installed cases and their unlock state.
- `ProgressionService` — rank and XP shell, filled in Phase 9.
- `HintService` — hint budget shell, filled when hints exist.
- `MonetizationGateway` — no-op implementation. Rewarded hints, premium packs, ad removal, and subscriptions plug in later.

### Navigation

Phase 1 screens:

1. Boot / title
2. Main menu: Continue, New Case, Case Files, Settings
3. Case briefing shell
4. Investigation hub shell, with locked entries for locations, devices, suspects, board, and timeline
5. Settings
6. Pause / save confirmation

Continue is enabled only when a valid save exists. Resume restores case id, screen, and progress payload. A missing or corrupt save returns to the menu with a clear message and does not crash.

### Save format

- File: `persistentDataPath/saves/slot0.json`
- Schema version field, written atomically through a temporary file
- Settings stored separately from case progress
- Auto-save on pause, on screen change, and on application background
- Resume is local only

## Gameplay loop

Each case follows the same loop. Phase 1 only builds the shell that later phases fill.

1. Receive the case and briefing.
2. Visit interactive locations.
3. Inspect and collect physical evidence.
4. Investigate digital devices.
5. Interrogate suspects.
6. Identify contradictions.
7. Connect evidence on the investigation board.
8. Reconstruct the timeline.
9. Name the responsible person, motive, and supporting evidence.
10. Submit the deduction and receive a score.

Maximum score requires the correct suspect, motive, supporting evidence, event order, and identified contradictions. A guess that skips those checks cannot earn a full score.

## First case bible — The Missing Blue Diamond

Status: design only. Not implemented in Phase 1.

The Hartwell Foundation keeps the Blue Diamond in a study safe before a charity viewing. Overnight the stone disappears. The player is asked to reconstruct the evening. This is a fictional theft. There is no murder.

### Locations

1. **Hartwell study** — safe, desk, window latch, carpet impression, fireplace ash.
2. **Service corridor and staff office** — key cabinet, delivery log, damp umbrella, torn glove.
3. **Conservatory terrace** — CCTV blind spot, cigarette case, footprint in wet soil, fallen earring.

### Suspects

1. **Elena Voss** — foundation curator. Calm, precise. Claims she locked the study at 21:10 and left for the station.
2. **Marcus Hale** — donor and family friend. Charming, impatient. Claims he was in the billiard room until 22:00.
3. **Priya Shah** — night archivist. Guarded. Claims she never left the archive after 20:40.
4. **Jonah Reed** — contract security lead. Defensive. Claims the east camera never dropped.

### Clue budget

At least 15 discoverable clues, including digital records and at least two believable red herrings. Hidden clues require observation: a reflection, a timestamp mismatch, an object that does not belong, a statement that ignores a physical fact.

Working solution, to be validated when the case is authored:

- Responsible person: **Marcus Hale**.
- Motive: he needed the stone as collateral after a private debt, and he used the viewing as cover to remove it before the appraisal.
- Method, in brief: he learned the safe code from a note Elena believed she had destroyed, used the camera dropout Jonah failed to report, and left through the terrace during the rain. Elena’s destroyed note and Jonah’s silence are real failures, and they are not the theft.
- Red herrings: Priya’s missing archive hour is a personal call she is ashamed of; the torn glove belongs to a gardener who left before the window of the theft.

This solution stays provisional until the authored case file passes validation. The case is not done until every required clue is reachable and the deduction rules accept only this answer at full score.

### Required case systems

- Digital phone and computer: messages, calls, email, photos, CCTV index, payments, location history, locked documents, contradictory timestamps.
- Interrogation: portraits, expressions, branching questions unlocked by clues, evidence confrontation against a specific statement.
- At least three meaningful contradictions.
- A reconstructable timeline built from verified events.
- Results screen with rank, score breakdown, and spoiler-safe share text for later daily cases.

## Phases

### Phase 1 — Architecture, navigation, mobile UI, save system

In scope:

- Unity 6.7 LTS URP project, Android-oriented player settings, landscape.
- Folder structure, assembly definitions, boot flow.
- Data model contracts and case-catalog loader that can read an empty or stub catalog.
- Case validation skeleton with tests for required fields and unreachable solutions.
- Title, menu, settings, briefing shell, investigation hub shell.
- UI Toolkit theme, safe area, landscape scaling, screen transitions.
- Versioned local save, continue, and resume.
- Placeholder ambient bed and UI feedback hooks.
- Edit Mode tests for save round-trip, corrupt save, navigation guards, and validation.

Out of scope for Phase 1: crime-scene interaction, devices, interrogation, board, timeline scoring, the finished case, ads, ranks content, APK.

### Phase 2 — Crime scene and evidence

Tap discovery, pinch zoom and pan, object inspection, drag and rotate, inventory, three locations, hidden clues, red herrings, optional forensic minigame hook.

### Phase 3 — Digital investigation

Original phone and computer shells. Player can extract a record and save it as evidence. Timestamps can contradict physical clues.

### Phase 4 — Interrogation

Portraits, expressions, branching dialogue, alibis, motives, evidence presentation against one statement, questions unlocked by clues.

### Phase 5 — Evidence board

Drag, organize, and connect suspects, evidence, documents, motives, and timeline events. Connections are checked against case rules.

### Phase 6 — Timeline and deduction

Chronological reconstruction, final accusation, scoring that refuses a maximum for unsupported guesses.

### Phase 7 — First playable case

Author **The Missing Blue Diamond** to the clue, suspect, contradiction, and timeline requirements. Complete results screen. Target 15–25 minutes.

### Phase 8 — Visual polish, sound, animation

Replace the roughest placeholders, add transitions, ambient audio, and dialogue presence. Keep assets replaceable.

### Phase 9 — Progression, daily cases, monetization architecture

Ranks, XP, ratings, achievements, hints, unlocks, difficulty, daily challenge share text without spoilers. Monetization remains an interface with a no-op offline implementation unless a later request asks for a real SDK.

### Phase 10 — Testing, performance, Android build

Device-oriented checks, frame-time and memory budget for mid-range Android, then an APK. iOS remains a later target.

## Dependencies and assets

Required once the Editor is licensed:

- Unity 6000.7.1f1
- Android Build Support, SDK, NDK, and OpenJDK, when Phase 10 builds an APK
- URP, Input System, UI Toolkit, and Test Framework, from the project template and package manager
- Cinemachine only if a later camera rig needs it

Placeholder assets to create in-repo, all original and replaceable:

- UI icons for menu, evidence, devices, suspects, board, timeline
- Location backplates for study, corridor, and terrace
- Four suspect portraits with neutral, guarded, and shaken expressions
- Evidence card frames and document textures
- Ambient loops: rain, room tone, paper, UI click
- App icon

No third-party art, characters, layouts, or proprietary game assets.

## Performance budget

- Mid-range Android, landscape, 30 fps minimum, 60 fps target on the menu and investigation UI.
- UI rebuilt from data, not from per-frame allocations in hot paths.
- Location art imported with mobile compression and capped resolution.
- One loaded location at a time. Unused location content is released when the player leaves.
- Audio clips streamed or compressed for ambient beds.

## Testing rule

A phase is complete only after the project compiles, relevant tests pass, and `PROGRESS.md` records what was actually verified. Features that were not run stay marked unverified.

## Decisions for this project

These follow the request for an offline first case and override optional Unity defaults:

- The project stays unlinked from Unity Cloud. The first case must run offline and must not need API keys.
- Game telemetry stays off for the same reason.
- Monetization is architecture only.
- UI Toolkit is the runtime UI framework, because the investigation screens are panel-heavy, themeable, and need safe-area scaling.
- Landscape is the play orientation.
