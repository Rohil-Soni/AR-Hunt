# AR-Hunt (TreasureHunt): Rework Guide for Claude Code

> **Repo:** https://github.com/Rohil-Soni/AR-Hunt (scanned at commit `1369c9e`)
> **Stack:** Unity `6000.3.23f1`, Vuforia Engine `11.4.4`, URP 17.3, legacy uGUI. Android only.
> **Goal:** fix every tracking and UI bug, rebuild the UI, keep everything in **one scene**, and make the build as small as possible.
> **Owner:** Rohil. Claude Code runs the issue → branch → PR → squash-merge flow for each step (Rule 1); only Rohil rewrites history or force-pushes.

---

## How to use this file

1. Put this file in the repo root as `AR-HUNT-REWORK-GUIDE.md`. Also create an empty `LOGBOOK.md` next to it (Claude Code creates it if it is missing).
2. Open Claude Code in the repo folder.
3. For each step, paste this into Claude Code:
   > Read `AR-HUNT-REWORK-GUIDE.md` and `LOGBOOK.md`. Follow the **Fixed Context** section. Do **Phase X, Step Y** only, then stop at the checkpoint.
4. When Claude Code stops, test what it asks you to test. Claude Code handles the issue, branch, PR and squash-merge (Rule 1).
5. Start a new Claude Code chat for each **phase**. Steps inside one phase can stay in the same chat.

---

## FIXED CONTEXT (Claude Code: read this first, every chat, every step)

### Project summary
AR-Hunt is an Android AR treasure-hunt game for a campus event. Teams log in, pick an unlocked zone on a map, scan real-world image targets (and one Vuforia Model Target, "Nehru") with the phone camera, solve a riddle for each target, then solve a zone "master riddle" that unlocks the next zone. When every zone is done, the victory screen shows team, score and time. The current build has broken tracking, broken game flow and a messy UI. This rework fixes them without adding scenes.

### Rule 1: Git. One issue, one branch, one squash-merged PR per step
Changed by Rohil on 2026-12-09. This replaces the earlier rule that Claude Code never commits or pushes.
- **Claude Code runs the whole flow** with `git` and `gh`, for every step:
  1. `gh issue create`: title `<phase>.<step>: <step title>`, body = the step's goal, bug IDs and a checklist (Claude Code tasks and Rohil's Unity tasks).
  2. Branch from an up-to-date `main`: `git switch main && git pull && git switch -c step/<phase>.<step>-<short-name>`.
  3. Do the work. Commit with real file paths (always the matching `.meta` for every added, renamed or deleted asset). Message: `<phase>.<step>: <what changed>`.
  4. `git push -u origin <branch>`, then `gh pr create` with `Closes #<issue>` in the body.
  5. Squash-merge (`gh pr merge --squash --delete-branch`) once the step is done and its checks pass. If the step still needs Rohil's Unity work or a device test, leave the PR open, or merge the code and leave the issue open with the remaining checklist, and say which.
- **No AI attribution anywhere:** no `Co-Authored-By` trailers, no "Generated with ..." lines, no AI or tool mentions in commit messages, PR titles or bodies, issues, or comments. Commits are authored by Rohil's git identity only.
- **Never** force-push to `main`, rewrite published history, `git filter-repo`, delete tags, or change repository settings without Rohil asking in chat.

### Rule 2: One step at a time, then stop
After each step:
1. Summarise what changed (files and the reason) in 3 to 6 bullets.
2. List what **Rohil must do in the Unity Editor** (Inspector or scene changes), as numbered clicks.
3. List how to **verify** it (Play mode check, Console check, or a device test).
4. Append one entry to `LOGBOOK.md` (format below).
5. Commit, push, and open or merge the PR (Rule 1); give the issue and PR links.
6. Ask: **"Ready to continue to the next step?"** and stop. Do not start the next step unasked.

### Rule 3: What Claude Code edits, and what Rohil edits in Unity
- **Claude Code edits:** C# scripts, Editor scripts, `.gitignore`, `Packages/manifest.json`, Markdown files, and simple `ProjectSettings/*.asset` values when the step says so.
- **Claude Code does NOT hand-edit `.unity` scene files or `.prefab` YAML.** Scene wiring (dragging references, removing button events, adding components) is done by Rohil in the Editor. Claude Code gives him exact numbered Editor steps. Exception: an Editor script (menu item) that Rohil runs from the Unity menu is fine and preferred for bulk changes.
- **Renaming a script:** rename the `.cs` file **and** its `.cs.meta` together so the GUID is kept and the scene does not lose the component. Print the `git mv` commands for Rohil if the rename should keep git history; otherwise rename both files and tell him.
- **Deleting an asset:** delete the asset **and** its `.meta`.

### Locked stack and conventions
- Unity `6000.3.23f1`. Vuforia `11.4.4` (local package `com.ptc.vuforia.engine-11.4.4.tgz`). URP. Input System (`activeInputHandler: 1`, new Input System only).
- **One scene only:** `Assets/Scenes/Main.unity` (renamed from `Location - 1.unity` in Phase 0). It is the only scene in Build Settings. Never add scenes. Every screen is a panel inside this scene.
- **Camera rule (locked by Rohil):** the AR camera is **paused** on Login, Map and Victory to save battery, and **running** while inside a zone (Scanning, Riddle, MasterRiddle). Exactly one script, `ARSessionController`, changes camera state. No Inspector button event and no other script touches `ARCamera`, `VuforiaBehaviour` or their `SetActive`.
- **Final stage (locked by Rohil):** zones are played in random order, then one fixed **Final** zone (its own targets, riddles and master riddle), then Victory. The Final zone stays locked on the map until every other zone is solved.
- **Source of truth:** `docs/ARCHITECTURE.md` (written in Step 2.5) replaces the older `ar_scavenger_hunt_architecture.md`. Where the old file and this guide disagree, this guide wins (see "Architecture file review" below).
- Namespace for all new code: `ARHunt`. Folders: `Assets/Scripts/Core`, `Assets/Scripts/AR`, `Assets/Scripts/UI`, `Assets/Scripts/Data`, `Assets/Scripts/Dev`, `Assets/Scripts/Editor`.
- One class per file, and the file name equals the class name. No spaces in file names.
- No `FindObjectsOfType` / `FindObjectOfType` in gameplay code. Use serialized references or registration. (In Unity 6 these are deprecated anyway.)
- No string zone IDs typed into Inspector button events. Zone IDs come from the `ZoneDatabase` asset.
- Target naming rule: `<ZoneId>_<number>`, for example `Cafe_3`. The Model Target is `Nehru` and counts as `Nehru_1`.
- Debug and dev-only code goes in `Assets/Scripts/Dev` and is wrapped in `#if UNITY_EDITOR || DEVELOPMENT_BUILD`.
- Portrait only. Canvas reference resolution `1080 x 1920`, match `0.5`.

### Must-haves (every phase must keep these working)
1. Inside a zone the camera feed and tracking work every time the player enters, including after leaving and re-entering 5+ times. Outside a zone the camera is paused.
2. A scan always reports one of: target matched, target seen but no riddle, nothing tracked. A scan never opens an empty riddle panel.
3. Each target can score only once per team, and a zone counts only targets that really exist in a Vuforia database.
4. Solving a zone's master riddle unlocks the next random zone. After the last random zone the Final zone unlocks. Solving Final leads to Victory.
5. Progress survives the app being killed or sent to the background.
6. No Vuforia license key or participant names in the repo after Phase 0.
7. Zero errors and zero "Missing Script" warnings in the Console on Play.
8. The project builds an Android `.aab` (and a test `.apk`) from the one scene.

