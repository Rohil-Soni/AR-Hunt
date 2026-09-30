# PHASE 06 - Augmentation Logic (What Happens After Selection)

Now the app knows which object the junior selected. This phase implements the actual treasure-hunt behavior - e.g., showing a clue, spawning a 3D reward, playing a sound, or unlocking the next location.

## What you need to decide first

| Augmentation type | What you will need | Example implementation |
|---|---|---|
| 3D model overlay | A prefab with a model | Instantiate(prefab, target.transform.position, target.transform.rotation); |
| UI panel with a clue | A Canvas prefab (disabled by default) | cluePanel.SetActive(true); |
| Audio feedback | An AudioSource component + clip | audioSource.PlayOneShot(clueClip); |
| Unlock next location | Call Next_Loc_Unlocker script (already in the project) | nextLocation.Unlock(); |

---

## Step 6.1 - Create a generic Augmentation component

1. In the Project window, right-click -> Create -> C# Script -> name it ARObjectAugmentation.
2. Open it and paste the following code:

```csharp
using UnityEngine;

public class ARObjectAugmentation : MonoBehaviour
{
    // Assign these in the Inspector for each object
    [Header("Optional 3D reward prefab")] public GameObject rewardPrefab;
    [Header("Optional UI clue panel (Canvas prefab)")] public GameObject cluePanelPrefab;
    [Header("Optional audio clip")] public AudioClip clueAudio;
    [Header("Reference to a Next-Location script")] public Next_Loc_Unlocker nextLocation;

    private AudioSource _audioSource;
    private GameObject _instantiatedCluePanel;

    void Awake()
    {
        // Always have an AudioSource even if you don't use it
        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null)
        {
            _audioSource = GetComponentInParent<AudioSource>();
        }
    }

    // This method will be called by LensObjectSelection when the user selects the object
    public void StartAugmentation()
    {
        Debug.Log("[AR Augmentation] Triggered on " + name);
        ShowRewardModel();
        ShowCluePanel();
        PlayAudio();
        UnlockNextLocation();
    }

    private void ShowRewardModel()
    {
        if (rewardPrefab == null) return;
        // Instantiate the 3D reward as a child of the tracked object so it moves with it.
        Instantiate(rewardPrefab, transform.position, transform.rotation, transform);
    }

    private void ShowCluePanel()
    {
        if (cluePanelPrefab == null) return;
        // Instantiate the UI panel under a Canvas that lives in World Space.
        _instantiatedCluePanel = Instantiate(cluePanelPrefab);
        // Position the panel a little above the object so it is visible.
        _instantiatedCluePanel.transform.position = transform.position + Vector3.up * 0.2f;
        // If the panel uses a Canvas set to World Space, it will render in AR.
        // If you use a Screen-Space canvas, you must instead enable the UI in a separate manager.
    }

    private void PlayAudio()
    {
        if (clueAudio == null) return;
        _audioSource.PlayOneShot(clueAudio);
    }

    private void UnlockNextLocation()
    {
        if (nextLocation != null)
        {
            // The Next_Loc_Unlocker script currently has an empty Update/Start.
            // You can add a public method like Unlock() there and call it here.
            var method = nextLocation.GetType().GetMethod("Unlock");
            method?.Invoke(nextLocation, null);
        }
    }

    // OPTIONAL: clean up when the object is lost (you can add logic on V,target's OnTargetLost)
    private void OnDisable()
    {
        if (_instantiatedCluePanel != null)
        {
            Destroy(_instantiatedCluePanel);
        }
    }
}
```

3. Save the file.

## Step 6.2 - Attach the augmentation component to each ModelTarget

1. In the Hierarchy, click a ModelTarget GameObject.
2. In the Inspector, click Add Component -> type ARObjectAugmentation -> add it.
3. Fill in the fields:
   - Reward Prefab - Drag a prefab that contains the treasure you want to show (e.g., a gold coin).
   - Clue Panel Prefab - Drag a Canvas prefab that contains a Text component with the clue.
   - Clue Audio - Drag an AudioClip (e.g., a chime).
   - Next Location - Drag the GameObject that has the Next_Loc_Unlocker script.
4. Repeat for every ModelTarget you want to have a treasure.

## Step 6.3 - Create a simple reward prefab (example)

1. In the Project window, right-click -> Create -> 3D Object -> Cube.
2. Rename it GoldCoinPrefab (or any name you like).
3. Change its scale to 0.03, 0.03, 0.005 (a thin coin).
4. Add a material with a gold texture (or a plain yellow material).
5. Drag the Cube from the Hierarchy back into the Project window to make it a prefab.
6. Delete the Cube from the scene.

## Step 6.4 - Create a clue UI panel prefab (example)

1. In the Hierarchy, right-click -> UI -> Canvas.
2. In the Canvas Render Mode, select World Space.
3. Set the Canvas size to 400 x 200.
4. Add a child UI -> Text (Text component).
5. Write a placeholder clue, e.g., Find the next valve behind the bookshelf.
6. Adjust the text font size and color.
7. Drag the Canvas from the Hierarchy into the Project folder - it becomes a prefab.
8. Delete the Canvas from the scene.

## Step 6.5 - Add an audio clip (optional)

1. Import any .wav or .mp3 file into Assets/Audio.
2. Drag it onto the Clue Audio field of the ARObjectAugmentation component.

---

End of Phase 06. When a junior draws a box around a tracked object, the treasure, clue, sound and next-location unlock will fire.