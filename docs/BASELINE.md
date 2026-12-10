# AR-Hunt baseline (before the rework)

Recorded in Phase 0 / Step 0.1 at commit `1369c9e` on `main`.

## Versions
| Item | Value |
|---|---|
| Unity | `6000.3.23f1` (revision `09d2ecc7fb28`) |
| Vuforia Engine | `11.4.4` (`file:com.ptc.vuforia.engine-11.4.4.tgz`) |
| Render pipeline | URP 17.3 |
| UI | legacy uGUI (`Text`, `InputField`) |
| Target platform | Android |

## Scenes
| Path | In Build Settings | Notes |
|---|---|---|
| `Assets/Scenes/Location - 1.unity` | yes, enabled (GUID `917f8f67a224796f18e826dad6f167f8`) | The real game scene |
| `Assets/Scenes/UI.unity` | no | Leftover |
| `Assets/_Recovery/0.unity` | no | Crash-recovery copy |
| `Assets/_Recovery/0 (1).unity` | no | Crash-recovery copy |
| `Assets/Scenes/SampleScene.unity` | listed but disabled | File does not exist; stale Build Settings entry |

## Scripts (`Assets/Scripts`)
| File | Class | Lines |
|---|---|---|
| `ActiveObjectScanner.cs` | `ActiveObjectScanner` | 66 |
| `ARGameManager.cs` | `ARGameManager` (+ structs `RiddleData`, `LocationZone`) | 84 |
| `ARStatusDebuggerARStatusDebugger.cs` | `ARStatusDebugger` (name mismatch) | 67 |
| `HuntScore System.cs` | `HuntScoreSystem` (name mismatch) | 73 |
| `LocationRiddleManager.cs` | `LocationRiddleManager` (+ class `LocationRiddle`) | 70 |
| `LocationUIManager.cs` | `LocationUIManager` | 30 |
| `ProgressManager.cs` | `ProgressManager` | 225 |
| `RiddleUIManager.cs` | `RiddleUIManager` | 119 |
| `ScoreAndRiddleManager.cs` | `ScoreManager` (name mismatch) | 58 |
| `TransformDebugger.cs` | `TransformDebugger` | 46 |

Also in `Assets/Scripts/plan/`: seven old `PHASE_0x_*.md` planning notes (not code).

## Vuforia data
- `Augmented_CyberQuest` image database: 30 targets. Missing vs riddles: `Chota_mandir_3` (database has typo `Chota_madir_3`), `Delhi_5`, `Fountain_4`, `Fountain_5`, `Nehru_5`. Extra: `Chota_mandir_5`.
- `CampusDatabase` Model Target: `Nehru`, one guide view `StandardView`, `trained="no"`.
- `VuforiaConfiguration.asset`: licence key present (to be removed in 0.2), `delayedInitialization: 0`, `maxSimultaneousImageTargets: 1`.

## Console errors on Play
_Rohil: open `Location - 1.unity`, press Play, paste every error and warning here._

```
(paste here)
```

### Missing Script / "associated script cannot be loaded"
_Rohil: select `MainMenuCanvas` and `ARSystems`, list any broken components._

- `MainMenuCanvas`:
- `ARSystems`:

## Build size
_Rohil: File > Build Profiles > Android > Build (APK), then fill in._

| Build | Type | Size | Date |
|---|---|---|---|
| Baseline (pre-rework) | APK | not measured: the pre-rework build can no longer be reproduced (its purchasing package broke Vuforia's Android step) | — |

## Size after (development APKs, IL2CPP ARM64, built with `BuildApk.DevelopmentBatch`)

| Build | Size | What changed |
|---|---|---|
| Step A (first working flow) | 86 MB | `com.unity.purchasing` removed |
| B1–B6b (new UI, Cinzel font, celebration) | 109 MB | uncompressed 2048 px UI art and the font atlas |
| Final batch (#34) | **78 MB** | ASTC 6x6 textures with size limits, 27 unused packages and modules removed, TMP Examples & Extras deleted, Medium stripping + `link.xml` |

A release (non-development) APK and the AAB come with the keystore (`docs/REMAINING_FIX_PLAN.md`, F8).
