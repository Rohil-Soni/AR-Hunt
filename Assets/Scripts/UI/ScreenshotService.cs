using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace ARHunt.UI
{
    /// <summary>
    /// Takes a photo of the AR view (buttons and debug text hidden for that frame) and saves it to the
    /// phone's Gallery in Pictures/AR-Hunt through Android MediaStore (no storage permission on Android 10+).
    ///
    /// Steps, each with a clear error message (F1):
    ///  1. capture at the end of the frame: ScreenCapture.CaptureScreenshotAsTexture, falling back to
    ///     Texture2D.ReadPixels if that fails;
    ///  2. write the PNG to Application.temporaryCachePath (there is always a copy);
    ///  3. insert a MediaStore row and copy the temp file into it with android.os.FileUtils.copy (Java streams,
    ///     no C# → Java byte-array conversion).
    /// In the Editor it writes to Application.persistentDataPath. <see cref="ShareLast"/> opens the share sheet.
    /// </summary>
    public class ScreenshotService : MonoBehaviour
    {
        public const string GalleryFolder = "Pictures/AR-Hunt";

        [Tooltip("Hidden for the captured frame (buttons, debug text, hints).")]
        [SerializeField] GameObject[] hideWhileCapturing = new GameObject[0];

        /// <summary>success, message for the player.</summary>
        public event Action<bool, string> Finished;

        /// <summary>Raised right after the frame is grabbed (for the white flash).</summary>
        public event Action Captured;

        public bool Busy { get; private set; }
        public bool CanShare => lastUri != null;
        public string LastFilePath { get; private set; }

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
            Texture2D tex = null;
            bool[] wasActive = HideAll(hideWhileCapturing);
            try
            {
                yield return null;                    // one frame without the hidden UI
                yield return new WaitForEndOfFrame(); // grab it after rendering
                tex = Grab(out string grabNote);
                if (grabNote != null) Debug.LogWarning("[ScreenshotService] " + grabNote);
            }
            finally
            {
                RestoreAll(hideWhileCapturing, wasActive); // always bring the UI back
            }

            if (tex == null)
            {
                Finish(false, "Couldn't take the photo (the screen could not be read).");
                yield break;
            }
            Captured?.Invoke();

            byte[] png = tex.EncodeToPNG();
            Destroy(tex);
            string name = $"ARHunt_{DateTime.Now:yyyyMMdd_HHmmss}.png";

            string tempPath = Path.Combine(Application.temporaryCachePath, name);
            try { File.WriteAllBytes(tempPath, png); }
            catch (Exception e)
            {
                Debug.LogError("[ScreenshotService] temp write: " + e);
                Finish(false, "Couldn't save the photo: " + Short(e.Message));
                yield break;
            }
            LastFilePath = tempPath;

            bool ok = SaveToGallery(tempPath, name, out string message);
            Finish(ok, message);
        }

        void Finish(bool ok, string message)
        {
            Busy = false;
            Debug.Log($"[ScreenshotService] {(ok ? "OK" : "FAILED")}: {message}");
            Finished?.Invoke(ok, message);
        }

        // ---------- capture ----------

        static Texture2D Grab(out string note)
        {
            note = null;
            Texture2D tex = null;
            try { tex = ScreenCapture.CaptureScreenshotAsTexture(); }
            catch (Exception e) { note = "CaptureScreenshotAsTexture failed, using ReadPixels: " + e.Message; }

            if (tex == null || tex.width < 8 || tex.height < 8)
            {
                if (tex != null) Destroy(tex);
                try
                {
                    tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                    tex.Apply();
                    note = (note ?? "") + " ReadPixels used.";
                }
                catch (Exception e)
                {
                    note = (note ?? "") + " ReadPixels failed: " + e.Message;
                    return null;
                }
            }
            if (LooksBlack(tex)) note = (note ?? "") + " The captured image looks black (camera image missing?).";
            return tex;
        }

        static bool LooksBlack(Texture2D tex)
        {
            float sum = 0f;
            int n = 0;
            for (int y = 1; y < 8; y++)
                for (int x = 1; x < 8; x++, n++)
                    sum += tex.GetPixelBilinear(x / 8f, y / 8f).grayscale;
            return n > 0 && sum / n < 0.02f;
        }

        // ---------- hide / restore (unit-tested) ----------

        /// <summary>Hides every active object; returns which ones were active.</summary>
        public static bool[] HideAll(GameObject[] objects)
        {
            var was = new bool[objects?.Length ?? 0];
            for (int i = 0; i < was.Length; i++)
            {
                var go = objects[i];
                was[i] = go != null && go.activeSelf;
                if (was[i]) go.SetActive(false);
            }
            return was;
        }

        /// <summary>Re-activates exactly the objects that were active before <see cref="HideAll"/>.</summary>
        public static void RestoreAll(GameObject[] objects, bool[] wasActive)
        {
            if (objects == null || wasActive == null) return;
            for (int i = 0; i < objects.Length && i < wasActive.Length; i++)
                if (objects[i] != null && wasActive[i]) objects[i].SetActive(true);
        }

        // ---------- save ----------

        bool SaveToGallery(string tempPath, string name, out string message)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
                using (var fileUtils = new AndroidJavaClass("android.os.FileUtils"))
                {
                    var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    var resolver = activity.Call<AndroidJavaObject>("getContentResolver");
                    var values = new AndroidJavaObject("android.content.ContentValues");
                    values.Call("put", "_display_name", name);
                    values.Call("put", "mime_type", "image/png");
                    values.Call("put", "relative_path", GalleryFolder);
                    var collection = media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");

                    var uri = resolver.Call<AndroidJavaObject>("insert", collection, values);
                    if (uri == null)
                    {
                        message = "The Gallery refused the new photo. A copy is in the app's cache.";
                        return false;
                    }

                    using (var output = resolver.Call<AndroidJavaObject>("openOutputStream", uri))
                    using (var input = new AndroidJavaObject("java.io.FileInputStream", tempPath))
                    {
                        long copied = fileUtils.CallStatic<long>("copy", input, output);
                        output.Call("flush");
                        output.Call("close");
                        input.Call("close");
                        Debug.Log($"[ScreenshotService] Copied {copied} bytes to {GalleryFolder}/{name}");
                    }
                    lastUri = uri;
                }
                message = "Saved to Gallery > Pictures > AR-Hunt";
                return true;
            }
            catch (AndroidJavaException e)
            {
                Debug.LogError("[ScreenshotService] MediaStore: " + e);
                message = "Couldn't add the photo to the Gallery: " + Short(e.Message);
                return false;
            }
            catch (Exception e)
            {
                Debug.LogError("[ScreenshotService] " + e);
                message = "Couldn't save the photo: " + Short(e.Message);
                return false;
            }
#else
            string path = Path.Combine(Application.persistentDataPath, name);
            File.Copy(tempPath, path, true);
            lastUri = path;
            message = "Photo saved: " + path;
            return true;
#endif
        }

        static string Short(string s)
        {
            if (string.IsNullOrEmpty(s)) return "unknown error";
            s = s.Split('\n')[0].Trim();
            return s.Length > 120 ? s.Substring(0, 120) + "…" : s;
        }

        /// <summary>Android share sheet for the last photo saved to the Gallery.</summary>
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
