# PHASE 05 - Overlap Detection (Check if the Box Contains an Object)

This phase connects the UI selection box to the V,target tracking system. When the user draws a box, the app checks if any tracked object is inside that box.

## What this phase builds

- A script that loops through all tracked objects.
- A script that converts 3D object positions to 2D screen positions.
- A script that checks if the object is inside the user's box.

---

## Step 5.1 - Create the overlap detection script

1. In the Project window, right-click and create a new C# script. Name it LensObjectSelection.
2. Open it and replace the entire content with this code:

```csharp
using UnityEngine;
using V,target;

public class LensObjectSelection : MonoBehaviour
{
    public LensSelectionDrawer selectionDrawer;
    public ModelTargetBehaviour[] modelTargets;

    void Update()
    {
        // This will be called by the selection drawer when the user releases their finger
    }

    public void CheckSelectionForObjects(Rect userSelectionRect)
    {
        if (modelTargets == null) return;

        foreach (var target in modelTargets)
        {
            if (target == null || !target.IsActive()) continue;

            // Convert the 3D position of the object to 2D screen coordinates
            Vector3 screenPos = Camera.main.WorldToScreenPoint(target.transform.position);

            // Check if the object is in front of the camera and inside the selection box
            if (screenPos.z > 0 && userSelectionRect.Contains((Vector2)screenPos))
            {
                Debug.Log("Selected Object: " + target.name);
                // Call your augmentation script here
                Object_Agumerntation augmentation = target.GetComponent<Object_Agumerntation>();
                if (augmentation != null)
                {
                    augmentation.StartAugmentation();
                }
            }
        }
    }
}
```

3. Save the file.

## Step 5.2 - Modify the selection drawer to call the overlap check

1. Open the LensSelectionDrawer script.
2. Find the Input.GetMouseButtonUp(0) section.
3. Replace the Debug.Log line with this:

```csharp
Rect finalSelectionRect = CalculateScreenRect(startPosition, currentPosition);

if (finalSelectionRect.width > 10 && finalSelectionRect.height > 10)
{
    LensObjectSelection selectionChecker = GetComponent<LensObjectSelection>();
    if (selectionChecker != null)
    {
        selectionChecker.CheckSelectionForObjects(finalSelectionRect);
    }
    else
    {
        Debug.Log("Selection box drawn: " + finalSelectionRect);
    }
}
```

4. Save the file.

## Step 5.3 - Connect the scripts

1. In the Hierarchy, click the SelectionManager GameObject.
2. In the Inspector, add the LensObjectSelection script to it.
3. Click the SelectionManager GameObject.
4. In the Inspector, find the modelTargets field.
5. Drag all the ModelTarget GameObjects from the Hierarchy into that field.

## Step 5.4 - Test the overlap detection

1. Press the Play button.
2. Draw a box around a tracked object.
3. Check the Console. You should see a message like:
   Selected Object: ModelTarget
4. Press Play again to stop.

## Step 5.5 - Connect to the augmentation script

1. Open the Object_Agumerntation script.
2. Add this method:

```csharp
public void StartAugmentation()
{
    Debug.Log("Starting augmentation for " + name);
    // Add your augmentation logic here
    // For example:
    // - Show a 3D model
    // - Play an animation
    // - Display information
}
```

3. Save the file.

---

End of Phase 05. The app now detects when the user selects an object. Move to Phase 06.