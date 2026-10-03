using UnityEngine;
using UnityEngine.UI;
using Vuforia;

public class ActiveObjectScanner : MonoBehaviour
{
    // Drag your Txt_Feedback (or any text object) into this slot in the Inspector!
    public Text onScreenDebugText; 

    // Main scan execution method called by the Scan Button
    public void OnScanButtonClicked()
    {
        if (onScreenDebugText != null) 
        {
            onScreenDebugText.gameObject.SetActive(true);
            onScreenDebugText.text = "Searching for targets...";
        }
        
        ObserverBehaviour[] allTargets = FindObjectsOfType<ObserverBehaviour>();
        bool foundTrackedObject = false;

        foreach (ObserverBehaviour target in allTargets)
        {
            // Ignore Vuforia's built-in phone spatial tracker
            if (target is DevicePoseBehaviour) continue;

            if (target.TargetStatus.Status == Status.TRACKED || 
                target.TargetStatus.Status == Status.EXTENDED_TRACKED)
            {
                foundTrackedObject = true;
                string detectedId = target.TargetName;
                
                if (onScreenDebugText != null) onScreenDebugText.text = "Vuforia sees: " + detectedId;

                if (ARGameManager.Instance.TryGetRiddleForTarget(detectedId, out RiddleData riddle))
                {
                    if (onScreenDebugText != null) onScreenDebugText.text = "Match found! Opening riddle...";
                    if (RiddleUIManager.Instance != null)
                    {
                        RiddleUIManager.Instance.OpenRiddlePopup(riddle, target.transform);
                    }
                    break; 
                }
                else
                {
                    if (onScreenDebugText != null) onScreenDebugText.text = "ERROR: '" + detectedId + "' has no riddle in active zone!";
                }
            }
        }

        if (!foundTrackedObject)
        {
            // Leaves the message clean and lets the player tap again immediately
            if (onScreenDebugText != null) onScreenDebugText.text = "No target detected. Reposition and try again!";
        }
    }

    // Optional helper method you can hook up to a "Clear / Reset Scan" button if needed
    public void ResetScannerState()
    {
        if (onScreenDebugText != null)
        {
            onScreenDebugText.text = "";
            onScreenDebugText.gameObject.SetActive(false);
        }
    }
}