### Avoid-list
- Adding scenes, additive scene loading, or `DontDestroyOnLoad` managers.
- Changing camera state anywhere except `ARSessionController`; toggling `ARSystems` with `SetActive`.
- Panel `SetActive` calls in Inspector button events (this is what opens blank popups today).
- Enabling/disabling the Scan button from `OnTargetFound`/`OnTargetLost` (causes flicker with camera jitter). The button stays enabled; a status chip shows tracking state.
- Nesting UI canvases or text inside Vuforia targets. All riddle UI is screen-space.
- `Invoke("MethodName", t)` string calls. Use coroutines or a timer.
- Hard-coded fake data (fake leaderboard rows).
- New third-party packages, unless Rohil approves first.
- Shared text fields: each message type gets its own text component.
- Large reformatting of files the step does not need to touch.

### Code discipline
- Reuse before writing. Smallest correct diff. Fix the root cause, not the symptom.
- Null-check every serialized reference in `Awake`/`OnValidate` and log a clear error naming the missing field.
- For non-trivial logic (answer matching, progress saving, zone unlock order), leave one check behind: an Edit Mode test in `Assets/Tests/EditMode` or a menu item validator.
- If the guide and the code disagree, trust the code, then tell Rohil what differed and log it under "Deviations".
- If something needs a decision that is not in this file, ask Rohil. Do not guess.

### Logbook
File: `LOGBOOK.md` in the repo root. Append only, one entry per completed step:
```
### [Phase N / Step M] <short title>: <done | blocked | partial>
- What changed: <files touched, features added>
- Decisions locked in: <anything later phases must not re-decide>
- Deviations from the plan: <if any, and why>
- Open questions / follow-ups: <anything left for later>
- Verified by: <the check that proves it works>
- Git: <branch, and the commit message Rohil was given>
```

---

## Reference: what the scan found

### Current file map
| Path | What it is | Fate |
|---|---|---|
| `Assets/Scenes/Location - 1.unity` | The real game scene (in Build Settings) | Renamed to `Main.unity` in Phase 0 |
| `Assets/Scenes/UI.unity` | Leftover scene | Delete (Phase 0) |
| `Assets/_Recovery/0.unity`, `0 (1).unity` | Unity crash-recovery copies | Delete (Phase 0) |
| `Assets/Scripts/ARGameManager.cs` | Zone and riddle data, active zone lookup | Replaced by `ZoneDatabase` and `GameState` (Phase 2) |
| `Assets/Scripts/ActiveObjectScanner.cs` | Scan button logic | Replaced by `TargetRegistry` and `ScanController` (Phase 1) |
| `Assets/Scripts/ProgressManager.cs` | Login, timer, zone unlocks, fake leaderboard | Replaced by `GameState` (Phase 2) |
| `Assets/Scripts/RiddleUIManager.cs` | Target riddle popup | Replaced by `RiddleDialog` (Phase 3) |
| `Assets/Scripts/LocationRiddleManager.cs` | Master riddles, toggles ARCamera | Replaced (Phase 2) |
| `Assets/Scripts/LocationUIManager.cs` | Background sprite per zone | Folded into `ZoneDatabase` (Phase 2) |
| `Assets/Scripts/ScoreAndRiddleManager.cs` | Contains class `ScoreManager` (name mismatch) | Delete (Phase 2) |
| `Assets/Scripts/HuntScore System.cs` | Contains `HuntScoreSystem`, toggles ARCamera | Delete (Phase 2) |
| `Assets/Scripts/ARStatusDebuggerARStatusDebugger.cs` | Contains `ARStatusDebugger` | Move to `Dev` (Phase 1) |
| `Assets/Scripts/TransformDebugger.cs` | Slider debug tool | Move to `Dev` (Phase 1) |
| `Assets/StreamingAssets/Vuforia/Augmented_CyberQuest.*` | Image target database (30 targets) | Keep; fix names (Phase 1) |
| `Assets/StreamingAssets/Vuforia/CampusDatabase.*` | Model Target database (`Nehru`) | Keep; retrain (Phase 1) |
| `Assets/Resources/VuforiaConfiguration.asset` | Holds the license key | Key removed (Phase 0) |
| `Assets/TextMesh Pro/Examples & Extras` | 6.5 MB demo content | Delete (Phase 4) |

### Scene objects that matter
`ARCamera` (VuforiaBehaviour), `ARSystems` (ARGameManager, ActiveObjectScanner, ProgressManager), `ModelTarget` (Nehru), `All_Image_Targets` (30 ImageTargets), `MainMenuCanvas` (Screen Space Overlay, sort order 99; holds RiddleUIManager, LocationUIManager, ScoreManager, LocationRiddleManager, HuntScoreSystem), panels `LoginPanel`, `MapPanel`, `RiddlePopupPanel`, `MasterRiddlePannel`, `VictoryPanel`, buttons `Btn_Nehru`, `Btn_CDC`, `Btn_Cafe`, `Btn_Acdemic`, `Btn_Delhi`, `Btn_Fountain`, `Btn_Final`, `Btn_ScanObject`, `Btn_SubmitAnswer` (x2), `Btn_Login`, `Btn_BackToMap`, text `Txt_Feedback` (shared by 3 scripts), debug sliders `Slider_X/Y/Z`, `StatusText`.

