using System.IO;
using System.Linq;
using ARHunt.Data;
using ARHunt.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ARHunt.EditorTools
{
    /// <summary>
    /// AR-Hunt > Preview UI Screens: renders Login, Map, HUD, Riddle, Master riddle and Victory to PNG
    /// files at 1080 × 1920 with real content (the longest riddle, every zone), without saving the scene.
    /// Output: ui-preview/ (git-ignored). Batch mode (needs a display, so no -nographics):
    ///   Unity -batchmode -projectPath . -executeMethod ARHunt.EditorTools.UiPreview.RunBatch
    /// </summary>
    public static class UiPreview
    {
        const int Width = 1080, Height = 1920;

        [MenuItem("AR-Hunt/Preview UI Screens")]
        public static void RunFromMenu()
        {
            string folder = Render();
            EditorUtility.RevealInFinder(folder);
        }

        public static void RunBatch()
        {
            try { Render(); EditorApplication.Exit(0); }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static string Render()
        {
            string folder = Path.GetFullPath("ui-preview");
            Directory.CreateDirectory(folder);
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            var root = scene.GetRootGameObjects().First(r => r.name == "UIRoot");
            var db = AssetDatabase.LoadAssetAtPath<ZoneDatabase>("Assets/Data/ZoneDatabase.asset");

            var rtex = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            var camGo = new GameObject("PreviewCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.28f, 0.3f, 0.27f); // stands in for the camera feed
            cam.targetTexture = rtex;
            cam.orthographic = true;

            var canvases = root.GetComponentsInChildren<Canvas>(true);
            foreach (var c in canvases)
            {
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = 10 + (40 - c.sortingOrder) * 0.1f;
            }

            T Find<T>(string path) where T : Component => root.transform.Find(path)?.GetComponent<T>();
            GameObject Go(string path) => root.transform.Find(path)?.gameObject;
            void Show(params string[] on)
            {
                foreach (var p in new[] { "Canvas_Screens/Background", "Canvas_Screens/SafeArea/LoginScreen", "Canvas_Screens/SafeArea/MapScreen",
                             "Canvas_Screens/SafeArea/VictoryScreen", "Canvas_HUD/SafeArea/HUD", "Canvas_Dialogs/Dim",
                             "Canvas_Dialogs/SafeArea/RiddleDialog", "Canvas_Dialogs/SafeArea/MasterDialog", "Canvas_Dialogs/SafeArea/RulesDialog" })
                    Go(p)?.SetActive(on.Contains(p));
            }
            void Text(string path, string s) { var t = Find<TMP_Text>(path); if (t != null) t.text = s; }
            void Shot(string name)
            {
                Canvas.ForceUpdateCanvases();
                foreach (var t in root.GetComponentsInChildren<TMP_Text>(false)) t.ForceMeshUpdate();
                Canvas.ForceUpdateCanvases();
                cam.Render();
                var prev = RenderTexture.active;
                RenderTexture.active = rtex;
                var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                Debug.Log("[UiPreview] " + Path.Combine(folder, name + ".png"));
            }

            // Login
            Show("Canvas_Screens/Background", "Canvas_Screens/SafeArea/LoginScreen");
            Text("Canvas_Screens/SafeArea/LoginScreen/Message", "Enter your team name and tap Start.");
            Shot("1_login");

            // Map: one row per zone, like UIController builds them.
            Show("Canvas_Screens/Background", "Canvas_Screens/SafeArea/MapScreen");
            var content = root.transform.Find("Canvas_Screens/SafeArea/MapScreen/ZoneList/Viewport/Content");
            var template = content.Find("ZoneRowTemplate").GetComponent<ZoneRow>();
            int i = 0;
            foreach (var z in db.zones.Where(z => !z.isFinal))
            {
                var row = Object.Instantiate(template, content);
                row.gameObject.SetActive(true);
                if (i < 2) row.Set(z.DisplayNameOrId, "DONE", new Color(0.18f, 0.45f, 0.2f, 0.95f), false, false);
                else if (i == 2) row.Set(z.DisplayNameOrId, "GO", new Color(0.75f, 0.5f, 0.12f, 1f), true, true);
                else row.Set(z.DisplayNameOrId, "LOCKED", new Color(0.25f, 0.2f, 0.15f, 0.9f), false, false);
                i++;
            }
            var final = Object.Instantiate(template, content);
            final.gameObject.SetActive(true);
            final.Set("Final", "SOON", new Color(0.3f, 0.3f, 0.3f, 0.85f), false, false);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)content);
            Text("Canvas_Screens/SafeArea/MapScreen/TeamLine", "TeamAlpha   •   Score 70   •   00:42:10");
            Text("Canvas_Screens/SafeArea/MapScreen/NextStop", $"Your next stop: <b>{db.zones[2].DisplayNameOrId}</b>. Go there, then tap GO.");
            Shot("2_map");

            // HUD
            Show("Canvas_HUD/SafeArea/HUD");
            Text("Canvas_HUD/SafeArea/HUD/TopBar/Score", "Score 70");
            Text("Canvas_HUD/SafeArea/HUD/TopBar/Timer", "00:42:10");
            Text("Canvas_HUD/SafeArea/HUD/TopBar/ZoneTitle", "Academic Block");
            Text("Canvas_HUD/SafeArea/HUD/TrackingPill/Text", "<color=#78EB78>Target in view: tap SCAN</color>");
            Text("Canvas_HUD/SafeArea/HUD/HintPill/Text", "<color=#F2C46D><b>Next clue:</b> Near the ____ (placeholder clue for Acdemic_3; edit it in ZoneDatabase)</color>");
            var acad = db.zones.First(z => z.id == "Acdemic");
            var progress = new ARHunt.Core.HuntProgress { teamName = "TeamAlpha", zoneOrder = new System.Collections.Generic.List<string> { "Acdemic" } };
            progress.solvedTargetIds.Add(acad.riddles[0].targetId);
            progress.solvedTargetIds.Add(acad.riddles[1].targetId);
            root.transform.Find("Canvas_HUD/SafeArea/HUD/Checklist").GetComponent<RiddleChecklist>().Show(acad, new ARHunt.Core.HuntSession(db, progress));
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)root.transform.Find("Canvas_HUD/SafeArea/HUD/Checklist/Boxes"));
            Text("Canvas_HUD/SafeArea/HUD/Debug", "<color=#5f5>SCANNING: ON</color>  state Scanning  camera ON\nVuforia init NONE, initialised True, running True\ntargets 30, events 12, last Acdemic_3 TRACKED/NORMAL\nin view: Acdemic_3(T)  best Acdemic_3\nzone Acdemic: Acdemic_1 (done), Acdemic_2 (done), Acdemic_3, Acdemic_4, Acdemic_5\nlast scan Matched: Target found!");
            Shot("3_hud");

            // Riddle: the longest riddle text in the database.
            var longest = db.zones.SelectMany(z => z.riddles).OrderByDescending(r => (r.text ?? "").Length).First();
            Show("Canvas_HUD/SafeArea/HUD", "Canvas_Dialogs/Dim", "Canvas_Dialogs/SafeArea/RiddleDialog");
            Text("Canvas_Dialogs/SafeArea/RiddleDialog/Panel/Title", longest.title);
            Text("Canvas_Dialogs/SafeArea/RiddleDialog/Panel/RiddleText/Viewport/Content/Text", longest.text);
            Text("Canvas_Dialogs/SafeArea/RiddleDialog/Panel/Feedback", "Type your answer and tap Submit.");
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)root.transform.Find("Canvas_Dialogs/SafeArea/RiddleDialog/Panel/RiddleText/Viewport/Content"));
            Shot("4_riddle_longest_" + longest.targetId);

            // Riddle answered correctly: the success view replaces the riddle.
            const string rd = "Canvas_Dialogs/SafeArea/RiddleDialog/Panel/";
            foreach (var p in new[] { "RiddleText", "Feedback", "AnswerInput", "SubmitButton", "BackButton", "Title" }) Go(rd + p)?.SetActive(false);
            Go(rd + "Success")?.SetActive(true);
            Text(rd + "Success/Points", "+10 POINTS");
            Text(rd + "Success/CluePill/Clue", "<size=80%><color=#F2C46D>YOUR NEXT CLUE IS WAITING</color></size>\nTap CONTINUE, then point your camera at this sign again to reveal it.");
            Shot("4b_riddle_correct");
            foreach (var p in new[] { "RiddleText", "Feedback", "AnswerInput", "SubmitButton", "BackButton", "Title" }) Go(rd + p)?.SetActive(true);
            Go(rd + "Success")?.SetActive(false);

            // Master riddle: the longest master riddle.
            var master = db.zones.OrderByDescending(z => (z.masterRiddleText ?? "").Length).First();
            Show("Canvas_HUD/SafeArea/HUD", "Canvas_Dialogs/Dim", "Canvas_Dialogs/SafeArea/MasterDialog");
            Text("Canvas_Dialogs/SafeArea/MasterDialog/Panel/Title", "Master Riddle\n<size=70%>" + master.DisplayNameOrId + "</size>");
            Text("Canvas_Dialogs/SafeArea/MasterDialog/Panel/RiddleText/Viewport/Content/Text", master.masterRiddleText);
            Text("Canvas_Dialogs/SafeArea/MasterDialog/Panel/Feedback", "<color=#FFD659>Every target here is solved! Answer this to unlock your next zone.</color>");
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)root.transform.Find("Canvas_Dialogs/SafeArea/MasterDialog/Panel/RiddleText/Viewport/Content"));
            Shot("5_master_" + master.id);

            // How to play: first and last page, as a new team sees them over the Map.
            var rules = AssetDatabase.LoadAssetAtPath<RulesContent>("Assets/Data/Rules.asset");
            if (rules != null && rules.pages.Count > 0)
            {
                const string rp = "Canvas_Dialogs/SafeArea/RulesDialog";
                var dots = root.transform.Find(rp + "/Panel/Dots");
                var dotTemplate = dots.Find("DotTemplate").gameObject;
                var dotList = new System.Collections.Generic.List<GameObject>();
                for (int d = 0; d < rules.pages.Count; d++) { var g = Object.Instantiate(dotTemplate, dots); g.SetActive(true); dotList.Add(g); }
                foreach (int page in new[] { 0, rules.pages.Count - 1 })
                {
                    Show("Canvas_Screens/Background", "Canvas_Screens/SafeArea/MapScreen", rp);
                    Go(rp + "/Panel/SkipButton")?.SetActive(false);
                    Text(rp + "/Panel/Title", rules.pages[page].title);
                    Text(rp + "/Panel/Body/Viewport/Content/Text", rules.pages[page].body);
                    Text(rp + "/Panel/NextButton/Label", page == rules.pages.Count - 1 ? "LET'S GO" : "NEXT");
                    for (int d = 0; d < dotList.Count; d++) dotList[d].GetComponent<Image>().color = d == page ? UIController.Gold : new Color(1f, 0.95f, 0.86f, 0.3f);
                    LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)dots);
                    LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)root.transform.Find(rp + "/Panel/Body/Viewport/Content"));
                    Shot($"0_rules_page{page + 1}");
                }
                Go(rp)?.SetActive(false);
            }

            // Victory
            Show("Canvas_Screens/Background", "Canvas_Screens/SafeArea/VictoryScreen");
            Text("Canvas_Screens/SafeArea/VictoryScreen/Panel/Details", "<b>TeamAlpha</b>\n\nScore  <b>460</b>\nTime  <b>02:14:37</b>");
            Shot("6_victory");

            Object.DestroyImmediate(camGo);
            rtex.Release();
            // The scene is not saved: the preview changes (camera, canvas modes, rows) are thrown away.
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            return folder;
        }
    }
}
