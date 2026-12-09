using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARHunt.UI
{
    /// <summary>One checkbox in <see cref="RiddleChecklist"/>: gold with a tick when solved, otherwise its number.</summary>
    public class RiddleBox : MonoBehaviour
    {
        public Image background;
        public Image check;
        public TMP_Text number;
        public Outline outline;

        static readonly Color SolvedFill = new Color(0.95f, 0.77f, 0.43f, 1f);
        static readonly Color OpenFill = new Color(0.12f, 0.08f, 0.05f, 1f); // opaque, so the gold outline only shows at the edge

        public void Set(int index, bool solved)
        {
            if (background != null) background.color = solved ? SolvedFill : OpenFill;
            if (check != null) check.gameObject.SetActive(solved);
            if (number != null)
            {
                number.text = index.ToString();
                number.gameObject.SetActive(!solved);
            }
            if (outline != null) outline.enabled = !solved;
        }
    }
}
