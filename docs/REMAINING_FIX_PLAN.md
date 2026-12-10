# AR-Hunt: remaining technical fix plan

Written 2026-12-10 after reviewing the whole rework against both plans: `AR-HUNT-REWORK-GUIDE.md` (Phases 0–5) and `docs/PLAN_STEP_B.md` (B1–B6).
**Technical work only.** Content (clue texts, answers, team names, the Final zone's riddles) is in `docs/HANDOVER.md`.

## How to use this file

For each step, paste into Claude Code:
> Read `AR-HUNT-REWORK-GUIDE.md` (Fixed Context), `LOGBOOK.md` and `docs/REMAINING_FIX_PLAN.md`. Do **Step Fx** only, then stop at its checkpoint.

The working rules still apply:
- **Git:** one GitHub issue, one branch `step/Fx-<name>`, one PR that is squash-merged. No AI attribution in commits, PRs or issues. Close an issue only when its "Done when" is met; otherwise leave it open with a comment saying what's left.
- **Scene changes:** only through the Editor builders (`UiBuilder`, `CelebrationBuilder`, `ProjectSetup`) run in batch mode, never by hand.
- **Before every PR:** run **AR-Hunt > Run All Checks** and the Edit Mode tests, and build the APK with `BuildApk.DevelopmentBatch`. **Never stop a build:** a stopped build leaves `Assets/VuforiaLicense.cs` behind (delete it if that happens).
- **Phone testing:** APK to `apk/`, shared over Wi-Fi with `python3 -m http.server 8765 --bind <PC IP> --directory apk`.
- **After each step:** a logbook entry, then stop and ask before the next step.

## Where things stand (2026-12-10)

| Area | State |
|---|---|
| Branch `step/final-finish` (issue #34) | All work written, Unity compiles it, checks pass, 33/33 tests, **but nothing is committed or merged and the APK was never rebuilt**: screenshots, back button, admin reset, key in the local file, packages removed, ASTC textures, mobile URP, player settings (com.arhunt.campus, 1.0.0, min API 29, no splash, Medium stripping + link.xml), docs. |
| APK on the phone | The B6b rescan build (00:25), **without** the final-branch features. |
| Open issues | #3, #4, #5, #11, #13, #15, #17, #22–#26, #31, #34 |
| Reported broken | **Screenshots don't work** (Rohil, 2026-12-10). |
| New request | A **rules guide** shown when a new team opens the app. |

## Order

| Step | What | Who | Blocks |
|---|---|---|---|
| F0 | Land the final branch (#34) | Claude Code + Rohil (phone) | everything else |
| F1 | Fix screenshots | Claude Code + Rohil (phone) | F0 |
| F2 | "How to play" rules guide for new teams | Claude Code | F0 |
| F3 | Device verification: start-up, camera, tracking | Rohil (phone) + Claude Code fixes | F0 |
| F4 | Device pass: text sizes, notch, keyboard (B5) | Rohil (screenshots) + Claude Code | F2 |
| F5 | Vuforia key rotation | Rohil (portal) + Claude Code check | F0 |
| F6 | Vuforia database clean-up | Rohil (Target Manager) + Claude Code | — |
| F7 | Nehru Model Target rebuild | Rohil (Windows) + Claude Code | — |
| F8 | Size, clean-up and release build | Claude Code + Rohil (keystore) | F1–F4 |
| F9 | Test-plan run, fix pass, release candidate | Rohil + Claude Code | all |

---

## F0: Land the final branch (issue #34)

**Why:** the biggest batch of fixes exists only as uncommitted files. Nothing after this can be tested on a phone until it's built and merged.

**Claude Code**
1. Check the state first: `git status` on `step/final-finish`; make sure no other session is editing the repo (this plan was written in a forked session); delete any `Assets/VuforiaLicense.cs`; check `Assets/Resources/VuforiaLicense.local.txt` exists.
2. Rerun `BatchChecks.Run` and the Edit Mode tests. Expected: Check Secrets PASS; only content items in Validate Zones / Validate Targets; 33/33.
3. Build `BuildApk.DevelopmentBatch` and **let it finish**. Record the APK size.
4. Serve it over Wi-Fi for Rohil.

**Rohil on the phone** (the risky parts of this branch)
- [ ] The camera starts inside a zone. The key now comes from the local file through `VuforiaLicenseLoader` with Delayed Initialization. **If the feed is black, stop and report:** the debug block's "Vuforia init" line shows the error.
- [ ] Android Back: riddle → "You can't go back…"; zone → Map; Map → "Press back again to exit".
- [ ] Long-press THE MAP for 3 s → Reset dialog → RESET → Login.
- [ ] The map chip shows `GO x/y`.
- [ ] A 4-finger tap hides and shows the debug block.

**Claude Code, after a pass**
5. Commit (excluding `apk/`, `ui-preview/`, the key file and `PerformanceTestRun*`), PR "Closes #34", squash-merge.
6. Logbook entry for the final batch. Fill the "Size after" table in `docs/BASELINE.md` (before: 86–109 MB development APKs; after: the new number).
7. Close the issues that are complete, each with a one-line note: #5, #13, #15, #22, #23, #24. Leave #3, #4, #11, #17, #25, #26, #31 open until their own steps below.

**Done when:** `main` has the final batch, the APK works on the phone, and the logbook and BASELINE are updated.

---

## F1: Fix screenshots (issue #25, B4)

**Problem (Rohil, 2026-12-10):** the screenshot feature doesn't work.

**First, make sure the right build is being tested.** The camera button and SAVE PHOTO exist only in the F0 build. If the phone still has the 00:25 build there is no button at all. Check with F0's APK before debugging.

**Likely causes** (`Assets/Scripts/UI/ScreenshotService.cs`):
1. **The Java write fails silently.** `stream.Call("write", (sbyte[])(Array)png)` goes through JNI array conversion; an exception there ends in "Couldn't save the photo." with details only in logcat.
2. **The MediaStore insert is refused** or returns null on some phones (no `IS_PENDING` handling, the relative path, the MIME type).
3. **The capture is black or missing the camera image.** `ScreenCapture.CaptureScreenshotAsTexture` after `WaitForEndOfFrame` under URP with Vuforia's video background can return a frame without the camera feed on some devices.
4. **The toast never shows**, because the HUD photo button's `onClick` isn't wired. `UiBuilder` adds the listener through `UIController.hudPhotoButton`; check the reference.

**Claude Code**
1. Reproduce with Rohil: install the F0 APK, run `tools/logcat.sh`, tap the camera button in a zone and SAVE PHOTO on Victory, and collect the `[ScreenshotService]` lines and any `AndroidJavaException`.
2. Make saving robust:
   - Write the PNG to `Application.temporaryCachePath` first, so there's always a copy.
   - Save to the Gallery with the safe sequence:
     1. `ContentValues` with `IS_PENDING = 1`;
     2. insert;
     3. write the bytes through `openOutputStream` using a `java.io.FileOutputStream` copy of the temp file (avoids the byte-array conversion);
     4. update the row with `IS_PENDING = 0`.
   - Use `android.provider.MediaStore$Images$Media.EXTERNAL_CONTENT_URI` and the `Pictures/AR-Hunt` relative path. Catch `AndroidJavaException` and log `e.ToString()`.
   - Fallback on failure: keep the temp file and offer **Share** through a `FileProvider` URI. If adding a FileProvider needs a manifest entry, add it with a small `Assets/Plugins/Android/AndroidManifest.xml` merge, or use `MediaScannerConnection.scanFile` on a file in `Pictures/` instead. Pick one, log the choice and test it.
3. Capture: if the camera image is missing, use `ScreenCapture.CaptureScreenshotIntoRenderTexture` or a one-frame `Texture2D.ReadPixels` at end of frame, and test which keeps the AR camera image on the device.
4. Feedback:
   - a short white flash and a shutter "click" (optional);
   - the toast says exactly what happened: "Saved to Gallery › Pictures › AR-Hunt", or the reason it failed;
   - SHARE works.
5. Editor: keep saving to `persistentDataPath`. Add a test that hidden objects are restored after a capture (Play Mode test, or a `ScreenshotService` method that can be tested without the camera).

**Done when:** on Rohil's phone, a photo taken in a zone (camera image + AR plaque, no buttons) appears in the Gallery app under AR-Hunt; SAVE PHOTO on Victory works; SHARE opens the share sheet; logcat has no exceptions.

---

## F2: "How to play" rules guide for new teams (new issue)

**Request (Rohil, 2026-12-10):** when a new team opens the app, show a rules guide.

**Behaviour**
- Shown **automatically once per team**: right after a successful login when the save is new, before the Map. It is not shown again when the app resumes an existing team's progress. After the admin reset, the next team sees it again.
- Always available from a **"?" / HOW TO PLAY** button on the Map.
- Paged cards with NEXT / BACK and a page indicator (● ○ ○ ○); the last page has **LET'S GO** → Map. A team can't skip the first showing until the last page (SKIP is allowed only when it was opened from the Map).
- The camera stays off while it's open (it's not an in-zone state).

**Default rules text** (stored in an editable asset; Rohil can reword it later without code):
1. **Goal:** "Find the hidden signs around campus, solve their riddles and finish every zone as fast as you can. Highest score wins; time breaks ties."
2. **The Map:** "Only one zone is open at a time (GO). Walk there, then tap it. The other zones unlock one by one, and the Final zone comes last."
3. **Scanning:** "Point the camera at a sign until the line turns green ('Target in view'), then tap SCAN. Hold the phone steady, 30–60 cm away, in good light."
4. **Riddles:** "Type your answer and tap SUBMIT. Capital letters and spaces don't matter. You can't leave a riddle until you solve it."
5. **Clues:** "After a correct answer, point at the same sign again: a clue in AR tells you where the next sign is. Solve every sign in the zone to unlock its master riddle."
6. **Fair play:** "Don't move, cover or photograph signs for other teams. One phone per team. Show the Victory screen to the event admin at the end."

**Claude Code**
- Data: `Assets/Scripts/Data/RulesContent.cs` (ScriptableObject: a list of `{title, body}` pages); `Assets/Data/Rules.asset` with the text above; `GameState`/`UIController` reference it.
- Progress: `HuntProgress.rulesSeen` (bool). `GameState.Login` → new team → state `Map`, but the UI shows the rules first while `!rulesSeen`. `GameState.MarkRulesSeen()` saves. Resume skips it.
- UI: `UiBuilder` builds `RulesDialog` in `Canvas_Dialogs`: framed panel, page title (Cinzel 56), body (Liberation 42, scrolls), page dots, BACK / NEXT / LET'S GO, SKIP when opened from the Map. Plus a "?" button on the Map header. `UIController` handles paging. Back button: previous page, or close if opened from the Map.
- Preview: `UiPreview` renders pages 1 and 6.
- Tests: new login → `rulesSeen == false`; after `MarkRulesSeen` and a save/reload → true; `ResetProgress` → the next login sees the rules again.

**Done when:** a new login shows the rules, resuming doesn't, the Map "?" reopens them, the admin reset makes the next team see them, and the text is editable in `Assets/Data/Rules.asset`.

---

## F3: Device verification of start-up, camera and tracking (issues #11, #31)

Points never confirmed on a phone:

| Check | Expected | If it fails |
|---|---|---|
| Cold start → Login | No black screen, no "Vuforia init" error in the debug block | Logcat; check the loader / Delayed Initialization path; temporary fallback: put the key back in the config for testing, never commit it |
| On the Map | Camera light off after a few seconds | `ARSessionController` must disable `VuforiaBehaviour` on Map |
| Enter / leave a zone 5+ times | Feed returns within ~2 s every time | `OnVuforiaStarted` handling; consider `VuforiaApplication.Instance.IsRunning` polling |
| Solved sign: look away and back | Plaque hides when not tracked and reappears with confetti, never floating | `ARCelebration.IsTargetTracked` grace time; status filter |
| App killed during a zone, reopened | Map, same progress | `ProgressStore` |
| Camera permission denied | Banner with ALLOW / SETTINGS works | `AndroidSettings` |

**Claude Code:** fix each failure as its own small PR. Close #11 and #31's tracking part when all of these pass (#31 then waits only on content).

---

## F4: Device pass: text sizes, notch, keyboard (issue #26, B5)

**Rohil:** screenshots of every screen on the event phone(s): Login, rules pages, Map, HUD with the checklist, Riddle, CORRECT!, Master, Victory, Reset dialog, toast; one with the keyboard open in a riddle; one on a notch phone.

**Claude Code**
- Tune the type scale and positions in `UiBuilder` only, then rerun Build UI and `UiPreview`.
- `KeyboardLift`: check the answer field stays visible; use a fixed lift if `TouchScreenKeyboard.area` is 0 on that phone.
- `SafeArea`: nothing under the notch or the gesture bar.
- Long Hindi-transliterated riddles still fit; scrolling works.

**Done when:** Rohil confirms every screen reads well on the event phones.

---

## F5: Vuforia key rotation (issue #4)

**Rohil:** in the Vuforia portal, create a new license key and put it on the first line of `Assets/Resources/VuforiaLicense.local.txt`. Keep or replace the `ufo:` line (the portal shows whether a UFO key exists).

**Claude Code**
1. Build, and Rohil confirms the camera works with the new key.
2. **Check Secrets** PASS; `git log -p` shows no key in any new commit.
3. Rohil deletes the old key in the portal.
4. Optional, Rohil's decision: rewrite git history to remove the old key (`git filter-repo`, force push). Only Rohil runs this.

**Done when:** the new key works, the old key is deleted, Check Secrets passes → close #4.

---

## F6: Vuforia database clean-up (issue #15)

**Rohil (Target Manager):** rename `Chota_madir_3` → `Chota_mandir_3`; delete `Chota_mandir_5`, `Cafe_5`, `CDC_5`; download for Unity Editor and import.

**Claude Code (one-shot Editor method, then deleted):**
- re-pick `Chota_mandir_3` on its scene ImageTarget;
- remove the alias and the three `retiredTargets`;
- rerun Collect targets;
- run Validate Targets: zero problems, including the look-alike check.

**Done when:** Validate Targets is fully clean → close #15.

---

## F7: Nehru Model Target rebuild (issue #17)

**Rohil (Windows, Model Target Generator 11.4):**
- units in metres, real statue size;
- tracking mode **Default** (not Car);
- 2–3 guide views at the distance a player stands (front, ±45°), or an Advanced 360° target;
- generate, then import the new `CampusDatabase`.

**Claude Code**
- Editor method: set `ModelTarget` → Guide View Mode = Guide View 2D, pick the guide view, recollect targets. Guide-view images are created by the Vuforia Editor, which needs Windows/macOS; if the Linux Editor can't do it, Rohil sets that one field in Unity on Windows.
- Check the "Line up the statue with the outline" hint (`OnModelTargetGuideNeeded`) shows after 5 s.
- Tune the Nehru plaque offset (`rewardLocalOffset` y ≈ 1.0, scale 1.6) on site.

**Done when:** the statue locks within ~5 s from each guide view and the plaque sits above it → close #17.

---

## F8: Size, clean-up and release build (Phase 4 leftovers)

**Claude Code**
1. Remove unused assets after checking references (GUID search):
   - `Assets/Scripts/plan/` (old planning notes);
   - `Assets/Images/Untitled.jpg`;
   - unused Cinzel weights (only `Cinzel-Bold` is used);
   - `Assets/Material/*` if unreferenced;
   - `Assets/Editor/Migration/AddVuforiaEnginePackage.cs` only if Vuforia no longer needs it.
2. Quality settings: only the Mobile level for Android (`ProjectSetup`), checked against `GraphicsSettings`.
3. Try **High** managed stripping with `link.xml`. Keep Medium if Vuforia or TMP break on the device.
4. Release (non-development) build:
   - the debug block must not show;
   - no Unity splash;
   - add `BuildApk.Release` (APK) and `BuildApk.Bundle` (AAB) menu and batch methods.
5. **Rohil:** create the release keystore outside the repo (`*.keystore` / `*.jks` are git-ignored) and give its path. The passwords are typed by Rohil into Player Settings, never written into files or chat.
6. Record the sizes in `docs/BASELINE.md`: development APK, release APK, AAB, and the per-step savings.

**Done when:** a signed release APK/AAB installs and runs, sizes are recorded, nothing unused is left.

---

## F9: Test plan run, fix pass, release candidate (Phase 5)

1. **Rohil:** run `docs/TEST_PLAN.md` (27 checks) on 2–3 phones with `tools/logcat.sh`, indoor and outdoor, including F1 (screenshots) and F2 (rules).
2. **Claude Code:** one issue + PR per failure (the guide's Step 5.2 rule), each with a logbook entry.
3. When everything passes: close #3 (record that the pre-rework baseline can't be measured any more, and point to the F8 sizes), #26, and any remaining issues.
4. **Rohil:** `git tag v1.0.0-rc1 && git push origin v1.0.0-rc1`; upload the AAB to Play internal testing, or share the release APK for the event.

---

## Known technical notes (no action unless they cause trouble)

- The Linux Editor logs `DllNotFoundException: VuforiaEngine.dll` on import (Vuforia has no Linux native library). It doesn't affect Android builds; Vuforia can't run in Play mode on Linux.
- One Edit Mode test run aborted in Unity's garbage-collector thread **after** writing its results (Editor shutdown). If it repeats, run tests with `-runTests` again and read the XML.
- Vuforia moves the license key into `Assets/VuforiaLicense.cs` during a build. It is git-ignored; delete it after a stopped build.
