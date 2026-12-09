using System;
using UnityEngine;
using UnityEngine.UI;
using Vuforia;

namespace ARHunt.AR
{
    public enum ScanResult
    {
        Matched,
        NoRiddleForTarget,
        NothingTracked
    }

    /// <summary>
    /// Scan button logic. Asks <see cref="TargetRegistry"/> for the best tracked target and
    /// opens the riddle popup ONLY when that target has a riddle in the active zone.
    /// </summary>
    public class ScanController : MonoBehaviour
    {
        [SerializeField] TargetRegistry targetRegistry;

        [Tooltip("Its own status text (not Txt_Feedback).")]
        [SerializeField] Text scanStatusText;

        /// <summary>Raised after every scan with the result and the target name (empty if none).</summary>
        public event Action<ScanResult, string> Scanned;

        public ScanResult LastResult { get; private set; } = ScanResult.NothingTracked;

        void Awake()
        {
            if (targetRegistry == null) Debug.LogError("[ScanController] 'targetRegistry' is not set.", this);
            if (scanStatusText == null) Debug.LogError("[ScanController] 'scanStatusText' is not set.", this);
        }

        /// <summary>Button entry point (UnityEvents need a void method). See <see cref="PerformScan"/>.</summary>
        public void Scan() => PerformScan();

        public ScanResult PerformScan()
        {
            string targetName = "";
            ScanResult result;

            if (ARGameManager.Instance == null || !ARGameManager.Instance.HasActiveZone)
            {
                result = ScanResult.NothingTracked;
                Debug.LogWarning("[ScanController] Scan pressed with no active zone.", this);
                SetStatus("Pick a zone on the map first.");
            }
            else if (targetRegistry == null || !targetRegistry.TryGetBestTarget(out ObserverBehaviour target))
            {
                result = ScanResult.NothingTracked;
                SetStatus("No target in view. Point the camera at a target and try again.");
            }
            else
            {
                targetName = target.TargetName;
                if (ARGameManager.Instance.TryGetRiddleForTarget(targetName, out RiddleData riddle))
                {
                    result = ScanResult.Matched;
                    SetStatus("Found " + targetName + ".");
                    if (RiddleUIManager.Instance != null)
                        RiddleUIManager.Instance.OpenRiddlePopup(riddle, target.transform);
                    else
                        Debug.LogError("[ScanController] RiddleUIManager.Instance is missing; cannot open the riddle.", this);
                }
                else
                {
                    result = ScanResult.NoRiddleForTarget;
                    SetStatus(targetName + " has no riddle in this zone.");
                }
            }

            LastResult = result;
            Scanned?.Invoke(result, targetName);
            return result;
        }

        void SetStatus(string message)
        {
            if (scanStatusText == null) return;
            scanStatusText.gameObject.SetActive(true);
            scanStatusText.text = message;
        }
    }
}
