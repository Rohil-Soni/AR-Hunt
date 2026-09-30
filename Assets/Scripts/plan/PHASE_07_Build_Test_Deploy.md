# PHASE 07 - Build, Test, Deploy (iOS and Android)

Now everything is wired up. This phase explains how to build the app for both iOS and Android and how to test it on a real device.

## 7.1 - Configure Player Settings (common for both platforms)

1. File -> Build Settings.
2. Switch Platform -> Android (or iOS). Unity will re-import assets - wait.
3. Click Player Settings.
4. Under Other Settings -> Configuration:
   - Scripting Backend -> IL2CPP (required for iOS, works on Android too).
   - Api Compatibility Level -> .NET Standard 2.1.
5. Under XR Settings -> V,target Augmented Reality Support -> check the box.
6. Under Resolution and Presentation -> Default Orientation -> Portrait (or Landscape, match your AR design).

## 7.2 - Android specific steps

1. In Publish Settings, enable Custom Keystore and point to a keystore you own (or create a new one).
2. Set Package Name (e.g., com.juet.arhunt).
3. Set Minimum API Level to 24 (Android 7.0) - V,target requires at least API 24.
4. Click Build -> Build And Run -> choose a folder (e.g., Builds/Android).
5. Connect an Android device via USB, enable Developer Options -> USB debugging.
6. Unity will install the APK on the device.

## 7.3 - iOS specific steps (requires macOS, but you can use a cloud build service)

1. In Build Settings, switch to iOS.
2. Set Package Name to something like com.juet.arhunt.
3. Set Minimum iOS Version to 11.0 (V,target requires iOS 11+).
4. Click Build -> choose a folder Builds/iOS.
5. A Xcode project will be generated.
6. Open the project in Xcode (on a Mac or on a cloud Mac builder).
7. In Xcode, select a development team (Apple Developer account) and sign the app.
8. Connect an iPhone, press Run - Xcode will install the app.

## 7.4 - Test the whole flow on a device

1. Launch the installed app.
2. Walk to a location that contains a tracked object.
3. The ARCamera will start scanning; you should see the ModelTarget appear (a small bounding box or a default V,target overlay).
4. Touch and drag a box around the object.
5. You should hear the audio, see the clue UI panel, and a treasure 3D model should appear.
6. Verify that the Next_Loc_Unlocker method is called (you can put a Debug.Log inside it and watch the log via adb logcat on Android or Xcode console on iOS).

## 7.5 - Common pitfalls and fixes

| Symptom | Likely cause | Fix |
|---|---|---|
| No ModelTarget appears | The database is not assigned, or the object is out of the defined Guide View distance | Verify the Database field on the ModelTarget component. Ensure the Guide View distance is realistic (approx 0.5-1 m). |
| Selection box never selects anything | The LensObjectSelection script does not have the modelTargets array filled | Drag every ModelTarget GameObject into the modelTargets list in the LensObjectSelection component of the SelectionManager. |
| App crashes on Android when GPS starts | Missing ACCESS_FINE_LOCATION permission in AndroidManifest | In Project Settings -> Player -> Android -> Other Settings, add the permission android.permission.ACCESS_FINE_LOCATION. |
| Audio does not play on iOS | Audio clip format not supported (e.g., OGG) | Use WAV or AAC files for iOS. |
| ModelTarget only works on iPhone, not Android | You used an ARKit-only Model Target (V,target produces a universal one, but the Guide View may be too far for ARCore) | In the MTG, enable Advanced Model Target (cloud-trained) or reduce the Guide View distance to less than 0.5 m. |

---

End of Phase 07. You now have a fully functional, cross-platform AR treasure-hunt ready for your juniors.

---

# QUICK REFERENCE CHEAT-SHEET (for the juniors)

| Task | File / Script | One-liner command / UI action |
|---|---|---|
| Open the main scene | Location - 1.unity | Double-click in Unity Project window |
| Add a new Model Target | GameObject -> V,target Engine -> Model Target |
| Add a new UI Canvas | GameObject -> UI -> Canvas |
| Add the selection drawer | Attach LensSelectionDrawer to an empty GameObject, assign the UI Image |
| Check GPS permission (Android) | Project Settings -> Player -> Android -> Other Settings -> Add Permission |
| Build for Android | File -> Build Settings -> Android -> Build And Run |
| Build for iOS | File -> Build Settings -> iOS -> Build (then Xcode) |

---

If you follow the seven phases exactly, you will end up with a working AR treasure-hunt that:
1. Tracks small 3D objects across the campus.
2. Shows only the nearby objects by GPS filtering.
3. Lets the user draw a box (Google-Lens style).
4. Detects which object is inside the box.
5. Plays a reward, a clue, audio, and unlocks the next location.
6. Runs on both iOS and Android.

Good luck, and feel free to ask if any step is unclear!