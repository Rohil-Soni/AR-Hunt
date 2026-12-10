using System.IO;
using System.Linq;
using ARHunt.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Vuforia;

namespace ARHunt.EditorTools
{
    /// <summary>
    /// AR-Hunt > Setup > Apply Project Settings (Phase 4 + issue #4), re-runnable:
    ///  - Player settings: name, package id, version 1.0.0, min Android 10 (API 29), portrait, no Unity splash,
    ///    IL2CPP ARM64, Medium managed stripping (Vuforia kept by Assets/link.xml).
    ///  - Textures: Android ASTC overrides and size limits for UI art and FX.
    ///  - Mobile URP asset: no HDR, MSAA 2x, no shadows, no additional lights (AR overlay only).
    ///  - Vuforia key: if Assets/Resources/VuforiaLicense.local.txt exists, the keys are cleared from
    ///    VuforiaConfiguration.asset, Delayed Initialization is turned on and VuforiaLicenseLoader is added to ARSystems.
    /// Batch mode: -executeMethod ARHunt.EditorTools.ProjectSetup.RunBatch
    /// </summary>
    public static class ProjectSetup
    {
        public const string PackageId = "com.arhunt.campus";
        const string KeyFile = "Assets/Resources/VuforiaLicense.local.txt";
        const string ConfigPath = "Assets/Resources/VuforiaConfiguration.asset";
        const string MobileUrpPath = "Assets/Settings/Mobile_RPAsset.asset";

        [MenuItem("AR-Hunt/Setup/Apply Project Settings")]
        public static void RunFromMenu() => Apply();

        public static void RunBatch()
        {
            bool ok = false;
            try { ok = Apply(); }
            catch (System.Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Apply()
        {
            ApplyPlayerSettings();
            ApplyTextures();
            ApplyMobileUrp();
            bool keyOk = ApplyLicenseKey();
            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectSetup] Done.");
            return keyOk;
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "AR Hunt";
            PlayerSettings.productName = "AR Hunt";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;      // Android 10
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.SplashScreen.show = false;
            Debug.Log($"[ProjectSetup] Player: {PlayerSettings.productName}, {PackageId}, 1.0.0 (1), min API 29, IL2CPP ARM64, Medium stripping, portrait, splash {(PlayerSettings.SplashScreen.show ? "on" : "off")}.");
        }

        static void ApplyTextures()
        {
            void Set(string path, int maxSize)
            {
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) return;
                var android = ti.GetPlatformTextureSettings("Android");
                if (android.overridden && android.format == TextureImporterFormat.ASTC_6x6 && android.maxTextureSize == maxSize && !ti.mipmapEnabled) return;
                android.overridden = true;
                android.format = TextureImporterFormat.ASTC_6x6;
                android.maxTextureSize = maxSize;
                ti.SetPlatformTextureSettings(android);
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
                Debug.Log($"[ProjectSetup] Texture {Path.GetFileName(path)}: Android ASTC 6x6, max {maxSize}.");
            }
            Set("Assets/Ui/Button.png", 1024);
            Set("Assets/Ui/inputfield.png", 1024);
            Set("Assets/Ui/WhatsApp Image 2026-09-30 at 4.41.38 PM.jpeg", 1024);
            Set("Assets/Ui/WhatsApp_Image_2026-10-01_at_2.36.50_AM-removebg-preview.png", 512);
            Set("Assets/Ui/check.png", 256);
            Set("Assets/Ui/camera.png", 256);
            foreach (var fx in Directory.GetFiles("Assets/Art/FX", "*.png")) Set(fx.Replace('\\', '/'), 128);
        }

        static void ApplyMobileUrp()
        {
            var asset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(MobileUrpPath);
            if (asset == null) { Debug.LogWarning("[ProjectSetup] " + MobileUrpPath + " not found."); return; }
            var so = new SerializedObject(asset);
            void SetBool(string name, bool v) { var p = so.FindProperty(name); if (p != null) p.boolValue = v; }
            void SetInt(string name, int v) { var p = so.FindProperty(name); if (p != null) p.intValue = v; }
            SetBool("m_SupportsHDR", false);
            SetInt("m_MSAA", 2);
            SetBool("m_MainLightShadowsSupported", false);
            SetInt("m_AdditionalLightsRenderingMode", 0); // Disabled
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            Debug.Log("[ProjectSetup] Mobile URP: HDR off, MSAA 2x, no shadows, no additional lights.");
        }

        /// <summary>Issue #4: key only in the git-ignored local file, loaded at runtime.</summary>
        static bool ApplyLicenseKey()
        {
            if (!File.Exists(KeyFile))
            {
                Debug.LogWarning($"[ProjectSetup] {KeyFile} missing: the key stays in {ConfigPath} (see docs/SECRETS.md).");
                return true;
            }
            var config = AssetDatabase.LoadAssetAtPath<VuforiaConfiguration>(ConfigPath);
            var so = new SerializedObject(config);
            so.FindProperty("vuforia.vuforiaLicenseKey").stringValue = "";
            so.FindProperty("vuforia.ufoLicenseKey").stringValue = "";
            so.FindProperty("vuforia.delayedInitialization").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);

            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            var systems = scene.GetRootGameObjects().First(r => r.name == "ARSystems");
            if (systems.GetComponent<VuforiaLicenseLoader>() == null) systems.AddComponent<VuforiaLicenseLoader>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[ProjectSetup] License: keys cleared from the config, Delayed Initialization on, VuforiaLicenseLoader on ARSystems.");
            return true;
        }
    }
}
