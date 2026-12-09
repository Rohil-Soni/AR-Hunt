using System;
using UnityEngine;
using Vuforia;

namespace ARHunt.AR
{
    /// <summary>
    /// The ONLY code allowed to change camera state. The ARCamera GameObject stays active;
    /// the camera is paused by turning the VuforiaBehaviour component off
    /// (Vuforia 11.4.4 has no VuforiaApplication.Pause). Starts paused.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class ARSessionController : MonoBehaviour
    {
        [Header("AR")]
        [Tooltip("The VuforiaBehaviour on ARCamera.")]
        [SerializeField] VuforiaBehaviour vuforiaBehaviour;
        [SerializeField] TargetRegistry targetRegistry;

        [Header("Temporary Phase 1 UI (replaced by GameState in Phase 2)")]
        [SerializeField] GameObject mapPanel;
        [SerializeField] GameObject scanButton;
        [SerializeField] RiddleUIManager riddleUI;

        bool wantRunning;
        bool reportedRunning;

        /// <summary>True once the camera was asked to run and Vuforia has started.</summary>
        public bool IsRunning => reportedRunning;

        /// <summary>Raised with true when the feed is running, false when paused.</summary>
        public event Action<bool> RunningChanged;

        void Awake()
        {
            if (vuforiaBehaviour == null) Debug.LogError("[ARSessionController] 'vuforiaBehaviour' is not set. Drag ARCamera here.", this);
            if (targetRegistry == null) Debug.LogError("[ARSessionController] 'targetRegistry' is not set.", this);
            if (mapPanel == null) Debug.LogError("[ARSessionController] 'mapPanel' is not set.", this);
            if (scanButton == null) Debug.LogError("[ARSessionController] 'scanButton' is not set.", this);
            if (riddleUI == null) Debug.LogError("[ARSessionController] 'riddleUI' is not set.", this);

            if (vuforiaBehaviour != null && !vuforiaBehaviour.gameObject.activeInHierarchy)
                Debug.LogError("[ARSessionController] ARCamera is inactive. Keep it active; this script pauses the camera.", this);

            ApplyCameraEnabled(false); // start paused
        }

        void OnEnable()
        {
            VuforiaApplication.Instance.OnVuforiaStarted += HandleVuforiaStarted;
        }

        void OnDisable()
        {
            VuforiaApplication.Instance.OnVuforiaStarted -= HandleVuforiaStarted;
        }

        public void SetRunning(bool running)
        {
            wantRunning = running;
            ApplyCameraEnabled(running);

            if (!running)
            {
                if (targetRegistry != null) targetRegistry.Clear(); // no stale "tracked" targets after resume
                Report(false);
            }
            else if (VuforiaApplication.Instance.IsRunning)
            {
                Report(true);
            }
            // else: HandleVuforiaStarted reports once Vuforia is up (delayed init).
        }

        void HandleVuforiaStarted()
        {
            if (wantRunning) Report(true);
            else ApplyCameraEnabled(false); // Vuforia came up while we want it paused
        }

        void ApplyCameraEnabled(bool enabledState)
        {
            if (vuforiaBehaviour != null && vuforiaBehaviour.enabled != enabledState)
                vuforiaBehaviour.enabled = enabledState;
        }

        void Report(bool running)
        {
            if (reportedRunning == running) return;
            reportedRunning = running;
            if (targetRegistry != null) targetRegistry.SetSessionRunning(running);
            RunningChanged?.Invoke(running);
        }

        // ---- Temporary Phase 1 entry points (Phase 2 drives this from GameState.StateChanged) ----

        /// <summary>Map zone button: run the camera, hide the map, show the scan button.</summary>
        public void EnterZoneView()
        {
            SetRunning(true);
            if (mapPanel != null) mapPanel.SetActive(false);
            if (scanButton != null) scanButton.SetActive(true);
        }

        /// <summary>Back to Map / master riddle solved: pause, close the riddle popup, show the map.</summary>
        public void ExitToMap()
        {
            SetRunning(false);
            if (riddleUI != null) riddleUI.ClosePopup();
            if (scanButton != null) scanButton.SetActive(false);
            if (mapPanel != null) mapPanel.SetActive(true);
        }
    }
}
