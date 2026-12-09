using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARHunt.Data
{
    /// <summary>A campus location with its target riddles and one master riddle.</summary>
    [Serializable]
    public class Zone
    {
        [Tooltip("e.g. \"Chota_mandir\". Target ids start with \"<id>_\".")]
        public string id;
        [Tooltip("Shown to players, e.g. \"Chhota Mandir\".")]
        public string displayName;
        public Sprite background;
        public List<TargetRiddle> riddles = new List<TargetRiddle>();
        [TextArea(3, 8)] public string masterRiddleText;
        public string[] masterAcceptedAnswers = new string[0];
        [Tooltip("-1 = every riddle in the zone.")]
        public int requiredSolves = -1;
        public int masterPoints = 20;
        [Tooltip("Exactly one zone has this. Always played last.")]
        public bool isFinal;

        public string DisplayNameOrId => string.IsNullOrWhiteSpace(displayName) ? id : displayName;

        /// <summary>Distinct solved targets needed before the master riddle opens.</summary>
        public int RequiredSolveCount
        {
            get
            {
                int count = riddles?.Count ?? 0;
                return requiredSolves < 0 ? count : Mathf.Min(requiredSolves, count);
            }
        }

        /// <summary>False while the zone has no riddles and no master riddle ("Coming soon").</summary>
        public bool HasContent => (riddles != null && riddles.Count > 0) || !string.IsNullOrWhiteSpace(masterRiddleText);
    }
}
