using UnityEngine;

namespace ARHunt.Core
{
    /// <summary>Saves <see cref="HuntProgress"/> as JSON in PlayerPrefs.</summary>
    public static class ProgressStore
    {
        public const string Key = "arhunt.progress.v1";

        public static void Save(HuntProgress progress)
        {
            if (progress == null) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(progress));
            PlayerPrefs.Save();
        }

        public static bool TryLoad(out HuntProgress progress)
        {
            progress = null;
            if (!PlayerPrefs.HasKey(Key)) return false;
            try
            {
                progress = JsonUtility.FromJson<HuntProgress>(PlayerPrefs.GetString(Key));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[ProgressStore] Save is unreadable, starting fresh: " + e.Message);
                return false;
            }
            if (progress == null || progress.version != HuntProgress.CurrentVersion || !progress.HasTeam) return false;
            return true;
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
