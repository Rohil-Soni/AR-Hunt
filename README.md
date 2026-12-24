<div align="center">

# 🗺️ AR Hunt

**An augmented-reality treasure hunt for a college campus, for Android.**
Walk between campus zones, scan real signs, solve their riddles and follow AR clues to the next one.

[![Download APK](https://img.shields.io/badge/Download-APK%20for%20Android-C9963B?style=for-the-badge&logo=android&logoColor=white)](https://github.com/Rohil-Soni/AR-Hunt/releases/latest/download/ARHunt.apk)

![Unity](https://img.shields.io/badge/Unity-6000.3.23f1-black?logo=unity)
![Vuforia](https://img.shields.io/badge/Vuforia_Engine-11.4.4-1f6feb)
![Android](https://img.shields.io/badge/Android-10%2B-3DDC84?logo=android&logoColor=white)
![Zones](https://img.shields.io/badge/Zones-7-C9963B)
![Riddles](https://img.shields.io/badge/Riddles-28-8B5A2B)

<img src="docs/images/login.jpg" width="200"> <img src="docs/images/map.jpg" width="200"> <img src="docs/images/ar-celebration.jpg" width="200"> <img src="docs/images/victory.jpg" width="200">

</div>

---

## Contents

- [Download and install](#-download-and-install)
- [How to play](#-how-to-play)
- [The zones](#-the-zones)
- [The target signs](#-the-target-signs)
- [Running an event](#-running-an-event)
- [Troubleshooting](#-troubleshooting)
- [Building from source](#-building-from-source)
- [Project structure](#-project-structure)
- [How the AR works](#-how-the-ar-works)
- [iPhone](#-iphone)
- [Documentation](#-documentation)
- [Credits](#-credits)

---

## 📲 Download and install

> **[⬇️ Download ARHunt.apk](https://github.com/Rohil-Soni/AR-Hunt/releases/latest/download/ARHunt.apk)** (about 70 MB, Android 10 or newer, 64-bit phone)

1. Open the link above on your Android phone, or download it on a computer and copy it to the phone.
2. Tap the downloaded **ARHunt.apk**.
3. If Android asks, allow **Install unknown apps** for your browser or file manager.
4. Tap **Install**, then **Open**.
5. Allow **camera access** when asked. The camera is what scans the signs.

> **Play Protect warning?** The app isn't from the Play Store, so Android may say "App not scanned". Tap **More details → Install anyway**.

> If an older test build of AR Hunt is installed, uninstall it first.

All releases are listed on the [Releases page](https://github.com/Rohil-Soni/AR-Hunt/releases).

---

## 🎮 How to play

| Step | What happens |
|---|---|
| **1. Log in** | Enter your team name. A new team gets a short **How to play** guide (the **?** on the map shows it again). |
| **2. Go to your zone** | The map opens one zone at a time, marked **GO**. Walk there and tap it. The others unlock one by one, in a random order for each team. |
| **3. Scan a sign** | Point the camera at a sign until the line turns green (**Target in view**), then tap **SCAN**. That sign's riddle opens. |
| **4. Solve the riddle** | Type the answer and tap **SUBMIT**. Capital letters, spaces and hyphens don't matter. You can't leave a riddle until it's solved. |
| **5. Follow the clue** | After **CORRECT!**, point at the same sign again: confetti and a floating plaque show a clue to where the next sign is. The clues lead through every sign in the zone, whichever one you started with. |
| **6. Master riddle** | Once every sign in the zone is ticked, the zone's **master riddle** opens. Solve it to unlock your next zone. |
| **7. Victory** | Finish every zone. The Victory screen shows your team, score and time. Show it to the event admin. |

<div align="center">
<img src="docs/images/scan.jpg" width="200"> <img src="docs/images/riddle.jpg" width="200"> <img src="docs/images/correct.jpg" width="200"> <img src="docs/images/rules.jpg" width="200">
<br><sub>Scanning with the solved-riddle checkboxes, a riddle, the CORRECT! screen and the How to play guide. (The small text on the scan screen is the debug block of development builds; the release APK doesn't show it.)</sub>
</div>

**Scoring:** 10 points per sign and 20 per master riddle, 420 in total. Each sign scores only once. Highest score wins; time breaks ties.

**Tips for good scanning**
- Get the **whole sign** in view, about **30–60 cm** away.
- Use good, even light and avoid glare and reflections.
- Hold the phone steady for a second.

**Extras:** the 📷 button saves a photo of the AR view to the Gallery (**Pictures/AR-Hunt**), with **SHARE**; **SAVE PHOTO** on the Victory screen does the same. The camera only runs inside a zone, to save battery.

---

## 🧭 The zones

| # | Zone | Signs to solve | Targets | Master riddle |
|:---:|---|:---:|---|:---:|
| 1 | Nehru | 4 | 3 signs + the **Nehru statue** (3D model target) | ✅ |
| 2 | Chhota Mandir | 4 | image targets | ✅ |
| 3 | Cafe | 4 | image targets | ✅ |
| 4 | Academic Block | 5 | image targets | ✅ |
| 5 | CDC | 4 | image targets | ✅ |
| 6 | Fountain | 3 | image targets | ✅ |
| 7 | Delhi | 4 | image targets | ✅ |
| ⭐ | Final | *coming soon* | added later by the organiser | — |

Teams play the seven zones in a **random order**. A **Final** zone, always played last, can be added to the data; until then Victory follows the seventh zone.

All riddles, answers, clues and points are in [`Assets/Data/ZoneDatabase.asset`](Assets/Data/ZoneDatabase.asset) (edited in Unity, no code).

Screen flow: **LOGIN → HOW TO PLAY → MAP → ZONE (scan → riddle → clue) → MASTER RIDDLE → MAP … → VICTORY**

---

## 🎯 The target signs

The game recognises **real signs on campus**: notice boards, direction signs and plaques, plus the Nehru statue. Nothing needs printing.

- The target pictures are in [`Assets/Editor/Vuforia/ImageTargetTextures/Augmented_CyberQuest/`](Assets/Editor/Vuforia/ImageTargetTextures/Augmented_CyberQuest). They aren't shown here, so players don't see them before the hunt.
- **To test at home**, open a target picture on a laptop or second phone screen and scan it.
- **Each sign must look unique.** Two photos of the same sign confuse the scanner. **AR-Hunt → Run All Checks** flags look-alike pictures.

When a sign is solved, the AR celebration appears on it, visible only while the sign is in view:

<div align="center">
<img src="docs/images/ar-celebration.jpg" width="240">
<br><sub>Confetti, sparkles and the clue plaque on a solved sign (rendered preview).</sub>
</div>

---

## 🏁 Running an event

| Before the event | How |
|---|---|
| **Team names** | Put one name per line in `Assets/StreamingAssets/teams.txt` and rebuild. Without the file, any team name can log in. |
| **Clues** | Write each sign's **Location Hint** in `ZoneDatabase` ("next to the notice board at the canteen door"). The riddle order in a zone is the walking route the clues follow. |
| **Rules text** | Edit the pages in `Assets/Data/Rules.asset`. |
| **One phone, many teams** | After a team finishes, **long-press THE MAP or VICTORY! for 3 seconds → RESET**. The next team logs in fresh and sees How to play again. |

Progress is saved on the phone, so closing or killing the app keeps the team's score, time and solved signs.

---

## 🔧 Troubleshooting

| Problem | Fix |
|---|---|
| **App won't install** | The phone needs **Android 10 or newer** and a 64-bit processor. Uninstall any older AR Hunt first. |
| **"Camera access is off" banner** | Tap **ALLOW**, or **SETTINGS → Permissions → Camera → Allow**. |
| **Camera works but SCAN says "No target in view"** | Show the whole sign, flat, in good light, 30–60 cm away, until the line turns green. |
| **"This target belongs to …"** | That sign is in another zone. Check which zone is **GO** on the map. |
| **"Already solved"** | You've done that sign; its clue plaque reappears on it. Follow the clue to the next one. |
| **Unknown team name** | The name isn't in `teams.txt`. Ask the event admin. |
| **Stuck on a riddle** | Back is blocked inside a riddle on purpose. Closing and reopening the app returns to the map with progress kept. |

**Development builds** have a debug block on the scan screen (4-finger tap shows or hides it) that shows what the AR engine sees:

```
SCANNING: ON  state Scanning  camera ON
Vuforia init NONE, initialised True, running True
targets 28, events 12, last Cafe_1 TRACKED/NORMAL
in view: Cafe_1(T)  best Cafe_1
zone Cafe: Cafe_1, Cafe_2 (done), Cafe_3, Cafe_4
last scan Matched: Target found!
```

- **`Vuforia init` isn't `NONE`:** there's a license or camera problem.
- **`events 0` while pointing at a sign:** nothing is being recognised. Check the light, the distance and that it's a real target picture.
- **Something under `in view` but SCAN still fails:** the `last scan` line says why.

---

## 🧑‍💻 Building from source

### Requirements

- **Unity 6000.3.23f1** with **Android Build Support** (OpenJDK, Android SDK and NDK, IL2CPP)
- **Vuforia Engine 11.4.4**
- A free **Vuforia license key** from the [Vuforia License Manager](https://developer.vuforia.com/license-manager)

### Setup

1. **Clone the repo**
   ```bash
   git clone https://github.com/Rohil-Soni/AR-Hunt.git
   ```
2. **Open it in Unity Hub** with Unity 6000.3.23f1. Unity will complain that Vuforia is missing; that's expected.
3. **Add Vuforia.** The Vuforia package is 132 MB, over GitHub's file limit, so it isn't in the repo.
   - Download `add-vuforia-package-11-4-4.unitypackage` from [developer.vuforia.com/downloads/sdk](https://developer.vuforia.com/downloads/sdk).
   - In Unity: **Assets → Import Package → Custom Package**, pick it, and click **Import**. Click **Update** if asked.
4. **Add your license key.** Create `Assets/Resources/VuforiaLicense.local.txt` and paste your key on the first line. The file is git-ignored, so the key is never committed ([docs/SECRETS.md](docs/SECRETS.md)).
5. **Switch to Android:** **File → Build Profiles → Android → Switch Platform**.
6. Run **AR-Hunt → Run All Checks**. **Check Secrets** must say PASS.

### Build

| Menu | What it does |
|---|---|
| **AR-Hunt → Build → Release APK** | Builds `apk/ARHunt.apk`, the file on the Releases page |
| **AR-Hunt → Build → Development APK** | Builds `apk/ARHunt-dev.apk` with the on-screen debug block |
| **AR-Hunt → Setup → Build UI** | Regenerates every screen. ⚠️ Overwrites manual UI edits; change `UiBuilder.cs` instead. |
| **AR-Hunt → Setup → Build AR Celebration** | Rebuilds the confetti and clue plaque prefab |
| **AR-Hunt → Setup → Apply Project Settings** | Player settings, texture compression, render settings and the license key set-up |
| **AR-Hunt → Preview UI Screens** | Renders every screen to `ui-preview/` without a phone |
| **AR-Hunt → Run All Checks** | Secrets, zones and targets (database ↔ riddles ↔ scene, look-alike pictures) |

> **Let builds finish.** During an Android build Vuforia moves the key into a temporary `Assets/VuforiaLicense.cs`. If a build is stopped, delete that file (it's git-ignored).

> Vuforia doesn't run in Play mode in the Linux editor (it logs `DllNotFoundException: VuforiaEngine.dll`), so test AR on a phone.

Batch mode, without opening the Editor:

```bash
Unity -batchmode -nographics -projectPath . -buildTarget Android \
  -executeMethod ARHunt.EditorTools.BuildApk.ReleaseBatch -logFile build.log
```

**Tests:** 40 Edit Mode tests in `Assets/Tests/EditMode` (answers, scoring, zone order, saving, the clue chain, the rules guide, screenshots). The device checklist is in [docs/TEST_PLAN.md](docs/TEST_PLAN.md); `tools/logcat.sh` records the phone's log.

### Publishing a new release

1. Build with **AR-Hunt → Build → Release APK**. The file must be named **`ARHunt.apk`**; the download button above links to that exact file name.
2. On GitHub, go to **Releases → Draft a new release**, create a tag such as `v1.1`, and attach `ARHunt.apk`.
3. Publish. The **Download APK** button now points to the new version.

The release APK is signed with Unity's debug key unless you set a keystore in **Player Settings → Publishing Settings**. That's fine for sideloading; Google Play needs your own keystore.

---

## 📁 Project structure

```
Assets/
├── Scenes/Main.unity          The only scene (built by the Setup menus)
├── Data/
│   ├── ZoneDatabase.asset     Zones, riddles, answers, clues, points
│   └── Rules.asset            The How to play pages
├── Scripts/
│   ├── Core/                  GameState, HuntSession (the rules), saving, answer matching, team list, license loader
│   ├── AR/                    ARSessionController (camera), TargetRegistry, ScanController, ARCelebration
│   ├── UI/                    UIController, map rows, riddle checklist, screenshots, safe area, keyboard lift
│   ├── Data/                  ZoneDatabase, Zone, TargetRiddle, RulesContent
│   ├── Dev/                   On-screen debug block (development builds only)
│   └── Editor/                UiBuilder, CelebrationBuilder, ProjectSetup, checks, previews, BuildApk
├── Tests/EditMode/            Unit tests
├── Prefabs/ARCelebration      Confetti, sparkles and clue plaque
├── Editor/Vuforia/            Target pictures (the AR targets)
├── StreamingAssets/Vuforia/   Augmented_CyberQuest (image targets) and CampusDatabase (Nehru statue)
├── Ui/ · Art/FX/              Treasure-map UI art and effect textures
└── Font/                      Cinzel
docs/                          Architecture, test plan, secrets, handover, plans, screenshots
tools/logcat.sh                Phone log recorder
```

---

## 🔍 How the AR works

- **One target per sign.** The scene has an **ARCamera** and 28 Vuforia Image Targets from the **Augmented_CyberQuest** database, plus a **Model Target** for the Nehru statue (**CampusDatabase**).
- **Event-based tracking.** `TargetRegistry` listens to every target's tracking status instead of searching the scene each frame. A target only counts while it's really tracked (or for 2 s after).
- **One camera owner.** `ARSessionController` is the only code that turns the camera on or off. It runs inside a zone and is paused on the map, login and Victory.
- **Smart scanning.** `ScanController` picks the best tracked target, preferring an unsolved sign of the current zone, and only opens a riddle when it matches.
- **Celebration follows the sign.** `ARCelebration` is visible only while its sign is tracked, faces the camera, and replays its confetti each time the sign is seen again.
- **Clue chain.** After solving a sign, the clue is the next **unsolved** sign in the zone's riddle order, wrapping round. Every first scan leads through the whole zone.
- **One source of truth.** `GameState` holds the screen, team, score, timer, zone order and solved signs, and saves them on the phone.

Settings you can change without code:

| Where | Setting | What it does |
|---|---|---|
| `ZoneDatabase` → riddle | **Accepted Answers** | Every answer that counts (case, spaces, hyphens and dots ignored) |
| `ZoneDatabase` → riddle | **Location Hint** | The clue shown after the previous sign |
| `ZoneDatabase` → riddle | **Points** / **Reward Offset** / **Reward Scale** | Score, and where and how big the AR plaque appears |
| `ZoneDatabase` → zone | **Required Solves** / **Master Points** / **Is Final** | When the master riddle opens, its score, and the last zone |
| `ZoneDatabase` | **Randomise Order** | Shuffle zones per team |
| `TargetRegistry` | **Model Target Guide Delay** | When the "Line up the statue with the outline" hint appears |

---

## 🍎 iPhone

AR Hunt is set up for **Android only**. An iPhone build would need **iOS Build Support** in Unity Hub, a **Mac with Xcode**, and some Android-specific code switched for iOS: saving photos and the camera-permission banner. Apple only allows iPhone apps to be built and signed on macOS. To share with others it would also need **TestFlight**, which requires the Apple Developer Program ($99/year).

---

## 📚 Documentation

| File | What's in it |
|---|---|
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | How the code fits together: states, camera rule, scan flow, scoring, save format |
| [docs/TEST_PLAN.md](docs/TEST_PLAN.md) | 27 device checks |
| [docs/HANDOVER.md](docs/HANDOVER.md) | Organiser tasks: key rotation, clue texts, Final zone, keystore |
| [docs/REMAINING_FIX_PLAN.md](docs/REMAINING_FIX_PLAN.md) | Optional follow-up steps |
| [docs/SECRETS.md](docs/SECRETS.md) | Where the license key and team names live |
| [LOGBOOK.md](LOGBOOK.md) | Step-by-step history of the project |

---

## 🙏 Credits

- Built with [Unity](https://unity.com) and [Vuforia Engine](https://developer.vuforia.com)
- Fonts: [Cinzel](https://fonts.google.com/specimen/Cinzel) (SIL Open Font License) and Liberation Sans (TextMesh Pro)
- Made for the campus AR treasure hunt by **Rohil Soni**
