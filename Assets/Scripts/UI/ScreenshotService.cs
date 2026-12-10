using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace ARHunt.UI
{
    /// <summary>
    /// Takes a screenshot of the AR view (buttons and debug text hidden for that frame) and saves it to the
    /// phone's Gallery in Pictures/AR-Hunt through Android MediaStore (no storage permission on Android 10+).
    /// In the Editor it writes to Application.persistentDataPath. <see cref="ShareLast"/> opens the share sheet.
    /// </summary>
    public class ScreenshotService : MonoBehaviour
    {
        [Tooltip("Hidden for the captured frame (buttons, debug text, hints).")]
        [SerializeField] GameObject[] hideWhileCapturing = new GameObject[0];

        /// <summary>success, message for the player.</summary>
        public event Action<bool, string> Finished;

        public bool Busy { get; private set; }
        public bool CanShare => lastUri != null;

#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidJavaObject lastUri;
#else
        object lastUri;
#endif

        public void Capture()
        {
            if (!Busy) StartCoroutine(CaptureRoutine());
        }

        IEnumerator CaptureRoutine()
        {
            Busy = true;
            var wasActive = new bool[hideWhileCapturing.Length];
            for (int i = 0; i < hideWhileCapturing.Length; i++)
            {
                var go = hideWhileCapturing[i];
                wasActive[i] = go != null && go.activeSelf;
                if (go != null) go.SetActive(false);
            }

            yield return null;                    // one frame without the hidden UI
            yield return new WaitForEndOfFrame(); // capture after it is rendered
            var tex = ScreenCapture.CaptureScreenshotAsTexture();

            for (int i = 0; i < hideWhileCapturing.Length; i++)
                if (hideWhileCapturing[i] != null && wasActive[i]) hideWhileCapturing[i].SetActive(true);

            byte[] png = tex.EncodeToPNG();
            Destroy(tex);
            string name = $"ARHunt_{DateTime.Now:yyyyMMdd_HHmmss}.png";
            bool ok = Save(png, name, out string message);
            Busy = false;
            Finished?.Invoke(ok, message);
        }

        bool Save(byte[] png, string name, out string message)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                {
                    var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    var resolver = activity.Call<AndroidJavaObject>("getContentResolver");
                    var values = new AndroidJavaObject("android.content.ContentValues");
                    values.Call("put", "_display_name", name);
                    values.Call("put", "mime_type", "image/png");
                    values.Call("put", "relative_path", "Pictures/AR-Hunt");
                    var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media");
                    var collection = media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");
                    var uri = resolver.Call<AndroidJavaObject>("insert", collection, values);
                    if (uri == null) { message = "Couldn't save the photo."; return false; }
                    var stream = resolver.Call<AndroidJavaObject>("openOutputStream", uri);
                    stream.Call("write", (sbyte[])(Array)png);
                    stream.Call("flush");
                    stream.Call("close");
                    lastUri = uri;
                }
                message = "Photo saved to Gallery (Pictures/AR-Hunt).";
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[ScreenshotService] " + e);
                message = "Couldn't save the photo.";
                return false;
            }
#else
            string path = Path.Combine(Application.persistentDataPath, name);
            File.WriteAllBytes(path, png);
            lastUri = path;
            message = "Photo saved: " + path;
            return true;
#endif
        }

        /// <summary>Android share sheet for the last saved screenshot.</summary>
        public void ShareLast()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (lastUri == null) return;
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var intentClass = new AndroidJavaClass("android.content.Intent"))
                {
                    var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND");
                    intent.Call<AndroidJavaObject>("setType", "image/png");
                    intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", lastUri);
                    intent.Call<AndroidJavaObject>("addFlags", 1); // FLAG_GRANT_READ_URI_PERMISSION
                    var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, "Share your AR Hunt photo");
                    activity.Call("startActivity", chooser);
                }
            }
            catch (Exception e) { Debug.LogError("[ScreenshotService] share: " + e); }
#else
            Debug.Log("[ScreenshotService] Share is only available on Android. Last photo: " + lastUri);
#endif
        }
    }
}
