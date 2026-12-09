using System;
using UnityEngine;

namespace ARHunt.Data
{
    /// <summary>One riddle attached to one Vuforia target.</summary>
    [Serializable]
    public class TargetRiddle
    {
        [Tooltip("Vuforia target name. Must exist in a Vuforia database (AR-Hunt > Validate Targets).")]
        public string targetId;
        public string title;
        [TextArea(3, 8)] public string text;
        [Tooltip("First entry = canonical answer shown to admins. Matching ignores case, spaces, hyphens and dots.")]
        public string[] acceptedAnswers = new string[0];
        [Tooltip("Where this target is, e.g. \"next to the notice board at the canteen door\". " +
                 "Shown as the clue (in AR and on screen) after the previous target in the zone is solved.")]
        [TextArea(2, 4)] public string locationHint;
        [Tooltip("Optional extra 3D reward spawned with the AR celebration. Leave empty for the celebration only.")]
        public GameObject rewardPrefab;
        [Tooltip("AR celebration position relative to the target (metres). The Nehru statue needs about y = 1.0.")]
        public Vector3 rewardLocalOffset = new Vector3(0f, 0.02f, 0f);
        [Tooltip("AR celebration size multiplier (1 = sized for a 0.5 m image target).")]
        public float rewardScale = 1f;
        public int points = 10;
    }
}
