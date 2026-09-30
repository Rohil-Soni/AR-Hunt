# PHASE 04 - UI Selection Box (Draw a Box on the Screen)

This phase creates the Google Lens selection box. The user drags their finger on the screen, and a box appears. When they release their finger, the box is used to check which object they selected.

## What this phase builds

- A UI Canvas that stays on top of the camera view.
- A semi-transparent box that follows the user's finger.
- A script that calculates the exact box position and size.

---

## Step 4.1 - Create the UI Canvas

1. In the Unity Editor, go to the top menu: GameObject -> UI -> Canvas.
2. A Canvas object will appear in the Hierarchy. Click it.
3. In the Inspector, find the Canvas component.
4. Set Render Mode to Screen Space - Overlay. This makes the UI stay on top of the camera.

## Step 4.2 - Create the selection box image

1. In the Hierarchy, click the Canvas object.
2. Go to the top menu: GameObject -> UI -> Image.
3. A new Image object will appear as a child of the Canvas. Name it SelectionBoxVisual.
4. Click the SelectionBoxVisual object.
5. In the Inspector, find the Image component.
6. Click the color picker and choose a light blue. Set the Alpha to about 100 so it is semi-transparent.
7. Find the Transform component.
8. Set Pivot to (0, 0).
9. Find the Rect Transform component.
10. Set Anchors to Min (0, 0) and Max (0, 0).
11. In the Hierarchy, right-click the SelectionBoxVisual object and select Disable. It should start hidden.

## Step 4.3 - Create the selection drawer script

1. In the Project window, right-click and create a new C# script. Name it LensSelectionDrawer.
2. Open it and replace the entire content with this code:

```csharp
using UnityEngine;
using UnityEngine.UI;

public class LensSelectionDrawer : MonoBehaviour
{
    [Header("UI References")]
    public RectTransform selectionBoxVisual;

    private Vector2 startPosition;
    private Vector2 currentPosition;
    private bool isSelecting = false;

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            isSelecting = true;
            startPosition = Input.mousePosition;
            selectionBoxVisual.SetActive(true);
            selectionBoxVisual.anchoredPosition = startPosition;
            selectionBoxVisual.sizeDelta = Vector2.zero;
        }

        if (Input.GetMouseButton(0) && isSelecting)
        {
            currentPosition = Input.mousePosition;
            UpdateVisualBox(startPosition, currentPosition);
        }

        if (Input.GetMouseButtonUp(0) && isSelecting)
        {
            isSelecting = false;
            currentPosition = Input.mousePosition;
            selectionBoxVisual.SetActive(false);

            Rect finalSelectionRect = CalculateScreenRect(startPosition, currentPosition);

            if (finalSelectionRect.width > 10 && finalSelectionRect.height > 10)
            {
                Debug.Log("Selection box drawn: " + finalSelectionRect);
            }
        }
    }

    private void UpdateVisualBox(Vector2 start, Vector2 end)
    {
        float x = Mathf.Min(start.x, end.x);
        float y = Mathf.Min(start.y, end.y);
        float width = Mathf.Abs(start.x - end.x);
        float height = Mathf.Abs(start.y - end.y);

        selectionBoxVisual.anchoredPosition = new Vector2(x, y);
        selectionBoxVisual.sizeDelta = new Vector2(width, height);
    }

    private Rect CalculateScreenRect(Vector2 start, Vector2 end)
    {
        float x = Mathf.Min(start.x, end.x);
        float y = Mathf.Min(start.y, end.y);
        float width = Mathf.Abs(start.x - end.x);
        float height = Mathf.Abs(start.y - end.y);

        return new Rect(x, y, width, height);
    }
}
```

3. Save the file.

## Step 4.4 - Connect the script to the UI

1. In the Hierarchy, create an empty GameObject. Name it SelectionManager.
2. Drag the LensSelectionDrawer script onto it.
3. Click the SelectionManager GameObject.
4. In the Inspector, find the selectionBoxVisual field.
5. Drag the SelectionBoxVisual object from the Hierarchy into that field.

## Step 4.5 - Test the selection box

1. Press the Play button at the top of the Unity Editor.
2. Click and drag your mouse on the screen. You should see a blue box appear and follow your mouse.
3. Release the mouse. The box should disappear and a message should appear in the Console.
4. Press Play again to stop.

---

End of Phase 04. The selection box works. Move to Phase 05.