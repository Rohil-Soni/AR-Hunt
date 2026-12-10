using System.Collections.Generic;
using UnityEngine;

namespace ARHunt.Data
{
    /// <summary>
    /// The "How to play" guide shown to each new team (Assets/Data/Rules.asset). Edit the text there;
    /// no code change is needed. Rich text (&lt;b&gt;, &lt;color&gt;) is allowed.
    /// </summary>
    [CreateAssetMenu(menuName = "AR-Hunt/Rules Content", fileName = "Rules")]
    public class RulesContent : ScriptableObject
    {
        public List<RulesPage> pages = new List<RulesPage>();

        /// <summary>The default pages (docs/REMAINING_FIX_PLAN.md, F2).</summary>
        public static List<RulesPage> DefaultPages() => new List<RulesPage>
        {
            new RulesPage("The Goal",
                "Find the hidden signs around campus, solve their riddles and finish every zone as fast as you can.\n\n<b>Highest score wins; time breaks ties.</b>"),
            new RulesPage("The Map",
                "Only one zone is open at a time (<b>GO</b>). Walk there, then tap it.\n\nThe other zones unlock one by one, and the <b>Final</b> zone comes last."),
            new RulesPage("Scanning",
                "Point the camera at a sign until the line turns green (<b>Target in view</b>), then tap <b>SCAN</b>.\n\nHold the phone steady, 30 to 60 cm away, in good light."),
            new RulesPage("Riddles",
                "Type your answer and tap <b>SUBMIT</b>. Capital letters and spaces don't matter.\n\nYou can't leave a riddle until you solve it."),
            new RulesPage("Clues",
                "After a correct answer, point at the same sign again: a clue in AR tells you where the next sign is.\n\nSolve every sign in the zone to unlock its <b>master riddle</b>."),
            new RulesPage("Fair Play",
                "Don't move, cover or photograph signs for other teams. One phone per team.\n\nShow the <b>Victory</b> screen to the event admin at the end."),
        };
    }
}
