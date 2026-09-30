# PHASE 03 - GPS Zone Manager (Load the Right Objects at the Right Place)

Your objects are scattered across the whole college campus. If the app tries to track all of them at once, the phone will overheat and tracking will fail. This phase builds a script that uses GPS to load only the objects near the user.

## What this script does

- It reads the user's GPS location (latitude and longitude).
- It checks which zone the user is in (e.g., Library Zone, Engineering Block Zone).
- It loads only the objects that belong to that zone.
- When the user walks to a different zone, it automatically swaps the loaded objects.

---

## Step 3.1 - Create the Zone data structure

1. In the Unity Editor, in the Project window, right-click and create a new C# script. Name it CampusARZone.
2. Open it and replace the entire content with this code:

```csharp
using UnityEngine;
using UnityEngine.XR.ARSubsystems;

[System.Serializable]
public class CampusARZone
{
    public string zoneName;
    public double latitude;
    public double longitude;
    public float radiusInMeters = 50f;
    public XRReferenceObjectLibrary zoneLibrary;
}
```

3. Save the file.

## Step 3.2 - Create the Zone Manager script

1. Right-click in the Project window, create a new C# script, and name it ARObjectZoneManager.
2. Open it and replace the entire content with this code:

```csharp
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using System.Collections.Generic;

public class ARObjectZoneManager : MonoBehaviour
{
    public ARTrackedObjectManager objectManager;
    public List<CampusARZone> campusZones;
    private CampusARZone currentActiveZone = null;

    void Start()
    {
        Input.location.Start(10f, 10f);
    }

    void Update()
    {
        if (Input.location.status != LocationServiceStatus.Running) return;

        double userLat = Input.location.lastData.latitude;
        double userLon = Input.location.lastData.longitude;

        CheckZones(userLat, userLon);
    }

    private void CheckZones(double userLat, double userLon)
    {
        foreach (var zone in campusZones)
        {
            float distance = CalculateDistanceMeters(userLat, userLon, zone.latitude, zone.longitude);

            if (distance <= zone.radiusInMeters)
            {
                if (currentActiveZone != zone)
                {
                    Debug.Log("Entered " + zone.zoneName + ". Swapping AR Library!");
                    SwapARLibrary(zone);
                }
                return;
            }
        }
    }

    private void SwapARLibrary(CampusARZone newZone)
    {
        currentActiveZone = newZone;
        objectManager.enabled = false;
        objectManager.referenceLibrary = newZone.zoneLibrary;
        objectManager.enabled = true;
    }

    private float CalculateDistanceMeters(double lat1, double lon1, double lat2, double lon2)
    {
        var R = 6378.137;
        var dLat = lat2 * Mathf.PI / 180 - lat1 * Mathf.PI / 180;
        var dLon = lon2 * Mathf.PI / 180 - lon1 * Mathf.PI / 180;
        var a = Mathf.Sin((float)dLat / 2) * Mathf.Sin((float)dLat / 2) +
                Mathf.Cos((float)(lat1 * Mathf.PI / 180)) * Mathf.Cos((float)(lat2 * Mathf.PI / 180)) *
                Mathf.Sin((float)dLon / 2) * Mathf.Sin((float)dLon / 2);
        var c = 2 * Mathf.Atan2(Mathf.Sqrt(a), Mathf.Sqrt(1 - a));
        var d = R * c;
        return (float)d * 1000f;
    }
}
```

3. Save the file.

## Step 3.3 - Set up the zones in the scene

1. In the Hierarchy, create an empty GameObject. Name it ZoneManager.
2. Drag the ARObjectZoneManager script onto it.
3. Click the ZoneManager GameObject. In the Inspector, you will see the campusZones list.
4. Click the + button to add a zone.
5. Fill in the fields:
   - zoneName: type a name, e.g., Library_Zone
   - latitude: the latitude of the library (get this from Google Maps)
   - longitude: the longitude of the library
   - radiusInMeters: how close the user must be (try 50)
   - zoneLibrary: drag the library asset for this zone from the Project window
6. Repeat for every zone on your campus.

## Step 3.4 - Find the GPS coordinates

1. Open Google Maps on your phone.
2. Find the spot where the object is located.
3. Long-press on that spot.
4. A card will appear showing the latitude and longitude.
5. Copy those numbers and paste them into the zone.

---

End of Phase 03. The app now loads only the objects near the user. Move to Phase 04.