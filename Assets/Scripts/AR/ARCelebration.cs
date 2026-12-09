using System;
using TMPro;
using UnityEngine;
using Vuforia;

namespace ARHunt.AR
{
    /// <summary>
    /// AR reward spawned on a target when its riddle is solved: a confetti burst, sparkles and a floating
    /// plaque ("SOLVED! +10" and the next clue) that pops in, bobs gently and always faces the camera.
    /// Built by AR-Hunt > Setup > Build AR Celebration (Assets/Prefabs/ARCelebration.prefab).
    /// It stays on its target and is visible ONLY while that target is really tracked (TRACKED, or briefly
    /// EXTENDED_TRACKED), so it never floats at a stale pose. Every time the target is found again it replays
    /// its pop and confetti ("rescan the sign to reveal your clue").
    /// </summary>
    public class ARCelebration : MonoBehaviour
    {
        [SerializeField] ParticleSystem burst;
        [SerializeField] ParticleSystem sparkles;
        [SerializeField] Transform plaque;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text clueText;

        [SerializeField] float popSeconds = 0.45f;
        [SerializeField] float bobHeight = 0.012f;
        [SerializeField] float bobSeconds = 2.4f;
        [Tooltip("How long it stays visible after the target drops from TRACKED to EXTENDED_TRACKED.")]
        [SerializeField] float extendedGraceSeconds = 1.5f;

        /// <summary>Raised the first time (and every later time) the celebration becomes visible on its tracked target.</summary>
        public event Action<ARCelebration> Revealed;

        public ObserverBehaviour Target { get; private set; }
        public bool HasBeenRevealed { get; private set; }

        Renderer[] renderers;
        bool visible;
        float lastTrackedTime = -100f;

        Camera viewer;
        Vector3 plaqueBasePos;
        Vector3 plaqueBaseScale;
        float startTime;

        void Awake()
        {
            if (plaque != null)
            {
                plaqueBasePos = plaque.localPosition;
                plaqueBaseScale = plaque.localScale;
                plaque.localScale = Vector3.zero;
            }
        }

        /// <summary>
        /// Attaches the celebration to <paramref name="target"/>. It appears (pop + confetti) as soon as the
        /// target is tracked, which may be right away or on the next rescan. <paramref name="clue"/> may be empty.
        /// </summary>
        public void Play(Camera camera, ObserverBehaviour target, string title, string clue)
        {
            viewer = camera;
            Target = target;
            if (titleText != null) titleText.text = title;
            if (clueText != null) clueText.text = clue ?? "";
            renderers = GetComponentsInChildren<Renderer>(true);
            SetVisible(false, force: true);
        }

        public void SetClue(string clue)
        {
            if (clueText != null) clueText.text = clue ?? "";
        }

        bool IsTargetTracked()
        {
            if (Target == null) return true; // no observer (editor preview): always show
            var status = Target.TargetStatus.Status;
            if (status == Status.TRACKED) { lastTrackedTime = Time.time; return true; }
            return status == Status.EXTENDED_TRACKED && Time.time - lastTrackedTime <= extendedGraceSeconds;
        }

        void SetVisible(bool on, bool force = false)
        {
            if (!force && on == visible) return;
            visible = on;
            // Override Vuforia's found/lost toggling: this object follows the live tracking state.
            if (renderers != null) foreach (var r in renderers) if (r != null) r.enabled = on;
            if (on)
            {
                startTime = Time.time;
                if (burst != null) { burst.Clear(true); burst.Play(true); }
                if (sparkles != null) sparkles.Play(true);
                HasBeenRevealed = true;
                Revealed?.Invoke(this);
            }
            else
            {
                if (sparkles != null) sparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                if (plaque != null) plaque.localScale = Vector3.zero;
            }
        }

        void LateUpdate()
        {
            if (renderers == null) return;
            bool tracked = IsTargetTracked();
            SetVisible(tracked);
            // Keep enforcing: Vuforia's handler may re-enable child renderers on its own found event.
            if (!tracked) { foreach (var r in renderers) if (r != null && r.enabled) r.enabled = false; return; }

            if (plaque == null) return;
            float t = Time.time - startTime;

            // Pop in with a small overshoot, then bob.
            float k = Mathf.Clamp01(t / popSeconds);
            plaque.localScale = plaqueBaseScale * BackOut(k);
            plaque.localPosition = plaqueBasePos + Vector3.up * (Mathf.Sin(t * Mathf.PI * 2f / bobSeconds) * bobHeight);

            // Face the camera, upright relative to the camera, so the text is always readable.
            if (viewer != null)
            {
                Vector3 toPlaque = plaque.position - viewer.transform.position;
                if (toPlaque.sqrMagnitude > 1e-6f) plaque.rotation = Quaternion.LookRotation(toPlaque, viewer.transform.up);
            }
        }

#if UNITY_EDITOR
        /// <summary>Editor preview: the fully popped-in pose facing <paramref name="camera"/> (no Play loop).</summary>
        public void PreviewPose(Camera camera, string title, string clue, float particleSeconds)
        {
            if (titleText != null) titleText.text = title;
            if (clueText != null) clueText.text = clue;
            if (plaque != null)
            {
                plaque.localScale = plaqueBaseScale == Vector3.zero ? Vector3.one : plaqueBaseScale;
                plaque.rotation = Quaternion.LookRotation(plaque.position - camera.transform.position, camera.transform.up);
            }
            if (titleText != null) titleText.ForceMeshUpdate();
            if (clueText != null) clueText.ForceMeshUpdate();
            if (burst != null) burst.Simulate(particleSeconds, true, true);
            if (sparkles != null) sparkles.Simulate(particleSeconds, true, true);
        }
#endif

        static float BackOut(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3) + c1 * Mathf.Pow(x - 1f, 2);
        }
    }
}
