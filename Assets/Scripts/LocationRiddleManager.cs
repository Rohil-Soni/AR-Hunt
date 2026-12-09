using UnityEngine;
using UnityEngine.UI; 
using ARHunt.AR;

[System.Serializable]
public class LocationRiddle
{
    public string locationID; 
    [TextArea(3, 5)] 
    public string riddleText; 
    public string correctAnswer;
}

public class LocationRiddleManager : MonoBehaviour
{
    [Header("Riddle Database")]
    public LocationRiddle[] allRiddles; 

    [Header("UI References")]
    public GameObject riddlePopupPanel; 
    public GameObject mapPanel; 
    public Text displayQuestionText;    
    public InputField playerAnswerInput; 

    [Header("Connections")]
    public HuntScoreSystem scoreManager; 
    [Tooltip("Camera owner. Master riddle success returns to the map through it.")]
    public ARSessionController arSession;

    private LocationRiddle currentRiddle; 

    public void LoadRiddleForLocation(string assignedLocation)
    {
        Debug.Log("🎯 Map Button Clicked! Trying to load location: [" + assignedLocation + "]");

        foreach (LocationRiddle riddle in allRiddles)
        {
            if (riddle.locationID.ToLower() == assignedLocation.ToLower())
            {
                Debug.Log("✅ MATCH FOUND! Loading riddle: " + riddle.riddleText);
                currentRiddle = riddle;
                displayQuestionText.text = currentRiddle.riddleText;
                playerAnswerInput.text = ""; 
                return;
            }
        }
        Debug.LogWarning("❌ FAILED: No match found in the list for: [" + assignedLocation + "]");
    }

    public void CheckPlayerAnswer()
    {
        if (currentRiddle == null) return;

        if (playerAnswerInput.text.Trim().ToLower() == currentRiddle.correctAnswer.ToLower())
        {
            Debug.Log("Riddle Solved!");
            
            if (scoreManager != null) scoreManager.AddPoint();
            if (riddlePopupPanel != null) riddlePopupPanel.SetActive(false);

            // Back to the map; ARSessionController pauses the camera.
            if (arSession != null) arSession.ExitToMap();
            else Debug.LogError("[LocationRiddleManager] 'arSession' is not set.", this);
        }
        else
        {
            Debug.Log("Wrong answer. Try again.");
        }
    }
}