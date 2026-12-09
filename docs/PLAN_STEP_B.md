# Step B plan: new UI (text sizes, map, progress boxes, screenshot)

Issues: B0 #21, B1 #22, B2 #23, B3 #24, B4 #25, B5 #26.

Written 2026-12-09 after Rohil's phone test of the Step A build.

**Works (confirmed on the phone):** riddle logic (scan → riddle → answer → master riddle → next zone) and map navigation.

**Asked for (Rohil):**
1. Text sizes are wrong everywhere: some too big, some too small.
2. Map buttons: the label doesn't fit the button ("Nehru" then a floating "(go!)"). The box must size to its text, and "GO" must sit inside the box.
3. Progress boxes: show how many riddles are solved, and which ones.
4. Riddle text: only the first few letters show; the rest is cut off.
5. Screenshots from inside the app.

## Why it looks wrong today

The panels still have Unity's default sizes, designed for a much smaller screen, on a 1080 × 1920 canvas:

| Element | Size now (px) | Result |
|---|---|---|
| Riddle text box | 300 × 60 | room for about one line; the rest is cut off |
| Answer field | 160 × 73 | tiny |
| Submit button | 160 × 53 | tiny |
| Feedback line | 160 × 30 | tiny |
| Map buttons | 160 × 72 | a two-line label spills out of the box |

`Button.png` (2001 × 786) and `inputfield.png` (2168 × 725) have **no 9-slice borders**, so resizing them stretches the ornate ends. The fix is a proper layout with one set of text sizes, not tweaking font sizes one by one.

## Approach

- **Everything is built by an Editor command** (**AR-Hunt > Setup > Build UI**), re-runnable, the same way Step A wired the scene. No manual Inspector work. Rohil reruns it after any change, and it is run in batch mode before each APK.
- **TextMeshPro** (guide Step 3.2): sharp text at every size, auto-size with a minimum and a maximum, Cinzel font. A TMP font asset is generated from `Assets/Font/Cinzel-*.ttf`.
- **One type scale** (canvas 1080 × 1920, match 0.5):

  | Use | Size (min–max) |
  |---|---|
  | Screen title | 64 (48–72) |
  | Dialog title | 52 (40–56) |
  | Riddle / body text | 40 (30–44), scrolls if longer |
  | Button label | 44 (32–48) |
  | Hint / status line | 34 (26–38) |
  | Small caption, chips | 28 (22–30) |

- **Theme:** the existing treasure-map art (`Button.png`, `inputfield.png`, the desk background, the gold frame), 9-sliced so it resizes cleanly.
- **Tap targets** at least 130 px tall (48 dp); safe area for notches; the riddle dialog moves up when the keyboard opens.

## Steps (one issue, branch and PR each; an APK in `apk/` after each)

### B1: UI kit, text sizes, riddle dialogs (fixes 1 and 4)
- 9-slice borders on `Button.png`, `inputfield.png` and the frame (set by the Editor command in the texture importer).
- TMP Cinzel font asset; switch every UI script to `TMP_Text` / `TMP_InputField`.
- Riddle dialog and master riddle dialog rebuilt: framed panel about 1000 × 1500; title 52; riddle text in a **scroll view**, 40 pt, 920 wide; answer field 920 × 140; Submit 600 × 150; feedback line 34. Submit also works from the keyboard's Done key. The dialog moves up while the keyboard is open.
- Login and Victory screens get the same sizes.
- Done when: on the phone, every riddle is fully readable (longest one: Chota_mandir_4), and nothing is cut off or overflows.

### B2: Map built from the ZoneDatabase (fix 2)
- One row per zone, generated from `ZoneDatabase` (so Chhota Mandir and Final come for free), in a vertical list under a "Your next stop" header.
- Each row is a 9-sliced button about 920 × 170: the zone name on the left (44, shrinks to fit), and a **status chip inside the box** on the right: `GO` (current zone), `DONE`, a lock (not yet), `3/5` progress.
- Locked rows are dimmed and can't be tapped; the current row is highlighted; Final is last, styled differently, and shows "Coming soon" while it has no content.
- Replaces `LegacyUIBridge`'s fixed `Btn_*` buttons (they are deleted).
- Done when: every label fits inside its box on the phone, and only the current zone can be tapped.

### B3: Progress boxes (fix 3)
- **Scan HUD:** a row of boxes, one per riddle in the current zone. A solved riddle is a filled gold box with a tick; an unsolved one is an empty outlined box. Next to it: "2 / 5 solved". After the last one, a "Master riddle" badge.
- **Map:** each zone row shows its `x/y` count; solved zones show `DONE`.
- Tapping a box shows that riddle's title and whether it's solved (riddle text only once its target has been scanned, so nothing is given away).
- Data comes from `HuntSession` (`SolvedCountInZone`, `IsTargetSolved`); it updates on `GameState.ProgressChanged`.

### B4: Screenshots (fix 5)
- A camera icon button on the Scan HUD and on the Victory screen.
- It captures the screen at the end of the frame, hiding the buttons and the debug block during the capture so the picture shows the AR view, the reward and the zone or score banner.
- **Saved to the phone's gallery** in `Pictures/AR-Hunt` through Android MediaStore (no storage permission needed on Android 10+), then a toast says "Saved to gallery". A **Share** button opens the Android share sheet for the last screenshot.
- Done when: a screenshot taken in a zone appears in the Gallery app.

### B5: Device pass
- Rohil sends phone screenshots of every screen (Login, Map, HUD, Riddle, Master, Victory); sizes are tuned from them.
- Safe-area check on a phone with a notch or punch-hole camera. The debug block stays only in development builds.

## Content fixes (Rohil, any time; no code)
- Chhota Mandir master riddle answer (currently empty: any answer is accepted).
- Extra accepted answers, e.g. `Zero knowledge proof` for `Chota_mandir_1`.
- One distinct picture per target: `CDC_5` and `Fountain_1` are the same Admission Cell sign; `Cafe_4` and `Cafe_5` are the same picture.
- B22 answers to check: `CDC_4` = Email, `CDC_5` = Folder.
- Final zone content (targets, riddles, master riddle).
- The issue #4 key steps (new key, ignored key file) and a lower minimum Android version (B19).

## Decisions needed (Claude Code asks when the step starts)
- B4: should the saved screenshot keep the score, timer and zone banner, or show only the camera view and the reward? (Default: keep a slim banner with the team name and zone.)
- B2: a plain list, or zone pins on a campus map picture? (Default: a list. A map needs a campus map image from Rohil.)
