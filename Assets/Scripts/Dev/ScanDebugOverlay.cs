using System.Linq;
using System.Text;
using ARHunt.AR;
using ARHunt.Core;
using UnityEngine;
using TMPro;

namespace ARHunt.Dev
{
    /// <summary>
    /// Development builds only: a small on-screen block that says whether scanning is really
    /// happening. It shows Vuforia start-up and camera state, how many target events arrived, what is
    /// tracked now, the current zone's riddle targets and the last scan result.
    /// A 4-finger tap shows or hides it. In release builds the text is hidden and nothing runs.
    /// </summary>
    public class ScanDebugOverlay : MonoBehaviour
    {
        [SerializeField] TMP_Text output;
        [SerializeField] GameState gameState;
        [SerializeField] ARSessionController session;
        [SerializeField] TargetRegistry registry;
        [SerializeField] ScanController scanner;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        float refresh;
        bool shown = true;
        bool gestureConsumed;
        readonly StringBuilder sb = new StringBuilder(512);

        void Awake()
        {
            if (output == null) { Debug.LogError("[ScanDebugOverlay] 'output' is not set.", this); enabled = false; return; }
            output.gameObject.SetActive(true);
            output.raycastTarget = false;
        }

        void Update()
        {
            // 4-finger tap toggles the block (development builds only).
            var touch = UnityEngine.InputSystem.Touchscreen.current;
            if (touch != null)
            {
                int down = 0;
                foreach (var t in touch.touches) if (t.isInProgress) down++;
                if (down >= 4 && !gestureConsumed) { gestureConsumed = true; shown = !shown; output.enabled = shown; }
                else if (down == 0) gestureConsumed = false;
            }
            if (!shown) return;

            refresh -= Time.unscaledDeltaTime;
            if (refresh > 0f) return;
            refresh = 0.25f;
            output.text = Build();
        }

        string Build()
        {
            sb.Clear();
            var vuforia = Vuforia.VuforiaApplication.Instance;
            bool camOn = session != null && session.CameraComponentEnabled;
            bool scanning = gameState != null && gameState.State == GameStateId.Scanning && camOn && vuforia.IsRunning;

            sb.Append(scanning ? "<color=#5f5>SCANNING: ON</color>" : "<color=#f77>SCANNING: OFF</color>");
            sb.Append($"  state {gameState?.State}  camera {(camOn ? "ON" : "off")}");
            sb.Append($"\nVuforia init {(session != null ? session.InitResult : "?")}, initialised {vuforia.IsInitialized}, running {vuforia.IsRunning}");

            if (registry != null)
            {
                sb.Append($"\ntargets {registry.Targets.Count}, events {registry.StatusEventCount}, last {registry.LastEventSummary}");
                var now = registry.TrackedTargets.Where(t => t.Behaviour != null)
                    .Select(t => $"{t.Behaviour.TargetName}({(t.Status == Vuforia.Status.TRACKED ? "T" : "X")})").ToList();
                sb.Append("\nin view: ").Append(now.Count == 0 ? "<color=#fd5>nothing</color>" : "<color=#5f5>" + string.Join(", ", now) + "</color>");
                if (registry.TryGetBestTarget(out var best)) sb.Append($"  best {best.TargetName}");
            }

            var zone = gameState?.CurrentZone;
            if (zone != null)
            {
                sb.Append($"\nzone {zone.id}: ");
                sb.Append(string.Join(", ", zone.riddles.Select(r => r.targetId + (gameState.Session.IsTargetSolved(r.targetId) ? " (done)" : ""))));
            }
            if (scanner != null) sb.Append($"\nlast scan {scanner.LastResult}: {scanner.LastMessage}");
            return sb.ToString();
        }
#else
        void Awake()
        {
            if (output != null) output.gameObject.SetActive(false);
            enabled = false;
        }
#endif
    }
}
