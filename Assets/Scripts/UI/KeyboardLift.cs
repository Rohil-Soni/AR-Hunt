using UnityEngine;

namespace ARHunt.UI
{
    /// <summary>
    /// Moves a dialog up while the on-screen keyboard is open, so the answer field stays visible.
    /// Uses TouchScreenKeyboard.area when the platform reports it, otherwise 40 % of the screen height.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class KeyboardLift : MonoBehaviour
    {
        [Tooltip("The field that must stay above the keyboard.")]
        public RectTransform keepVisible;
        [Tooltip("Gap between the field and the keyboard, in canvas units.")]
        public float margin = 40f;

        RectTransform rt;
        Canvas canvas;
        Vector2 basePos;
        float currentLift;

        void Awake()
        {
            rt = (RectTransform)transform;
            canvas = GetComponentInParent<Canvas>();
            basePos = rt.anchoredPosition;
        }

        void OnDisable()
        {
            currentLift = 0f;
            if (rt != null) rt.anchoredPosition = basePos;
        }

        void Update()
        {
            float target = 0f;
            if (TouchScreenKeyboard.visible && keepVisible != null && canvas != null)
            {
                float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
                float keyboardPx = TouchScreenKeyboard.area.height > 1f ? TouchScreenKeyboard.area.height : Screen.height * 0.4f;
                float keyboardTop = keyboardPx / scale;

                // Bottom of the field in canvas units, measured from the bottom of the screen (without lift).
                var corners = new Vector3[4];
                keepVisible.GetWorldCorners(corners);
                float fieldBottom = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, corners[0]).y / scale - currentLift;
                target = Mathf.Max(0f, keyboardTop + margin - fieldBottom);
            }
            currentLift = Mathf.Lerp(currentLift, target, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
            if (Mathf.Abs(currentLift - target) < 0.5f) currentLift = target;
            rt.anchoredPosition = basePos + new Vector2(0f, currentLift);
        }
    }
}
