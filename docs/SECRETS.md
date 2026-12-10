# Secrets

Nothing secret is committed to this repo. This page lists each secret and where it lives.

## Vuforia license key
- **File:** `Assets/Resources/VuforiaLicense.local.txt` (and its `.meta`). Both are in `.gitignore`.
- **Format:** plain text. First non-empty line = the App License Key. Optional line `ufo:<key>` = the UFO license key (copied from the old config).
- **Where to get it:** Vuforia Developer Portal > Plan & Licenses > your licence > copy the key.
- **Status (2026-12-10):** in use. `VuforiaConfiguration.asset` has no key and Delayed Initialization is on (applied by **AR-Hunt > Setup > Apply Project Settings**).
- **How it is used:** `ARHunt.Core.VuforiaLicenseLoader` (on `ARSystems`) runs first, reads the file through `Resources.Load`, sets `VuforiaConfiguration.Instance.Vuforia.LicenseKey`, then calls `VuforiaApplication.Instance.Initialize()`. This only works with **Delayed Initialization** ticked in `Assets/Resources/VuforiaConfiguration.asset`.
- **In the Editor** the loader puts the blank value back after Vuforia starts, so the key is never saved into the `.asset` file.
- **In builds** the key is packed inside the app (every Vuforia app ships its key). It just isn't in git.

### New machine / new clone
1. Create `Assets/Resources/VuforiaLicense.local.txt`.
2. Paste the key, save.
3. Run **AR-Hunt > Check Secrets**. It must say PASS.

### Builds
During an Android build Vuforia writes `Assets/VuforiaLicense.cs` and removes it at the end. It is git-ignored; if a build is stopped, delete it.

### If the key leaks
1. Make a new key in the Developer Portal and put it in the local file.
2. Delete the old key in the portal.

## Check
**AR-Hunt > Check Secrets** (`Assets/Scripts/Editor/SecretsCheck.cs`) fails when:
- `vuforiaLicenseKey` or `ufoLicenseKey` in `VuforiaConfiguration.asset` is not empty,
- Delayed Initialization is off,
- `.gitignore` does not list the local key file.

It warns (no fail) when the local key file is missing.

## Team names
Participant and team names are not committed. Phase 2 (Step 2.4) loads them from `Assets/StreamingAssets/teams.txt`, which is git-ignored. `teams.example.txt` shows the format.
