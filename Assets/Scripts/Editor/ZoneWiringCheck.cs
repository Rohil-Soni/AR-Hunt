using System;
using System.Collections.Generic;
using System.Linq;
using ARHunt.Core;
using ARHunt.Data;
using ARHunt.UI;
using UnityEditor;
using UnityEngine;

namespace ARHunt.EditorTools
{
    /// <summary>
    /// AR-Hunt > Validate Zones: checks Assets/Data/ZoneDatabase.asset (ids, Final zone, answers,
    /// master riddles) and, in the open scene, that every zone has a map button and GameState uses
    /// this database.
    /// </summary>
    public static class ZoneWiringCheck
    {
        [MenuItem("AR-Hunt/Validate Zones")]
        public static void RunFromMenu()
        {
            var problems = Run(out string summary);
            if (problems.Count == 0)
            {
                Debug.Log("[ValidateZones] PASS. " + summary);
                EditorUtility.DisplayDialog("Validate Zones", "PASS\n\n" + summary, "OK");
                return;
            }
            foreach (var p in problems) Debug.LogWarning("[ValidateZones] " + p);
            EditorUtility.DisplayDialog("Validate Zones",
                $"{problems.Count} problem(s):\n\n" + string.Join("\n", problems.Take(25)) + "\n\n" + summary, "OK");
        }

        public static List<string> Run(out string summary)
        {
            var problems = new List<string>();
            summary = "";
            var db = TargetDatabaseCheck.LoadZoneDatabase(problems);
            if (db == null) return problems;

            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int finals = 0;
            foreach (var z in db.zones ?? new List<Zone>())
            {
                if (z == null) { problems.Add("A zone entry is empty."); continue; }
                if (string.IsNullOrWhiteSpace(z.id)) { problems.Add("A zone has no id."); continue; }
                if (!ids.Add(z.id)) problems.Add($"Zone id '{z.id}' is used more than once.");
                if (z.isFinal) finals++;

                if (!z.HasContent)
                {
                    problems.Add($"Zone '{z.id}' has no riddles and no master riddle" + (z.isFinal ? " (Final shows 'coming soon' and is skipped)." : "."));
                    continue;
                }
                if (string.IsNullOrWhiteSpace(z.masterRiddleText)) problems.Add($"Zone '{z.id}': master riddle text is empty.");
                if (!AnswerMatcher.HasAnyAnswer(z.masterAcceptedAnswers)) problems.Add($"Zone '{z.id}': master riddle has no answer (any answer is accepted until filled).");
                if (z.requiredSolves > (z.riddles?.Count ?? 0)) problems.Add($"Zone '{z.id}': requiredSolves {z.requiredSolves} is more than its {z.riddles.Count} riddles.");
                foreach (var r in z.riddles ?? new List<TargetRiddle>())
                {
                    if (r == null) { problems.Add($"Zone '{z.id}': empty riddle entry."); continue; }
                    if (!AnswerMatcher.HasAnyAnswer(r.acceptedAnswers)) problems.Add($"Riddle '{r.targetId}': no accepted answer.");
                    if (string.IsNullOrWhiteSpace(r.text)) problems.Add($"Riddle '{r.targetId}': text is empty.");
                }
            }
            if (finals == 0) problems.Add("No Final zone (isFinal). Victory follows the last random zone until one is added.");
            if (finals > 1) problems.Add($"{finals} zones are marked isFinal; exactly one is allowed.");

            // Scene wiring.
            var states = UnityEngine.Object.FindObjectsByType<GameState>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (states.Length != 1) problems.Add($"Expected exactly 1 GameState in the open scene, found {states.Length}.");
            else if (states[0].Database != db) problems.Add("GameState does not use Assets/Data/ZoneDatabase.asset.");

            var bridges = UnityEngine.Object.FindObjectsByType<LegacyUIBridge>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (bridges.Length == 1)
            {
                var bound = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var list = new SerializedObject(bridges[0]).FindProperty("zoneButtons");
                for (int i = 0; i < list.arraySize; i++)
                {
                    var item = list.GetArrayElementAtIndex(i);
                    string zoneId = item.FindPropertyRelative("zoneId").stringValue;
                    if (item.FindPropertyRelative("button").objectReferenceValue == null) problems.Add($"Map button for '{zoneId}' is missing.");
                    if (!ids.Contains(zoneId) && zoneId != "Final") problems.Add($"Map button points at unknown zone '{zoneId}'.");
                    bound.Add(zoneId);
                }
                foreach (var id in ids)
                    if (!bound.Contains(id)) problems.Add($"Zone '{id}' has no map button.");
            }

            summary = $"Zones: {string.Join(", ", ids)}.";
            return problems;
        }
    }
}
