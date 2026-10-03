using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic; // Required for lists

public class ProgressManager : MonoBehaviour
{
    public static ProgressManager Instance;

    [Header("UI Panels")]
    public GameObject loginPanel;
    public GameObject mapPanel;
    public GameObject masterRiddlePanel;
    public GameObject victoryPanel;

    [Header("Valid Teams")]
    public string[] allowedTeams = { "Team1", "TeamAlpha", "TechSquad", "CyberGroup" }; // Add your allowed team names here!
    public Text loginErrorText; // Optional: Drag a text field here to show "Invalid Team Name"

    [Header("Login UI")]
    public InputField teamIdInput;
    public Text leaderboardText;
    
    [Header("Timer & Scoring")]
    public Text timerText;
    public Text victoryDetailsText;

    [Header("Map Buttons")]
    public Button[] locationButtons; // Make sure all 7 buttons are in this array in the Inspector!

    private int teamScore = 0;
    private int riddlesSolvedInCurrentZone = 0;
    private int currentZoneIndex = 0; 
    
    private float elapsedTime = 0f;
    private bool isTimerRunning = false;
    private string teamName = "";
    
    private List<int> availableZones = new List<int>(); // Tracks remaining random locations

    void Awake()
    {
        if (Instance == null) Instance = this;
        
        loginPanel.SetActive(true);
        mapPanel.SetActive(false);
        if(masterRiddlePanel != null) masterRiddlePanel.SetActive(false);
        if(victoryPanel != null) victoryPanel.SetActive(false);
    }

    void Update()
    {
        if (isTimerRunning)
        {
            elapsedTime += Time.deltaTime;
            UpdateTimerDisplay();
        }
    }

    public void OnLoginClicked()
    {
        string enteredName = teamIdInput.text.Trim();
        bool isTeamValid = false;

        // Check if the entered name matches any allowed team
        foreach (string team in allowedTeams)
        {
            if (team.Equals(enteredName, System.StringComparison.OrdinalIgnoreCase))
            {
                isTeamValid = true;
                break;
            }
        }

        if (isTeamValid)
        {
            teamName = enteredName;
            PlayerPrefs.SetString("TeamID", teamName);
            loginPanel.SetActive(false);
            mapPanel.SetActive(true);
            
            isTimerRunning = true; 
            
            availableZones.Clear();
            for(int i = 0; i < locationButtons.Length; i++)
            {
                availableZones.Add(i);
            }
            
            PickNextRandomZone();
            UpdateMapLocks();
            UpdateFakeLeaderboard();
        }
        else
        {
            Debug.Log("Invalid Team Name!");
            if (loginErrorText != null)
            {
                loginErrorText.text = "<color=red>Invalid Team ID! Try again.</color>";
            }
        }
    }

    private void PickNextRandomZone()
    {
        if (availableZones.Count == 0) return;
        
        // Pick a random number from the remaining zones
        int randomListPos = Random.Range(0, availableZones.Count);
        
        // Assign that zone, then remove it from the list so it doesn't repeat
        currentZoneIndex = availableZones[randomListPos];
        availableZones.RemoveAt(randomListPos);
    }

    private void UpdateTimerDisplay()
    {
        if (timerText != null)
        {
            int minutes = Mathf.FloorToInt(elapsedTime / 60F);
            int seconds = Mathf.FloorToInt(elapsedTime - minutes * 60);
            timerText.text = string.Format("Time: {0:00}:{1:00}", minutes, seconds);
        }
    }

    public void UpdateMapLocks()
    {
        // Lock all buttons
        for (int i = 0; i < locationButtons.Length; i++)
        {
            locationButtons[i].interactable = false;
        }

        // Unlock ONLY the currently active random zone
        if (currentZoneIndex < locationButtons.Length)
        {
            locationButtons[currentZoneIndex].interactable = true;
        }
    }

    public void AddPointsForRiddle()
    {
        teamScore += 10;
        riddlesSolvedInCurrentZone += 1;
        UpdateFakeLeaderboard();

        // 1. Get exact number of targets for this location from ARGameManager
        int totalObjectsInZone = ARGameManager.Instance.ActiveRiddleCount;
        
        // Failsafe in case ARGameManager hasn't loaded targets yet
        if (totalObjectsInZone == 0) totalObjectsInZone = 5; 

        // 2. Check if all normal targets are scanned
        if (riddlesSolvedInCurrentZone >= totalObjectsInZone)
        {
            TriggerMasterRiddle();
        }
    }

    private void TriggerMasterRiddle()
    {
        // 1. Show the Master Riddle Panel
        if (masterRiddlePanel != null) masterRiddlePanel.SetActive(true);

        // 2. Tell the LocationRiddleManager to load the text for the current zone!
        string currentZone = ARGameManager.Instance.currentActiveZone;
        LocationRiddleManager riddleManager = FindObjectOfType<LocationRiddleManager>();

        if (riddleManager != null)
        {
            riddleManager.LoadRiddleForLocation(currentZone);
            Debug.Log("🎯 Master Riddle triggered for zone: " + currentZone);
        }
        else
        {
            Debug.LogError("❌ LocationRiddleManager is missing from the scene!");
        }
    }

    public void OnMasterRiddleSolved()
    {
        if (masterRiddlePanel != null) masterRiddlePanel.SetActive(false);
        riddlesSolvedInCurrentZone = 0; 
        
        // If there are no zones left, they win!
        if (availableZones.Count == 0)
        {
            TriggerVictory();
        }
        else
        {
            PickNextRandomZone(); // Grab the next random location
            UpdateMapLocks(); // Unlock it on the UI
        }
    }

    private void TriggerVictory()
    {
        isTimerRunning = false; 
        mapPanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(true);

        int minutes = Mathf.FloorToInt(elapsedTime / 60F);
        int seconds = Mathf.FloorToInt(elapsedTime - minutes * 60);
        string finalTime = string.Format("{0:00}:{1:00}", minutes, seconds);

        if (victoryDetailsText != null)
        {
            victoryDetailsText.text = $"TEAM: {teamName}\n" +
                                      $"FINAL SCORE: {teamScore} pts\n" +
                                      $"TOTAL TIME: {finalTime}\n\n" +
                                      "Show this screen to the Event Admin!";
        }
    }

    private void UpdateFakeLeaderboard()
    {
        if (leaderboardText != null)
        {
            string myTeam = PlayerPrefs.GetString("TeamID", "My Team");
            leaderboardText.text = "--- LIVE LEADERBOARD ---\n" +
                                   "1. Team Alpha - " + (teamScore + 20) + " pts\n" +
                                   "2. " + myTeam + " - " + teamScore + " pts\n" +
                                   "3. TechSquad - " + (teamScore > 10 ? teamScore - 10 : 0) + " pts";
        }
    }
}