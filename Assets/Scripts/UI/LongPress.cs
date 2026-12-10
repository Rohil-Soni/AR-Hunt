using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ARHunt.UI
{
    /// <summary>Raises <see cref="LongPressed"/> after the element is held for <see cref="holdSeconds"/> (admin gestures).</summary>
    public class LongPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float holdSeconds = 3f;
        public event Action LongPressed;

        float downAt = -1f;

        public void OnPointerDown(PointerEventData e) => downAt = Time.unscaledTime;
        public void OnPointerUp(PointerEventData e) => downAt = -1f;
        public void OnPointerExit(PointerEventData e) => downAt = -1f;

        void Update()
        {
            if (downAt < 0f || Time.unscaledTime - downAt < holdSeconds) return;
            downAt = -1f;
            LongPressed?.Invoke();
        }
    }
}
