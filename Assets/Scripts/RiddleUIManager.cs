using UnityEngine;
using UnityEngine.UI;

public class RiddleUIManager : MonoBehaviour
{
    public static RiddleUIManager Instance;

    [Header("UI Panel & Texts")]
    public GameObject popupPanel;
    public Text titleText;
    public Text descriptionText;
    public InputField answerInputField;
    public Text feedbackText;

    [Header("Submit Button")]
    public Button submitButton;

    private RiddleData currentActiveRiddle;
    private Transform currentTargetTransform;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (popupPanel != null) popupPanel.SetActive(false);
    }

    void Start()
    {
        if (submitButton != null)
        {
            submitButton.onClick.AddListener(OnSubmitAnswerClicked);
        }
    }

    public void OpenRiddlePopup(RiddleData riddle, Transform targetTransform)
    {
        currentActiveRiddle = riddle;
        currentTargetTransform = targetTransform;

        if (titleText != null) titleText.text = riddle.riddleTitle;
        if (descriptionText != null) descriptionText.text = riddle.riddleText;
        if (answerInputField != null) answerInputField.text = "";
        
        if (feedbackText != null) 
        {
            feedbackText.text = "";
            feedbackText.gameObject.SetActive(true); // Ensure text object is active
        }

        if (popupPanel != null) popupPanel.SetActive(true);
    }

    public void OnSubmitAnswerClicked()
    {
        if (answerInputField == null) return;

        string playerInput = answerInputField.text.Trim().ToLower();
        string correctAns = currentActiveRiddle.correctAnswer.Trim().ToLower();

        if (playerInput == correctAns)
        {
            Debug.Log("Correct Answer!");

            // Give the player 10 points and check for the Master Riddle!
            if (ProgressManager.Instance != null)
            {
                ProgressManager.Instance.AddPointsForRiddle();
            }

            // 1. Update Feedback Text
            if (feedbackText != null)
            {
                feedbackText.gameObject.SetActive(true);
                feedbackText.color = Color.green;
                feedbackText.text = "Correct! Augmentation Unlocked!";
            }

            // 2. Spawn and Force-Enable the Augmentation
            if (currentActiveRiddle.rewardPrefab != null && currentTargetTransform != null)
            {
                GameObject reward = Instantiate(currentActiveRiddle.rewardPrefab, currentTargetTransform);

                // FORCE ACTIVE: Fixes hidden/inactive prefab trap
                reward.SetActive(true);

                // FORCE POSITIONAL OFFSET: Places cube slightly above center so it isn't buried inside the object
                reward.transform.localPosition = new Vector3(0f, 0.25f, 0f); 
                reward.transform.localRotation = Quaternion.identity;
                
                // FORCE SCALE: Ensures uniform scale regardless of Vuforia target scaling
                reward.transform.localScale = Vector3.one * 0.2f; // Adjust 0.2f as needed for real-world size
            }

            Invoke("ClosePopup", 3f);
        }
        else
        {
            Debug.Log("Wrong Answer. Try again.");
            if (feedbackText != null)
            {
                feedbackText.gameObject.SetActive(true);
                feedbackText.color = Color.red;
                feedbackText.text = "Incorrect! Try again.";
            }
        }
    }

    public void ClosePopup()
    {
        if (popupPanel != null) popupPanel.SetActive(false);

        // Reset feedback text so it's fresh for the next scan
        if (feedbackText != null)
        {
            feedbackText.text = "";
        }
    }
}