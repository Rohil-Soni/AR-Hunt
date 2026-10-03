using UnityEngine;
using UnityEngine.UI;

public class ScoreManager : MonoBehaviour // Renamed from ScoreAndRiddleManager for clarity
{
    [Header("UI Elements")]
    public Text scoreText; 
    public GameObject victoryPanel; // Triggered when they finish all locations

    [Header("Game Settings")]
    public int pointsToWin = 5; // How many locations they need to solve

    private int currentScore = 0;

    void Start()
    {
        currentScore = PlayerPrefs.GetInt("PlayerScore", 0);
        UpdateScoreDisplay();
        
        if (victoryPanel != null) victoryPanel.SetActive(false);
    }

    public void AddPoint()
    {
        currentScore += 1;
        PlayerPrefs.SetInt("PlayerScore", currentScore);
        PlayerPrefs.Save(); 
        
        UpdateScoreDisplay();
        CheckWinCondition();
    }

    private void UpdateScoreDisplay()
    {
        if (scoreText != null) 
        {
            scoreText.text = "Score: " + currentScore.ToString();
        }
    }

    private void CheckWinCondition()
    {
        // If they reach the required score, they win the game directly
        if (currentScore >= pointsToWin && victoryPanel != null)
        {
            victoryPanel.SetActive(true);
            
            // Optional: You could hide the map or other UI elements here
        }
    }
    
    public void ResetScore()
    {
        currentScore = 0;
        PlayerPrefs.SetInt("PlayerScore", 0);
        PlayerPrefs.Save();
        UpdateScoreDisplay();
    }
}