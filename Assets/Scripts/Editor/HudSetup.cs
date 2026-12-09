using System.Collections.Generic;
using System.Linq;
using ARHunt.AR;
using ARHunt.Core;
using ARHunt.Dev;
using ARHunt.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ARHunt.EditorTools
{
    /// <summary>
    /// AR-Hunt > Setup > Apply HUD Layout: lays out the HUD texts so they fit the screen
    /// (wrap and shrink, no overflow, readable over the camera feed), adds the live tracking line and
    /// the development-only scan debug overlay, and wires them. Safe to run again.
    /// Batch mode: -executeMethod ARHunt.EditorTools.HudSetup.RunBatch
    /// </summary>
    public static class HudSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        static readonly List<string> Log = new List<string>();

        [MenuItem("AR-Hunt/Setup/Apply HUD Layout")]
        public static void RunFromMenu()
        {
            bool ok = Apply(EditorSceneManager.GetActiveScene().path == ScenePath ? null : ScenePath);
            EditorUtility.DisplayDialog("Apply HUD Layout", (ok ? "Done.\n\n" : "FAILED.\n\n") + string.Join("\n", Log), "OK");
        }

        public static void RunBatch()
        {
            bool ok = false;
            try { ok = Apply(ScenePath); }
            catch (System.Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Apply(string openPath)
        {
            Log.Clear();
            var scene = openPath != null ? EditorSceneManager.OpenScene(openPath, OpenSceneMode.Single) : EditorSceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            var canvas = roots.FirstOrDefault(r => r.name == "MainMenuCanvas");
            var systems = roots.FirstOrDefault(r => r.name == "ARSystems");
            if (canvas == null || systems == null) { Note("ERROR: MainMenuCanvas or ARSystems missing."); Flush(); return false; }

            var template = canvas.transform.Find("Txt_Score")?.GetComponent<Text>();
            if (template == null) { Note("ERROR: Txt_Score (font template) missing."); Flush(); return false; }

            // Hint / scan result: full width above the Back and Scan buttons, shrinks to fit.
            var status = Ensure(template, canvas.transform, "Txt_ScanStatus");
            StretchBottom(status, 60f, 200f, 210f);
            Style(status, 22, 40, TextAnchor.MiddleCenter);

            // Live tracking line under the score and timer.
            var tracking = Ensure(template, canvas.transform, "Txt_Tracking");
            StretchTop(tracking, 60f, 140f, 80f);
            Style(tracking, 22, 38, TextAnchor.MiddleCenter);

            // Development-only debug block, plain font for readability.
            var debug = Ensure(template, canvas.transform, "Txt_Debug");
            StretchTop(debug, 30f, 230f, 330f);
            Style(debug, 20, 20, TextAnchor.UpperLeft);
            debug.resizeTextForBestFit = false;
            debug.fontSize = 22;
            debug.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            debug.supportRichText = true;
            debug.color = Color.white;

            // Riddle dialogs: readable sizes, text shrinks instead of spilling out.
            foreach (var panel in new[] { "RiddlePopupPanel", "MasterRiddlePannel" })
            {
                var body = canvas.transform.Find(panel + "/Txt_RiddleDescription")?.GetComponent<Text>();
                var feedback = canvas.transform.Find(panel + "/Txt_Feedback")?.GetComponent<Text>();
                if (body != null) { Style(body, 24, 44, TextAnchor.UpperCenter); Note($"{panel}: riddle text 24-44 pt, wraps and shrinks."); }
                if (feedback != null) { Style(feedback, 22, 36, TextAnchor.MiddleCenter); }
            }
            var loginError = canvas.transform.Find("LoginPanel/Txt_LoginError")?.GetComponent<Text>();
            if (loginError != null) Style(loginError, 22, 36, TextAnchor.MiddleCenter);

            // Wire the bridge and the overlay.
            var bridge = canvas.GetComponent<LegacyUIBridge>();
            if (bridge == null) { Note("ERROR: LegacyUIBridge missing on MainMenuCanvas."); Flush(); return false; }
            var registry = systems.GetComponent<TargetRegistry>();
            Set(bridge, "targetRegistry", registry);
            Set(bridge, "trackingText", tracking);
            Set(bridge, "scanStatusText", status);

            var overlay = systems.GetComponent<ScanDebugOverlay>();
            if (overlay == null) overlay = systems.AddComponent<ScanDebugOverlay>();
            Set(overlay, "output", debug);
            Set(overlay, "gameState", systems.GetComponent<GameState>());
            Set(overlay, "session", systems.GetComponent<ARSessionController>());
            Set(overlay, "registry", registry);
            Set(overlay, "scanner", systems.GetComponent<ScanController>());
            Note("ScanDebugOverlay wired (visible in development builds only).");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Note("Scene saved.");
            Flush();
            return true;
        }

        static Text Ensure(Text template, Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t != null) return t.GetComponent<Text>();
            var go = Object.Instantiate(template.gameObject, parent);
            go.name = name;
            go.SetActive(true);
            var text = go.GetComponent<Text>();
            text.text = "";
            Note($"Added {name}.");
            return text;
        }

        static void StretchBottom(Text t, float sideMargin, float bottom, float height)
        {
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(sideMargin, bottom);
            rt.offsetMax = new Vector2(-sideMargin, bottom + height);
        }

        static void StretchTop(Text t, float sideMargin, float top, float height)
        {
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(sideMargin, -top - height);
            rt.offsetMax = new Vector2(-sideMargin, -top);
        }

        /// <summary>Wrap, shrink to fit, never overflow, with a drop shadow for contrast on the camera feed.</summary>
        static void Style(Text t, int min, int max, TextAnchor align)
        {
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = min;
            t.resizeTextMaxSize = max;
            t.fontSize = max;
            t.alignment = align;
            t.raycastTarget = false;
            var shadow = t.GetComponent<Shadow>();
            if (shadow == null) shadow = t.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(2f, -2f);
            EditorUtility.SetDirty(t);
        }

        static void Set(Component target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Note($"ERROR: {target.GetType().Name}.{field} not found."); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Note(string line) => Log.Add(line);
        static void Flush() { foreach (var l in Log) Debug.Log("[HudSetup] " + l); }
    }
}
