using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ARHunt.EditorTools
{
    /// <summary>
    /// AR-Hunt > Validate Zones: checks the open scene's map buttons against
    /// ARGameManager.allLocationZones. Reports buttons whose SwitchLocationZone argument
    /// matches no zone, zone buttons that set no zone, and zones with no button.
    /// Temporary for Phase 1; Phase 2 rewrites it to check the ZoneDatabase.
    /// </summary>
    public static class ZoneWiringCheck
    {
        const string SwitchMethod = "SwitchLocationZone";
        const string EnterZoneMethod = "EnterZoneView";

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
                $"{problems.Count} problem(s):\n\n" + string.Join("\n", problems) + "\n\n" + summary, "OK");
        }

        public static List<string> Run(out string summary)
        {
            var problems = new List<string>();

            var managers = UnityEngine.Object.FindObjectsByType<ARGameManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (managers.Length != 1)
            {
                problems.Add($"Expected exactly 1 ARGameManager in the open scene, found {managers.Length}.");
                summary = "";
                return problems;
            }

            var zones = (managers[0].allLocationZones ?? new List<LocationZone>())
                .Select(z => z.zoneName ?? "").ToList();
            var zonesWithButton = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var buttons = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .OrderBy(b => b.name);
            foreach (var button in buttons)
            {
                var calls = new SerializedObject(button).FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
                bool setsZone = false, entersZone = false;

                for (int i = 0; i < calls.arraySize; i++)
                {
                    var call = calls.GetArrayElementAtIndex(i);
                    string method = call.FindPropertyRelative("m_MethodName").stringValue;
                    if (method == EnterZoneMethod) entersZone = true;
                    if (method != SwitchMethod) continue;

                    setsZone = true;
                    string arg = call.FindPropertyRelative("m_Arguments.m_StringArgument").stringValue;
                    string match = zones.FirstOrDefault(z => string.Equals(z, arg?.Trim(), StringComparison.OrdinalIgnoreCase));
                    if (match == null)
                        problems.Add($"Button '{button.name}': {SwitchMethod}(\"{arg}\") matches no zone.");
                    else
                        zonesWithButton.Add(match);
                }

                if (entersZone && !setsZone)
                    problems.Add($"Button '{button.name}': enters a zone but calls no {SwitchMethod} (no zone).");
            }

            foreach (var zone in zones)
                if (!zonesWithButton.Contains(zone))
                    problems.Add($"Zone '{zone}' has no map button.");

            summary = $"Zones: {string.Join(", ", zones)}.";
            return problems;
        }
    }
}
