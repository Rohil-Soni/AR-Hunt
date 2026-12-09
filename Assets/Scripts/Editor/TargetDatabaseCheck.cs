using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using ARHunt.Data;
using Vuforia;

namespace ARHunt.EditorTools
{
    /// <summary>
    /// AR-Hunt > Validate Targets: compares the Vuforia databases, the scene's target objects
    /// and the riddle target ids.
    /// The Model Target "Nehru" is the riddle id "Nehru" (locked decision, Step 1.4).
    /// Riddles come from Assets/Data/ZoneDatabase.asset (Step A).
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

            // 2. Riddle target ids from the ZoneDatabase (aliases map database names to riddle ids).
            var zoneDb = LoadZoneDatabase(problems);
            if (zoneDb == null)
            {
                summary = "";
                return problems;
            }

            var riddleIds = new HashSet<string>(StringComparer.Ordinal);
            var aliasOf = new Dictionary<string, string>(StringComparer.Ordinal); // riddle id -> database name
            foreach (var a in zoneDb.aliases ?? new List<TargetAlias>())
                if (a != null && !string.IsNullOrEmpty(a.targetId)) aliasOf[a.targetId] = a.databaseName;

            foreach (var zone in zoneDb.zones ?? new List<Zone>())
            {
                foreach (var riddle in zone.riddles ?? new List<TargetRiddle>())
                {
                    string id = riddle?.targetId ?? "";
                    if (string.IsNullOrWhiteSpace(id))
                    {
                        problems.Add($"Zone '{zone.id}': a riddle has an empty targetId.");
                        continue;
                    }
                    if (!riddleIds.Add(id))
                        problems.Add($"Riddle id '{id}' is used more than once.");
                    string dbName = aliasOf.TryGetValue(id, out var alias) ? alias : id;
                    if (!dbTargets.ContainsKey(dbName))
                        problems.Add($"Riddle '{id}' (zone {zone.id}) has no target '{dbName}' in any Vuforia database.");
                    else if (dbName != id)
                        problems.Add($"NOTE: riddle '{id}' uses alias '{dbName}'. Rename the target in Vuforia and remove the alias.");
                    if (id != zone.id && !id.StartsWith(zone.id + "_", StringComparison.Ordinal))
                        problems.Add($"Riddle '{id}' does not follow the '<ZoneId>_<number>' rule for zone '{zone.id}'.");
                }
            }

            var coveredDbNames = new HashSet<string>(riddleIds.Select(id => aliasOf.TryGetValue(id, out var a) ? a : id), StringComparer.Ordinal);
            foreach (var name in dbTargets.Keys.OrderBy(n => n))
                if (!coveredDbNames.Contains(name) && !zoneDb.IsRetired(name))
                    problems.Add($"Database target '{name}' has no riddle (add one, or list it in ZoneDatabase.retiredTargets).");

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
            {
                bool inScene = sceneNames.ContainsKey(name);
                if (zoneDb.IsRetired(name))
                {
                    if (inScene) problems.Add($"Retired target '{name}' still has a scene object; delete it so Vuforia never reports it.");
                }
                else if (!inScene)
                    problems.Add($"Database target '{name}' has no scene object, so it can never be tracked.");
            }
            foreach (var retired in zoneDb.retiredTargets ?? new List<string>())
                if (riddleIds.Contains(retired)) problems.Add($"Retired target '{retired}' still has a riddle.");

            // 4. Look-alike image targets: Vuforia can confuse them, so one riddle steals another's scan.
            problems.AddRange(FindLookAlikeImages(zoneDb));

            summary = $"Database targets: {dbTargets.Count}. Riddles: {riddleIds.Count}. Scene target objects: {sceneNames.Values.Sum(v => v.Count)}.";
            return problems;
        }

        public const string ZoneDatabasePath = "Assets/Data/ZoneDatabase.asset";

        public static ZoneDatabase LoadZoneDatabase(List<string> problems)
        {
            var db = AssetDatabase.LoadAssetAtPath<ZoneDatabase>(ZoneDatabasePath);
            if (db == null) problems.Add($"{ZoneDatabasePath} not found. Run AR-Hunt > Setup first.");
            return db;
        }

        const string TargetTextureFolder = "Assets/Editor/Vuforia/ImageTargetTextures";
        const int LookAlikeMaxBitDifference = 40; // of 256; identical photos score 0, unrelated ones about 100

        /// <summary>
        /// Flags image targets whose pictures are (near) identical, using a 256-bit difference hash of
        /// the preview textures. Catches copies, not two different photos of the same sign.
        /// </summary>
        static List<string> FindLookAlikeImages(ZoneDatabase zoneDb)
        {
            var result = new List<string>();
            if (!Directory.Exists(TargetTextureFolder)) return result;

            var hashes = new List<(string name, bool[] bits)>();
            foreach (var path in Directory.GetFiles(TargetTextureFolder, "*_scaled.jpg", SearchOption.AllDirectories).OrderBy(p => p))
            {
                var tex = new Texture2D(2, 2);
                try
                {
                    if (!tex.LoadImage(File.ReadAllBytes(path))) continue;
                    string name = Path.GetFileName(path).Replace("_scaled.jpg", "");
                    if (!zoneDb.IsRetired(name)) hashes.Add((name, DifferenceHash(tex)));
                }
                finally { UnityEngine.Object.DestroyImmediate(tex); }
            }

            for (int i = 0; i < hashes.Count; i++)
                for (int j = i + 1; j < hashes.Count; j++)
                {
                    int diff = 0;
                    for (int k = 0; k < hashes[i].bits.Length; k++) if (hashes[i].bits[k] != hashes[j].bits[k]) diff++;
                    if (diff <= LookAlikeMaxBitDifference)
                        result.Add($"Targets '{hashes[i].name}' and '{hashes[j].name}' are (nearly) the same picture (hash difference {diff}/256). Vuforia may report either one; use a different picture for one of them.");
                }
            return result;
        }

        static bool[] DifferenceHash(Texture2D tex)
        {
            const int w = 17, h = 16;
            var gray = new float[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    gray[y * w + x] = tex.GetPixelBilinear((x + 0.5f) / w, 1f - (y + 0.5f) / h).grayscale;
            var bits = new bool[(w - 1) * h];
            int n = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w - 1; x++)
                    bits[n++] = gray[y * w + x] > gray[y * w + x + 1];
            return bits;
        }
    }
}
