using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace ARHunt.EditorTools
{
    /// <summary>
    /// AR-Hunt > Check Secrets: fails if a Vuforia license key is still stored in the
    /// committed VuforiaConfiguration.asset, or if the local key file is not git-ignored.
    /// </summary>
    public static class SecretsCheck
    {
        const string ConfigPath = "Assets/Resources/VuforiaConfiguration.asset";
        const string LocalKeyPath = "Assets/Resources/VuforiaLicense.local.txt";
        static readonly string[] KeyFields = { "vuforiaLicenseKey", "ufoLicenseKey" };

        [MenuItem("AR-Hunt/Check Secrets")]
        public static void RunFromMenu()
        {
            var problems = Run();
            if (problems.Count == 0)
            {
                Debug.Log("[SecretsCheck] PASS: no license key in " + ConfigPath + ".");
                EditorUtility.DisplayDialog("Check Secrets", "PASS: no secrets found.", "OK");
                return;
            }
            foreach (var p in problems) Debug.LogError("[SecretsCheck] " + p);
            EditorUtility.DisplayDialog("Check Secrets",
                "FAIL:\n\n" + string.Join("\n\n", problems), "OK");
        }

        public static List<string> Run()
        {
            var problems = new List<string>();
            AssetDatabase.SaveAssets(); // check what would be committed, not a stale file

            if (!File.Exists(ConfigPath))
            {
                problems.Add(ConfigPath + " not found.");
                return problems;
            }

            var yaml = File.ReadAllText(ConfigPath);
            foreach (var field in KeyFields)
            {
                var m = Regex.Match(yaml, @"^\s*" + field + @":[ \t]*(.*)$", RegexOptions.Multiline);
                var value = m.Success ? m.Groups[1].Value.Trim().Trim('\'', '"') : "";
                if (value.Length > 0)
                    problems.Add($"'{field}' in {ConfigPath} is not empty. Clear it in the Inspector " +
                                 "and keep the key only in " + LocalKeyPath + ".");
            }

            var delayed = Regex.Match(yaml, @"^\s*delayedInitialization:[ \t]*(\d)", RegexOptions.Multiline);
            if (!delayed.Success || delayed.Groups[1].Value != "1")
                problems.Add("'Delayed Initialization' is off in " + ConfigPath +
                             ". VuforiaLicenseLoader needs it on.");

            var gitignore = File.Exists(".gitignore") ? File.ReadAllText(".gitignore") : "";
            if (!gitignore.Contains("VuforiaLicense.local.txt"))
                problems.Add(".gitignore does not list " + LocalKeyPath + ".");

            if (!File.Exists(LocalKeyPath))
                Debug.LogWarning("[SecretsCheck] " + LocalKeyPath + " is missing; Vuforia will not start. " +
                                 "See docs/SECRETS.md.");

            return problems;
        }
    }
}
