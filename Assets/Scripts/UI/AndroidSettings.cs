using UnityEngine;

namespace ARHunt.UI
{
    /// <summary>Camera permission helpers (Android; always "granted" in the Editor).</summary>
    public static class AndroidSettings
    {
        public static bool HasCamera()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera);
#else
            return true;
#endif
        }

        public static void RequestCamera()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Camera);
#endif
        }

        /// <summary>Opens this app's page in Android Settings (to turn the camera permission on).</summary>
        public static void OpenAppSettings()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var uriClass = new AndroidJavaClass("android.net.Uri"))
                {
                    var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    var intent = new AndroidJavaObject("android.content.Intent", "android.settings.APPLICATION_DETAILS_SETTINGS");
                    var uri = uriClass.CallStatic<AndroidJavaObject>("parse", "package:" + Application.identifier);
                    intent.Call<AndroidJavaObject>("setData", uri);
                    activity.Call("startActivity", intent);
                }
            }
            catch (System.Exception e) { Debug.LogError("[AndroidSettings] " + e); }
#endif
        }
    }
}
