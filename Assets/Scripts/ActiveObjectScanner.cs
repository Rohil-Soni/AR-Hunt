using UnityEngine;
using UnityEngine.UI; // Needed for UI
using Vuforia;

public class ActiveObjectScanner : MonoBehaviour
{
    // Drag your Txt_Feedback (or any text object) into this slot in the Inspector!
    public Text onScreenDebugText; 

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
            if (target.TargetStatus.Status == Status.TRACKED || 
                target.TargetStatus.Status == Status.EXTENDED_TRACKED)
            {
                foundTrackedObject = true;
                string detectedId = target.TargetName;
                
                // IT SEES THE TARGET!
                if (onScreenDebugText != null) onScreenDebugText.text = "Vuforia sees: " + detectedId;

                if (ARGameManager.Instance.TryGetRiddleForTarget(detectedId, out RiddleData riddle))
                {
                    if (onScreenDebugText != null) onScreenDebugText.text = "Match found! Opening riddle...";
                    if (RiddleUIManager.Instance != null)
                    {
                        RiddleUIManager.Instance.OpenRiddlePopup(riddle, target.transform);
                    }
                }
                else
                {
                    // THIS IS LIKELY YOUR ERROR:
                    if (onScreenDebugText != null) onScreenDebugText.text = "ERROR: '" + detectedId + "' has no riddle in the active zone!";
                }
                break; 
            }
        }

        if (!foundTrackedObject)
        {
            if (onScreenDebugText != null) onScreenDebugText.text = "No target detected. Get closer!";
        }
    }
}