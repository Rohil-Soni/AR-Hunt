using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ARHunt.EditorTools
{
    /// <summary>
    /// AR-Hunt > Build > Development APK: builds Main.unity to apk/ARHunt-dev.apk (the apk/ folder is
    /// git-ignored); AR-Hunt > Build > Release APK builds apk/ARHunt.apk. Batch mode:
    ///   Unity -batchmode -projectPath . -buildTarget Android -executeMethod ARHunt.EditorTools.BuildApk.DevelopmentBatch
    ///   Unity -batchmode -projectPath . -buildTarget Android -executeMethod ARHunt.EditorTools.BuildApk.ReleaseBatch
    /// </summary>
    public static class BuildApk
    {
        const string Scene = "Assets/Scenes/Main.unity";
        const string OutputFolder = "apk";

        [MenuItem("AR-Hunt/Build/Development APK")]
        public static void Development() => Build(true);

        public static void DevelopmentBatch() => EditorApplication.Exit(Build(true) ? 0 : 1);

        /// <summary>
        /// Non-development APK (no debug block, no profiler) at apk/ARHunt.apk, for sharing and the GitHub release.
        /// Signed with the keystore set in Player Settings, or Unity's debug key if none is set (fine for sideloading,
        /// not for Google Play).
        /// </summary>
        [MenuItem("AR-Hunt/Build/Release APK")]
        public static void Release() => Build(false);

        public static void ReleaseBatch() => EditorApplication.Exit(Build(false) ? 0 : 1);

        static bool Build(bool development)
        {
            Directory.CreateDirectory(OutputFolder);
            string path = Path.Combine(OutputFolder, development ? "ARHunt-dev.apk" : "ARHunt.apk");
            EditorUserBuildSettings.buildAppBundle = false;

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = path,
                target = BuildTarget.Android,
                options = development ? BuildOptions.Development : BuildOptions.None,
            });

            var s = report.summary;
            bool ok = s.result == BuildResult.Succeeded;
            Debug.Log($"[BuildApk] {s.result}: {Path.GetFullPath(path)}  {s.totalSize / (1024f * 1024f):0.0} MB in {s.totalTime:mm\\:ss}. " +
                      "Errors logged during the build on Linux include Vuforia's VuforiaEngine.dll import message, which does not affect Android.");
            return ok;
        }
    }
}
