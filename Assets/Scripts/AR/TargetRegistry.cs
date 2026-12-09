using System;
using System.Collections.Generic;
using ARHunt.Core;
using UnityEngine;
using Vuforia;

namespace ARHunt.AR
{
    /// <summary>
    /// Keeps the set of currently tracked Vuforia targets, driven by OnTargetStatusChanged
    /// (no per-tap scene search). Fill <see cref="targets"/> with the Inspector button
    /// "Collect targets in scene".
    /// </summary>
    public class TargetRegistry : MonoBehaviour
    {
        /// <summary>EXTENDED_TRACKED counts only this long after the target was last TRACKED.</summary>
        public const float ExtendedTrackedGraceSeconds = 2f;

        public class TrackedInfo
        {
            public ObserverBehaviour Behaviour;
            public Status Status;
            public StatusInfo StatusInfo;
            public float LastSeenTime;     // when it last became TRACKED or EXTENDED_TRACKED
            public float LastTrackedTime;  // last moment it was known to be TRACKED
            public Transform Transform => Behaviour.transform;
        }

        [Tooltip("Every Image Target and Model Target in the scene. Use the 'Collect targets in scene' button.")]
        [SerializeField] List<ObserverBehaviour> targets = new List<ObserverBehaviour>();

        [Tooltip("Camera used to pick the target closest to screen centre when several are tracked.")]
        [SerializeField] Camera arCamera;

        [Tooltip("Used to know whether the current zone uses a Model Target.")]
        [SerializeField] GameState gameState;

        [Tooltip("Seconds with nothing tracked, in a zone that uses a Model Target, before the 'line up the outline' hint is requested.")]
        [SerializeField] float modelTargetGuideDelay = 5f;

        readonly Dictionary<string, TrackedInfo> tracked = new Dictionary<string, TrackedInfo>();
        readonly List<ModelTargetBehaviour> modelTargets = new List<ModelTargetBehaviour>();
        bool sessionRunning;
        float idleSince;

        public event Action<ObserverBehaviour, TargetStatus> TargetStatusChanged;

        /// <summary>
        /// True when the camera runs in a zone with a Model Target and nothing has been tracked
        /// for <see cref="modelTargetGuideDelay"/> seconds; false again once something is tracked,
        /// the zone changes or the camera pauses. Phase 3 shows "Line up the outline" on true.
        /// </summary>
        public event Action<bool> OnModelTargetGuideNeeded;

        public bool IsModelTargetGuideNeeded { get; private set; }

        public IReadOnlyList<ObserverBehaviour> Targets => targets;

        /// <summary>Targets currently in the tracked set (diagnostics).</summary>
        public IEnumerable<TrackedInfo> TrackedTargets => tracked.Values;

        /// <summary>Status events received since start (diagnostics: 0 means Vuforia reports nothing).</summary>
        public int StatusEventCount { get; private set; }

        /// <summary>Last status event, e.g. "Cafe_1 TRACKED/NORMAL" (diagnostics).</summary>
        public string LastEventSummary { get; private set; } = "none";

        public bool IsAnyTargetTracked
        {
            get
            {
                foreach (var info in tracked.Values)
                    if (IsUsable(info)) return true;
                return false;
            }
        }

        void Awake()
        {
            if (targets == null || targets.Count == 0)
                Debug.LogError("[TargetRegistry] 'targets' is empty. Click 'Collect targets in scene' on this component.", this);
            if (arCamera == null)
                Debug.LogError("[TargetRegistry] 'arCamera' is not set. Drag the ARCamera's Camera here.", this);
            if (gameState == null)
                Debug.LogError("[TargetRegistry] 'gameState' is not set.", this);

            foreach (var t in targets)
                if (t is ModelTargetBehaviour mt) modelTargets.Add(mt);
        }

        void Update()
        {
            bool anyTracked = IsAnyTargetTracked;
            if (anyTracked || !sessionRunning) idleSince = Time.time;

            bool needed = sessionRunning && !anyTracked
                          && Time.time - idleSince >= modelTargetGuideDelay
                          && ActiveZoneUsesModelTarget();
            SetModelTargetGuideNeeded(needed);
        }

        /// <summary>Called by ARSessionController when the camera feed starts or pauses.</summary>
        public void SetSessionRunning(bool running)
        {
            sessionRunning = running;
            idleSince = Time.time;
            if (!running) SetModelTargetGuideNeeded(false);
        }

        bool ActiveZoneUsesModelTarget()
        {
            var zone = gameState != null ? gameState.CurrentZone : null;
            if (zone == null) return false;
            foreach (var mt in modelTargets)
                if (mt != null && gameState.Database.TryGetRiddle(zone.id, gameState.Database.ResolveTargetId(mt.TargetName), out _))
                    return true;
            return false;
        }

