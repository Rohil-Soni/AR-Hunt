# AR-Hunt architecture

How the code is built **now** (2026-12-10). This replaces `ar_scavenger_hunt_architecture.md`, which is not in the repo. Where `AR-HUNT-REWORK-GUIDE.md` and this file disagree about the current code, this file wins.

## One scene

`Assets/Scenes/Main.unity` is the only scene and the only Build Settings entry.

| Root object | What it holds |
|---|---|
| `ARCamera` | `VuforiaBehaviour` (always active; the camera pauses by disabling the component), tag `MainCamera` |
| `ARSystems` | `VuforiaLicenseLoader`, `GameState`, `TargetRegistry`, `ARSessionController`, `ScanController`, `ScanDebugOverlay` |
| `All_Image_Targets` | 28 `ImageTargetBehaviour`s (`Augmented_CyberQuest`) |
| `ModelTarget` | Nehru (`CampusDatabase`) |
| `UIRoot` | `UIController`, `ScreenshotService`; `Canvas_Screens` (10), `Canvas_HUD` (20), `Canvas_Dialogs` (30), each with a `SafeArea` |
| `EventSystem` | Input System UI module |

**Scene objects are never edited by hand.** These Editor commands build them and can be rerun:

| Menu | What it builds |
|---|---|
| AR-Hunt > Setup > Build UI (`UiBuilder`) | everything under `UIRoot` |
| AR-Hunt > Setup > Build AR Celebration (`CelebrationBuilder`) | `Assets/Prefabs/ARCelebration.prefab`, its materials, wiring into `GameState` |
| AR-Hunt > Setup > Apply Project Settings (`ProjectSetup`) | player settings, textures, mobile URP, license key set-up |

## Code layout

All code is under `Assets/Scripts`, in the `ARHunt.*` namespaces and the `ARHunt` assembly (the Editor code is in `ARHunt.Editor`, the tests in `ARHunt.Tests.EditMode`).

| Folder | Classes |
|---|---|
| `Data` | `ZoneDatabase` (ScriptableObject), `Zone`, `TargetRiddle`, `TargetAlias` |
| `Core` | `GameState`, `HuntSession` (pure rules), `HuntProgress` (save data), `ProgressStore`, `AnswerMatcher`, `TeamList`, `VuforiaLicenseLoader`, result enums |
| `AR` | `ARSessionController`, `TargetRegistry`, `ScanController`, `ARCelebration` |
| `UI` | `UIController`, `ZoneRow`, `RiddleChecklist`, `RiddleBox`, `ScreenshotService`, `LongPress`, `SafeArea`, `KeyboardLift`, `AndroidSettings` |
| `Dev` | `ScanDebugOverlay` (development builds only) |
| `Editor` | the builders above; `BatchChecks`, `SecretsCheck`, `ZoneWiringCheck`, `TargetDatabaseCheck`, `UiPreview`, `BuildApk`, `TargetRegistryEditor` |

## States

```mermaid
stateDiagram-v2
    [*] --> Login
    Login --> Map: team name accepted
    Map --> Scanning: tap the GO zone
    Scanning --> Map: Back
    Scanning --> Riddle: Scan matched an unsolved target
    Riddle --> Scanning: CONTINUE after a correct answer
    Riddle --> MasterRiddle: CONTINUE after the zone's last target
    Scanning --> MasterRiddle: entering a zone whose targets are all solved
    MasterRiddle --> Map: correct master answer (next zone unlocks)
    MasterRiddle --> Victory: correct master answer in the last zone
    Victory --> Login: admin reset
    Map --> Login: admin reset
```

`GameState` is the only thing that changes state; everything else listens to `StateChanged` / `ProgressChanged` / `ClueRevealed`. Back is blocked in `Riddle` and `MasterRiddle` (message instead).

## Camera rule

`ARSessionController` is the **only** code that changes camera state. The camera runs in `Scanning`, `Riddle` and `MasterRiddle`, and is paused on `Login`, `Map` and `Victory` by disabling `VuforiaBehaviour` (Vuforia 11.4.4 has no Pause API). Pausing clears `TargetRegistry`.

## Data and the two identifier touchpoints

Hunt content lives in `Assets/Data/ZoneDatabase.asset`. Identifiers exist in only two places: the **Vuforia target name** and the **`ZoneDatabase`**.

- `Zone`: `id`, `displayName`, `riddles`, master riddle text and answers, `requiredSolves` (-1 = all), `masterPoints`, `isFinal`.
- `TargetRiddle`: `targetId` (Vuforia name), `title`, `text`, `acceptedAnswers`, `locationHint` (clue text), celebration offset and scale, `points`.
- `aliases`: database name → riddle id, for a database typo (`Chota_madir_3` → `Chota_mandir_3`).
- `retiredTargets`: database names deliberately unused (`Chota_mandir_5`, `Cafe_5`, `CDC_5`).
- Answers are matched by `AnswerMatcher`: trimmed, any case, spaces / hyphens / underscores / dots ignored, unit suffix tolerated (`17` = `17m`).

## Scan flow

1. `TargetRegistry` listens to `OnTargetStatusChanged` for every target in the scene (no scene search per tap). `EXTENDED_TRACKED` only counts within 2 s of real tracking.
2. Tapping SCAN: `ScanController` picks the best tracked target, **preferring an unsolved target of the current zone**, then reports `Matched`, `NoRiddleForTarget` (other zone / no riddle / already solved) or `NothingTracked`. Only `Matched` opens the riddle (`GameState.OpenRiddle`).
3. Correct answer: the success view, then CONTINUE. The `ARCelebration` spawns on the target and is visible **only while that target is tracked**. The player rescans the sign to reveal the next clue (plaque in AR + "Next clue" in the HUD).

## Scoring, order and clues

- One score. Each target scores once (`points`, default 10); each master riddle adds `masterPoints` (default 20).
- Zone order: the non-final zones shuffled per team at login, then the Final zone if it has content. Only the current zone can be entered.
- The master riddle opens after the zone's distinct solved targets reach `RequiredSolveCount`. Zones with no master answer accept any answer and log an error.
- **Clue chain:** after solving target *i*, the clue is the `locationHint` of the next **unsolved** target in the zone's `riddles` order, wrapping round. Every first scan therefore leads through the whole zone; the order of `riddles` is the walking route.

## Save format

`PlayerPrefs["arhunt.progress.v1"]` holds a JSON `HuntProgress`: version, team, score, elapsed seconds, zone order, current zone index, solved target ids, solved zone ids, last solved target. It is saved on every state change, on pause and quit, and every 10 s. On start, a saved team resumes on the Map, and the zone order is reconciled with the current database. The admin reset (long-press THE MAP or VICTORY! for 3 s, then confirm) clears it.

## Login

Team names come from `Assets/StreamingAssets/teams.txt` (git-ignored, one per line; `teams.example.txt` shows the format). If the file is missing or empty, any non-empty name is accepted.

## Secrets

The Vuforia key is only in `Assets/Resources/VuforiaLicense.local.txt` (git-ignored). `VuforiaConfiguration.asset` has no key and Delayed Initialization is on, and `VuforiaLicenseLoader` applies the key at start. See `docs/SECRETS.md`.

## Checks and tests

- **AR-Hunt > Run All Checks** (`BatchChecks`, also in batch mode): Check Secrets, Validate Zones, Validate Targets (database ↔ riddles ↔ scene objects, aliases, retired targets, look-alike pictures).
- Edit Mode tests (`Assets/Tests/EditMode`): answer matching, scoring once, master unlock, zone order and shuffle, Final, save / reload, reconcile, aliases, team list, clue chain (33 tests).
