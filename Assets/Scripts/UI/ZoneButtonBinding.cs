using System;
using UnityEngine.UI;

namespace ARHunt.UI
{
    /// <summary>A map button and the ZoneDatabase zone id it enters.</summary>
    [Serializable]
    public class ZoneButtonBinding
    {
        public string zoneId;
        public Button button;
        public Text label;
    }
}
