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
        public GameObject rewardPrefab;
        [Tooltip("Reward position relative to the target. The Nehru statue needs about y = 1.1.")]
        public Vector3 rewardLocalOffset = new Vector3(0f, 0.25f, 0f);
        public float rewardScale = 0.2f;
        public int points = 10;
    }
}
