using System.Collections.Generic;
using ARHunt.Core;
using ARHunt.Data;
using TMPro;
using UnityEngine;

namespace ARHunt.UI
{
    /// <summary>
    /// Scan screen: one box per riddle in the current zone (ticked when solved) and a "SOLVED x / y" line.
    /// Boxes are numbered in the zone's riddle order; the riddle text is never shown here (no spoilers).
    /// </summary>
    public class RiddleChecklist : MonoBehaviour
    {
        [SerializeField] RectTransform boxRoot;
        [SerializeField] RiddleBox boxTemplate;
        [SerializeField] TMP_Text countText;

        readonly List<RiddleBox> boxes = new List<RiddleBox>();

        void Awake()
        {
            if (boxTemplate != null) boxTemplate.gameObject.SetActive(false);
        }

        public void Show(Zone zone, HuntSession session)
        {
            if (zone == null || session == null || boxTemplate == null || boxRoot == null)
            {
                gameObject.SetActive(false);
                return;
            }
            gameObject.SetActive(true);

            int count = zone.riddles?.Count ?? 0;
            while (boxes.Count < count)
            {
                var box = Instantiate(boxTemplate, boxRoot);
                box.name = "Box_" + (boxes.Count + 1);
                boxes.Add(box);
            }

            int solved = 0;
            for (int i = 0; i < boxes.Count; i++)
            {
                bool used = i < count;
                boxes[i].gameObject.SetActive(used);
                if (!used) continue;
                bool done = session.IsTargetSolved(zone.riddles[i].targetId);
                if (done) solved++;
                boxes[i].Set(i + 1, done);
            }

            if (countText != null)
                countText.text = solved >= zone.RequiredSolveCount && count > 0
                    ? $"SOLVED {solved} / {count}  •  MASTER RIDDLE NEXT"
                    : $"SOLVED {solved} / {count}";
        }
    }
}
