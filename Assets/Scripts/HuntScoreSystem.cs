using UnityEngine;
using UnityEngine.UI;

public class HuntScoreSystem : MonoBehaviour 
{
    [Header("UI Elements")]
    public Text scoreText; 
    public GameObject victoryPanel; 
    public GameObject mapPanel; 
    public GameObject finalLocationButton; 

    [Header("Game Settings")]
    public int pointsToUnlockFinal = 5; 
    public int pointsToWin = 6;         

    private int currentScore = 0;

    void Start()
    {
        currentScore = PlayerPrefs.GetInt("PlayerScore", 0);
        UpdateScoreDisplay();
        
        if (victoryPanel != null) victoryPanel.SetActive(false);
        
        if (finalLocationButton != null && currentScore < pointsToUnlockFinal) 
        {
            finalLocationButton.SetActive(false);
        }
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
        if (currentScore >= pointsToWin)
        {
            if (victoryPanel != null) victoryPanel.SetActive(true);
            if (mapPanel != null) mapPanel.SetActive(false);
        }
        else if (currentScore >= pointsToUnlockFinal)
        {
            if (finalLocationButton != null) finalLocationButton.SetActive(true);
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