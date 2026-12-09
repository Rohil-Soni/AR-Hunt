# AR-Hunt rework logbook

Append-only. One entry per completed step. Format is defined in `AR-HUNT-REWORK-GUIDE.md` > Fixed Context > Logbook.

### [Phase 0 / Step 0.1] Record the baseline: partial (waiting on Rohil's Play-mode errors and APK size)
- What changed: added `docs/BASELINE.md` (versions, scenes, scripts, Vuforia data, empty sections for Console errors and build size); added `LOGBOOK.md`; copied `AR-HUNT-REWORK-GUIDE.md` into the repo root.
- Decisions locked in: none new.
- Deviations from the plan:
  - Bug list B1–B27 matches the code and scene. Specific confirmations: `TestZone` load in `ARGameManager.Start` (B2); `Fountian` argument and 6 `SwitchLocationZone` calls for 7 buttons (B3); `ChangeBackgroundToLocation("Fountain")` on all 7 buttons (B18); master riddle id `Chhota` (B5); scene thresholds `pointsToUnlockFinal: 50`, `pointsToWin: 60` on `HuntScoreSystem` and `pointsToWin: 10` on `ScoreManager` (code defaults are 5/6/5, the scene overrides them) (B4, B9); `maxSimultaneousImageTargets: 1` (B11); `trained="no"` on Nehru (B12).
  - ~~The image database has 29 targets, not 30.~~ Corrected in Step 1.4: it has 30, as the guide says.
  - `Assets/Scenes/SampleScene.unity` is in Build Settings (disabled) but the file does not exist.
  - `ar_scavenger_hunt_architecture.md` is not in the repo. The "Architecture file review" section of the guide can't be checked against it; Step 2.5 will just write `docs/ARCHITECTURE.md` fresh.
  - Extra leftovers not in the guide: `Assets/Scripts/plan/` (7 old planning `.md` files + `.meta`), and 12 `mono_crash.mem.*.blob` files (~120 MB) in the repo root (already git-ignored, safe to delete locally).
  - `ARStatusDebugger.Update` reads `augmentedCube.transform` without a null check (fixed in 1.1 as planned).
- Open questions / follow-ups: Rohil fills "Console errors on Play", "Missing Script" and "Build size" in `docs/BASELINE.md`. Decide whether to delete `Assets/Scripts/plan/` in Step 0.3.
- Verified by: reading every script, grepping the scene YAML, `VuforiaConfiguration.asset` and both Vuforia XML databases.
- Git: issue #3, PR #1 (squash-merged as `0.1: record baseline, add logbook and rework guide`).

### [Phase 0 / Step 0.2] Remove secrets and personal data (B20): partial (waiting on Rohil's Unity steps and device check)
- What changed: `.gitignore` ignores `Assets/Resources/VuforiaLicense.local.txt(.meta)`; new `Assets/Scripts/Core/VuforiaLicenseLoader.cs` (`ARHunt.Core`, execution order -1000) reads the key from that file and calls `VuforiaApplication.Instance.Initialize()`; new `Assets/Scripts/Editor/SecretsCheck.cs` (menu **AR-Hunt > Check Secrets**); new `docs/SECRETS.md`.
- Decisions locked in: the key file is plain text, key on the first non-empty line, loaded with `Resources.Load<TextAsset>("VuforiaLicense.local")`. Vuforia runs with Delayed Initialization on, and `VuforiaLicenseLoader` is the only thing that calls `Initialize()`.
- Deviations from the plan:
  - API checked against the 11.4.4 `Vuforia.Unity.Engine.dll` metadata: `VuforiaConfiguration.Instance.Vuforia.LicenseKey` (get/set), `DelayedInitialization`, `VuforiaApplication.Instance.Initialize()`, `IsInitialized`, `IsRunning`, `OnVuforiaInitialized(Action<VuforiaInitError>)`, `OnVuforiaStarted(Action)`, `OnVuforiaPaused(Action<bool>)`. All match the guide.
  - **`VuforiaApplication` has no `Pause(bool)` method in 11.4.4.** Step 1.2 must use `VuforiaBehaviour.Instance.enabled`.
  - The asset also holds a second secret, `ufoLicenseKey` (508 chars, different from the app key). Its setter is internal, so the loader cannot set it. `SecretsCheck` flags it as well. If clearing the App License Key in the Inspector does not empty it, Claude Code clears that YAML line with Unity closed.
  - In the Editor, `VuforiaConfiguration.Instance` is the real asset, so the loader puts the original (blank) key back after init or on destroy. Without that, saving the project after Play would write the key back into the asset.
  - Scene code still sets the `ARCamera` GameObject inactive in `HuntScoreSystem.Start`, until Step 1.2. Initialising Vuforia while `ARCamera` is inactive is untested; the device check below covers it.
