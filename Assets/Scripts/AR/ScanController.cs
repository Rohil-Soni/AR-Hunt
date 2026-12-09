using System;
using ARHunt.Core;
using ARHunt.Data;
using UnityEngine;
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
    /// Scan button logic. Asks <see cref="TargetRegistry"/> for the best tracked target and opens its
    /// riddle through <see cref="GameState"/> ONLY when that target has an unsolved riddle in the current zone.
    /// Every scan reports one <see cref="ScanResult"/> plus a player-facing message.
    /// </summary>
    public class ScanController : MonoBehaviour
    {
        [SerializeField] TargetRegistry targetRegistry;
        [SerializeField] GameState gameState;

        /// <summary>Result, target name (empty if none) and the message to show.</summary>
        public event Action<ScanResult, string, string> Scanned;

        public ScanResult LastResult { get; private set; } = ScanResult.NothingTracked;
        public string LastMessage { get; private set; } = "";

        void Awake()
        {
            if (targetRegistry == null) Debug.LogError("[ScanController] 'targetRegistry' is not set.", this);
            if (gameState == null) Debug.LogError("[ScanController] 'gameState' is not set.", this);
        }

        /// <summary>
        /// Prefer a tracked target with an unsolved riddle in the current zone, so a look-alike target
        /// from another zone (e.g. two photos of the same sign) can't win; otherwise take the best one.
        /// </summary>
        bool TryPickTarget(out ObserverBehaviour target)
        {
            var db = gameState.Database;
            string zoneId = gameState.CurrentZoneId;
            bool UnsolvedHere(ObserverBehaviour o)
            {
                string id = db.ResolveTargetId(o.TargetName);
                return db.TryGetRiddle(zoneId, id, out _) && !gameState.Session.IsTargetSolved(id);
            }
            return targetRegistry.TryGetBestTarget(UnsolvedHere, out target) || targetRegistry.TryGetBestTarget(out target);
        }

        /// <summary>Button entry point (UnityEvents need a void method). See <see cref="PerformScan"/>.</summary>
        public void Scan() => PerformScan();

        public ScanResult PerformScan()
        {
            string targetName = "";
            ScanResult result;
            string message;

            if (gameState == null || gameState.State != GameStateId.Scanning || gameState.CurrentZone == null)
            {
                result = ScanResult.NothingTracked;
                message = "Pick a zone on the map first.";
                Debug.LogWarning("[ScanController] Scan pressed outside a zone.", this);
            }
            else if (targetRegistry == null || !TryPickTarget(out ObserverBehaviour target))
            {
                result = ScanResult.NothingTracked;
                message = "No target in view. Point the camera at a target and try again.";
            }
            else
            {
                targetName = target.TargetName;
                var db = gameState.Database;
                string targetId = db.ResolveTargetId(targetName);
                var zone = gameState.CurrentZone;

                if (db.TryGetRiddle(zone.id, targetId, out TargetRiddle riddle))
                {
                    if (gameState.Session.IsTargetSolved(targetId))
                    {
                        result = ScanResult.NoRiddleForTarget;
                        gameState.ShowSolvedTarget(riddle, target.transform); // its celebration + clue reappear on the sign
                        message = "Already solved. Its clue is on the sign; keep it in view.";
                    }
                    else
                    {
                        result = ScanResult.Matched;
                        message = "Target found!";
                        gameState.OpenRiddle(riddle, target.transform);
                    }
                }
                else if (db.TryFindZoneOfTarget(targetId, out Zone other))
                {
                    result = ScanResult.NoRiddleForTarget;
                    message = $"This target belongs to {other.DisplayNameOrId}.";
                }
                else
                {
                    result = ScanResult.NoRiddleForTarget;
                    message = "No riddle here. Try another target.";
                }
            }

            LastResult = result;
            LastMessage = message;
            Scanned?.Invoke(result, targetName, message);
            return result;
        }
    }
}
