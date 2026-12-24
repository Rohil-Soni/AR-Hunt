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

### [Step A] One GameState for navigation, camera and riddles, with automatic scene setup: partial (waiting on Rohil's phone test)
- Why: Rohil reported on 2026-12-09 that "the app is just not working". Diagnosis: none of the Phase 1 code was wired into `Main.unity`. The new components were on no object, the buttons still called the deleted `ActiveObjectScanner` and switched `ARCamera` on, and every image target's `OnTargetFound` / `OnTargetLost` turned `Btn_ScanObject` on. The Acdemic riddles were never changed.
- What changed:
  - Data (`Assets/Scripts/Data`): `TargetRiddle`, `Zone`, `ZoneDatabase` (guide data contract) plus `TargetAlias`. New asset `Assets/Data/ZoneDatabase.asset`: 7 zones, 30 riddles, no Final yet; alias `Chota_madir_3` → `Chota_mandir_3`; `Cafe_5` title typo fixed; Nehru reward offset y = 1.1.
  - Core (`Assets/Scripts/Core`): `AnswerMatcher`, `HuntProgress`, `HuntSession` (pure rules), `GameState` (MonoBehaviour), `GameStateId`, `TargetAnswerResult`, `MasterAnswerResult`, `LoginResult`, `ProgressStore` (PlayerPrefs `arhunt.progress.v1`), `TeamList` (`StreamingAssets/teams.txt`, git-ignored; `teams.example.txt` committed).
  - AR: `ARSessionController` follows `GameState.StateChanged` (camera runs only in Scanning / Riddle / MasterRiddle); `ScanController` and `TargetRegistry` read the zone from `GameState`.
  - UI: temporary `LegacyUIBridge` + `ZoneButtonBinding` drive the existing panels and add every button listener in code.
  - Editor: `BatchChecks` (**AR-Hunt > Run All Checks**, and the batch entry point); Validate Zones / Validate Targets now read `ZoneDatabase`. The one-shot `StepASceneSetup` was run in batch mode and then deleted; it is kept in git history.
  - Assembly definitions: `ARHunt`, `ARHunt.Editor` (references `VuforiaScripts`), `ARHunt.Tests.EditMode`.
  - Deleted: `ARGameManager`, `ProgressManager`, `RiddleUIManager`, `LocationRiddleManager`, `LocationUIManager`, `ScoreManager`, `HuntScoreSystem` (+ `.meta`).
  - Scene (written by the setup run): old components and 1 Missing Script removed; all 43 Inspector button events removed; 58 target found/lost → `Btn_ScanObject.SetActive` events removed; `GameState`, `TargetRegistry` (30 targets), `ARSessionController`, `ScanController` added to `ARSystems`; `LegacyUIBridge` added to `MainMenuCanvas`; new `Txt_ScanStatus`, `Txt_LoginError` and `Btn_Chota_mandir`; scene objects `ImageTarget (30)` (`Chota_mandir_5`) and duplicate `ImageTarget (9)` (`Acdemic_2`) removed; participant names left the scene together with `ProgressManager`. `VuforiaConfiguration.asset`: `maxSimultaneousImageTargets` 1 → 2, nothing else changed.
- Decisions locked in:
  - Rohil: scene wiring is done by Editor commands, not manual Inspector steps. Order is Step A (flow), then Step B (new UI); Rohil gave creative freedom for the UI, using the existing images.
  - Login is by team name only for now; the unused Password field is still on screen (decide in Step B).
  - The Final zone is skipped while it has no content, so Victory follows the last random zone.
  - A zone whose master riddle has no answer accepts any non-empty answer and logs an error, so a team is never stranded; Validate Zones flags it.
  - Inside the riddle dialog, Back closes the dialog; elsewhere in a zone, Back returns to the map.
  - The background image is hidden inside a zone so the camera feed is visible.
