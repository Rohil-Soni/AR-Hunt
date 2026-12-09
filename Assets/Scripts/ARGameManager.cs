using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public struct RiddleData
{
    public string targetId;           // Matches your Model Target name (e.g., "Nehru")
    public string riddleTitle;        // Title of the riddle
    [TextArea(3, 5)]
    public string riddleText;         // The actual riddle clue
    public string correctAnswer;      // The expected text answer for validation (e.g., "valve" or "water")
    public GameObject rewardPrefab;   // The 3D augmentation or UI to reveal
}

[System.Serializable]
public struct LocationZone
{
    public string zoneName;               // e.g., "Engineering Block"
    public List<RiddleData> zoneRiddles;  // Riddles available only in this zone
}

public class ARGameManager : MonoBehaviour
{
    public static ARGameManager Instance;

    [Header("Scalable Location Database")]
    public List<LocationZone> allLocationZones;
    
    [Header("Current Active State")]
    public string currentActiveZone = "";
    
    private Dictionary<string, RiddleData> activeRiddleLookup = new Dictionary<string, RiddleData>();

    public int ActiveRiddleCount => activeRiddleLookup.Count;

    /// <summary>True once a map button has set a valid zone.</summary>
    public bool HasActiveZone => !string.IsNullOrEmpty(currentActiveZone);

    void Awake()
    {
        if (Instance == null) 
        { 
            Instance = this; 
            DontDestroyOnLoad(gameObject); 
        }
        else 
        { 
            Destroy(gameObject); 
        }
    }

    // Call this when the user enters a new location zone to filter memory/search pools
    public void SwitchLocationZone(string zoneName)
    {
        // The active zone is set only by a map button (no zone is loaded at start).
        LocationZone zone = allLocationZones.Find(z =>
            string.Equals(z.zoneName, zoneName?.Trim(), System.StringComparison.OrdinalIgnoreCase));
        if (zone.zoneName != null)
        {
            currentActiveZone = zone.zoneName;
            activeRiddleLookup.Clear();

            // Populate the fast-lookup dictionary *only* for this active zone
            foreach (var riddle in zone.zoneRiddles)
            {
                if (!activeRiddleLookup.ContainsKey(riddle.targetId))
                {
                    activeRiddleLookup.Add(riddle.targetId, riddle);
                }
            }
            Debug.Log($"Zone switched to: {currentActiveZone}. Loaded {activeRiddleLookup.Count} targets into active search pool.");
        }
        else
        {
            var valid = allLocationZones.ConvertAll(z => z.zoneName);
            Debug.LogWarning($"Zone '{zoneName}' not found. Valid zones: {string.Join(", ", valid)}");
        }
    }

    // Fast O(1) lookup when an object is successfully "circled" and scanned
    public bool TryGetRiddleForTarget(string targetId, out RiddleData riddleData)
    {
        return activeRiddleLookup.TryGetValue(targetId, out riddleData);
    }
}