        void SetModelTargetGuideNeeded(bool needed)
        {
            if (IsModelTargetGuideNeeded == needed) return;
            IsModelTargetGuideNeeded = needed;
            OnModelTargetGuideNeeded?.Invoke(needed);
        }

        void OnEnable()
        {
            foreach (var t in targets)
                if (t != null && !(t is DevicePoseBehaviour)) t.OnTargetStatusChanged += HandleStatusChanged;
        }

        void OnDisable()
        {
            foreach (var t in targets)
                if (t != null) t.OnTargetStatusChanged -= HandleStatusChanged;
            tracked.Clear();
        }

        /// <summary>Forget every tracked target (called while the camera is paused).</summary>
        public void Clear() => tracked.Clear();

        void HandleStatusChanged(ObserverBehaviour behaviour, TargetStatus status)
        {
            if (behaviour == null || behaviour is DevicePoseBehaviour) return;

            string name = behaviour.TargetName;
            float now = Time.time;
            bool wasKnown = tracked.TryGetValue(name, out var info);

            if (status.Status == Status.TRACKED || status.Status == Status.EXTENDED_TRACKED)
            {
                if (!wasKnown)
                {
                    info = new TrackedInfo { Behaviour = behaviour, LastSeenTime = now };
                    tracked[name] = info;
                }
                else if (info.Status != Status.TRACKED && info.Status != Status.EXTENDED_TRACKED)
                {
                    info.LastSeenTime = now;
                }

                // Leaving TRACKED: it was tracked right up to now. Entering TRACKED: same.
                if (status.Status == Status.TRACKED || info.Status == Status.TRACKED)
                    info.LastTrackedTime = now;

                info.Status = status.Status;
                info.StatusInfo = status.StatusInfo;
            }
            else if (wasKnown)
            {
                tracked.Remove(name);
            }

            StatusEventCount++;
            LastEventSummary = $"{name} {status.Status}/{status.StatusInfo}";
            TargetStatusChanged?.Invoke(behaviour, status);
        }

        static bool IsUsable(TrackedInfo info)
        {
            if (info.Behaviour == null) return false;
            if (info.Status == Status.TRACKED) return true;
            return info.Status == Status.EXTENDED_TRACKED
                   && Time.time - info.LastTrackedTime <= ExtendedTrackedGraceSeconds;
        }

        /// <summary>
        /// Best target to scan: TRACKED over EXTENDED_TRACKED, then the most recently seen,
        /// then the one closest to the screen centre.
        /// </summary>
        public bool TryGetBestTarget(out ObserverBehaviour target) => TryGetBestTarget(null, out target);

        /// <summary>Same ranking, limited to targets that pass <paramref name="filter"/> (null = all).</summary>
        public bool TryGetBestTarget(Predicate<ObserverBehaviour> filter, out ObserverBehaviour target)
        {
            TrackedInfo best = null;
            foreach (var info in tracked.Values)
            {
                if (!IsUsable(info)) continue;
                if (filter != null && !filter(info.Behaviour)) continue;
                if (best == null || IsBetter(info, best)) best = info;
            }
            target = best?.Behaviour;
            return target != null;
        }

        public bool TryGetInfo(string targetName, out TrackedInfo info) => tracked.TryGetValue(targetName, out info);

        bool IsBetter(TrackedInfo a, TrackedInfo b)
        {
            bool aTracked = a.Status == Status.TRACKED, bTracked = b.Status == Status.TRACKED;
            if (aTracked != bTracked) return aTracked;
            if (!Mathf.Approximately(a.LastSeenTime, b.LastSeenTime)) return a.LastSeenTime > b.LastSeenTime;
            return DistanceToScreenCentre(a) < DistanceToScreenCentre(b);
        }

        float DistanceToScreenCentre(TrackedInfo info)
        {
            if (arCamera == null) return 0f;
            Vector3 vp = arCamera.WorldToViewportPoint(info.Transform.position);
            if (vp.z < 0f) return float.MaxValue; // behind the camera
            return Vector2.Distance(new Vector2(vp.x, vp.y), new Vector2(0.5f, 0.5f));
        }

#if UNITY_EDITOR
        /// <summary>Editor-only: fill <see cref="targets"/> with every target in the open scene.</summary>
        public void CollectTargetsInScene()
        {
            UnityEditor.Undo.RecordObject(this, "Collect targets in scene");
            targets.Clear();
            var all = FindObjectsByType<ObserverBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in all)
                if (!(t is DevicePoseBehaviour) && t.gameObject.scene == gameObject.scene) targets.Add(t);
            targets.Sort((x, y) => string.CompareOrdinal(x.name, y.name));
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log($"[TargetRegistry] Collected {targets.Count} targets.", this);
        }
#endif
    }
}