- Open questions / follow-ups: Rohil decides whether to rewrite git history (old key is in `1369c9e` and earlier; rotating the key is the real fix). Team names in `ProgressManager.cs` code defaults (`Team1`, `TeamAlpha`, `TechSquad`, `CyberGroup`) are placeholders, not participants; the real names live only in the scene and Rohil deletes them. They may also be in `_Recovery/*.unity` and `UI.unity`, which Step 0.3 deletes.
- Verified by: both scripts compile against the Unity 6000.3.23f1 and Vuforia 11.4.4 DLLs, with and without `UNITY_EDITOR`. Still to check in Unity: Check Secrets PASS, camera starts in Play and on device.
- Git: issue #4, branch `step/0.2-secrets`, PR #7 (squash-merged code; issue stays open for Rohil's Unity steps).

### [Phase 0 / Step 0.3] Delete leftovers and rename the scene: partial (waiting on Rohil's Play-mode check)
- What changed: deleted `Assets/_Recovery/` (2 scenes), `Assets/Scenes/UI.unity`, `Assets/TutorialInfo/` (Readme scripts, icon, layout) and `Assets/Readme.asset`, all with their `.meta` files. Renamed `Assets/Scenes/Location - 1.unity` to `Assets/Scenes/Main.unity` together with its `.meta` (GUID `917f8f67a224796f18e826dad6f167f8` kept). `ProjectSettings/EditorBuildSettings.asset` now lists only `Assets/Scenes/Main.unity`, enabled; the stale `SampleScene` entry is gone.
- Decisions locked in: `Assets/Scenes/Main.unity` is the only scene and the only Build Settings entry.
- Deviations from the plan: none. Checked first that no scene, asset, prefab or script referenced the GUIDs of `Readme.asset` or `UI.unity`. `Assets/Scripts/plan/` (old planning notes) was left alone; it was not in this step.
- Open questions / follow-ups: delete `Assets/Scripts/plan/`? (Rohil's call.) Rohil's Unity steps for 0.2 were not done yet when 0.3 started (no `.meta` files for the new scripts, key still in the asset).
- Verified by: `git status` shows the deletions and the rename; the scene `.meta` keeps its GUID; the Build Settings diff has one enabled entry. Still to check: Rohil reopens Unity, opens `Main.unity`, presses Play, and the Console matches the baseline.
- Git: issue #5, branch `step/0.3-leftovers`, PR #8 (squash-merged; issue stays open for Rohil's Play check).

### [Phase 1 / Step 1.1] Fix script names and isolate debug tools (B7, B17): partial (waiting on Rohil's Play-mode check)
- What changed: `git mv` with `.meta` (GUIDs kept): `ScoreAndRiddleManager.cs` → `ScoreManager.cs`, `HuntScore System.cs` → `HuntScoreSystem.cs`, `ARStatusDebuggerARStatusDebugger.cs` → `Dev/ARStatusDebugger.cs`, `TransformDebugger.cs` → `Dev/TransformDebugger.cs`. New folder `Assets/Scripts/Dev` (+ `.meta`). The Dev scripts' methods compile only under `UNITY_EDITOR || DEVELOPMENT_BUILD`. `ARStatusDebugger.Update` no longer reads `augmentedCube.transform` when it is null.
- Decisions locked in: Dev scripts keep their serialized fields in every build and guard only their methods.
- Deviations from the plan: the guide says to wrap the scripts' bodies; the fields were left outside the `#if` on purpose. If the fields disappeared in release builds, the scene's saved values for them would not match the class. With the fields kept, the component loads and does nothing. No scene event calls `UpdatePosition`, so the stripped methods can't break a button. (`ActiveObjectScanner.ResetScannerState` is referenced by the scene, but it is not a Dev script.)
- Open questions / follow-ups: Step 3.4 removes the debug objects from the scene.
- Verified by: every runtime script in `Assets/Scripts` compiles against the Unity 6000.3.23f1, uGUI and Vuforia 11.4.4 DLLs, with and without `UNITY_EDITOR`; `git status` shows all four as renames with unchanged GUIDs. Still to check: Rohil presses Play, no Missing Script on `MainMenuCanvas` / `ARSystems`.
- Git: issue #9, branch `step/1.1-script-names`, PR #10 (squash-merged; issue stays open for Rohil's Play check).

### [Phase 1 / Step 1.2] One camera owner, event-based scanning, clean button events (B1, B11, B23, B24, B25): partial (waiting on Rohil's scene wiring and phone test)
- What changed: new `Assets/Scripts/AR/` (+ `.meta`) with `ARSessionController`, `TargetRegistry`, `ScanController`; new `Assets/Scripts/Editor/TargetRegistryEditor.cs` (the "Collect targets in scene" button). Deleted `ActiveObjectScanner.cs` (+ `.meta`). `HuntScoreSystem`: `arCamera` field and both `SetActive` calls removed. `LocationRiddleManager`: `arCamera` field and both camera toggles removed; new `arSession` field; master riddle success calls `ARSessionController.ExitToMap()`.
- Decisions locked in:
  - The camera pauses through `VuforiaBehaviour.enabled` only (11.4.4 has no `VuforiaApplication.Pause`). The `ARCamera` GameObject stays active. `ARSessionController` starts paused and is the only script that touches the camera.
  - `SetRunning(true)` reports running when `VuforiaApplication.IsRunning` is true, otherwise on `OnVuforiaStarted`. Pausing clears `TargetRegistry`.
  - `TargetRegistry` counts `EXTENDED_TRACKED` only within 2 s of the target leaving `TRACKED`. Best target order: `TRACKED` first, then the most recently seen, then the one closest to screen centre.
- Deviations from the plan:
  - `ScanController.Scan()` stays `void`, because Unity button events can only call void methods. `PerformScan()` returns the `ScanResult`, and the `Scanned` event carries it.
  - `scanStatusText` is a legacy `UnityEngine.UI.Text`, to match the current UI; Phase 3 switches it to TMP.
  - `ExitToMap` now shows the map, so `LocationRiddleManager.CheckPlayerAnswer` no longer calls `mapPanel.SetActive(true)` itself.
  - `EnterZoneView` shows the scan button for every zone, which also fixes `Btn_Cafe` missing that event (B3). Step 1.3's "add `Btn_ScanObject.SetActive` to `Btn_Cafe`" is no longer needed.
  - Scene check found `Btn_Final` with two `Btn_ScanObject.SetActive` events; both go away with this rewiring.
- Open questions / follow-ups: `ProgressManager.TriggerMasterRiddle` still uses `FindObjectOfType<LocationRiddleManager>` (Phase 2 removes it). Untested on a phone: does Vuforia finish initialising while `VuforiaBehaviour` is disabled from the first frame, and does `OnVuforiaStarted` fire on each re-enable?
- Verified by: all scripts in `Assets/Scripts` compile against the Unity 6000.3.23f1, uGUI and Vuforia 11.4.4 DLLs, with and without `UNITY_EDITOR`, with no errors. No `arCamera` or `FindObjectsOfType` left in the AR code. Still to check: Rohil's wiring and the phone test.
- Git: issue #11, branch `step/1.2-camera-and-scan`, PR #12 (squash-merged; issue stays open for wiring and phone test).

### [Phase 1 / Step 1.3] Correct zone wiring for now (B2, B3 part 1): partial (waiting on Rohil's `Fountian` fix and zone test)
- What changed: `ARGameManager`: no zone is loaded at start (the `TestZone` call is removed); `SwitchLocationZone` matches names case-insensitively and trims them, and logs every valid zone name when nothing matches; new `HasActiveZone`. `ScanController`: with no active zone it logs a warning and shows "Pick a zone on the map first." New `Assets/Scripts/Editor/ZoneWiringCheck.cs` (menu **AR-Hunt > Validate Zones**).
- Decisions locked in: until Phase 2, only a map button sets the active zone.
- Deviations from the plan:
  - The guide's Rohil step "add `Btn_ScanObject.SetActive` to `Btn_Cafe`" is dropped: since 1.2, `EnterZoneView` shows the scan button for every zone.
  - A no-zone scan returns `ScanResult.NothingTracked`. The guide defines only three results, and it opens no popup.
  - Validate Zones also flags buttons that call `EnterZoneView` without `SwitchLocationZone`. That is how it reports `Btn_Final` ("no zone").
- Open questions / follow-ups: expected warnings after Rohil's fix are `Chota_mandir` with no button and `Btn_Final` with no zone; Phase 2 fixes both (map built from `ZoneDatabase`). Until the 1.2 wiring is done, `Btn_Final` won't be flagged, because it doesn't call `EnterZoneView` yet.
- Verified by: all scripts compile against the Unity 6000.3.23f1, uGUI and Vuforia 11.4.4 DLLs, with and without `UNITY_EDITOR`, with no errors. Expected Validate Zones result on the current scene: `Btn_Fountain` "Fountian" matches no zone; `Fountain` and `Chota_mandir` have no button. Still to check: Rohil runs it in Unity and tests each zone.
- Git: issue #13, branch `step/1.3-zone-wiring`, PR #14 (squash-merged; issue stays open for the `Fountian` fix and zone test).

### [Phase 1 / Step 1.4] Align target names with riddles (B6): partial (waiting on Rohil's database re-import and scene clean-up)
- What changed: new `Assets/Scripts/Editor/TargetDatabaseCheck.cs` (menu **AR-Hunt > Validate Targets**). It reads `<ImageTarget name>` / `<ModelTarget name>` from `Assets/StreamingAssets/Vuforia/*.xml` and `<ModelTarget name>` from `Assets/Editor/Vuforia/**/authoringinfo.xml`, then reports: riddle with no database target, database target with no riddle, scene target not in its database, the same target on several scene objects, database target with no scene object, empty or duplicate riddle ids, and riddle ids that break the `<ZoneId>_<number>` rule. Fixed the image target count in `docs/BASELINE.md` (30, not 29).
- Decisions locked in:
  - Rohil, 2026-12-09: riddles `Delhi_5`, `Fountain_4`, `Fountain_5`, `Nehru_5` are removed for now; target `Chota_mandir_5` is removed from the database.
  - The Model Target keeps riddle id `Nehru` (not `Nehru_1`), because the name is baked into `CampusDatabase`. A riddle id equal to the zone id counts as valid in the naming rule.
- Deviations from the plan:
  - The guide doesn't mention it, but two scene objects, `ImageTarget (9)` and `ImageTarget (10)`, both use `Acdemic_2`. Rohil keeps one.
  - The validator reads the scene targets' serialized `mTrackableName` / `mDataSetPath`, not `TargetName`, so it works outside Play mode.
  - The riddle removals and the `Chota_mandir_3` re-pick are done by Rohil in the Inspector (Rule 3), not by code.
- Open questions / follow-ups: after the 4 riddles are removed, zones have Nehru 4, Delhi 4, Fountain 3 riddles. The old `ActiveRiddleCount` logic counts those correctly; Step 2.2 replaces it anyway.
- Verified by: compiles against the Unity 6000.3.23f1 and Vuforia 11.4.4 DLLs with `UNITY_EDITOR`. A Python run of the same rules on today's files predicts 8 problems: riddles `Chota_mandir_3`, `Delhi_5`, `Fountain_4`, `Fountain_5`, `Nehru_5` with no target; targets `Chota_madir_3`, `Chota_mandir_5` with no riddle; `Acdemic_2` on 2 scene objects. Still to check: zero problems after Rohil's changes.
- Git: issue #15, branch `step/1.4-target-names`, PR #16 (squash-merged; issue stays open for the database and scene changes).

### [Phase 1 / Step 1.5] Make the Nehru Model Target lock on (B12): partial (waiting on Rohil's Model Target Generator work and on-site test)
- What changed: `TargetRegistry` gets the `OnModelTargetGuideNeeded` event (`Action<bool>`), `IsModelTargetGuideNeeded` and the Inspector field `modelTargetGuideDelay` (default 5 s). It raises `true` when the camera runs, the active zone has a riddle for a Model Target and nothing has been tracked for 5 s, and `false` again once something is tracked or the camera pauses. New `SetSessionRunning(bool)`, called by `ARSessionController` whenever it reports running or paused.
- Decisions locked in: the guide hint is driven by `TargetRegistry` only. Phase 3's Scan HUD listens to `OnModelTargetGuideNeeded`. Phase 2 replaces the `ARGameManager` zone lookup inside `ActiveZoneUsesModelTarget` with `GameState`.
- Deviations from the plan: none in the code. The read-only scene check found more than the guide expected:
  - `ModelTarget` uses `Vuforia/CampusDatabase.xml` (correct), but **Guide View mode is `NoGuideView`** (`mGuideViewDisplayMode: 0`), so the player never sees the outline an untrained Model Target needs. This is the most likely cause of B12.
  - **Tracking mode is `CAR`** (`mTrackingMode: 1`, `trackingMode="car"` in `CampusDatabase.xml`). That mode is for vehicles; a statue should be regenerated with Default.
  - One guide view `StandardView`, `trained="no"`, at 1.5 m, rotated 180° about X (`AD: 1 0 0 180`), which looks upside down.
- Open questions / follow-ups: is the real statue about 0.99 m tall (bbox 0.37 × 0.99 × 0.32 m)? If it's bigger, the model must be rescaled in the Model Target Generator. Can the licence train an Advanced (360°) target?
- Verified by: all scripts compile against the Unity 6000.3.23f1, uGUI and Vuforia 11.4.4 DLLs, with and without `UNITY_EDITOR`. Enum values checked in the DLL: `GuideViewDisplayMode` {NoGuideView, GuideView2D, GuideView3D}; `ModelTargetTrackingMode` {DEFAULT, CAR, SCAN}. Still to check: on site, a lock within ~5 s from each guide view.
- Git: issue #17, branch `step/1.5-model-target`, PR #18 (squash-merged; issue stays open for the regenerated database and the on-site test).
