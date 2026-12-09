using System;
using ARHunt.Core;
using UnityEngine;
using Vuforia;

namespace ARHunt.AR
{
    /// <summary>
    /// The ONLY code allowed to change camera state. Follows <see cref="GameState"/>: the camera runs
    /// in Scanning, Riddle and MasterRiddle, and is paused on Login, Map and Victory.
    /// The ARCamera GameObject stays active; pausing turns the VuforiaBehaviour component off
    /// (Vuforia 11.4.4 has no VuforiaApplication.Pause).
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class ARSessionController : MonoBehaviour
    {
        [Tooltip("The VuforiaBehaviour on ARCamera.")]
        [SerializeField] VuforiaBehaviour vuforiaBehaviour;
        [SerializeField] TargetRegistry targetRegistry;
        [SerializeField] GameState gameState;

        bool wantRunning;
        bool reportedRunning;

        /// <summary>True once the camera was asked to run and Vuforia has started.</summary>
        public bool IsRunning => reportedRunning;

        /// <summary>Raised with true when the feed is running, false when paused.</summary>
        public event Action<bool> RunningChanged;

        /// <summary>Vuforia start-up result, e.g. "NONE" or a license error (diagnostics).</summary>
        public string InitResult { get; private set; } = "waiting";

        /// <summary>True while the VuforiaBehaviour (camera) component is enabled.</summary>
        public bool CameraComponentEnabled => vuforiaBehaviour != null && vuforiaBehaviour.enabled;

        void Awake()
        {
            if (vuforiaBehaviour == null) Debug.LogError("[ARSessionController] 'vuforiaBehaviour' is not set. Drag ARCamera here.", this);
            if (targetRegistry == null) Debug.LogError("[ARSessionController] 'targetRegistry' is not set.", this);
            if (gameState == null) Debug.LogError("[ARSessionController] 'gameState' is not set.", this);

            if (vuforiaBehaviour != null && !vuforiaBehaviour.gameObject.activeInHierarchy)
                Debug.LogError("[ARSessionController] ARCamera is inactive. Keep it active; this script pauses the camera.", this);

            ApplyCameraEnabled(false); // start paused
        }

        void OnEnable()
        {
            VuforiaApplication.Instance.OnVuforiaStarted += HandleVuforiaStarted;
            VuforiaApplication.Instance.OnVuforiaInitialized += HandleVuforiaInitialized;
            if (VuforiaApplication.Instance.IsInitialized) InitResult = "NONE";
            if (gameState != null) gameState.StateChanged += HandleStateChanged;
        }

        void OnDisable()
        {
            VuforiaApplication.Instance.OnVuforiaStarted -= HandleVuforiaStarted;
            VuforiaApplication.Instance.OnVuforiaInitialized -= HandleVuforiaInitialized;
            if (gameState != null) gameState.StateChanged -= HandleStateChanged;
        }

        void HandleStateChanged(GameStateId state)
        {
            SetRunning(state == GameStateId.Scanning || state == GameStateId.Riddle || state == GameStateId.MasterRiddle);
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

        void HandleVuforiaInitialized(VuforiaInitError error)
        {
            InitResult = error.ToString();
            if (error != VuforiaInitError.NONE)
                Debug.LogError("[ARSessionController] Vuforia failed to initialise: " + error, this);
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
    }
}
