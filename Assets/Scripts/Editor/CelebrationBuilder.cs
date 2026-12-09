using System.IO;
using System.Linq;
using ARHunt.AR;
using ARHunt.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ARHunt.EditorTools
{
    /// <summary>
    /// AR-Hunt > Setup > Build AR Celebration: creates the URP materials and
    /// Assets/Prefabs/ARCelebration.prefab (confetti burst, sparkles, a floating clue plaque that faces the
    /// camera), wires it into GameState, and renders ui-preview/7_ar_celebration.png.
    /// Re-runnable: change the look HERE. Sizes are in metres for a 0.5 m image target (TargetRiddle.rewardScale scales it).
    /// Batch mode (the preview needs a display, so no -nographics):
    ///   -executeMethod ARHunt.EditorTools.CelebrationBuilder.RunBatch
    /// </summary>
    public static class CelebrationBuilder
    {
        const string PrefabPath = "Assets/Prefabs/ARCelebration.prefab";
        const string MaterialFolder = "Assets/Materials/Celebration";
        const string FxFolder = "Assets/Art/FX";
        const string HeadingFontPath = "Assets/Font/Cinzel-Bold SDF.asset";
        const string BodyFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        static readonly Color Gold = new Color(0.95f, 0.77f, 0.43f);
        static readonly Color Cream = new Color(1f, 0.95f, 0.86f);

        [MenuItem("AR-Hunt/Setup/Build AR Celebration")]
        public static void RunFromMenu()
        {
            Build(renderPreview: true);
            EditorUtility.DisplayDialog("Build AR Celebration", "Done: " + PrefabPath, "OK");
        }

        public static void RunBatch()
        {
            bool ok = false;
            try { ok = Build(renderPreview: true); }
            catch (System.Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Build(bool renderPreview)
        {
            Directory.CreateDirectory(MaterialFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            foreach (var tex in new[] { "fx_glow.png", "fx_sparkle.png", "fx_confetti.png" }) PrepareTexture($"{FxFolder}/{tex}");

            var confettiMat = ParticleMaterial("Confetti", $"{FxFolder}/fx_confetti.png", additive: false);
            var sparkleMat = ParticleMaterial("Sparkle", $"{FxFolder}/fx_sparkle.png", additive: true);
            var glowMat = ParticleMaterial("Glow", $"{FxFolder}/fx_glow.png", additive: true);
            var fillMat = UnlitMaterial("PlaqueFill", new Color(0.11f, 0.075f, 0.045f, 0.9f));
            var rimMat = UnlitMaterial("PlaqueRim", Gold);
            var heading = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HeadingFontPath);
            var body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFontPath);
            if (heading == null || body == null) { Debug.LogError("[CelebrationBuilder] Fonts missing; run AR-Hunt > Setup > Build UI first."); return false; }

            // ---------- hierarchy ----------
            var root = new GameObject("ARCelebration");
            var celebration = root.AddComponent<ARCelebration>();

            var burst = MakeBurst(root.transform, confettiMat);
            var sparkles = MakeSparkles(root.transform, sparkleMat, glowMat);

            var plaque = new GameObject("Plaque").transform;
            plaque.SetParent(root.transform, false);
            plaque.localPosition = new Vector3(0f, 0.2f, 0f);

            Quad("Rim", plaque, rimMat, new Vector3(0f, 0f, 0f), new Vector2(0.47f, 0.29f), 0);
            Quad("Fill", plaque, fillMat, new Vector3(0f, 0f, -0.002f), new Vector2(0.454f, 0.274f), 1);
            var title = Text3D("Title", plaque, heading, "SOLVED!  +10", Gold, new Vector3(0f, 0.09f, -0.004f), new Vector2(0.42f, 0.065f), TextAlignmentOptions.Center);
            var clue = Text3D("Clue", plaque, body, "NEXT CLUE\nNear the ____", Cream, new Vector3(0f, -0.025f, -0.004f), new Vector2(0.41f, 0.17f), TextAlignmentOptions.Center);
            clue.lineSpacing = -10f;

            var so = new SerializedObject(celebration);
            so.FindProperty("burst").objectReferenceValue = burst;
            so.FindProperty("sparkles").objectReferenceValue = sparkles;
            so.FindProperty("plaque").objectReferenceValue = plaque;
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("clueText").objectReferenceValue = clue;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[CelebrationBuilder] Saved " + PrefabPath);

            // ---------- wire into the scene ----------
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var state = roots.First(r => r.name == "ARSystems").GetComponent<GameState>();
            var camera = roots.First(r => r.name == "ARCamera").GetComponent<Camera>();
            var gs = new SerializedObject(state);
            gs.FindProperty("celebrationPrefab").objectReferenceValue = prefab.GetComponent<ARCelebration>();
            gs.FindProperty("arCamera").objectReferenceValue = camera;
            gs.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[CelebrationBuilder] GameState wired.");

            if (renderPreview) RenderPreview(prefab.GetComponent<ARCelebration>());
            return true;
        }

        // ---------- particles ----------

        static ParticleSystem MakeBurst(Transform parent, Material mat)
        {
            var go = new GameObject("ConfettiBurst");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.55f, 1.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.028f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0.32f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 400;
            main.startColor = new ParticleSystem.MinMaxGradient(Palette()) { mode = ParticleSystemGradientMode.RandomColor };

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 150), new ParticleSystem.Burst(0.25f, 60) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.04f;
            shape.rotation = new Vector3(-90f, 0f, 0f); // cone along the target's normal (+Y)

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);

            var vel = ps.limitVelocityOverLifetime;
            vel.enabled = true;
            vel.dampen = 0.08f;
            vel.limit = 2f;

            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            fade.color = new ParticleSystem.MinMaxGradient(FadeOut());

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortingOrder = 3;
            return ps;
        }

        static ParticleSystem MakeSparkles(Transform parent, Material sparkleMat, Material glowMat)
        {
            var go = new GameObject("Sparkles");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 3f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.05f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.65f), Gold);

            var emission = ps.emission;
            emission.rateOverTime = 7f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.55f, 0.05f, 0.36f); // spread over the image plane (X-Z); Y is the target normal

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0f)));

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = sparkleMat;
            r.sortingOrder = 4;

            // A soft glow halo behind the plaque.
            var glow = new GameObject("Glow");
            glow.transform.SetParent(go.transform, false);
            glow.transform.localPosition = new Vector3(0f, 0f, 0.01f);
            var gps = glow.AddComponent<ParticleSystem>();
            gps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var gm = gps.main;
            gm.playOnAwake = false;
            gm.loop = true;
            gm.duration = 2f;
            gm.startLifetime = 2f;
            gm.startSpeed = 0f;
            gm.startSize = 0.75f;
            gm.simulationSpace = ParticleSystemSimulationSpace.Local;
            gm.scalingMode = ParticleSystemScalingMode.Hierarchy;
            gm.startColor = new Color(1f, 0.75f, 0.35f, 0.35f);
            gm.maxParticles = 2;
            var ge = gps.emission;
            ge.rateOverTime = 1f;
            var gshape = gps.shape;
            gshape.enabled = false;
            var gcol = gps.colorOverLifetime;
            gcol.enabled = true;
            gcol.color = new ParticleSystem.MinMaxGradient(Pulse());
            var gr = glow.GetComponent<ParticleSystemRenderer>();
            gr.sharedMaterial = glowMat;
            gr.sortingOrder = -1;
            return ps;
        }

        static Gradient Palette()
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Gold, 0f), new GradientColorKey(new Color(1f, 0.55f, 0.25f), 0.25f), new GradientColorKey(Cream, 0.5f),
                        new GradientColorKey(new Color(0.3f, 0.8f, 0.75f), 0.75f), new GradientColorKey(new Color(0.85f, 0.3f, 0.35f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }

        static Gradient FadeOut()
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        static Gradient Pulse()
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        // ---------- plaque ----------

        static void Quad(string name, Transform parent, Material mat, Vector3 pos, Vector2 size, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingOrder = order;
        }

        static TextMeshPro Text3D(string name, Transform parent, TMP_FontAsset font, string text, Color color, Vector3 pos, Vector2 size, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshPro>();
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;
            rt.localPosition = pos;
            t.font = font;
            t.text = text;
            t.color = color;
            t.alignment = align;
            t.enableAutoSizing = true;
            t.fontSizeMin = 0.05f;
            t.fontSizeMax = 1.2f;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.richText = true;
            go.GetComponent<MeshRenderer>().sortingOrder = 2;
            return t;
        }

        // ---------- assets ----------

        static void PrepareTexture(string path)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Debug.LogError("[CelebrationBuilder] Missing " + path); return; }
            if (ti.textureType == TextureImporterType.Default && ti.alphaIsTransparency && !ti.mipmapEnabled) return;
            ti.textureType = TextureImporterType.Default;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }

        static Material ParticleMaterial(string name, string texturePath, bool additive)
        {
            var mat = LoadOrCreate(name, "Universal Render Pipeline/Particles/Unlit");
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            mat.SetColor("_BaseColor", Color.white);
            MakeTransparent(mat, additive);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material UnlitMaterial(string name, Color color)
        {
            var mat = LoadOrCreate(name, "Universal Render Pipeline/Unlit");
            mat.SetColor("_BaseColor", color);
            MakeTransparent(mat, false);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material LoadOrCreate(string name, string shaderName)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new System.Exception("Shader not found: " + shaderName);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else mat.shader = shader;
            return mat;
        }

        /// <summary>URP transparent setup (what the material inspector does), alpha or additive blend.</summary>
        static void MakeTransparent(Material mat, bool additive)
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            if (additive) mat.EnableKeyword("_BLENDMODE_ADD"); else mat.DisableKeyword("_BLENDMODE_ADD");
            mat.renderQueue = (int)RenderQueue.Transparent;
        }

        // ---------- preview ----------

        static void RenderPreview(ARCelebration prefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("PreviewCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.27f, 0.29f, 0.26f);
            cam.fieldOfView = 55f;
            cam.transform.position = new Vector3(0f, 0.02f, -1.15f);   // a player about 1 m from the sign
            cam.transform.LookAt(new Vector3(0f, 0.04f, -0.1f));

            // A stand-in 0.5 m image target, upright like a sign on a wall.
            var target = new GameObject("FakeTarget").transform;
            target.rotation = Quaternion.Euler(-90f, 0f, 0f); // target normal (+Y) faces the camera
            var board = GameObject.CreatePrimitive(PrimitiveType.Quad);
            board.transform.SetParent(target, false);
            board.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            board.transform.localScale = new Vector3(0.5f, 0.333f, 1f);
            var boardMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            boardMat.SetColor("_BaseColor", new Color(0.12f, 0.36f, 0.27f));
            board.GetComponent<MeshRenderer>().sharedMaterial = boardMat;

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath); // reload: references go stale across scene changes
            var instance = ((GameObject)PrefabUtility.InstantiatePrefab(asset, target)).GetComponent<ARCelebration>();
            instance.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            instance.PreviewPose(cam, "SOLVED!  +10", "<size=80%><color=#F2C46D>NEXT CLUE</color></size>\nNear the ____ (placeholder clue for Cafe_3; edit it in ZoneDatabase)", 0.55f);

            var rt = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Directory.CreateDirectory("ui-preview");
            File.WriteAllBytes("ui-preview/7_ar_celebration.png", tex.EncodeToPNG());
            Debug.Log("[CelebrationBuilder] Preview: ui-preview/7_ar_celebration.png");
            rt.Release();
        }
    }
}
