using System;
using System.Collections.Generic;

namespace ARHunt.Core
{
    /// <summary>Everything that must survive an app kill. Saved as JSON by <see cref="ProgressStore"/>.</summary>
    [Serializable]
    public class HuntProgress
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public string teamName = "";
        public int score;
        public float elapsedSeconds;
        public List<string> zoneOrder = new List<string>();   // non-final zones (shuffled), then Final
        public int currentZoneIndex;
        public List<string> solvedTargetIds = new List<string>();
        public List<string> solvedZoneIds = new List<string>();
        public string lastSolvedTargetId = "";                // drives the next-target clue chain
        public bool rulesSeen;                                // "How to play" shown to this team

        public bool HasTeam => !string.IsNullOrWhiteSpace(teamName);
    }
}
