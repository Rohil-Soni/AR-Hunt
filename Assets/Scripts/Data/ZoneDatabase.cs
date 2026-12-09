using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARHunt.Data
{
    /// <summary>
    /// All hunt content. One of only two identifier touchpoints: Vuforia target names and this asset.
    /// </summary>
    [CreateAssetMenu(menuName = "AR-Hunt/Zone Database", fileName = "ZoneDatabase")]
    public class ZoneDatabase : ScriptableObject
    {
        public List<Zone> zones = new List<Zone>();
        [Tooltip("Shuffle the non-final zones per team. The Final zone is always last.")]
        public bool randomiseOrder = true;
        public List<TargetAlias> aliases = new List<TargetAlias>();
        [Tooltip("Vuforia database names that are deliberately unused (look-alikes, removed riddles). " +
                 "They have no riddle and no scene object, and the checks don't flag them.")]
        public List<string> retiredTargets = new List<string>();

        public bool IsRetired(string databaseName) => retiredTargets != null && retiredTargets.Contains(databaseName);

        public Zone FinalZone => zones?.Find(z => z != null && z.isFinal);

        public bool TryGetZone(string zoneId, out Zone zone)
        {
            zone = zones?.Find(z => z != null && string.Equals(z.id, zoneId, StringComparison.OrdinalIgnoreCase));
            return zone != null;
        }

        /// <summary>Vuforia target name → riddle targetId (applies <see cref="aliases"/>).</summary>
        public string ResolveTargetId(string vuforiaName)
        {
            if (aliases != null)
                foreach (var a in aliases)
                    if (a != null && string.Equals(a.databaseName, vuforiaName, StringComparison.Ordinal))
                        return a.targetId;
            return vuforiaName;
        }

        public bool TryGetRiddle(string zoneId, string targetId, out TargetRiddle riddle)
        {
            riddle = null;
            if (!TryGetZone(zoneId, out var zone) || zone.riddles == null) return false;
            riddle = zone.riddles.Find(r => r != null && string.Equals(r.targetId, targetId, StringComparison.Ordinal));
            return riddle != null;
        }

        /// <summary>Which zone owns this target id (any zone).</summary>
        public bool TryFindZoneOfTarget(string targetId, out Zone zone)
        {
            zone = null;
            if (zones == null) return false;
            foreach (var z in zones)
                if (z?.riddles != null && z.riddles.Exists(r => r != null && r.targetId == targetId))
                {
                    zone = z;
                    return true;
                }
            return false;
        }
    }
}
