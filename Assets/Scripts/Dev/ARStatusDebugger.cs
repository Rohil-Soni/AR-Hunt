using UnityEngine;
using UnityEngine.UI;
using Vuforia;

public class ARStatusDebugger : MonoBehaviour
{
    [Header("UI Text to Display Status")]
    public Text statusText;

    [Header("The Augmented Cube / Target")]
    public ModelTargetBehaviour modelTarget;
    public GameObject augmentedCube;

    // Debug tool: fields stay in every build so scene data still loads; behaviour only runs
    // in the Editor and development builds.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private bool isTracking = false;

    void Start()
    {
        if (modelTarget != null)
        {
            // Register to Vuforia's tracking status update event
            modelTarget.OnTargetStatusChanged += OnTargetStatusChanged;
        }
        else
        {
            Debug.LogError("ARStatusDebugger: Model Target reference is missing!");
        }
    }

    void OnDestroy()
    {
        if (modelTarget != null)
        {
            modelTarget.OnTargetStatusChanged -= OnTargetStatusChanged;
        }
    }

    private void OnTargetStatusChanged(ObserverBehaviour behaviour, TargetStatus status)
    {
        // Check if Vuforia has locked onto the target
        if (status.Status == Status.TRACKED || status.Status == Status.EXTENDED_TRACKED)
        {
            isTracking = true;
        }
        else
        {
            isTracking = false;
        }
    }

    void Update()
    {
        if (statusText == null) return;

        string trackingState = isTracking ? "<color=green>TRACKING ACTIVE</color>" : "<color=red>SEARCHING FOR OBJECT...</color>";
        string cubeState = "Hidden";

        if (augmentedCube != null)
        {
            cubeState = augmentedCube.activeInHierarchy ? "<color=green>Active (Augmented)</color>" : "<color=yellow>Inactive (Hidden)</color>";
        }

        string cubePos = augmentedCube != null ? augmentedCube.transform.localPosition.ToString() : "n/a";

        // Print real-time diagnostics to the phone screen
        statusText.text = $"<b>AR STATUS DIAGNOSTICS:</b>\n" +
                          $"Target: {trackingState}\n" +
                          $"Cube Augmentation: {cubeState}\n" +
                          $"Cube Local Pos: {cubePos}";
    }
#endif
}