- Deviations from the plan: the guide's Phase 2 (2.1–2.4) comes before Phase 3 and is merged into one step. Batch-mode Unity works on this machine, so Claude Code runs the setup, checks, tests and builds itself. Scenes are changed only through Editor scripts, never by hand.
- Open questions / follow-ups: fill the `Chota_mandir` master answer; check the B22 answers (`CDC_4` = `Email`, `CDC_5` = `Folder`); add the Final zone content; rename `Chota_madir_3` in Vuforia, then remove the alias; delete `Chota_mandir_5` from the Vuforia database; the issue #4 key steps.
- Verified by: Unity batch compile with no errors; setup log as above; **Run All Checks** reports only the expected items (key still in the asset and Delayed Initialization off (#4); no `Chota_mandir` master answer; no Final zone; the `Chota_madir_3` alias; `Chota_mandir_5` still in the Vuforia database); Edit Mode tests 30 / 30 passed (answers, scoring once, master unlock, zone order and shuffle, Final, save/reload, reconcile, aliases, team list). Not yet verified on a phone.
- Git: issue #19, branch `step/A-game-flow`, PR (squash-merged; issue stays open for the phone test).

### [Step A, round 2] Scan debug line, HUD text fit, guide messages, Back blocked in riddles: partial (waiting on Rohil's phone test)
- Why: Rohil's phone test of the first Step A APK (screenshot, 2026-12-09) showed the camera running in a zone, but Scan never opened a riddle; the status text ran off the screen; there were no guide messages.
- What changed:
  - `Dev/ScanDebugOverlay` (development builds only): SCANNING ON/OFF, state, camera component, Vuforia init result / initialised / running, target count, status-event count, last event, targets in view and the best pick, the zone's riddle targets, last scan result.
  - `TargetRegistry` gained `TrackedTargets`, `StatusEventCount`, `LastEventSummary` and a `TryGetBestTarget(filter, …)` overload. `ARSessionController` gained `InitResult` and `CameraComponentEnabled`.
  - `ScanController` prefers a tracked target with an unsolved riddle in the current zone, so look-alike targets from other zones can't win.
  - `LegacyUIBridge`: debounced live tracking line ("Searching for targets..." / "Target in view: tap SCAN OBJECT" / "Line up the statue with the outline"); guide messages on Login, Map, Scanning, the riddle and master dialogs and failed scans; **Back is blocked in the Riddle and MasterRiddle states** ("You can't go back until you solve this riddle"; Rohil, 2026-12-09).
  - `Editor/HudSetup` (**AR-Hunt > Setup > Apply HUD Layout**, re-runnable): `Txt_ScanStatus` is full width above the buttons, wraps, shrinks 22–40 and never overflows; new `Txt_Tracking`; new `Txt_Debug`; riddle text 24–44 (was a fixed 14); shadows for contrast on the camera feed.
  - `Editor/BuildApk` (**AR-Hunt > Build > Development APK**) builds to `apk/ARHunt-dev.apk`. `apk/`, `*.apk` and `*.aab` are git-ignored.
  - Validate Targets flags look-alike image targets (256-bit difference hash of the preview textures; ≤ 40 bits different).
  - Removed `com.unity.purchasing` (and `Assets/Resources/BillingMode.json`, brought forward from Step 4.1). Its `gradle.properties` block repeated `android.useAndroidX` and crashed Vuforia's `PostProcessAndroidBuild`, so the first Step A APK was built without Vuforia's Gradle settings.
  - The test runner's `PerformanceTestRun*.json` files in Resources are git-ignored.
- Decisions locked in: no leaving an open riddle or master riddle with Back. Restarting the app returns to the Map with progress kept (the only escape for a stuck team).
- Deviations from the plan / findings:
  - **Content bug:** `CDC_5` and `Fountain_1` are two photos of the same "Admission Cell" sign, and `Cafe_4` and `Cafe_5` are the identical "Use Garbage Bins" picture. Vuforia reports either one. The hash check catches only the identical pair; `CDC_5` / `Fountain_1` was found by eye. Rohil should replace one picture in each pair.
  - An interrupted batch build blanked `vuforiaLicenseKey` in `VuforiaConfiguration.asset` (16:03). The line was restored from git so builds keep working until #4; only `maxSimultaneousImageTargets` 1 → 2 is committed.
  - The minimum Android version is still API 35 (B19, Step 4.3): phones below Android 15 can't install the APK.
- Verified by: Edit Mode tests 30 / 30; **Run All Checks** shows only the known open items plus the `Cafe_4` / `Cafe_5` look-alike; Android development APK built in batch mode, and Vuforia's `PostProcessAndroidBuild` ran without the duplicate-key error. Not yet verified on a phone.
- Git: issue #19, branch `step/A-game-flow`.

### [Step A] Phone test result: done
- Verified by Rohil on the phone (2026-12-09): **riddle logic works** (scan → riddle → answer → master riddle → next zone) and **map navigation works**. Issues #19 and #9 closed. #11 and #13 updated (camera off on the Map and every zone's scan still to confirm).
- Content found while testing: Chhota Mandir master answer is empty (any answer accepted); `Chota_mandir_1` only accepts `ZKP`.

### [Step B / B0] Plan for the new UI: done
- What changed: `docs/PLAN_STEP_B.md`; issues B1 #22, B2 #23, B3 #24, B4 #25, B5 #26.
- Rohil's requests (2026-12-09): fix text sizes (too big / too small); map labels must sit inside their buttons ("GO" inside the box); progress boxes for solved riddles; riddle text fully visible; screenshots in the app.
- Root cause recorded: panels keep Unity's default sizes on a 1080 × 1920 canvas (riddle text box 300 × 60 px, answer field 160 × 73, Submit 160 × 53, map buttons 160 × 72), and `Button.png` / `inputfield.png` have no 9-slice borders.
- Decisions locked in: the UI is built by a re-runnable Editor command (**AR-Hunt > Setup > Build UI**); TextMeshPro with the Cinzel font; one type scale (titles 64 / dialog titles 52 / body 40 / buttons 44 / hints 34 / captions 28); the treasure-map art, 9-sliced; order B1 → B5, one APK in `apk/` per step.
- Open questions: B4, should the saved screenshot keep the banner? B2, a list or pins on a campus map picture (needs an image)? Rohil's attached screenshot of the wrong map button did not arrive in chat.
- Git: issue #21, branch `step/B0-plan`, PR (squash-merged).

### [Step B / B1] UI kit, text sizes and readable riddle dialogs: partial (waiting on Rohil's phone check)
- What changed:
  - New runtime UI: `UI/UIController` (replaces `LegacyUIBridge`; TextMeshPro; same rules: guide messages, debounced tracking line, Back blocked inside riddles); `UI/ZoneRow` (one map row: name + status chip inside the button); `UI/SafeArea`; `UI/KeyboardLift` (the dialog moves above the keyboard; `TouchScreenKeyboard.area`, else 40 % of the screen).
  - New `Editor/UiBuilder` (**AR-Hunt > Setup > Build UI**, re-runnable). It crops `Button.png` / `inputfield.png` to their visible area with 9-slice borders, creates `Assets/Font/Cinzel-Bold SDF.asset` (dynamic, ASCII pre-baked, LiberationSans fallback), deletes the old `MainMenuCanvas` (and its debug sliders), and builds `UIRoot` with `Canvas_Screens` (10: background, Login, Map, Victory), `Canvas_HUD` (20) and `Canvas_Dialogs` (30: dim, riddle, master riddle), each with a SafeArea. Everything is wired to `UIController` and `ScanDebugOverlay`.
  - New `Editor/UiPreview` (**AR-Hunt > Preview UI Screens**): renders every screen to `ui-preview/*.png` (git-ignored) with real content, including the longest riddle (`CDC_2`).
  - The map is now built from `ZoneDatabase` (rows DONE / GO / LOCKED / SOON; Final last). This brings most of B2 forward.
  - The login screen has no Password field any more (it was never checked). The riddle dialogs got a BACK button that shows "You can't go back until you solve this riddle"; Submit also works from the keyboard's Done key.
  - Removed `LegacyUIBridge`, `ZoneButtonBinding`, `HudSetup`. `ScanDebugOverlay` uses `TMP_Text`. Validate Zones checks `UIController`'s references. The asmdefs reference `Unity.TextMeshPro`; `ARHunt.Editor` also references `Unity.2D.Sprite.Editor`.
- Decisions locked in: the layout lives only in `UiBuilder` (never edit the UI by hand in the scene; rerun the command). Type scale: titles 76, dialog titles 56, riddle text 42 (scrolls), buttons 50, hints 36, captions 32. Cinzel for headings, buttons and chips; LiberationSans for body, hints and inputs. Login is by team name only.
- Deviations from the plan: B2's data-driven map rows were done in B1, because the map labels were part of the text-size problem. B2 stays open for phone verification and any polish.
- Verified by: batch build of the UI; previews reviewed (all six screens; labels inside buttons; the longest riddle fully readable); **Run All Checks**: no UI problems (only the known content items); Edit Mode tests 30 / 30; development APK built with BuildApk. Not yet checked on a phone.
- Git: issue #22, branch `step/B1-ui-kit`, PR (squash-merged; issue stays open for the phone check).

### [Content] Remove look-alike targets Cafe_5 and CDC_5: done
- Why: Rohil (2026-12-09) found that `Cafe_4` and `Cafe_5` overlap ("remove Cafe_5 and check this for other places too").
- Check: ORB feature matching with a RANSAC homography over all 30 target images. Exactly two look-alike pairs: `Cafe_4` / `Cafe_5` (1287 inliers, identical picture) and `CDC_5` / `Fountain_1` (65 inliers, the same Admission Cell sign). Every other pair has 16 or fewer (noise).
- What changed: riddles `Cafe_5` and `CDC_5` removed (Cafe and CDC have 4 riddles each); their scene objects `ImageTarget (7)` and `ImageTarget (25)` removed; `TargetRegistry` recollected (28 targets). New `ZoneDatabase.retiredTargets` = `Chota_mandir_5`, `Cafe_5`, `CDC_5`: deliberately unused database names. Validate Targets doesn't flag them, but does flag one that still has a riddle or a scene object, and leaves them out of the look-alike check. The change was made by a one-shot Editor method, deleted afterwards.
- Decisions locked in: for the Admission Cell pair, `Fountain_1` stays and `CDC_5` goes (CDC keeps 4 riddles, Fountain only had 3, and `CDC_5`'s answer "Folder" was already flagged in B22). Rohil can reverse this.
- Verified by: Validate Targets shows only the `Chota_madir_3` alias note (28 riddles, 28 scene targets).
- Git: issue #29, branch `step/B3-checklist`, PR #30 (squash-merged; closes #29).

### [Step B / B3] Checkboxes for solved riddles on the scan screen: partial (waiting on Rohil's phone check)
- What changed: `UI/RiddleChecklist` + `UI/RiddleBox`: under the tracking line, "SOLVED x / y" (plus "• MASTER RIDDLE NEXT" when the zone is complete) and one box per riddle of the current zone, numbered in riddle order. Solved = gold box with a tick (`Assets/Ui/check.png`, generated); open = dark box with a gold rim and its number. It updates on `ProgressChanged` and on entering a zone. Built by `UiBuilder`; the dev debug block moved down; `UiPreview` shows the checklist.
- Decisions locked in: the boxes never show riddle text (no spoilers). Map rows still show DONE / GO / LOCKED; the per-zone x/y count on the map is not done yet (B3 follow-up if wanted).
- Verified by: preview reviewed (2 of 5 ticked); Run All Checks: no UI problems; Edit Mode 30 / 30; development APK built. Not yet checked on a phone.
- Git: issue #24, branch `step/B3-checklist`, PR #30 (squash-merged; #24 stays open for the phone check).

### [Build] Why interrupted builds wipe the Vuforia key: done
- Finding: during an Android build, Vuforia moves the license key out of `VuforiaConfiguration.asset` into an auto-generated `Assets/VuforiaLicense.cs` (`GetLicenseKey()`), and restores both at the end. A stopped build leaves the key in that untracked file and the config blank (seen 3 times on 2026-12-09).
- What changed: `/Assets/VuforiaLicense.cs(.meta)` added to `.gitignore`, so the key can never be committed from it. After a stopped build: delete that file and run `git checkout -- Assets/Resources/VuforiaConfiguration.asset`.
- Decisions locked in: never stop a running build. Issue #4 (key in a git-ignored file, loaded by `VuforiaLicenseLoader`) remains the real fix.

### [Step B / B6] AR celebration with a next-target clue chain, new correct-answer display: partial (waiting on Rohil's real clues and phone test)
- Why (Rohil, 2026-12-09): fix how a correct answer is shown; replace the cube with an AR celebration; the AR model should carry a clue to the next object; the first scan is random, so the clues must lead to every scannable object whatever the start; the clue also shows as text (what the next object is near); placeholder text for now.
- What changed:
  - Data: `TargetRiddle.locationHint` (where the target is). Placeholders for all 28 riddles ("Near the ____ (placeholder clue for <id>; edit it in ZoneDatabase)"). `rewardPrefab` cleared (the cube is gone; `Assets/Models/Cube.prefab` deleted). `rewardLocalOffset` / `rewardScale` now place and size the celebration (image targets y 0.02 / ×1; Nehru y 1.0 / ×1.6). `HuntProgress.lastSolvedTargetId`.
  - **Clue chain** (`HuntSession.NextClueTarget` / `CurrentNextClueTarget`): after solving target *i*, the clue is the next **unsolved** target in the zone's riddle order, wrapping round. Tests prove that every possible first scan visits every target, that targets solved out of order are skipped, and that there is no clue before the first solve.
  - `AR/ARCelebration` + `Editor/CelebrationBuilder` (**AR-Hunt > Setup > Build AR Celebration**): `Assets/Prefabs/ARCelebration.prefab` with a confetti burst (210 particles, cone along the target normal, gravity), looping sparkles and a glow, and a floating plaque ("SOLVED! +10" / "NEXT CLUE …"; Cinzel and LiberationSans 3D TMP) that pops in, bobs and faces the AR camera. URP transparent and additive materials in `Assets/Materials/Celebration`; generated FX textures in `Assets/Art/FX`. Preview: `ui-preview/7_ar_celebration.png`.
  - `GameState`: `celebrationPrefab` and `arCamera`; the celebration spawns when the riddle dialog closes, so the confetti is not hidden behind the dimmed dialog; `NextClueText`; `LastPoints`.
  - UI: the riddle dialog's success view ("CORRECT!", "+10 POINTS", next clue, CONTINUE) replaces the riddle, answer field, Submit, Back and title. The scan hint box shows "Next clue: …" in gold. No more 2-second auto-close.
- Decisions locked in: clues follow the zone's riddle order cyclically, so the order of `riddles` in `ZoneDatabase` is the walking route. `locationHint` describes where that target is (what it is near). The celebration stays on its target.
- Open questions / follow-ups: Rohil writes the 28 real `locationHint` texts in `Assets/Data/ZoneDatabase.asset` and orders each zone's riddles along a sensible walking route. Should the master riddle also get a success view?
- Verified by: Edit Mode 33 / 33 (3 new clue-chain tests); Run All Checks: only the known content items; previews of the AR celebration, the success view and the HUD clue reviewed; development APK built. Not yet checked on a phone (particles and URP materials are only truly checked on the device).
- Git: issue #31, branch `step/B6-celebration-clues`, PR #32 (squash-merged; #31 stays open for the real clues and the phone test).

### [Step B / B6b] Rescan to reveal the clue; the celebration follows its target's tracking: partial (waiting on Rohil's phone test)
- Why (Rohil, 2026-12-10, phone test): after a solved riddle the message should be "rescan the object", then the clue text should appear; and the tracking of the object just solved looked wrong.
- Cause of the tracking problem: Vuforia's `DefaultObserverEventHandler` enables or disables a target's child renderers only at found / lost events. The celebration was created after the last event, so it showed even when the target was lost (frozen at the last pose) and drifted under extended tracking.
- What changed:
  - `ARCelebration` follows its target's live status: visible while `TRACKED`, or within 1.5 s of dropping to `EXTENDED_TRACKED`; hidden otherwise. Every frame it overrides Vuforia's toggling. Each time it becomes visible it replays the pop and confetti and raises `Revealed`. `Play(camera, observer, title, clue)`; `SetClue`.
  - `GameState`: after CONTINUE, a rescan is pending for the solved target (`IsRescanPending`) until its celebration is revealed (`ClueRevealed`); leaving the zone clears it. `ClueAfter(riddle)` computes each plaque's clue. `RefreshCelebrationClues()` keeps every plaque in the zone up to date as more targets are solved, so an older plaque never points at a solved target. `ShowSolvedTarget()` respawns a missing celebration (e.g. after an app restart).
  - UI: the success view says "YOUR NEXT CLUE IS WAITING: tap CONTINUE, then point your camera at this sign again to reveal it" (the clue is no longer shown in the dialog). The scan hint shows "Rescan the sign you just solved to reveal your next clue" (amber), then "Next clue: …" (gold) once revealed.
  - `ScanController`: scanning an already-solved target respawns or reveals its celebration ("Already solved. Its clue is on the sign; keep it in view.").
- Decisions locked in: the clue is revealed in AR on the solved sign and then repeated in the hint box. If the sign is still in view at CONTINUE, the reveal happens at once.
- Verified by: compile with 0 errors; Run All Checks: only the known content items; Edit Mode 33 / 33; success-view preview reviewed; development APK built. The tracking behaviour can only be confirmed on the phone.
- Git: issue #31, branch `step/B6b-rescan-reveal`, PR #33 (squash-merged; #31 stays open).

### [Final / F0] Finish the remaining rework (#34): done (phone: camera confirmed)
- What changed:
  - Features: `ScreenshotService` (camera button on the scan screen, SAVE PHOTO on Victory; Gallery `Pictures/AR-Hunt` via MediaStore; toast with SHARE); map chip `GO x/y`; Android back (riddle / master → message, zone → Map, elsewhere press twice to exit); admin reset (`LongPress` 3 s on THE MAP or VICTORY! → confirm dialog → `GameState.ResetProgress`); camera-permission banner with ALLOW / SETTINGS (`AndroidSettings`); 4-finger tap toggles the dev debug block; the unused legacy `ARStatusDebugger` and `TransformDebugger` removed. All UI is built by `UiBuilder`.
  - Secrets (#4): the key is now only in the git-ignored `Assets/Resources/VuforiaLicense.local.txt` (license + `ufo:` line). `VuforiaConfiguration.asset` has empty keys and Delayed Initialization on; `VuforiaLicenseLoader` is on `ARSystems` and sets the UFO key by reflection (its setter is internal). Check Secrets PASS.
  - Build (Phase 4): new `ProjectSetup` (**AR-Hunt > Setup > Apply Project Settings**): "AR Hunt", `com.arhunt.campus`, 1.0.0 (1), min API 29 (Android 10), target auto, IL2CPP ARM64, Medium stripping + `Assets/link.xml`, portrait only, no Unity splash; ASTC 6x6 Android overrides with size limits; mobile URP without HDR, shadows or additional lights, MSAA 2x. Removed 27 unused packages and modules and `TextMesh Pro/Examples & Extras`. The `Unity.InputSystem` reference was added to the `ARHunt` asmdef.
  - Docs: `docs/ARCHITECTURE.md`, `docs/TEST_PLAN.md` (27 checks), `docs/HANDOVER.md` (tasks only Rohil can do), `tools/logcat.sh`, `docs/BASELINE.md` size table, `docs/SECRETS.md` updated, `docs/REMAINING_FIX_PLAN.md` (F0–F9).
- Decisions locked in: package id `com.arhunt.campus` (changeable in `ProjectSetup.PackageId` before any Play upload); minimum Android 10, which also lets screenshots use MediaStore without a storage permission.
- Deviations from the plan: Medium (not High) stripping until the device test of F8. The Quality-level clean-up moved to F8.
- Open questions / follow-ups: F1 screenshots (reported not working on the earlier build; check on this one), F2 rules guide, F3–F9 per `docs/REMAINING_FIX_PLAN.md`.
- Verified by: compile with 0 errors; Run All Checks (Check Secrets PASS; only content items left); Edit Mode 33 / 33 (Unity aborted in its GC thread on shutdown after writing the results); development APK 78 MB with the key file packed (build report: `Assets/Resources/VuforiaLicense.local.txt` 0.9 KB); **Rohil, 2026-12-10: the camera works on the phone with the loader.**
- Git: issue #34, branch `step/final-finish`, PR #35 (squash-merged; closes #34).

### [F1] Fix screenshots (#25): done
- What changed: `ScreenshotService`: end-of-frame capture with a `ReadPixels` fallback and a black-image warning; PNG written to `temporaryCachePath` first; MediaStore insert into `Pictures/AR-Hunt`, then `android.os.FileUtils.copy` from a `FileInputStream` (no C# → Java byte-array conversion); `AndroidJavaException`s caught, with the short reason in the toast and the full one in logcat; the UI is restored in `finally` (static `HideAll` / `RestoreAll` + 2 Edit Mode tests); white capture flash (`UIController.photoFlash`, built by `UiBuilder`).
- Decisions locked in: no FileProvider fallback (it would need a manifest entry). On failure the toast says why, and the temp copy stays in the app cache.
- Deviations from the plan: no logcat reproduction first (no phone on USB); the scene wiring was checked instead (all references set) and the save path hardened directly.
- Verified by: Edit Mode 35 / 35; Run All Checks unchanged; development APK built (97 MB: user assets are unchanged at 17.4 MB, the difference is in `libil2cpp.so` of the development build); **Rohil, 2026-12-10: the photo is saved to the Gallery on the phone.**
- Git: issue #25, branch `step/F1-screenshots`, PR #36 (squash-merged; closes #25).

### [F2] "How to play" rules guide for new teams (#37): done
- What changed: `Data/RulesContent` + `Data/RulesPage`; `Assets/Data/Rules.asset` (6 default pages, editable without code). `HuntProgress.rulesSeen`; `HuntSession.InferRulesSeenForOldSaves` (old saves with progress count as seen); `GameState.NeedsRules` / `MarkRulesSeen`. `UiBuilder`: rules dialog in `Canvas_Dialogs` (title, scrolling text, page dots, BACK / NEXT → LET'S GO, SKIP only from "?") and the "?" button on the Map; `UIController` paging and Android Back; `UiPreview` renders pages 1 and 6.
- Decisions locked in: shown once per team right after login (Map state, camera off); not skippable the first time; the admin reset makes the next team see it; the text lives only in `Rules.asset`.
- Deviations from the plan: none.
- Verified by: Edit Mode 40 / 40 (5 new); Run All Checks unchanged; previews reviewed; development APK built; **Rohil, 2026-12-10: works on the phone.**
- Git: issue #37, branch `step/F2-rules-guide`, PR #38 (squash-merged; closes #37).

### [F3] Device verification of start-up, camera and tracking (#11, #31): done
- Checks run by Rohil on the phone (2026-12-10), with the build from `main` at `e1c3e2e`. **All six pass:**
  1. Cold start → Login / Map, no black screen, Vuforia init `NONE` (key from the local file).
  2. On the Map the camera turns off within a few seconds.
  3. Entering and leaving a zone 5+ times: the feed returns within about 2 s every time.
  4. A solved sign's plaque hides when the sign is out of view and reappears with confetti, never floating.
  5. App killed inside a zone → reopened on the Map with the same team, score and solved targets.
  6. Camera permission denied → banner; ALLOW and SETTINGS work.
- What changed: no code change needed.
- Issues: #11 closed (one camera owner, event-based scanning and button wiring all confirmed on the device). #31's tracking part is confirmed; it stays open only for the real clue texts (content, `docs/HANDOVER.md`).
- Git: branch `step/F3-device-check`, PR (squash-merged; closes #11).

### [Release] README and GitHub Release v1.0.0: done
- What changed: `README.md` (what the game is, the direct APK download link, install steps including the Play Protect note, how to play, screenshots, features, developer setup, building, editing the hunt, checks, project layout, docs index); `docs/images/*.jpg` (compressed previews); `BuildApk.Release` / `ReleaseBatch` (**AR-Hunt > Build > Release APK** → `apk/ARHunt.apk`, non-development, no debug block).
- Release APK: 70 MB (development build: 97 MB), `com.arhunt.campus` 1.0.0 (1), signed with Unity's Android debug certificate (fine for sideloading, not for Google Play), license key file packed.
- Decisions locked in (Rohil, 2026-12-24): the APK is published publicly as GitHub Release `v1.0.0`; the README links to `releases/latest/download/ARHunt.apk`, so it always serves the newest release whose asset is named `ARHunt.apk`.
- Note: any distributed APK contains the Vuforia license key; rotating the key (docs/HANDOVER.md) and publishing a new release replaces it.
- Git: branch `step/readme-release`, PR (squash-merged), release `v1.0.0` on the merge commit.
