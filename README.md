# AR Hunt

**An augmented-reality treasure hunt for a college campus.** Teams walk between campus zones, point their phone at real signs, solve the riddle each sign hides, and follow AR clues from one sign to the next until every zone, and finally the hunt, is complete.

Built with Unity 6 and Vuforia Engine for Android.

## Download

### [⬇ Download AR Hunt for Android (APK)](https://github.com/Rohil-Soni/AR-Hunt/releases/latest/download/ARHunt.apk)

All versions and release notes are on the [Releases page](https://github.com/Rohil-Soni/AR-Hunt/releases).

| | |
|---|---|
| **Needs** | Android 10 or newer, 64-bit (ARM64) phone, rear camera |
| **Size** | about 70 MB |
| **Package** | `com.arhunt.campus` |

### Installing it

1. On the phone, open the download link above in Chrome and download `ARHunt.apk`.
2. Tap the downloaded file. If Android asks, allow **Install unknown apps** for Chrome (Settings › Apps › Chrome › Install unknown apps).
3. Tap **Install**, then **Open**.
4. Allow **camera access** when asked; the hunt can't work without it.

> **Play Protect warning?** The APK is not from the Play Store, so Android may show "App not scanned" or "Unsafe app blocked". Tap **More details › Install anyway**.

> **Installed an older test build?** Older test builds used a different package name. Uninstall them first so you don't end up with two icons.

## How to play

New teams see these rules in the app right after logging in; the **?** button on the map shows them again.

1. **Log in** with your team name.
2. **The map** shows one open zone at a time (**GO**). Walk there and tap it. The other zones unlock one by one, and the **Final** zone comes last.
3. **Scan:** point the camera at a sign until the line turns green (**Target in view**), then tap **SCAN**. Hold the phone steady, 30–60 cm away, in good light.
4. **Solve the riddle:** type your answer and tap **SUBMIT**. Capital letters, spaces and hyphens don't matter. You can't leave a riddle until it's solved.
5. **Follow the clue:** after a correct answer, point at the same sign again. Confetti and a floating plaque appear with a clue to where the next sign is. The clues lead you through every sign in the zone, whichever one you started with.
6. **Master riddle:** once every sign in a zone is solved, its master riddle opens. Solve it to unlock your next zone.
7. **Victory:** finish every zone. The Victory screen shows your team, score and time. Show it to the event admin.

**Scoring:** 10 points per sign, 20 per master riddle. Highest score wins; time breaks ties. Each sign scores only once.

## Screenshots

| Login | How to play | Map | Scanning |
|---|---|---|---|
| ![Login](docs/images/login.jpg) | ![How to play](docs/images/rules.jpg) | ![Map](docs/images/map.jpg) | ![Scan screen](docs/images/scan.jpg) |

| Riddle | Correct! | AR clue | Victory |
|---|---|---|---|
| ![Riddle](docs/images/riddle.jpg) | ![Correct answer](docs/images/correct.jpg) | ![AR celebration and clue](docs/images/ar-celebration.jpg) | ![Victory](docs/images/victory.jpg) |

*Rendered from the real scene with **AR-Hunt › Preview UI Screens**. The small text block on the scan screen is the debug block of development builds; the release APK doesn't show it.*

## Features

- **Seven campus zones** (Nehru, Chhota Mandir, Cafe, Academic Block, CDC, Fountain, Delhi) with 28 image targets and a 3D model target (the Nehru statue), played in a random order per team.
- **One riddle per sign** plus a **master riddle** per zone.
- **Answer matching** that ignores capital letters, spaces, hyphens and dots, and accepts several answers per riddle.
- **AR celebration:** confetti, sparkles and a floating clue plaque that face the player, visible only while its sign is tracked.
- **Clue chain:** each clue points to the next unsolved sign in a loop, so any first scan leads through the whole zone.
- **Progress on screen:** solved-riddle checkboxes for the zone, and a live "Searching… / Target in view" line.
- **Saving:** progress survives the app being closed or killed, and the timer only runs while playing.
- **Photos:** a camera button and SAVE PHOTO on Victory save to the Gallery (Pictures/AR-Hunt), with Share.
- **Event tools:** team login from a list, "How to play" for each new team, and an admin reset (long-press **THE MAP** or **VICTORY!** for 3 s) so one phone can serve many teams.
- **Battery:** the camera runs only inside a zone and is paused on the map.
- **Phone handling:** Android Back, notch-safe layout, a keyboard that never covers the answer field, and a camera-permission banner.

## For developers

### Requirements

- **Unity 6000.3.23f1** with Android Build Support (IL2CPP)
- **Vuforia Engine 11.4.4** (included as a local package, `Packages/com.ptc.vuforia.engine-11.4.4.tgz`)
- A **Vuforia license key**

**Linux Editor:** Vuforia ships no Linux native library. The Editor logs a `DllNotFoundException: VuforiaEngine.dll` on import, and AR doesn't run in Play mode. Android builds work fine; test AR on a phone, or use a Windows or macOS Editor.

### First-time setup

1. Clone the repo and open the folder in Unity 6000.3.23f1.
2. **License key:** create `Assets/Resources/VuforiaLicense.local.txt` with your Vuforia license key on the first line. This file is git-ignored; the key is never committed. See [docs/SECRETS.md](docs/SECRETS.md).
3. **Team names (optional):** create `Assets/StreamingAssets/teams.txt` with one team name per line (also git-ignored; see `teams.example.txt`). Without it, any team name can log in.
4. Run **AR-Hunt › Run All Checks**. Check Secrets must pass.

### Building

| Menu | Output |
|---|---|
| **AR-Hunt › Build › Release APK** | `apk/ARHunt.apk`: what goes on the Releases page |
| **AR-Hunt › Build › Development APK** | `apk/ARHunt-dev.apk`, with the on-screen debug block (4-finger tap toggles it) |

Batch mode (no Editor window):

```bash
Unity -batchmode -nographics -projectPath . -buildTarget Android -executeMethod ARHunt.EditorTools.BuildApk.ReleaseBatch -logFile build.log
```

> **Let builds finish.** During an Android build, Vuforia moves the license key into a temporary `Assets/VuforiaLicense.cs`. If a build is stopped, delete that file (it is git-ignored).

The release APK is signed with Unity's debug key unless you set a keystore in Player Settings › Publishing Settings. That's fine for sideloading; Google Play needs your own keystore.

### Editing the hunt (no code needed)

| What | Where |
|---|---|
| Zones, riddles, answers, clues, points, master riddles | `Assets/Data/ZoneDatabase.asset` |
| The "How to play" pages | `Assets/Data/Rules.asset` |
| Team names | `Assets/StreamingAssets/teams.txt` |

In `ZoneDatabase`, each riddle's **Location Hint** is the clue shown after the previous sign. The order of riddles in a zone is the walking route the clue chain follows. Run **AR-Hunt › Run All Checks** after editing.

### Scene and UI

The scene `Assets/Scenes/Main.unity` is built by code. Change the builders, then rerun them; don't edit the UI by hand.

| Menu | Builds |
|---|---|
| **AR-Hunt › Setup › Build UI** | every screen (`UiBuilder.cs`) |
| **AR-Hunt › Setup › Build AR Celebration** | the confetti and clue plaque prefab (`CelebrationBuilder.cs`) |
| **AR-Hunt › Setup › Apply Project Settings** | player settings, textures, render settings, license key set-up (`ProjectSetup.cs`) |
| **AR-Hunt › Preview UI Screens** | PNG renders of every screen in `ui-preview/` |

### Checks and tests

- **AR-Hunt › Run All Checks:** Check Secrets, Validate Zones and Validate Targets (Vuforia database ↔ riddles ↔ scene objects, look-alike pictures).
- **Edit Mode tests** (`Assets/Tests/EditMode`, 40 tests): answer matching, scoring, zone order, save / reload, the clue chain, the rules guide and screenshots.
- **Device test plan:** [docs/TEST_PLAN.md](docs/TEST_PLAN.md). Record the phone's log with `tools/logcat.sh`.

### Project layout

```
Assets/
  Scenes/Main.unity          the only scene
  Data/                      ZoneDatabase.asset (hunt content), Rules.asset (How to play)
  Scripts/
    Core/                    GameState, HuntSession (rules), saving, answer matching, team list, license loader
    AR/                      camera owner, target tracking, scanning, AR celebration
    UI/                      UIController, map rows, checklist, screenshots, safe area, keyboard
    Data/                    ZoneDatabase, Zone, TargetRiddle, RulesContent
    Dev/                     on-screen debug block (development builds only)
    Editor/                  builders, checks, previews, build commands
  Tests/EditMode/            unit tests
  StreamingAssets/Vuforia/   image target and model target databases
docs/                        architecture, test plan, secrets, handover, logbook-style plans
tools/logcat.sh              phone log recorder
```

### Documentation

| File | What's in it |
|---|---|
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | how the code fits together: states, camera rule, scan flow, scoring, save format |
| [docs/TEST_PLAN.md](docs/TEST_PLAN.md) | 27 device checks |
| [docs/HANDOVER.md](docs/HANDOVER.md) | tasks left for the organiser (key rotation, clue texts, Final zone, keystore) |
| [docs/REMAINING_FIX_PLAN.md](docs/REMAINING_FIX_PLAN.md) | optional follow-up steps |
| [docs/SECRETS.md](docs/SECRETS.md) | where the license key and team names live |
| [LOGBOOK.md](LOGBOOK.md) | step-by-step history of the rework |

## Tech stack

Unity 6 (6000.3.23f1) · Universal Render Pipeline · Vuforia Engine 11.4.4 (image targets + model target) · TextMesh Pro · Input System · C# · IL2CPP, Android ARM64
