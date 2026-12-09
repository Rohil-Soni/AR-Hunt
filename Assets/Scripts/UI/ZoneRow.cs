using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARHunt.UI
{
    /// <summary>One map row: zone name and a status chip, both inside the button art.</summary>
    public class ZoneRow : MonoBehaviour
    {
        public Button button;
        public Image background;
        public TMP_Text nameText;
        public TMP_Text chipText;
        public Image chipBackground;
        [HideInInspector] public string zoneId;

        public void Set(string displayName, string chip, Color chipColor, bool interactable, bool highlighted)
        {
            if (nameText != null) nameText.text = displayName;
            if (chipText != null) chipText.text = chip;
            if (chipBackground != null) chipBackground.color = chipColor;
            if (button != null) button.interactable = interactable;
            if (background != null)
                background.color = highlighted ? Color.white : interactable ? new Color(0.9f, 0.9f, 0.9f) : new Color(0.55f, 0.55f, 0.55f, 0.9f);
            if (nameText != null) nameText.alpha = interactable || highlighted ? 1f : 0.6f;
        }
    }
}
