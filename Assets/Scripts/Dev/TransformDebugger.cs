using UnityEngine;
using UnityEngine.UI;

public class TransformDebugger : MonoBehaviour
{
    [Header("The Object to Move")]
    public Transform targetObject; // Drag your 3D Cube here

    [Header("UI Sliders")]
    public Slider sliderX;
    public Slider sliderY;
    public Slider sliderZ;

    [Header("UI Text Displays")]
    public Text textX;
    public Text textY;
    public Text textZ;

    // Debug tool: fields stay in every build so scene data still loads; behaviour only runs
    // in the Editor and development builds.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    void Start()
    {
        // Set the sliders to move the object between -0.5 and +0.5 meters
        sliderX.minValue = -0.5f; sliderX.maxValue = 0.5f;
        sliderY.minValue = -0.5f; sliderY.maxValue = 0.5f;
        sliderZ.minValue = -0.5f; sliderZ.maxValue = 0.5f;

        // Reset sliders to 0 at the start
        sliderX.value = 0f;
        sliderY.value = 0f;
        sliderZ.value = 0f;

        // Make the sliders trigger the UpdatePosition function when moved
        sliderX.onValueChanged.AddListener(delegate { UpdatePosition(); });
        sliderY.onValueChanged.AddListener(delegate { UpdatePosition(); });
        sliderZ.onValueChanged.AddListener(delegate { UpdatePosition(); });
    }

    public void UpdatePosition()
    {
        // 1. Move the 3D object to match the slider values
        targetObject.localPosition = new Vector3(sliderX.value, sliderY.value, sliderZ.value);

        // 2. Update the text on screen so you can read the exact coordinates
        textX.text = "X Pos: " + sliderX.value.ToString("F3");
        textY.text = "Y Pos: " + sliderY.value.ToString("F3");
        textZ.text = "Z Pos: " + sliderZ.value.ToString("F3");
    }
#endif
}
