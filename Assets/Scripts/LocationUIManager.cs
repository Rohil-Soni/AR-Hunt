using UnityEngine;
using UnityEngine.UI; // Required for UI elements

public class LocationUIManager : MonoBehaviour
{
    [Header("UI References")]
    public Image backgroundImage; // Drag your Background Image here
    
    [Header("Location Backgrounds")]
    public Sprite defaultBackground;
    public Sprite fountainLocationBackground;
    public Sprite libraryLocationBackground;
    // Add as many as you need, or use an Array: public Sprite[] locationBackgrounds;

    // Call this function when the user selects a location
    public void ChangeBackgroundToLocation(string locationName)
    {
        switch (locationName.ToLower())
        {
            case "fountain":
                backgroundImage.sprite = fountainLocationBackground;
                break;
            case "library":
                backgroundImage.sprite = libraryLocationBackground;
                break;
            default:
                backgroundImage.sprite = defaultBackground;
                break;
        }
    }
}