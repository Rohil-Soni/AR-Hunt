using UnityEngine;
using UnityEngine.UI; 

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
    public GameObject arCamera; // NEW: Reference to the AR Camera
    public Text displayQuestionText;    
    public InputField playerAnswerInput; 

    [Header("Connections")]
    public HuntScoreSystem scoreManager; 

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
                
                if (arCamera != null) arCamera.SetActive(true);
                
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
            if (mapPanel != null) mapPanel.SetActive(true);
            
            // Turn OFF the AR Camera because they are returning to the map
            if (arCamera != null) arCamera.SetActive(false);
        }
        else
        {
            Debug.Log("Wrong answer. Try again.");
        }
    }
}