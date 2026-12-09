using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Vuforia;

namespace ARHunt.EditorTools
{
    /// <summary>
    /// AR-Hunt > Validate Targets: compares the Vuforia databases, the scene's target objects
    /// and the riddle target ids (ARGameManager.allLocationZones in the open scene).
    /// The Model Target "Nehru" is the riddle id "Nehru" (locked decision, Step 1.4).
    /// </summary>
    public static class TargetDatabaseCheck
    {
        const string StreamingDbFolder = "Assets/StreamingAssets/Vuforia";
        const string ModelTargetAuthoringFolder = "Assets/Editor/Vuforia";

        static readonly Regex ImageTargetName = new Regex(@"<ImageTarget\s[^>]*\bname=""([^""]+)""");
        static readonly Regex ModelTargetName = new Regex(@"<ModelTarget\s[^>]*\bname=""([^""]+)""");

        [MenuItem("AR-Hunt/Validate Targets")]
        public static void RunFromMenu()
        {
            var problems = Run(out string summary);
            if (problems.Count == 0)
            {
                Debug.Log("[ValidateTargets] PASS. " + summary);
                EditorUtility.DisplayDialog("Validate Targets", "PASS\n\n" + summary, "OK");
                return;
            }
            foreach (var p in problems) Debug.LogWarning("[ValidateTargets] " + p);
            EditorUtility.DisplayDialog("Validate Targets",
                $"{problems.Count} problem(s), details in the Console:\n\n" +
                string.Join("\n", problems.Take(20)) + (problems.Count > 20 ? "\n..." : "") + "\n\n" + summary, "OK");
        }

        public static List<string> Run(out string summary)
        {
            var problems = new List<string>();

            // 1. Database targets: name -> database file(s) ("Vuforia/<file>.xml", as the scene stores it).
            var dbTargets = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            void AddDb(string name, string db)
            {
                if (!dbTargets.TryGetValue(name, out var set)) dbTargets[name] = set = new HashSet<string>();
                set.Add(db);
            }

            if (Directory.Exists(StreamingDbFolder))
            {
                foreach (var path in Directory.GetFiles(StreamingDbFolder, "*.xml"))
                {
                    string db = "Vuforia/" + Path.GetFileName(path);
                    string xml = File.ReadAllText(path);
                    foreach (Match m in ImageTargetName.Matches(xml)) AddDb(m.Groups[1].Value, db);
                    foreach (Match m in ModelTargetName.Matches(xml)) AddDb(m.Groups[1].Value, db);
                }
            }
            else problems.Add($"{StreamingDbFolder} not found.");

            if (Directory.Exists(ModelTargetAuthoringFolder))
            {
                foreach (var path in Directory.GetFiles(ModelTargetAuthoringFolder, "authoringinfo.xml", SearchOption.AllDirectories))
                {
                    string db = "Vuforia/" + Path.GetFileName(Path.GetDirectoryName(path)) + ".xml";
                    foreach (Match m in ModelTargetName.Matches(File.ReadAllText(path))) AddDb(m.Groups[1].Value, db);
                }
            }

            // 2. Riddle target ids from the open scene.
            var managers = UnityEngine.Object.FindObjectsByType<ARGameManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (managers.Length != 1)
            {
                problems.Add($"Expected exactly 1 ARGameManager in the open scene, found {managers.Length}.");
                summary = "";
                return problems;
            }

            var riddleIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var zone in managers[0].allLocationZones ?? new List<LocationZone>())
            {
                foreach (var riddle in zone.zoneRiddles ?? new List<RiddleData>())
                {
                    string id = riddle.targetId ?? "";
                    if (string.IsNullOrWhiteSpace(id))
                    {
                        problems.Add($"Zone '{zone.zoneName}': a riddle has an empty targetId.");
                        continue;
                    }
                    if (!riddleIds.Add(id))
                        problems.Add($"Riddle id '{id}' is used more than once.");
                    if (!dbTargets.ContainsKey(id))
                        problems.Add($"Riddle '{id}' (zone {zone.zoneName}) has no target in any Vuforia database.");
                    if (id != zone.zoneName && !id.StartsWith(zone.zoneName + "_", StringComparison.Ordinal))
                        problems.Add($"Riddle '{id}' does not follow the '<ZoneId>_<number>' rule for zone '{zone.zoneName}'.");
                }
            }

            foreach (var name in dbTargets.Keys.OrderBy(n => n))
                if (!riddleIds.Contains(name))
                    problems.Add($"Database target '{name}' has no riddle.");

            // 3. Scene target objects.
            var sceneNames = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var observers = UnityEngine.Object.FindObjectsByType<ObserverBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(o => !(o is DevicePoseBehaviour)).OrderBy(o => o.name);
            foreach (var observer in observers)
            {
                var so = new SerializedObject(observer);
                string name = so.FindProperty("mTrackableName")?.stringValue ?? observer.TargetName ?? "";
                string db = so.FindProperty("mDataSetPath")?.stringValue ?? "";

                if (!sceneNames.TryGetValue(name, out var objs)) sceneNames[name] = objs = new List<string>();
                objs.Add(observer.name);

                if (!dbTargets.TryGetValue(name, out var dbs))
                    problems.Add($"Scene object '{observer.name}' uses target '{name}', which is in no Vuforia database.");
                else if (db.Length > 0 && !dbs.Contains(db))
                    problems.Add($"Scene object '{observer.name}' uses '{name}' from '{db}', but it is only in {string.Join(", ", dbs)}.");
            }

            foreach (var kv in sceneNames.Where(kv => kv.Value.Count > 1).OrderBy(kv => kv.Key))
                problems.Add($"Target '{kv.Key}' is used by {kv.Value.Count} scene objects: {string.Join(", ", kv.Value)}. Keep one.");

            foreach (var name in dbTargets.Keys.OrderBy(n => n))
                if (!sceneNames.ContainsKey(name))
                    problems.Add($"Database target '{name}' has no scene object, so it can never be tracked.");

            summary = $"Database targets: {dbTargets.Count}. Riddles: {riddleIds.Count}. Scene target objects: {sceneNames.Values.Sum(v => v.Count)}.";
            return problems;
        }
    }
}
