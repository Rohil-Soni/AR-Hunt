using TMPro;
using UnityEngine;

namespace ARHunt.AR
{
    /// <summary>
    /// AR reward spawned on a target when its riddle is solved: a confetti burst, sparkles and a floating
    /// plaque ("SOLVED! +10" and the next clue) that pops in, bobs gently and always faces the camera.
    /// Built by AR-Hunt > Setup > Build AR Celebration (Assets/Prefabs/ARCelebration.prefab).
    /// It stays on the target; Vuforia's DefaultObserverEventHandler hides it while the target is lost.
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

        /// <summary>Starts the celebration. <paramref name="clue"/> may be null (no next target).</summary>
        public void Play(Camera camera, string title, string clue)
        {
            viewer = camera;
            if (titleText != null) titleText.text = title;
            if (clueText != null) clueText.text = clue ?? "";
            startTime = Time.time;
            if (burst != null) burst.Play(true);
            if (sparkles != null) sparkles.Play(true);
        }

        void LateUpdate()
        {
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
