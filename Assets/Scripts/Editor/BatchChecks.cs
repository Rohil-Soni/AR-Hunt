using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ARHunt.EditorTools
{
    /// <summary>
    /// Runs every AR-Hunt check on Main.unity without the Editor UI and exits with 0 (all pass) or 1:
    ///   Unity -batchmode -projectPath . -executeMethod ARHunt.EditorTools.BatchChecks.Run -logFile -
    /// Same checks as the AR-Hunt menu: Check Secrets, Validate Zones, Validate Targets.
    /// </summary>
    public static class BatchChecks
    {
        [MenuItem("AR-Hunt/Run All Checks")]
        public static void RunFromMenu() => Execute(out _);

        public static void Run()
        {
            int failures = 1;
            try
            {
                EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
                Execute(out failures);
            }
            catch (Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(failures == 0 ? 0 : 1);
        }

        static void Execute(out int failures)
        {
            failures = 0;
            failures += Report("Check Secrets", SecretsCheck.Run(), "");
            failures += Report("Validate Zones", ZoneWiringCheck.Run(out var zs), zs);
            failures += Report("Validate Targets", TargetDatabaseCheck.Run(out var ts), ts);
            Debug.Log($"[AR-Hunt checks] {(failures == 0 ? "ALL PASS" : failures + " check(s) with problems")}");
        }

        static int Report(string name, List<string> problems, string summary)
        {
            if (problems.Count == 0) { Debug.Log($"[AR-Hunt checks] {name}: PASS. {summary}"); return 0; }
            Debug.Log($"[AR-Hunt checks] {name}: {problems.Count} problem(s). {summary}\n  - " + string.Join("\n  - ", problems));
            return 1;
        }
    }
}