### Bug list (IDs used in the steps)
| ID | Pri | Bug | Fixed in |
|---|---|---|---|
| B1 | P0 | Camera state has five owners: `HuntScoreSystem.Start` (off), every map button (on), `Btn_BackToMap` (sets it **on**, so the camera keeps running on the map), `LocationRiddleManager.LoadRiddleForLocation` (on) and `CheckPlayerAnswer` (off). Vuforia also starts disabled, so the first zone entry does the full Vuforia start-up. Nothing coordinates these. | 1.2 |
| B23 | P0 | `Btn_ScanObject` calls `RiddlePopupPanel.SetActive(true)` in the Inspector as well as the scan, so every tap opens the popup, blank if nothing matched. (The architecture file's own rule forbids this.) | 1.2 |
| B24 | P0 | `Btn_BackToMap` calls `RiddlePopupPanel.SetActive(true)`, so going back to the map opens the riddle popup over it. It also leaves `Btn_ScanObject` visible. | 1.2 |
| B25 | P1 | `RiddlePopupPanel/Btn_SubmitAnswer` has an Inspector event to `LocationRiddleManager.CheckPlayerAnswer` (the master riddle checker) in addition to the code listener, so every normal submit also runs the master check. | 1.2 |
| B26 | P0 | A zone's master riddle opens when solved count reaches `ActiveRiddleCount`, which counts riddles with no scannable target. Nehru (5 riddles / 4 scannable), Chota_mandir (4 / 3), Fountain (5 / 3), Delhi (5 / 4) can only finish because the same target can be re-solved (B8). Fixing B8 alone would make those zones impossible. Fix B6 and B8 together. | 1.4, 2.2 |
| B27 | P1 | Rewards always spawn at local `(0, 0.25, 0)` with scale `0.2`. The Nehru Model Target is about 0.99 m tall, so the reward appears inside the statue. Image targets and the Model Target need different offsets. | 2.2 |
| B2 | P0 | `ARGameManager.Start` loads zone `"TestZone"`, which does not exist. Lookup is empty until a button is pressed. | 1.3 |
| B3 | P0 | `Btn_Fountain` passes `"Fountian"`. `Btn_Final` passes no zone. No button for `Chota_mandir` (`ProgressManager.locationButtons` has 6 buttons for 7 zones, so that zone is never offered). `Btn_Cafe` does not enable `Btn_ScanObject`. `ProgressManager` picks a random zone but never calls `SwitchLocationZone`. | 1.3, 2.3 |
| B4 | P0 | Master riddle success never calls `ProgressManager.OnMasterRiddleSolved`. The map keeps the same zone unlocked, `riddlesSolvedInCurrentZone` is not reset (the next scan reopens the master riddle), and `TriggerVictory` is never reached. `Btn_Final` needs 50 points in `HuntScoreSystem` but gets +1 per zone, so Final and Victory are unreachable. | 2.3 |
| B5 | P0 | Master riddle id `"Chhota"` does not match zone `Chota_mandir`, and its answer is empty. | 2.1 |
| B6 | P0 | Riddle ids with no database target: `Chota_mandir_3`, `Delhi_5`, `Fountain_4`, `Fountain_5`, `Nehru_5`. Database targets with no riddle: `Chota_madir_3` (typo), `Chota_mandir_5`. Scene GameObject `ModelTarget` is `Nehru` (no `_1`). | 1.4 |
| B7 | P0 | Script file names do not match class names (`ScoreAndRiddleManager.cs` / `ScoreManager`, `HuntScore System.cs` / `HuntScoreSystem`, `ARStatusDebuggerARStatusDebugger.cs` / `ARStatusDebugger`). May show as Missing Script. | 1.1 |
| B8 | P1 | Same target can be solved again for points; reward prefab spawns again; solved count triggers master riddle early. | 2.2 |
| B9 | P1 | Three score systems (`ScoreManager` win 10, `HuntScoreSystem` 50/60, `ProgressManager` +10) and two victory paths. | 2.2 |
| B10 | P1 | `Txt_Feedback` is shared by login error, riddle feedback and scanner text. Victory details and leaderboard share one text. | 3.2 |
| B11 | P1 | Scan only checks status at the tap instant; `FindObjectsOfType` each tap; `maxSimultaneousImageTargets: 1`. | 1.2 |
| B12 | P1 | Nehru Model Target has one untrained guide view (`trained="no"`). | 1.5 |
| B13 | P1 | Fake leaderboard; logins are a hard-coded name array; no null checks in `ProgressManager.Awake`. | 2.4 |
| B14 | P2 | One overlay canvas holds everything; panels toggled by scattered Inspector events. | 3.1 |
| B15 | P2 | Auto-rotation with all 4 orientations, but the layout is portrait. | 3.1 |
| B16 | P2 | Legacy `Text`/`InputField`, no safe area, keyboard covers the answer field. | 3.2, 3.3 |
| B17 | P2 | Debug sliders, `ARStatusDebugger`, `TransformDebugger` in the release scene. | 1.1, 3.4 |
| B18 | P2 | Every zone button passes `"Fountain"` to `ChangeBackgroundToLocation`; library sprite equals fountain sprite. | 2.1 |
| B19 | P3 | Package id is the Unity template id; Min SDK 35; Unity splash on; no keystore. | 4.3 |
| B20 | P3 | Vuforia license key and ~30 participant names committed to a public repo. | 0.2 |
| B21 | P3 | Unused packages and modules, TMP examples, leftover scenes, heavy URP mobile settings. | 4.1, 4.2 |
| B22 | P1 | Riddle content looks wrong: `CDC_4` (occlusion riddle) answer is `Email`; `CDC_5` (anchor/tracking riddle) answer is `Folder`; `Cafe_5` title typo `Rddle - 5`. Answers like `17m` vs `17` will be rejected. | 2.1 |

### Architecture file review (`ar_scavenger_hunt_architecture.md`)
That file describes the **intended** design. These parts are kept: the game loop (login, random zones, scan, riddle, master riddle, victory), one riddle lookup per active zone, skipping `DevicePoseBehaviour`, treating Image and Model Targets the same through `ObserverBehaviour`, screen-space-only UI, a Scan button that stays enabled, and the camera paused outside zones.

These statements in it do not match the current scene, or are replaced by this guide:
| Architecture file says | Reality in the repo | This guide |
|---|---|---|
| Map has `Btn_Chhota` | No such button; Chota_mandir never offered | Map buttons generated from `ZoneDatabase` (2.3) |
| Zone id `Chhota_mandir` | Code uses `Chota_mandir`, master riddle uses `Chhota`, a target is `Chota_madir_3` | One id `Chota_mandir`; validator enforces it (1.4, 2.1) |
| Map buttons activate ARCamera; master riddle hides it | Back to Map turns it **on**; five uncoordinated owners | `ARSessionController` is the only owner (1.2) |
| Master riddle solved → next random zone unlocks | Never calls `OnMasterRiddleSolved`; same zone stays unlocked | `GameState.TrySubmitMasterAnswer` advances (2.2) |
| `Btn_Final` unlocks at 50, win at 60 | +1 per zone, so unreachable | Fixed Final zone after all random zones (2.2, 2.3) |
| `Btn_ScanObject` must only call the scanner | It also opens `RiddlePopupPanel` | Fixed in 1.2 |
| Submit buttons rely on the code listener only | Both submit buttons have Inspector `CheckPlayerAnswer` events | Fixed in 1.2 |
| Farming happens through Inspector submit events | Real farming: re-solving the same target | Solved-target set (2.2) |
| "Live leaderboard" | Hard-coded fake numbers | Removed; local score only (2.4) |
| Strict string parity across 4 touchpoints | Correct diagnosis, but 4 hand-typed copies are the cause | 2 touchpoints: Vuforia target name and `ZoneDatabase`, checked by validators |
| Fixed reward offset `(0, 0.25, 0)`, scale `0.2` | Inside the Nehru statue | Per-riddle offset and scale (2.2) |
| `ARGameManager` uses `DontDestroyOnLoad` | Pointless with one scene | Removed |

### Phase overview
| Phase | Outcome you can test | Depends on |
|---|---|---|
| 0. Safety and baseline | Clean branch, key rotated, leftovers gone, baseline Console log recorded | none |
| 1. Tracking | Camera never goes black; scanning works on device for every target in a zone | 0 |
| 2. Game flow | Full hunt playable end to end: login, all zones, master riddles, victory, resume after kill | 1 |
| 3. UI rework | New portrait UI, one screen at a time, safe area, keyboard-safe, no debug UI in release | 2 |
| 4. Size and build | Release `.aab` with measured size drop, correct package id and SDK levels | 3 |
| 5. Test and release | Device test matrix passed, release candidate tagged by Rohil | 4 |

### Docs to keep open
- Vuforia Engine library: https://developer.vuforia.com/library/ (pages: "Model Targets", "Model Target Generator User Guide", "Image Targets", "Observer and Target Status" / `ObserverBehaviour.OnTargetStatusChanged`, "Vuforia Engine Supported Versions", "Build for Android").
- Unity 6 manual: "Android Player settings", "Build an Android application" (App Bundle), "Managed code stripping", "Canvas Scaler", `Screen.safeArea`, `TouchScreenKeyboard`.
- TextMeshPro: Unity manual page "TextMesh Pro".

---

## PHASE 0: Safety and baseline

**Branch (Rohil runs):**
```bash
git switch main          # or your default branch; check with: git branch --show-current
git pull
git tag pre-rework-baseline
git push origin pre-rework-baseline
git switch -c rework/phase-0-safety
```

### Step 0.1: Record the baseline
**Claude Code:**
1. Read every file in `Assets/Scripts` and confirm the bug list above still matches the code. Note differences under "Deviations".
2. Create `docs/BASELINE.md` with: Unity version, Vuforia version, list of scenes, list of scripts, and empty sections "Console errors on Play" and "Build size" for Rohil to fill.
3. Create `LOGBOOK.md` if missing.

**Rohil in Unity:**
1. Open the project in `6000.3.23f1`. Open `Assets/Scenes/Location - 1.unity`.
2. Press Play. Copy every Console error and warning into `docs/BASELINE.md`.
3. Select `MainMenuCanvas` and `ARSystems`. Note any component showing "Missing Script" or "The associated script cannot be loaded".
4. Build an `.apk` once (File > Build Profiles > Android > Build). Write the file size into `docs/BASELINE.md`.

**Verify:** `docs/BASELINE.md` has real errors and the APK size.

### Step 0.2: Remove secrets and personal data (B20)
**Rohil first (outside Unity):**
1. In the Vuforia Developer Portal, create a **new** license key. The old key is public and must be treated as leaked; delete or disable it after the new one works.

**Claude Code:**
1. Add `Assets/Resources/VuforiaLicense.local.txt` and `Assets/Resources/VuforiaLicense.local.txt.meta` patterns to `.gitignore`.
2. Write `Assets/Scripts/Core/VuforiaLicenseLoader.cs` that, before Vuforia initialises, reads the key from a git-ignored source and applies it. Use the Vuforia 11 API for delayed init: set `Delayed Initialization` on, then call `VuforiaConfiguration.Instance.Vuforia.LicenseKey = key;` followed by `VuforiaApplication.Instance.Initialize();`. Check the exact member names against the 11.4.4 package source in `Library/PackageCache/com.ptc.vuforia.engine*` before writing; if they differ, use what the package has and log the deviation.
3. Add `docs/SECRETS.md` explaining where the key file goes and that it is never committed.
4. Write an Editor validator `Assets/Scripts/Editor/SecretsCheck.cs` (menu: **AR-Hunt > Check Secrets**) that fails if `VuforiaConfiguration.asset` still contains a non-empty `vuforiaLicenseKey`.

**Rohil in Unity:**
1. Open `Assets/Resources/VuforiaConfiguration.asset`, clear the **App License Key** field, tick **Delayed Initialization**.
2. Create `Assets/Resources/VuforiaLicense.local.txt` and paste the **new** key.
3. Add `VuforiaLicenseLoader` to `ARSystems`.
4. Select `ARSystems` > `ProgressManager` > `Allowed Teams`: delete all participant names. (Phase 2 replaces login with a loaded team list.)
5. Run **AR-Hunt > Check Secrets**. Press Play: the camera must still start.

**Cleaning git history (Rohil decides and runs; this rewrites history and needs a force push):**
```bash
pip install git-filter-repo
git filter-repo --path Assets/Resources/VuforiaConfiguration.asset --invert-paths --force   # only if you accept losing that file's history
# Then re-add the cleaned asset, commit, and:
git push --force-with-lease origin main
```
Claude Code only prints these; it never runs them. Rotating the key (step 1) is the real fix; history cleaning is optional.

### Step 0.3: Delete leftovers and rename the scene
**Claude Code:**
1. Delete `Assets/_Recovery/` (folder, both scenes, all `.meta`), `Assets/Scenes/UI.unity` and its `.meta`.
2. Delete `Assets/TutorialInfo/` and `Assets/Readme.asset` (+ `.meta`) (template leftovers).
3. Rename `Assets/Scenes/Location - 1.unity` to `Assets/Scenes/Main.unity` **with its `.meta`** (keep the GUID).
4. Edit `ProjectSettings/EditorBuildSettings.asset`: one entry only, `Assets/Scenes/Main.unity`, same GUID `917f8f67a224796f18e826dad6f167f8`, enabled. Remove the `SampleScene` entry.

**Rohil in Unity:** reopen the project, open `Main.unity`, press Play, confirm the Console matches the baseline (no new errors).

**Checkpoint git (example Claude Code must print with real paths):**
```bash
git status
git add .gitignore LOGBOOK.md docs/ Assets/Scripts/Core/VuforiaLicenseLoader.cs* Assets/Scripts/Editor/SecretsCheck.cs* Assets/Resources/VuforiaConfiguration.asset ProjectSettings/EditorBuildSettings.asset Assets/Scenes/
git add -u Assets/_Recovery Assets/TutorialInfo Assets/Readme.asset Assets/Readme.asset.meta
git commit -m "0.3: remove leftovers, rename scene to Main, load Vuforia key from ignored file"
git push -u origin rework/phase-0-safety
```

---

## PHASE 1: Tracking

**Goal:** the camera feed never goes black, and scanning finds the right target every time it is visibly tracked.
**Branches:** one per step, created by Claude Code from `main` (Rule 1).

### Step 1.1: Fix script names and isolate debug tools (B7, B17)
**Claude Code:**
1. Rename with `.meta` (GUID kept):
   - `Assets/Scripts/ScoreAndRiddleManager.cs` to `Assets/Scripts/ScoreManager.cs`
   - `Assets/Scripts/HuntScore System.cs` to `Assets/Scripts/HuntScoreSystem.cs`
   - `Assets/Scripts/ARStatusDebuggerARStatusDebugger.cs` to `Assets/Scripts/Dev/ARStatusDebugger.cs`
   - `Assets/Scripts/TransformDebugger.cs` to `Assets/Scripts/Dev/TransformDebugger.cs`
2. Wrap both Dev scripts' bodies in `#if UNITY_EDITOR || DEVELOPMENT_BUILD`. In `ARStatusDebugger.Update`, null-check `augmentedCube` before reading its transform (current code throws).
3. Print the `git mv` commands for Rohil so history follows the files:
   ```bash
   git mv "Assets/Scripts/HuntScore System.cs" Assets/Scripts/HuntScoreSystem.cs
   git mv "Assets/Scripts/HuntScore System.cs.meta" Assets/Scripts/HuntScoreSystem.cs.meta
   # ...same for the others
   ```
   (If Claude Code already renamed them on disk, git detects the rename on `git add -A <paths>`; tell Rohil which.)

**Verify:** Play mode. No "Missing Script" on `MainMenuCanvas` or `ARSystems`. Console has no new errors.

### Step 1.2: One camera owner, event-based scanning, clean button events (B1, B11, B23, B24, B25)
**Claude Code:**
0. Create `Assets/Scripts/AR/ARSessionController.cs`, the **only** code allowed to change camera state:
   - `public void SetRunning(bool running)`, `public bool IsRunning { get; }`, `event Action<bool> RunningChanged`.
   - Keep the `ARCamera` GameObject **active** at all times. Pause by turning the `VuforiaBehaviour` component off and on (`VuforiaBehaviour.Instance.enabled = running`). Before writing, read the Vuforia 11.4.4 package source in `Library/PackageCache/com.ptc.vuforia.engine*`: if `VuforiaApplication.Instance` has a `Pause(bool)` method, prefer it and log that choice. Pick one method and use only that one.
   - If Vuforia is not initialised yet (delayed init from Step 0.2), `SetRunning(true)` waits for `VuforiaApplication.Instance.OnVuforiaStarted` (check the exact event name in the package) before reporting running.
   - While paused, clear `TargetRegistry` so stale "tracked" targets cannot match after resuming.
   - Start paused.
   - Temporary for Phase 1: public `EnterZoneView()` (resume, hide map, show scan button) and `ExitToMap()` (pause, close riddle popup, hide scan button, show map). Phase 2 replaces these with `GameState.StateChanged`.
1. Create `Assets/Scripts/AR/TargetRegistry.cs`:
   - Serialized list of `ObserverBehaviour` (filled by an Editor button "Collect targets in scene", which is allowed to use `FindObjectsByType` because it runs in the Editor only).
   - Subscribes to `OnTargetStatusChanged` in `OnEnable`, unsubscribes in `OnDisable`.
   - Keeps `Dictionary<string, TrackedInfo>` of targets whose `Status` is `TRACKED` or `EXTENDED_TRACKED`, with `StatusInfo`, the last-seen time and the transform.
   - Public API:
     ```csharp
     public bool TryGetBestTarget(out ObserverBehaviour target); // prefer TRACKED over EXTENDED_TRACKED, then most recent, then closest to screen centre
     public event Action<ObserverBehaviour, TargetStatus> TargetStatusChanged;
     public bool IsAnyTargetTracked { get; }
     ```
   - Ignore `DevicePoseBehaviour`.
   - Treat `EXTENDED_TRACKED` as valid only if it was `TRACKED` within the last 2 seconds (stops stale matches).
2. Create `Assets/Scripts/AR/ScanController.cs`:
   - Uses `TargetRegistry`, not `FindObjectsOfType`.
   - `public void Scan()` returns a result enum: `Matched`, `NoRiddleForTarget`, `NothingTracked`, and raises `event Action<ScanResult, string targetName>`.
   - For now, looks up riddles through the existing `ARGameManager.Instance.TryGetRiddleForTarget` and opens `RiddleUIManager.Instance.OpenRiddlePopup`, exactly like the old scanner. (Phase 2 swaps the data source.)
   - Writes status to its own `TMP_Text`/`Text` field `scanStatusText` (not `Txt_Feedback`).
3. Delete every `arCamera.SetActive(...)` line in `HuntScoreSystem.cs` and `LocationRiddleManager.cs`, and remove their `arCamera` fields. `LocationRiddleManager.CheckPlayerAnswer` calls `ARSessionController.ExitToMap()` instead.
4. Remove `ActiveObjectScanner.cs` (+ `.meta`) after `ScanController` replaces it. `ScanController` opens the riddle popup **only** on `Matched`.

**Rohil in Unity (exact clicks):**
1. On `ARSystems`: remove `ActiveObjectScanner`; add `ARSessionController`, `TargetRegistry` (click **Collect targets in scene**) and `ScanController` (drag `TargetRegistry` into it).
2. `Btn_ScanObject` > On Click: delete **both** events (the scanner and `RiddlePopupPanel.SetActive`). Add one: `ARSystems` > `ScanController.Scan`.
3. Every zone button (`Btn_Nehru`, `Btn_CDC`, `Btn_Cafe`, `Btn_Acdemic`, `Btn_Delhi`, `Btn_Fountain`, `Btn_Final`): delete the `MapPanel.SetActive`, `Btn_ScanObject.SetActive` and `ARCamera.SetActive` events. Keep `SwitchLocationZone` and add `ARSystems` > `ARSessionController.EnterZoneView`.
4. `Btn_BackToMap` > On Click: delete **all four** events. Add one: `ARSessionController.ExitToMap`.
5. `RiddlePopupPanel/Btn_SubmitAnswer` > On Click: delete the `CheckPlayerAnswer` event (the code listener in `RiddleUIManager` already handles it). Leave `MasterRiddlePannel/Btn_SubmitAnswer` as it is.
6. Make sure `ARCamera` is **active** in the Hierarchy.
7. `Assets/Resources/VuforiaConfiguration.asset`: **Max Simultaneous Tracked Images** = `2`.

**Verify on a phone:** on the map the camera is paused (no camera light/indicator after a few seconds). Enter a zone, go back, enter again, 5 times: the feed appears every time within about 2 s. Tap Scan with nothing in view: a message appears and **no** popup opens. Back to Map: no popup over the map, no scan button. Point at `Cafe_1`: Scan opens its riddle.

### Step 1.3: Correct zone wiring for now (B2, B3 part 1)
**Claude Code:**
1. In `ARGameManager.Start`, remove `SwitchLocationZone("TestZone")`. Instead do nothing; the active zone is set by the map button. Log a warning if `Scan` runs while `currentActiveZone` is empty, and show "Pick a zone on the map first" in `scanStatusText`.
2. In `SwitchLocationZone`, compare zone names case-insensitively and log the list of valid zone names when a name is not found.
3. Add Editor validator `Assets/Scripts/Editor/ZoneWiringCheck.cs` (menu **AR-Hunt > Validate Zones**) that, for the open scene, lists: every Button whose persistent `SwitchLocationZone` string argument does not match a zone in `ARGameManager.allLocationZones`; every zone without a button.

**Rohil in Unity:**
1. `Btn_Fountain` > On Click > `SwitchLocationZone` argument: change `Fountian` to `Fountain`.
2. `Btn_Cafe` > On Click: add `Btn_ScanObject` > `GameObject.SetActive` (ticked), same as the other buttons.
3. Run **AR-Hunt > Validate Zones**. Expected remaining warnings: `Chota_mandir` has no button, `Btn_Final` has no zone. These are fixed in Phase 2.

**Verify:** each zone button, then Scan on one of its targets opens that zone's riddle.

### Step 1.4: Align target names with riddles (B6)
**Decision needed from Rohil before this step (Claude Code must ask):**
- For `Delhi_5`, `Fountain_4`, `Fountain_5`, `Nehru_5`: (a) Rohil will photograph and add these targets, or (b) remove these riddles for now.
- `Chota_mandir_5` exists in the database: write a riddle for it, or remove the target?

**Rohil in Vuforia Target Manager:**
1. Rename target `Chota_madir_3` to `Chota_mandir_3` (or delete and re-upload with the right name).
2. Add or remove targets per the decision above. Download the database for Unity Editor and import it, replacing `Augmented_CyberQuest`.

**Claude Code:**
1. Write an Editor validator `Assets/Scripts/Editor/TargetDatabaseCheck.cs` (menu **AR-Hunt > Validate Targets**) that parses `Assets/StreamingAssets/Vuforia/*.xml` for `ImageTarget name="..."` and `Assets/Editor/Vuforia/CampusDatabase/authoringinfo.xml` for `ModelTarget name="..."`, then compares against every riddle `targetId` in the scene. Report: riddle without target, target without riddle, scene `ImageTargetBehaviour` whose target name is not in the database.
2. Treat the Model Target `Nehru` as the riddle id `Nehru` (keep the existing riddle id `Nehru`; do not rename it to `Nehru_1`, because the Model Target name is baked into the database). Record this in the logbook as a locked decision.

**Verify:** **AR-Hunt > Validate Targets** reports zero mismatches, or only the ones Rohil chose to keep and listed in the logbook.

### Step 1.5: Make the Nehru Model Target lock on (B12)
**Rohil in Model Target Generator 11.4 (Windows or a Windows VM):**
1. Open the Nehru model. Confirm units are **metres** and the size matches the real statue (current bbox is about 0.37 m wide x 0.99 m tall; if the real statue is bigger, rescale).
2. Add 2 to 3 guide views: front, front-left 45°, front-right 45°, at the distance a player will stand. Or create an **Advanced** (360°/trained) Model Target if your licence allows training.
3. Generate, import the new `CampusDatabase` into Unity.

**Claude Code:**
1. In `TargetRegistry`, expose `OnModelTargetGuideNeeded` when the Model Target is the active zone's target and nothing is tracked for 5 seconds, so Phase 3 can show "Line up the outline".
2. Confirm in the scene YAML (read only) that `ModelTarget` uses `CampusDatabase.xml` and tell Rohil if the Guide View mode is off.

**Rohil in Unity:** `ModelTarget` > Model Target Behaviour: Guide View Mode = **Guide View 2D**, set the guide view you want. Add `DefaultObserverEventHandler` (already there) and leave it.

**Verify on site:** the Nehru target locks within about 5 s from each guide view; Scan opens its riddle.

**Phase 1 checkpoint:** print git commands for all Phase 1 files and ask Rohil to open a PR from `rework/phase-1-tracking` himself.

---

## PHASE 2: Game flow

**Goal:** a full hunt plays end to end with one source of truth, no double scoring and save/resume.
**Branches:** one per step, created by Claude Code from `main` (Rule 1).

### Data contract (Claude Code builds exactly this)
```csharp
namespace ARHunt.Data {
  [Serializable] public class TargetRiddle {
    public string targetId;          // must exist in a Vuforia database
    public string title;
    [TextArea(3,8)] public string text;
    public string[] acceptedAnswers; // first = canonical answer shown to admins
    public GameObject rewardPrefab;
    public Vector3 rewardLocalOffset = new Vector3(0f, 0.25f, 0f); // per target; Nehru needs about y = 1.1
    public float rewardScale = 0.2f;
    public int points = 10;
  }
  [Serializable] public class Zone {
    public string id;                // e.g. "Chota_mandir"; matches the target prefix
    public string displayName;       // e.g. "Chhota Mandir"
    public Sprite background;
    public List<TargetRiddle> riddles;
    [TextArea(3,8)] public string masterRiddleText;
    public string[] masterAcceptedAnswers;
    public int requiredSolves = -1;  // -1 = all riddles in the zone
    public int masterPoints = 20;
    public bool isFinal;             // exactly one zone has this; always played last
  }
  [CreateAssetMenu(menuName="AR-Hunt/Zone Database")]
  public class ZoneDatabase : ScriptableObject {
    public List<Zone> zones;
    public bool randomiseOrder = true; // applies to non-final zones only
    public Zone FinalZone { get; }
    public bool TryGetRiddle(string zoneId, string targetId, out TargetRiddle r);
  }
}
```
Answer matching (`ARHunt.Core.AnswerMatcher.IsMatch(input, accepted[])`): trim, lower-case (invariant), remove spaces, hyphens and dots, then compare to each accepted answer normalised the same way. So `17 m`, `17m`, `17` all match if `17` and `17m` are listed.

### Step 2.1: Migrate riddle data into a ZoneDatabase asset (B5, B18, B22)
**Claude Code:**
1. Create the data classes above in `Assets/Scripts/Data/`.
2. Create Editor menu **AR-Hunt > Migrate Riddles to ZoneDatabase** (`Assets/Scripts/Editor/RiddleMigration.cs`) that reads the open scene's `ARGameManager.allLocationZones` and `LocationRiddleManager.allRiddles` and writes `Assets/Data/ZoneDatabase.asset`:
   - Copy every target riddle; `acceptedAnswers = { correctAnswer }`.
   - Match master riddles by zone id case-insensitively, with the alias map `{"Chhota": "Chota_mandir"}`.
   - Copy the background sprite currently on `LocationUIManager` (all are the same now; Rohil sets real ones).
   - Log every zone with a missing master riddle or empty answer.
3. Add `AnswerMatcher` plus an Edit Mode test `Assets/Tests/EditMode/AnswerMatcherTests.cs` (asmdef included) covering case, spaces, `17m`/`17`, `Bloom filter`/`bloomfilter`.

**Rohil in Unity, then in the asset:**
1. Run the migration. Open `Assets/Data/ZoneDatabase.asset`.
2. Fill the empty master answer for `Chota_mandir`.
3. Check the flagged content (B22): `CDC_4` answer `Email` (riddle describes occlusion), `CDC_5` answer `Folder` (riddle describes tracking/anchors), `Cafe_5` title `Rddle - 5`. Fix what is wrong.
4. Add extra accepted answers where useful (for example `ZKP`, `Zero knowledge proof`; `17`, `17m`).
5. Set a background sprite per zone.
6. Add the **Final** zone: `id = Final`, `isFinal = true`, its targets (upload them to the Vuforia database first, named `Final_1`, `Final_2`, ...), riddles and master riddle. Until the content exists, Claude Code's validator reports it as missing and Final shows "Coming soon" on the map; it must not block the other zones.
7. For the `Nehru` riddle set `rewardLocalOffset` above the statue (start at `y = 1.1`) and tune it on site with the Dev sliders.

**Verify:** Test Runner > Edit Mode > all `AnswerMatcherTests` pass. The asset has 7 random zones plus 1 Final zone, each with a master riddle and answer. **AR-Hunt > Validate Targets** shows every riddle has a database target.

### Step 2.2: One GameState, one score (B8, B9)
**Claude Code:**
1. Create `Assets/Scripts/Core/GameState.cs` (plain MonoBehaviour on `ARSystems`, no `DontDestroyOnLoad`):
   - States: `Login`, `Map`, `Scanning`, `Riddle`, `MasterRiddle`, `Victory`. `event Action<GameStateId> StateChanged`.
   - Fields: `teamName`, `score`, `elapsedSeconds`, `zoneOrder` (shuffled non-final zone ids, then the Final id last, built once at login and saved), `currentZoneIndex`, `HashSet<string> solvedTargetIds`, `HashSet<string> solvedZoneIds`.
   - `bool TrySubmitTargetAnswer(TargetRiddle r, string input)`: if `r.targetId` already solved, return false with reason `AlreadySolved`; on a match add points once, add to `solvedTargetIds`, spawn the reward once under the target transform using `rewardLocalOffset` and `rewardScale` (keep a dictionary of spawned rewards per target), and open the master riddle when the count of **distinct solved targets in this zone** reaches `requiredSolves` (`-1` = number of riddles in the zone; the validator guarantees each has a target).
   - `bool TrySubmitMasterAnswer(string input)`: on a match add `masterPoints`, mark the zone solved, advance `currentZoneIndex`, go to `Map`; after the Final zone go to `Victory` and stop the timer.
   - `string CurrentZoneId`, `bool IsZoneUnlocked(string id)` (only the current zone), `bool IsFinalUnlocked` (all non-final zones solved).
   - Camera: `ARSessionController` subscribes to `StateChanged` and runs the camera only in `Scanning`, `Riddle` and `MasterRiddle`. Remove the temporary `EnterZoneView`/`ExitToMap` methods from Step 1.2 and their button events (give Rohil the list).
2. Update `ScanController` to look up riddles via `ZoneDatabase.TryGetRiddle(GameState.CurrentZoneId, targetName, ...)`. If the target belongs to another zone, show "This target belongs to <zone>". If it is already solved, show "Already solved".
3. Delete `ScoreManager.cs`, `HuntScoreSystem.cs`, `LocationUIManager.cs`, `LocationRiddleManager.cs`, `ARGameManager.cs` (+ `.meta`) once nothing references them. Strip the score, zone and master-riddle logic from `ProgressManager` and `RiddleUIManager`, or delete them if `GameState` and temporary adapters cover everything. Keep the UI working with temporary adapters (`RiddleUIManager` calls `GameState.TrySubmitTargetAnswer`) until Phase 3 replaces the UI.

**Rohil in Unity:**
1. Add `GameState` to `ARSystems`; drag `ZoneDatabase.asset` into it and into `ScanController`.
2. Remove the deleted components from `MainMenuCanvas` (they will show as Missing until removed).
3. `Btn_SubmitAnswer` (master riddle panel) > On Click: point to `GameState.TrySubmitMasterAnswer` via the adapter Claude Code names.

**Verify:** Edit Mode test `GameStateTests` (Claude Code writes it): solving the same target twice scores once and does not count twice toward the master riddle; solving all targets opens the master riddle; master riddle advances to the next zone; Final stays locked until every other zone is solved; solving Final reaches Victory; the zone order is the same after save and reload.

### Step 2.3: Map driven by data (B3 part 2, B4)
**Claude Code:**
1. Create `Assets/Scripts/UI/MapController.cs`: builds one button per zone from `ZoneDatabase` into a `layoutRoot` using a `zoneButtonPrefab`, shows locked/unlocked/solved states from `GameState`, and on tap calls `GameState.EnterZone(id)` (which sets state to `Scanning`). No string arguments in Inspector events.
2. `GameState.EnterZone` sets the background sprite and shows the scan HUD. `Back` returns to `Map` without touching the camera.

**Rohil in Unity:**
1. Create a simple zone button prefab (Button + label + lock icon). Claude Code lists the exact child names it expects.
2. Delete the old `Btn_Nehru`, `Btn_CDC`, `Btn_Cafe`, `Btn_Acdemic`, `Btn_Delhi`, `Btn_Fountain`, `Btn_Final`. Final now comes from the `ZoneDatabase` entry with `isFinal = true`, shown last with a distinct style.
3. Add `MapController` to `MapPanel`, assign prefab and layout root.

**Verify:** **AR-Hunt > Validate Zones** (Claude Code updates it to check `ZoneDatabase` instead of buttons) is clean. All 7 zones appear including `Chota_mandir`, plus Final at the end. Only the current zone is tappable; Final is locked until the other 7 are solved.

### Step 2.5: Write the new architecture file
**Claude Code:** write `docs/ARCHITECTURE.md` describing the code as it now is: scene hierarchy, states and transitions (a Mermaid state diagram), the camera rule, the data contract, scan flow, scoring rules, save format, validators, and the "only 2 identifier touchpoints" rule (Vuforia target name and `ZoneDatabase`). Mark `ar_scavenger_hunt_architecture.md` as superseded at its top (Rohil can delete it). Phase 3 updates the UI section.
**Verify:** every class and menu item named in the file exists in the repo (Claude Code checks with grep and lists the result).

### Step 2.4: Login, timer, save and resume (B13)
**Claude Code:**
1. `Assets/Scripts/Core/ProgressStore.cs`: save `GameState` as JSON in `PlayerPrefs["arhunt.progress.v1"]` on every state change and in `OnApplicationPause(true)` / `OnApplicationQuit`. Load on start; if a saved team exists, skip login and go to `Map`. Add `ResetProgress()` behind a hidden admin gesture (long-press the title for 3 s, then confirm).
2. Timer: accumulate `elapsedSeconds` only while not paused; store it in the save.
3. Login: read allowed team names from `Assets/StreamingAssets/teams.txt` (one per line, case-insensitive). Add `Assets/StreamingAssets/teams.txt` to `.gitignore` and commit `teams.example.txt` with `TeamAlpha` and `TechSquad`. On Android, read StreamingAssets with `UnityWebRequest` (they are inside the APK). If the file is missing, accept any non-empty name and log a warning.
4. Remove the fake leaderboard. Show only "Your score".

**Verify:** log in, solve one target, kill the app from recents, reopen: same team, score, solved targets and roughly the same time.

**Phase 2 checkpoint:** print git commands, including deletions (`git add -u Assets/Scripts`).

---

## PHASE 3: UI rework

**Goal:** a clean portrait UI where exactly one screen shows at a time, safe on notches and with the keyboard open, and no debug UI in release.
**Branches:** one per step, created by Claude Code from `main` (Rule 1).

**Before Claude Code starts:** Rohil shares the Figma frames (or says "propose a layout"). Screens: Login, Map, Scan HUD, Riddle dialog, Master riddle dialog, Victory, Admin reset confirm. If no Figma, Claude Code proposes a layout in text and waits for approval.

### Step 3.1: Screen structure and orientation (B14, B15)
**Rohil in Unity:**
1. Player Settings > Resolution and Presentation: **Default Orientation = Portrait**. Untick the other orientations.
2. Under one `UIRoot` create three canvases (Screen Space Overlay, Canvas Scaler: Scale With Screen Size 1080x1920, match 0.5): `Canvas_Screens` (sort 10), `Canvas_HUD` (sort 20), `Canvas_Dialogs` (sort 30). Move the panels: Login, Map, Victory into Screens; Scan HUD into HUD; Riddle and Master riddle into Dialogs.

**Claude Code:**
1. `Assets/Scripts/UI/UIManager.cs`: listens to `GameState.StateChanged` and shows exactly the panels for that state (table in code: Login → LoginScreen; Map → MapScreen; Scanning → HUD; Riddle → HUD + RiddleDialog; MasterRiddle → MasterDialog; Victory → VictoryScreen). Uses `CanvasGroup` alpha + interactable + blocksRaycasts, not `SetActive`, for panels that animate.
2. Remove every remaining panel `SetActive` call from other scripts. Give Rohil the list of buttons whose Inspector events must be cleared, and the single method each should call instead.
3. `SafeArea.cs`: fits a RectTransform to `Screen.safeArea`, updates on change.

**Verify:** run through every state in Play mode with the Device Simulator (a notched phone); only one screen shows; nothing sits under the notch.

### Step 3.2: TextMeshPro and separate message fields (B10, B16)
**Rohil:** Window > TextMeshPro > Import TMP Essential Resources (only Essentials, not Examples).
**Claude Code:**
1. Switch every UI script to `TMP_Text` and `TMP_InputField`.
2. Separate fields: `loginErrorText`, `scanStatusText`, `riddleFeedbackText`, `masterFeedbackText`, `victoryDetailsText`, `scoreText`, `timerText`. No field is shared.
3. Give Rohil an Editor helper **AR-Hunt > Report Legacy UI** that lists every remaining `UnityEngine.UI.Text`/`InputField` in the scene so he can replace them.

**Verify:** **Report Legacy UI** lists nothing; every message appears in its own place.

### Step 3.3: Scan HUD and riddle dialogs
**Claude Code:**
1. Scan HUD: reticle, tracking chip (`Searching…` / `Locked: <target>` from `TargetRegistry`, debounced by 0.5 s so it does not flicker), Scan button **always enabled** (never toggled by found/lost events), hint "Line up the outline" for the Nehru Model Target (from step 1.5), zone name, score, timer, Back.
2. Riddle dialog: title, scrollable text, answer field, Submit, Close. Submit on keyboard Done. Feedback: correct (green, then auto-close after 2 s via coroutine), wrong (red, shake), already solved.
3. Keyboard: when `TouchScreenKeyboard.visible`, move the dialog up by the keyboard height (`TouchScreenKeyboard.area` where available; otherwise a fixed 40% of screen height on Android).
4. Tap targets at least 48 dp (about 130 px at 1080 wide).

**Verify on a phone:** the answer field stays visible while typing; scan button state matches tracking.

### Step 3.4: Remove debug UI from release (B17)
**Claude Code:** `Assets/Scripts/Dev/DevTools.cs` creates the slider panel and status overlay at runtime only in `UNITY_EDITOR || DEVELOPMENT_BUILD`, toggled by a 4-finger tap.
**Rohil:** delete `Slider_X/Y/Z`, `Text_X/Y/Z`, `StatusText` and the old debug objects from the scene.
**Verify:** a non-development build shows no debug UI; a development build shows it after a 4-finger tap.

**Phase 3 checkpoint:** git commands; ask Rohil to attach screenshots of each screen to the PR.

---

## PHASE 4: Size and build

**Goal:** a release `.aab` that is measurably smaller, with correct identity and SDK levels.
**Branches:** one per step, created by Claude Code from `main` (Rule 1).

### Step 4.1: Remove unused packages and content (B21)
**Claude Code edits `Packages/manifest.json`, removing:**
`com.unity.purchasing`, `com.unity.visualscripting`, `com.unity.timeline`, `com.unity.ai.navigation`, `com.unity.multiplayer.center`, `com.unity.collab-proxy`, `com.unity.sdk.linux-arm64`, `com.unity.sdk.linux-x86_64`, `com.unity.toolchain.linux-x86_64-linux`, and modules `ai`, `cloth`, `terrain`, `terrainphysics`, `tilemap`, `vehicles`, `wind`, `umbra`, `unityanalytics`, `vr`, `video`, `physics2d`, `accessibility`, `director` (only if Timeline is gone), `unitywebrequestassetbundle`, `unitywebrequestaudio`, `unitywebrequestwww`.
**Keep:** Vuforia, URP, uGUI, Input System, test-framework, ide packages, `androidjni`, `xr` (Vuforia may need it), `physics`, `imageconversion`, `jsonserialize`, `unitywebrequest`, `unitywebrequesttexture`, `ui`, `uielements`, `imgui`, `audio`, `animation`, `particlesystem` (only if rewards use it).
**Also delete:** `Assets/Resources/BillingMode.json` (+ `.meta`), `Assets/TextMesh Pro/Examples & Extras/` (+ `.meta`), `Assets/Settings/PC_RPAsset.asset`, `PC_Renderer.asset`, `SampleSceneProfile.asset` (+ `.meta`) if nothing references them (Claude Code checks GUID references first with grep).
**Rule:** remove in two batches; Rohil reopens Unity and checks the Console after each batch. If anything breaks, restore that one package.

### Step 4.2: Render and texture settings
**Rohil in Unity (Claude Code may edit the asset YAML if Rohil prefers):**
- `Mobile_RPAsset`: HDR off, MSAA 2x, Render Scale 0.8 (keep), Shadow Distance 15, Cascades 1, Main Light Shadowmap 1024 (or shadows off if rewards do not need them), Additional Lights off.
- Quality settings: only the Mobile level for Android.
- Textures: Android override ASTC 6x6 for UI, max size 1024 unless the image needs more. Mesh compression Medium on models.

### Step 4.3: Player settings and build (B19)
**Rohil in Player Settings (Android):**
- Company name and Product name: real values. Package name: `com.<company>.arhunt` (Rohil chooses).
- Version `1.0.0`, Bundle Version Code `1`.
- Min API level: the lowest your test phones need **and** Vuforia 11.4 supports (check "Vuforia Engine Supported Versions"). Not 35.
- Target API level: Automatic (highest installed), which must meet Google Play's current requirement.
- Scripting Backend IL2CPP, Target Architectures **ARM64 only**, Managed Stripping Level **High** (if Vuforia breaks, use Medium and add a `link.xml` that Claude Code writes).
- Splash screen: off if your Unity plan allows.
- Publishing: create a keystore (Rohil keeps it outside the repo; add `*.keystore`, `*.jks` to `.gitignore`), Minify Release on, **Build App Bundle (.aab)** on for release.

**Claude Code:** add `link.xml` preserving Vuforia assemblies if stripping removes them; update `.gitignore`; update `docs/BASELINE.md` with a "Size after" table.
**Verify:** build a development APK and a release AAB. Record sizes before and after each of 4.1, 4.2, 4.3 in `docs/BASELINE.md`.

---

## PHASE 5: Test and release

**Branches:** one per step, created by Claude Code from `main` (Rule 1).

### Step 5.1: Test plan and logcat tooling
**Claude Code:**
1. Write `docs/TEST_PLAN.md` with this matrix and a pass/fail column per phone (low, mid, high-end Android):
   - Fresh install, camera permission allowed / denied (show a clear message and a Settings button).
   - Login valid / invalid / missing `teams.txt`.
   - Each zone end to end on site, indoor and outdoor light.
   - Wrong answer, answer with different case/spaces, repeat scan of a solved target.
   - Tracking lost mid-scan, then regained.
   - App sent to background during a riddle; app killed and reopened.
   - Android back button on every screen (define: back = close dialog, else go to Map, else ask to quit).
   - Low battery / thermal: 20 minutes continuous scanning, no crash, FPS above 25.
2. Write `tools/logcat.sh` (Rohil runs it):
   ```bash
   adb logcat -c && adb logcat -v time Unity:V Vuforia:V AndroidRuntime:E *:S | tee logcat_$(date +%Y%m%d_%H%M).txt
   ```

### Step 5.2: Fix pass
Rohil runs the plan and pastes failures and logcat excerpts. Claude Code fixes them one per step (Rule 2), each with its own logbook entry and git commands.

### Step 5.3: Release candidate (Rohil only)
```bash
git switch main && git pull
git tag v1.0.0-rc1
git push origin v1.0.0-rc1
```
Upload the `.aab` to Google Play internal testing (or share the APK for the event).

---

## Target architecture after the rework
- **Scene:** `Main.unity` only. `ARCamera` (GameObject always active; Vuforia paused outside zones by `ARSessionController`), `Targets` root (ImageTargets + ModelTarget), `ARSystems` (GameState, ARSessionController, TargetRegistry, ScanController, ProgressStore, VuforiaLicenseLoader), `UIRoot` (Canvas_Screens, Canvas_HUD, Canvas_Dialogs).
- **Flow:** Login → Map → random zones (Scanning ⇄ Riddle → MasterRiddle → Map) → Final zone → Victory.
- **Data:** `Assets/Data/ZoneDatabase.asset`, `StreamingAssets/teams.txt` (not committed), `Resources/VuforiaLicense.local.txt` (not committed).
- **Scripts:** Core (`GameState`, `AnswerMatcher`, `ProgressStore`, `VuforiaLicenseLoader`), AR (`ARSessionController`, `TargetRegistry`, `ScanController`), UI (`UIManager`, `MapController`, `RiddleDialog`, `MasterRiddleDialog`, `ScanHud`, `SafeArea`), Data (`ZoneDatabase` and classes), Dev (`DevTools`, `ARStatusDebugger`, `TransformDebugger`), Editor (validators and migration), Tests (EditMode).

## Open questions (Claude Code: ask Rohil when a step reaches one)
1. Lowest Android version and test phones (Phase 4.3).
2. Missing targets `Delhi_5`, `Fountain_4`, `Fountain_5`, `Nehru_5` and extra `Chota_mandir_5`: add or remove (Phase 1.4).
3. Correct answers for `CDC_4` and `CDC_5` (Phase 2.1).
4. Real shared leaderboard later, or local score only (out of scope for this rework unless Rohil adds it).
5. Figma screens ready, or Claude Code proposes the layout (Phase 3).
6. Final zone content: which physical location, its targets, riddles and master riddle (Step 2.1).

Decided by Rohil (do not re-ask): camera paused outside zones; random zone order followed by one fixed Final zone.
