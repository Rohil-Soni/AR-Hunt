using System.Collections.Generic;
using System.IO;
using System.Linq;
using ARHunt.AR;
using ARHunt.Core;
using ARHunt.Data;
using ARHunt.Dev;
using ARHunt.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace ARHunt.EditorTools
{
    /// <summary>
    /// AR-Hunt > Setup > Build UI: builds the whole UI of Main.unity from code and wires it to
    /// <see cref="UIController"/>. Re-runnable: it deletes and rebuilds "UIRoot" each time, so change the
    /// layout HERE, never by hand in the scene. Canvas 1080 × 1920, match 0.5.
    /// Batch mode: -executeMethod ARHunt.EditorTools.UiBuilder.RunBatch
    /// </summary>
    public static class UiBuilder
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string RootName = "UIRoot";

        const string ButtonSpritePath = "Assets/Ui/Button.png";
        const string InputSpritePath = "Assets/Ui/inputfield.png";
        const string FrameSpritePath = "Assets/Ui/WhatsApp_Image_2026-10-01_at_2.36.50_AM-removebg-preview.png";
        const string BackgroundSpritePath = "Assets/Ui/WhatsApp Image 2026-09-30 at 4.41.38 PM.jpeg";
        const string CheckSpritePath = "Assets/Ui/check.png";
        const string CameraSpritePath = "Assets/Ui/camera.png";
        const string HeadingTtfPath = "Assets/Font/Cinzel-Bold.ttf";
        const string HeadingFontPath = "Assets/Font/Cinzel-Bold SDF.asset";
        const string BodyFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        // Visible part of the art (x, y from bottom-left, width, height) and its 9-slice borders
        // (left, bottom, right, top) inside that rect, in texture pixels, measured from the images.
        // Cropping the transparent padding lets the art fill the whole button / field height.
        static readonly Rect ButtonRect = new Rect(100, 157, 1798, 460);
        static readonly Vector4 ButtonBorder = new Vector4(260, 92, 260, 92);
        static readonly Rect InputRect = new Rect(46, 197, 2080, 320);
        static readonly Vector4 InputBorder = new Vector4(96, 64, 96, 64);

        // Type scale (see docs/PLAN_STEP_B.md).
        const float TitleSize = 76, DialogTitleSize = 56, BodySize = 42, ButtonSize = 50, HintSize = 36, CaptionSize = 32;

        static readonly Color Panel = new Color(0.13f, 0.085f, 0.05f, 0.96f);
        static readonly Color Shade = new Color(0f, 0f, 0f, 0.55f);

        static readonly List<string> Log = new List<string>();
        static readonly List<GameObject> hideForPhotos = new List<GameObject>();
        static readonly List<LongPress> resetGestures = new List<LongPress>();
        static TMP_FontAsset heading, body;
        static Sprite buttonSprite, inputSprite, frameSprite, backgroundSprite, roundSprite;

        [MenuItem("AR-Hunt/Setup/Build UI")]
        public static void RunFromMenu()
        {
            bool ok = Build(EditorSceneManager.GetActiveScene().path == ScenePath ? null : ScenePath);
            EditorUtility.DisplayDialog("Build UI", (ok ? "Done.\n\n" : "FAILED.\n\n") + string.Join("\n", Log.Take(30)), "OK");
        }

        public static void RunBatch()
        {
            bool ok = false;
            try { ok = Build(ScenePath); }
            catch (System.Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Build(string openPath)
        {
            Log.Clear();
            PrepareSprites();
            heading = EnsureFontAsset(HeadingTtfPath, HeadingFontPath);
            body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFontPath);
            buttonSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ButtonSpritePath);
            inputSprite = AssetDatabase.LoadAssetAtPath<Sprite>(InputSpritePath);
            frameSprite = AssetDatabase.LoadAssetAtPath<Sprite>(FrameSpritePath);
            backgroundSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundSpritePath);
            roundSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            if (heading == null || body == null || buttonSprite == null || inputSprite == null || frameSprite == null || backgroundSprite == null)
            {
                Note("ERROR: a font or sprite is missing (see the paths at the top of UiBuilder).");
                Flush();
                return false;
            }

            var scene = openPath != null ? EditorSceneManager.OpenScene(openPath, OpenSceneMode.Single) : EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            var systems = roots.FirstOrDefault(r => r.name == "ARSystems");
            if (systems == null) { Note("ERROR: ARSystems not found."); Flush(); return false; }

            foreach (var old in roots.Where(r => r.name == RootName || r.name == "MainMenuCanvas"))
            {
                Note($"Removed old {old.name}.");
                Object.DestroyImmediate(old);
            }

            hideForPhotos.Clear();
            resetGestures.Clear();
            var root = new GameObject(RootName);
            var ui = root.AddComponent<UIController>();
            var shots = root.AddComponent<ScreenshotService>();
            var refs = new SerializedObject(ui);
            void Ref(string field, Object value)
            {
                var p = refs.FindProperty(field);
                if (p == null) Note($"ERROR: UIController.{field} not found.");
                else p.objectReferenceValue = value;
            }

            Ref("gameState", systems.GetComponent<GameState>());
            Ref("scanController", systems.GetComponent<ScanController>());
            Ref("targetRegistry", systems.GetComponent<TargetRegistry>());
            Ref("rules", EnsureRulesAsset());

            BuildScreens(root.transform, Ref);
            var debugText = BuildHud(root.transform, Ref);
            BuildDialogs(root.transform, Ref);
            Ref("screenshots", shots);
            var gestures = refs.FindProperty("resetGestures");
            gestures.arraySize = resetGestures.Count;
            for (int i = 0; i < resetGestures.Count; i++) gestures.GetArrayElementAtIndex(i).objectReferenceValue = resetGestures[i];
            refs.ApplyModifiedPropertiesWithoutUndo();

            var shotRefs = new SerializedObject(shots);
            var hide = shotRefs.FindProperty("hideWhileCapturing");
            hide.arraySize = hideForPhotos.Count;
            for (int i = 0; i < hideForPhotos.Count; i++) hide.GetArrayElementAtIndex(i).objectReferenceValue = hideForPhotos[i];
            shotRefs.ApplyModifiedPropertiesWithoutUndo();
            Note($"Screenshots hide {hideForPhotos.Count} UI objects; {resetGestures.Count} admin reset gestures.");

            var overlay = systems.GetComponent<ScanDebugOverlay>();
            if (overlay == null) overlay = systems.AddComponent<ScanDebugOverlay>();
            var o = new SerializedObject(overlay);
            o.FindProperty("output").objectReferenceValue = debugText;
            o.FindProperty("gameState").objectReferenceValue = systems.GetComponent<GameState>();
            o.FindProperty("session").objectReferenceValue = systems.GetComponent<ARSessionController>();
            o.FindProperty("registry").objectReferenceValue = systems.GetComponent<TargetRegistry>();
            o.FindProperty("scanner").objectReferenceValue = systems.GetComponent<ScanController>();
            o.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Note("UI built and scene saved.");
            Flush();
            return true;
        }

        // ======================= screens (Login, Map, Victory) =======================

        static void BuildScreens(Transform root, System.Action<string, Object> Ref)
        {
            var canvas = MakeCanvas("Canvas_Screens", root, 10);

            var bg = Node("Background", canvas);
            Stretch(bg);
            Img(bg, backgroundSprite, Color.white, false);
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = backgroundSprite.rect.width / backgroundSprite.rect.height;
            var veil = Node("Veil", bg);
            Stretch(veil);
            Img(veil, null, new Color(0f, 0f, 0f, 0.35f), false);
            Ref("background", bg.gameObject);

            var safe = Node("SafeArea", canvas);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeArea>();

            // ---- Login ----
            var login = Node("LoginScreen", safe);
            Stretch(login);
            Label(Place(Node("Title", login), Top, new Vector2(0, -220), new Vector2(1000, 220)), heading, "AR HUNT", 110, 70, UIController.Gold, TextAlignmentOptions.Center);
            Label(Place(Node("Subtitle", login), Top, new Vector2(0, -430), new Vector2(1000, 90)), body, "Campus Treasure Hunt", 46, 30, UIController.Cream, TextAlignmentOptions.Center);
            Ref("teamInput", MakeInput(login, "TeamInput", "Team name", Center, new Vector2(0, 90), new Vector2(900, 160)));
            Ref("loginButton", MakeButton(login, "StartButton", "START", Center, new Vector2(0, -130), new Vector2(720, 170), ButtonSize + 4));
            Ref("loginMessage", Label(Place(Node("Message", login), Center, new Vector2(0, -310), new Vector2(940, 140)), body, "", HintSize, 24, UIController.Cream, TextAlignmentOptions.Center));
            Ref("loginScreen", login.gameObject);

            // ---- Map ----
            var map = Node("MapScreen", safe);
            Stretch(map);
            var mapTitle = Label(Place(Node("Title", map), Top, new Vector2(0, -110), new Vector2(1000, 130)), heading, "THE MAP", TitleSize, 50, UIController.Gold, TextAlignmentOptions.Center);
            mapTitle.raycastTarget = true;
            resetGestures.Add(mapTitle.gameObject.AddComponent<LongPress>());

            // "?" opens the How to play guide.
            var help = Place(Node("HelpButton", map), TopRight, new Vector2(-40, -112), new Vector2(118, 118));
            var helpBg = Img(help, roundSprite, new Color(0.13f, 0.085f, 0.05f, 0.95f), true);
            helpBg.type = Image.Type.Sliced;
            helpBg.pixelsPerUnitMultiplier = 0.25f;
            var helpRim = help.gameObject.AddComponent<Outline>();
            helpRim.effectColor = UIController.Gold;
            helpRim.effectDistance = new Vector2(3, -3);
            Label(Stretch(Node("Label", help), 0, 6, 0, 0), heading, "?", 72, 40, UIController.Gold, TextAlignmentOptions.Center);
            var helpButton = help.gameObject.AddComponent<Button>();
            helpButton.targetGraphic = helpBg;
            Tint(helpButton);
            Ref("mapHelpButton", helpButton);
            Ref("mapTeamLine", Label(Place(Node("TeamLine", map), Top, new Vector2(0, -215), new Vector2(1000, 70)), body, "", CaptionSize + 2, 24, UIController.Cream, TextAlignmentOptions.Center));
            Ref("mapNextStop", Label(Place(Node("NextStop", map), Top, new Vector2(0, -305), new Vector2(980, 110)), body, "", HintSize + 2, 26, UIController.Cream, TextAlignmentOptions.Center));

            var list = MakeScroll(map, "ZoneList", out var content, 26f, new RectOffset(0, 0, 10, 40));
            Stretch(list, 60, 50, 60, 380);
            var row = MakeZoneRow(content);
            Ref("zoneListContent", content);
            Ref("zoneRowTemplate", row);
            Ref("mapScreen", map.gameObject);

            // ---- Victory ----
            var victory = Node("VictoryScreen", safe);
            Stretch(victory);
            var vPanel = FramedPanel(victory, "Panel", new Vector2(980, 1300));
            var vTitle = Label(Place(Node("Title", vPanel), Top, new Vector2(0, -150), new Vector2(880, 200)), heading, "VICTORY!", 110, 70, UIController.Gold, TextAlignmentOptions.Center);
            vTitle.raycastTarget = true;
            resetGestures.Add(vTitle.gameObject.AddComponent<LongPress>());
            Ref("victoryDetails", Label(Place(Node("Details", vPanel), Center, new Vector2(0, 90), new Vector2(800, 480)), body, "", 56, 34, UIController.Cream, TextAlignmentOptions.Center));
            Label(Place(Node("Footer", vPanel), Bottom, new Vector2(0, 270), new Vector2(800, 120)), body, "Show this screen to the event admin.", HintSize + 2, 26, UIController.Warn, TextAlignmentOptions.Center);
            var victoryPhoto = MakeButton(vPanel, "PhotoButton", "SAVE PHOTO", Bottom, new Vector2(0, 85), new Vector2(640, 160), ButtonSize);
            Ref("victoryPhotoButton", victoryPhoto);
            hideForPhotos.Add(victoryPhoto.gameObject);
            Ref("victoryScreen", victory.gameObject);

            login.gameObject.SetActive(true);
            map.gameObject.SetActive(false);
            victory.gameObject.SetActive(false);
        }

        static ZoneRow MakeZoneRow(RectTransform content)
        {
            var rt = Node("ZoneRowTemplate", content);
            rt.sizeDelta = new Vector2(0, 170);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = 170;

            var bg = Img(rt, buttonSprite, Color.white, true);
            Sliced(bg, 170);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            Tint(button);

            var name = Label(Stretch(Node("Name", rt), 200, 22, 400, 22), heading, "Zone", 48, 26, UIController.Cream, TextAlignmentOptions.MidlineLeft);
            name.textWrappingMode = TextWrappingModes.NoWrap; // one line; auto-size shrinks long names

            var chip = Node("Chip", rt);
            chip.anchorMin = chip.anchorMax = new Vector2(1f, 0.5f);
            chip.pivot = new Vector2(1f, 0.5f);
            chip.anchoredPosition = new Vector2(-185, 0);
            chip.sizeDelta = new Vector2(190, 88);
            var chipBg = Img(chip, roundSprite, new Color(0.25f, 0.2f, 0.15f, 0.9f), false);
            chipBg.type = Image.Type.Sliced;
            chipBg.pixelsPerUnitMultiplier = 0.35f;
            var chipText = Label(Stretch(Node("Text", chip), 10, 6, 10, 6), heading, "GO", 34, 20, Color.white, TextAlignmentOptions.Center);

            var zr = rt.gameObject.AddComponent<ZoneRow>();
            zr.button = button;
            zr.background = bg;
            zr.nameText = name;
            zr.chipText = chipText;
            zr.chipBackground = chipBg;
            rt.gameObject.SetActive(false);
            return zr;
        }

        // ======================= HUD (inside a zone) =======================

        static TMP_Text BuildHud(Transform root, System.Action<string, Object> Ref)
        {
            var canvas = MakeCanvas("Canvas_HUD", root, 20);
            var safe = Node("SafeArea", canvas);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeArea>();
            var hud = Node("HUD", safe);
            Stretch(hud);

            var top = Node("TopBar", hud);
            top.anchorMin = new Vector2(0, 1);
            top.anchorMax = new Vector2(1, 1);
            top.pivot = new Vector2(0.5f, 1);
            top.offsetMin = new Vector2(0, -215);
            top.offsetMax = Vector2.zero;
            Img(top, null, Shade, false);
            Ref("scoreText", Label(Place(Node("Score", top), TopLeft, new Vector2(40, -25), new Vector2(480, 70)), heading, "Score 0", 40, 26, UIController.Cream, TextAlignmentOptions.MidlineLeft));
            Ref("timerText", Label(Place(Node("Timer", top), TopRight, new Vector2(-40, -25), new Vector2(480, 70)), heading, "00:00:00", 40, 26, UIController.Cream, TextAlignmentOptions.MidlineRight));
            Ref("zoneTitle", Label(Place(Node("ZoneTitle", top), Top, new Vector2(0, -105), new Vector2(760, 95)), heading, "", 54, 34, UIController.Gold, TextAlignmentOptions.Center));

            // Round camera button (screenshot) at the right of the zone title.
            var photo = Place(Node("PhotoButton", top), TopRight, new Vector2(-30, -92), new Vector2(118, 118));
            var photoBg = Img(photo, roundSprite, new Color(0.13f, 0.085f, 0.05f, 0.95f), true);
            photoBg.type = Image.Type.Sliced;
            photoBg.pixelsPerUnitMultiplier = 0.25f;
            var photoRim = photo.gameObject.AddComponent<Outline>();
            photoRim.effectColor = UIController.Gold;
            photoRim.effectDistance = new Vector2(3, -3);
            Img(Place(Node("Icon", photo), Center, Vector2.zero, new Vector2(70, 70)), AssetDatabase.LoadAssetAtPath<Sprite>(CameraSpritePath), UIController.Gold, false);
            var photoButton = photo.gameObject.AddComponent<Button>();
            photoButton.targetGraphic = photoBg;
            Tint(photoButton);
            Ref("hudPhotoButton", photoButton);
            hideForPhotos.Add(photo.gameObject);

            var tracking = Place(Node("TrackingPill", hud), Top, new Vector2(0, -240), new Vector2(940, 92));
            Img(tracking, roundSprite, Shade, false).type = Image.Type.Sliced;
            hideForPhotos.Add(tracking.gameObject);
            Ref("trackingText", Label(Stretch(Node("Text", tracking), 24, 8, 24, 8), body, "Searching for targets...", HintSize + 2, 26, UIController.Warn, TextAlignmentOptions.Center));

            Ref("checklist", BuildChecklist(hud));

            var debug = Label(Stretch(Node("Debug", hud), 30, 0, 30, 0), body, "", 26, 26, Color.white, TextAlignmentOptions.TopLeft, autoSize: false);
            var drt = debug.rectTransform;
            drt.anchorMin = new Vector2(0, 1);
            drt.anchorMax = new Vector2(1, 1);
            drt.pivot = new Vector2(0.5f, 1);
            hideForPhotos.Add(debug.gameObject);
            drt.offsetMin = new Vector2(30, -1030);
            drt.offsetMax = new Vector2(-30, -590);
            debug.richText = true;
            debug.outlineWidth = 0.2f;
            debug.outlineColor = new Color32(0, 0, 0, 255);

            var hint = Place(Node("HintPill", hud), Bottom, new Vector2(0, 250), new Vector2(1000, 160));
            Img(hint, roundSprite, Shade, false).type = Image.Type.Sliced;
            hideForPhotos.Add(hint.gameObject);
            Ref("hintText", Label(Stretch(Node("Text", hint), 28, 12, 28, 12), body, "", HintSize + 2, 24, UIController.Cream, TextAlignmentOptions.Center));

            var back = MakeButton(hud, "BackButton", "BACK", BottomLeft, new Vector2(40, 60), new Vector2(380, 150), 44);
            var scan = MakeButton(hud, "ScanButton", "SCAN", BottomRight, new Vector2(-40, 50), new Vector2(600, 175), 58);
            Ref("backButton", back);
            Ref("scanButton", scan);
            hideForPhotos.Add(back.gameObject);
            hideForPhotos.Add(scan.gameObject);

            // Camera permission banner (shown only when Android denies the camera).
            var banner = Place(Node("PermissionBanner", hud), Center, new Vector2(0, 40), new Vector2(980, 520));
            Img(banner, roundSprite, Panel, true).type = Image.Type.Sliced;
            Label(Place(Node("Text", banner), Top, new Vector2(0, -40), new Vector2(880, 230)), body,
                "<b>Camera access is off.</b>\nAR Hunt needs the camera to find the targets.", 44, 28, UIController.Cream, TextAlignmentOptions.Center);
            Ref("permissionAllow", MakeButton(banner, "AllowButton", "ALLOW", BottomLeft, new Vector2(40, 50), new Vector2(430, 160), 44));
            Ref("permissionSettings", MakeButton(banner, "SettingsButton", "SETTINGS", BottomRight, new Vector2(-40, 50), new Vector2(430, 160), 44));
            Ref("permissionBanner", banner.gameObject);
            banner.gameObject.SetActive(false);
            Ref("hud", hud.gameObject);
            hud.gameObject.SetActive(false);
            return debug;
        }

        /// <summary>"SOLVED x / y" and one checkbox per riddle of the zone, under the tracking line.</summary>
        static RiddleChecklist BuildChecklist(RectTransform hud)
        {
            var pill = Place(Node("Checklist", hud), Top, new Vector2(0, -350), new Vector2(940, 215));
            Img(pill, roundSprite, Shade, false).type = Image.Type.Sliced;
            var count = Label(Place(Node("Count", pill), Top, new Vector2(0, -12), new Vector2(880, 62)), heading, "SOLVED 0 / 0", CaptionSize + 2, 22, UIController.Gold, TextAlignmentOptions.Center);

            var row = Place(Node("Boxes", pill), Bottom, new Vector2(0, 18), new Vector2(880, 124));
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 26;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            var box = Node("BoxTemplate", row);
            box.sizeDelta = new Vector2(120, 120);
            var bg = Img(box, roundSprite, new Color(0.12f, 0.08f, 0.05f, 1f), false);
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 0.4f;
            var outline = box.gameObject.AddComponent<Outline>();
            outline.effectColor = UIController.Gold;
            outline.effectDistance = new Vector2(3, -3);
            var check = Place(Node("Check", box), Center, Vector2.zero, new Vector2(92, 92));
            Img(check, AssetDatabase.LoadAssetAtPath<Sprite>(CheckSpritePath), new Color(0.25f, 0.14f, 0.05f), false);
            var number = Label(Stretch(Node("Number", box)), heading, "1", 54, 30, UIController.Cream, TextAlignmentOptions.Center);

            var rb = box.gameObject.AddComponent<RiddleBox>();
            rb.background = bg;
            rb.check = check.GetComponent<Image>();
            rb.number = number;
            rb.outline = outline;
            box.gameObject.SetActive(false);

            var list = pill.gameObject.AddComponent<RiddleChecklist>();
            var so = new SerializedObject(list);
            so.FindProperty("boxRoot").objectReferenceValue = row;
            so.FindProperty("boxTemplate").objectReferenceValue = rb;
            so.FindProperty("countText").objectReferenceValue = count;
            so.ApplyModifiedPropertiesWithoutUndo();
            return list;
        }

        // ======================= dialogs (riddle, master riddle) =======================

        static void BuildDialogs(Transform root, System.Action<string, Object> Ref)
        {
            var canvas = MakeCanvas("Canvas_Dialogs", root, 30);
            var dim = Node("Dim", canvas);
            Stretch(dim);
            Img(dim, null, new Color(0f, 0f, 0f, 0.7f), true);
            Ref("dialogDim", dim.gameObject);
            dim.gameObject.SetActive(false);

            var safe = Node("SafeArea", canvas);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeArea>();

            BuildDialog(safe, "RiddleDialog", "riddle", Ref);
            BuildDialog(safe, "MasterDialog", "master", Ref);

            BuildRulesDialog(safe, Ref);

            // Admin reset confirmation (long-press THE MAP or VICTORY! for 3 s).
            var reset = Stretch(Node("ResetDialog", safe));
            Img(reset, null, new Color(0f, 0f, 0f, 0.7f), true);
            var rPanel = FramedPanel(reset, "Panel", new Vector2(940, 900));
            Label(Place(Node("Title", rPanel), Top, new Vector2(0, -120), new Vector2(820, 140)), heading, "RESET THIS PHONE?", 60, 36, UIController.Gold, TextAlignmentOptions.Center);
            Label(Place(Node("Text", rPanel), Center, new Vector2(0, 40), new Vector2(800, 300)), body,
                "Deletes this team's progress, score and time so a new team can log in.\n<b>This cannot be undone.</b>", 42, 28, UIController.Cream, TextAlignmentOptions.Center);
            Ref("resetCancel", MakeButton(rPanel, "CancelButton", "CANCEL", BottomLeft, new Vector2(60, 80), new Vector2(390, 150), 42));
            Ref("resetConfirm", MakeButton(rPanel, "ResetButton", "RESET", BottomRight, new Vector2(-60, 80), new Vector2(390, 150), 42));
            Ref("resetDialog", reset.gameObject);
            reset.gameObject.SetActive(false);

            // White flash when a photo is taken (not in the photo itself: shown after the capture).
            var flash = Stretch(Node("PhotoFlash", canvas));
            Ref("photoFlash", Img(flash, null, new Color(1f, 1f, 1f, 0f), false));
            flash.gameObject.SetActive(false);

            // Toast (messages and the Share button after a photo).
            var toast = Place(Node("Toast", safe), Bottom, new Vector2(0, 470), new Vector2(980, 170));
            Img(toast, roundSprite, new Color(0.06f, 0.04f, 0.02f, 0.92f), true).type = Image.Type.Sliced;
            Ref("toastText", Label(Stretch(Node("Text", toast), 34, 14, 290, 14), body, "", 36, 24, UIController.Cream, TextAlignmentOptions.MidlineLeft));
            Ref("toastShareButton", MakeButton(toast, "ShareButton", "SHARE", Right, new Vector2(-24, 0), new Vector2(250, 120), 38));
            Ref("toast", toast.gameObject);
            hideForPhotos.Add(toast.gameObject);
            toast.gameObject.SetActive(false);
        }

        static void BuildDialog(RectTransform parent, string name, string prefix, System.Action<string, Object> Ref)
        {
            var container = Node(name, parent);
            Stretch(container);
            var panel = FramedPanel(container, "Panel", new Vector2(1000, 1620));

            Ref(prefix + "Back", MakeButton(panel, "BackButton", "BACK", TopLeft, new Vector2(60, -60), new Vector2(340, 120), 40));
            Ref(prefix + "Title", Label(Place(Node("Title", panel), Top, new Vector2(0, -195), new Vector2(860, 160)), heading, "Riddle", DialogTitleSize, 34, UIController.Gold, TextAlignmentOptions.Center));

            var scroll = MakeScroll(panel, "RiddleText", out var content, 0f, new RectOffset(10, 10, 10, 10));
            Stretch(scroll, 80, 590, 80, 370);
            var text = Label(Node("Text", content), body, "", BodySize, BodySize, UIController.Cream, TextAlignmentOptions.Top, autoSize: false);
            text.lineSpacing = 12;
            Ref(prefix + "Body", text);
            Ref(prefix + "Scroll", scroll.GetComponent<ScrollRect>());

            Ref(prefix + "Feedback", Label(Place(Node("Feedback", panel), Bottom, new Vector2(0, 450), new Vector2(880, 120)), body, "", HintSize, 24, UIController.Cream, TextAlignmentOptions.Center));
            var input = MakeInput(panel, "AnswerInput", "Your answer", Bottom, new Vector2(0, 275), new Vector2(880, 160));
            Ref(prefix + "Input", input);
            Ref(prefix + "Submit", MakeButton(panel, "SubmitButton", "SUBMIT", Bottom, new Vector2(0, 75), new Vector2(620, 170), ButtonSize + 2));
            if (prefix == "riddle") BuildRiddleSuccess(panel, Ref);

            var lift = panel.gameObject.AddComponent<KeyboardLift>();
            lift.keepVisible = (RectTransform)input.transform;

            Ref(prefix == "riddle" ? "riddleDialog" : "masterDialog", container.gameObject);
            container.gameObject.SetActive(false);
        }

        /// <summary>How to play: paged rules for a new team (text in Assets/Data/Rules.asset).</summary>
        static void BuildRulesDialog(RectTransform parent, System.Action<string, Object> Ref)
        {
            var container = Stretch(Node("RulesDialog", parent));
            Img(container, null, new Color(0f, 0f, 0f, 0.75f), true);
            var panel = FramedPanel(container, "Panel", new Vector2(1000, 1620));

            Label(Place(Node("Header", panel), Top, new Vector2(0, -95), new Vector2(560, 60)), heading, "HOW TO PLAY", CaptionSize + 4, 24, UIController.Cream, TextAlignmentOptions.Center);
            Ref("rulesSkip", MakeButton(panel, "SkipButton", "SKIP", TopRight, new Vector2(-60, -60), new Vector2(250, 110), 36));
            Ref("rulesTitle", Label(Place(Node("Title", panel), Top, new Vector2(0, -190), new Vector2(860, 140)), heading, "The Goal", 64, 40, UIController.Gold, TextAlignmentOptions.Center));

            var scroll = MakeScroll(panel, "Body", out var content, 0f, new RectOffset(10, 10, 10, 10));
            Stretch(scroll, 90, 430, 90, 350);
            var text = Label(Node("Text", content), body, "", 46, 46, UIController.Cream, TextAlignmentOptions.Top, autoSize: false);
            text.lineSpacing = 14;
            Ref("rulesBody", text);
            Ref("rulesScroll", scroll.GetComponent<ScrollRect>());

            var dots = Place(Node("Dots", panel), Bottom, new Vector2(0, 300), new Vector2(700, 40));
            var row = dots.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 24;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = false;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var dot = Node("DotTemplate", dots);
            dot.sizeDelta = new Vector2(30, 30);
            var dotImg = Img(dot, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"), UIController.Gold, false);
            dot.gameObject.SetActive(false);
            Ref("rulesDots", dots);
            Ref("rulesDotTemplate", dotImg);

            Ref("rulesBack", MakeButton(panel, "BackButton", "BACK", BottomLeft, new Vector2(60, 85), new Vector2(380, 160), 44));
            var next = MakeButton(panel, "NextButton", "NEXT", BottomRight, new Vector2(-60, 85), new Vector2(440, 160), 46);
            Ref("rulesNext", next);
            Ref("rulesNextLabel", next.GetComponentInChildren<TextMeshProUGUI>(true));

            Ref("rulesDialog", container.gameObject);
            container.gameObject.SetActive(false);
        }

        const string RulesAssetPath = "Assets/Data/Rules.asset";

        /// <summary>Creates Assets/Data/Rules.asset with the default pages if it doesn't exist; never overwrites edits.</summary>
        static RulesContent EnsureRulesAsset()
        {
            var rules = AssetDatabase.LoadAssetAtPath<RulesContent>(RulesAssetPath);
            if (rules != null) return rules;
            rules = ScriptableObject.CreateInstance<RulesContent>();
            rules.pages = RulesContent.DefaultPages();
            AssetDatabase.CreateAsset(rules, RulesAssetPath);
            AssetDatabase.SaveAssets();
            Note($"Created {RulesAssetPath} with {rules.pages.Count} default pages.");
            return rules;
        }

        /// <summary>Shown in the riddle dialog after a correct answer: CORRECT!, points, next clue, CONTINUE.</summary>
        static void BuildRiddleSuccess(RectTransform panel, System.Action<string, Object> Ref)
        {
            var group = Stretch(Node("Success", panel));
            Label(Place(Node("Correct", group), Top, new Vector2(0, -250), new Vector2(860, 210)), heading, "CORRECT!", 124, 70, UIController.Good, TextAlignmentOptions.Center);
            Ref("successPoints", Label(Place(Node("Points", group), Top, new Vector2(0, -450), new Vector2(860, 110)), heading, "+10 POINTS", 66, 40, UIController.Gold, TextAlignmentOptions.Center));

            var cluePill = Place(Node("CluePill", group), Center, new Vector2(0, -60), new Vector2(860, 560));
            Img(cluePill, roundSprite, new Color(0f, 0f, 0f, 0.35f), false).type = Image.Type.Sliced;
            Ref("successClue", Label(Stretch(Node("Clue", cluePill), 40, 30, 40, 30), body, "", 46, 30, UIController.Cream, TextAlignmentOptions.Center));

            Ref("continueButton", MakeButton(group, "ContinueButton", "CONTINUE", Bottom, new Vector2(0, 75), new Vector2(660, 170), ButtonSize + 2));
            Ref("riddleSuccess", group.gameObject);
            group.gameObject.SetActive(false);
        }

        static RectTransform FramedPanel(RectTransform parent, string name, Vector2 size)
        {
            var panel = Place(Node(name, parent), Center, Vector2.zero, size);
            Img(panel, roundSprite, Panel, true).type = Image.Type.Sliced;
            var frame = Node("Frame", panel);
            Stretch(frame, -14, -14, -14, -14);
            Img(frame, frameSprite, Color.white, false);
            return panel;
        }

        // ======================= building blocks =======================

        static readonly Vector2 Center = new Vector2(0.5f, 0.5f), Top = new Vector2(0.5f, 1f), Bottom = new Vector2(0.5f, 0f), Right = new Vector2(1f, 0.5f);
        static readonly Vector2 TopLeft = new Vector2(0f, 1f), TopRight = new Vector2(1f, 1f), BottomLeft = new Vector2(0f, 0f), BottomRight = new Vector2(1f, 0f);

        static RectTransform MakeCanvas(string name, Transform parent, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return (RectTransform)go.transform;
        }

        static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static RectTransform Stretch(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static Image Img(RectTransform rt, Sprite sprite, Color color, bool raycast)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>9-slice the ornate art so its borders take about 80 % of the height at most.</summary>
        static void Sliced(Image img, float height)
        {
            img.type = Image.Type.Sliced;
            var b = img.sprite.border;
            img.pixelsPerUnitMultiplier = Mathf.Max(1f, (b.y + b.w) / (0.8f * height));
        }

        static TextMeshProUGUI Label(RectTransform rt, TMP_FontAsset font, string text, float size, float min, Color color,
            TextAlignmentOptions align, bool autoSize = true)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.enableAutoSizing = autoSize;
            t.fontSizeMin = min;
            t.fontSizeMax = size;
            t.color = color;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = autoSize ? TextOverflowModes.Ellipsis : TextOverflowModes.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static Button MakeButton(RectTransform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, float fontSize)
        {
            var rt = Place(Node(name, parent), anchor, pos, size);
            var img = Img(rt, buttonSprite, Color.white, true);
            Sliced(img, size.y);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            Tint(b);
            float side = Mathf.Max(30f, img.sprite.border.x / img.pixelsPerUnitMultiplier * 0.5f); // labels may overlap the inner rim, not the diamond caps
            Label(Stretch(Node("Label", rt), side, size.y * 0.16f, side, size.y * 0.16f), heading, label, fontSize, fontSize * 0.6f, UIController.Cream, TextAlignmentOptions.Center);
            return b;
        }

        static void Tint(Button b)
        {
            var c = b.colors;
            c.normalColor = Color.white;
            c.highlightedColor = new Color(1f, 0.96f, 0.88f);
            c.pressedColor = new Color(0.78f, 0.7f, 0.6f);
            c.selectedColor = Color.white;
            c.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.75f);
            b.colors = c;
        }

        static TMP_InputField MakeInput(RectTransform parent, string name, string placeholder, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = Place(Node(name, parent), anchor, pos, size);
            var img = Img(rt, inputSprite, Color.white, true);
            Sliced(img, size.y);

            var area = Stretch(Node("TextArea", rt), 70, 24, 70, 24);
            area.gameObject.AddComponent<RectMask2D>();
            var ph = Label(Stretch(Node("Placeholder", area)), body, placeholder, 46, 46, new Color(1f, 0.95f, 0.86f, 0.5f), TextAlignmentOptions.MidlineLeft, autoSize: false);
            ph.fontStyle = FontStyles.Italic;
            ph.textWrappingMode = TextWrappingModes.NoWrap;
            var txt = Label(Stretch(Node("Text", area)), body, "", 46, 46, UIController.Cream, TextAlignmentOptions.MidlineLeft, autoSize: false);
            txt.textWrappingMode = TextWrappingModes.NoWrap;

            var input = rt.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = img;
            input.textViewport = area;
            input.textComponent = txt;
            input.placeholder = ph;
            input.fontAsset = body;
            input.pointSize = 46;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.characterLimit = 60;
            input.onFocusSelectAll = true;
            input.caretColor = UIController.Cream;
            input.customCaretColor = true;
            input.caretWidth = 3;
            return input;
        }

        static RectTransform MakeScroll(RectTransform parent, string name, out RectTransform content, float spacing, RectOffset padding)
        {
            var rt = Node(name, parent);
            var scroll = rt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 30f;

            var viewport = Stretch(Node("Viewport", rt));
            viewport.gameObject.AddComponent<RectMask2D>();
            Img(viewport, null, new Color(0, 0, 0, 0), true); // catches drags

            content = Node("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            return rt;
        }

        // ======================= assets =======================

        static void PrepareSprites()
        {
            SetCroppedSprite(ButtonSpritePath, ButtonRect, ButtonBorder);
            SetCroppedSprite(InputSpritePath, InputRect, InputBorder);
            SetSprite(FrameSpritePath, Vector4.zero);
            SetSprite(BackgroundSpritePath, Vector4.zero);
            SetSprite(CheckSpritePath, Vector4.zero);
            SetSprite(CameraSpritePath, Vector4.zero);
        }

        static void SetSprite(string path, Vector4 border)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Note($"ERROR: no texture at {path}."); return; }
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            bool changed = ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single
                           || ti.spriteBorder != border || settings.spriteMeshType != SpriteMeshType.FullRect || ti.mipmapEnabled;
            if (!changed) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(settings);
            ti.spriteBorder = border;
            ti.SaveAndReimport();
            Note($"Sprite settings: {Path.GetFileName(path)} (single, border {border}).");
        }

        /// <summary>One sprite cut to the visible rect of the texture, with 9-slice borders.</summary>
        static void SetCroppedSprite(string path, Rect rect, Vector4 border)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Note($"ERROR: no texture at {path}."); return; }

            var factory = new UnityEditor.U2D.Sprites.SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(ti);
            dp.InitSpriteEditorDataProvider();
            var current = dp.GetSpriteRects();
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            if (ti.spriteImportMode == SpriteImportMode.Multiple && current.Length == 1 && current[0].rect == rect
                && current[0].border == border && settings.spriteMeshType == SpriteMeshType.FullRect && !ti.mipmapEnabled)
                return;

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Multiple;
            ti.mipmapEnabled = false;
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(settings);

            dp = factory.GetSpriteEditorDataProviderFromObject(ti);
            dp.InitSpriteEditorDataProvider();
            var id = current.Length > 0 ? current[0].spriteID : GUID.Generate();
            dp.SetSpriteRects(new[]
            {
                new UnityEditor.SpriteRect
                {
                    name = Path.GetFileNameWithoutExtension(path) + "_visible",
                    rect = rect,
                    border = border,
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    spriteID = id,
                }
            });
            dp.Apply();
            ti.SaveAndReimport();
            Note($"Sprite: {Path.GetFileName(path)} cropped to {rect}, border {border}.");
        }

        static TMP_FontAsset EnsureFontAsset(string ttfPath, string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;
            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null) { Note($"ERROR: no font at {ttfPath}."); return null; }

            var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = Path.GetFileNameWithoutExtension(assetPath);
            const string chars = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~•‘’“”–—…";
            fa.TryAddCharacters(chars, out string missing);
            if (!string.IsNullOrEmpty(missing)) Note($"Cinzel has no glyphs for: {missing} (the fallback font is used).");

            AssetDatabase.CreateAsset(fa, assetPath);
            for (int i = 0; i < fa.atlasTextures.Length; i++)
            {
                fa.atlasTextures[i].name = $"{fa.name} Atlas {i}";
                AssetDatabase.AddObjectToAsset(fa.atlasTextures[i], fa);
            }
            fa.material.name = fa.name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFontPath);
            if (fallback != null) fa.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            Note($"Created {assetPath}.");
            return fa;
        }

        static void Note(string line) => Log.Add(line);
        static void Flush() { foreach (var l in Log) Debug.Log("[UiBuilder] " + l); }
    }
}
