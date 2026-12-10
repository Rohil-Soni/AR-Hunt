# Handover: what only Rohil can do

All code work of the rework is done and every GitHub issue is closed (2026-12-10). These tasks need the Vuforia portal, a Windows PC, the campus or event decisions, so they are listed here instead of in open issues. Tick them off here, or open a new issue per item if you want tracking.

## Before the event (must)

- [ ] **Rotate the Vuforia license key** (old key is in git history, so treat it as leaked). Vuforia Developer Portal → new license key → put it on the first line of `Assets/Resources/VuforiaLicense.local.txt` (keep the `ufo:` line if the portal gives a new one) → build → test → delete the old key in the portal. *(was issue #4)*
- [ ] **Write the 28 clues.** `Assets/Data/ZoneDatabase.asset` → each riddle → **Location Hint** ("next to the notice board at the canteen door"). Order each zone's riddles along a walking route: the clue chain follows that order in a loop. *(was #31)*
- [ ] **Chhota Mandir master answer** (empty: any answer is accepted right now). Same asset → zone `Chota_mandir` → Master Accepted Answers.
- [ ] **Check the B22 answers:** `CDC_4` = "Email" (the riddle describes occlusion). Fix it if wrong. Add extra accepted answers where useful (e.g. `Zero knowledge proof` for `Chota_mandir_1`).
- [ ] **Team list:** create `Assets/StreamingAssets/teams.txt` (git-ignored), one team name per line. Without it, any name logs in.
- [ ] **On-site test** with `docs/TEST_PLAN.md` on 2–3 phones (Android 10+), indoor and outdoor. *(was #3, #5, #11, #13, #22–#26)*

## Should

- [ ] **Nehru Model Target** (needs Windows): Model Target Generator 11.4 → units in metres, real statue size, tracking mode **Default** (not Car), 2–3 guide views (front, ±45°) or an Advanced 360° target → import the new `CampusDatabase` → `ModelTarget`: Guide View Mode = Guide View 2D → rerun **TargetRegistry › Collect targets in scene**. *(was #17)*
- [ ] **Vuforia database clean-up** (Target Manager): rename `Chota_madir_3` → `Chota_mandir_3`, then remove the alias in `ZoneDatabase`; delete `Chota_mandir_5`, `Cafe_5`, `CDC_5`; re-download for Unity. *(was #15, #29)*
- [ ] **Final zone:** add a zone with `isFinal` ticked, its targets (`Final_1`, …, uploaded to Vuforia), riddles, clues and master riddle. Until then, Victory follows the last random zone.
- [ ] **Release keystore** (keep it outside the repo; `*.keystore` / `*.jks` are git-ignored) → Player Settings → Publishing Settings → build a release `.aab` for Google Play, or a release `.apk` for sideloading.
- [ ] **Package name:** set to `com.arhunt.campus` in `ProjectSetup.PackageId`. Change it there and rerun **AR-Hunt > Setup > Apply Project Settings** if you want your own (it can't change after a Play Store upload).

## Nice to have

- [ ] Zone background sprites (all zones use the same one).
- [ ] A campus map picture for the Map screen (currently a list).
- [ ] Optional history clean-up of the old key with `git filter-repo` (see the guide, Step 0.2); rotating the key is the real fix.

## Everyday commands

| What | How |
|---|---|
| Change the UI layout | edit `UiBuilder.cs` → **AR-Hunt > Setup > Build UI** |
| Change the AR celebration | edit `CelebrationBuilder.cs` → **AR-Hunt > Setup > Build AR Celebration** |
| Check everything | **AR-Hunt > Run All Checks** |
| Look at every screen without a phone | **AR-Hunt > Preview UI Screens** → `ui-preview/` |
| Test APK | **AR-Hunt > Build > Development APK** → `apk/ARHunt-dev.apk` (let builds finish: a stopped build leaves `Assets/VuforiaLicense.cs` behind; delete it) |
| Phone log | `tools/logcat.sh` |
| Reset a phone after a team | long-press THE MAP or VICTORY! for 3 s → RESET |
