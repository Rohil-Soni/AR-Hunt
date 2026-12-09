using UnityEngine;
using Vuforia;

namespace ARHunt.Core
{
    /// <summary>
    /// Applies the Vuforia license key from a git-ignored file, then starts Vuforia.
    /// Requires "Delayed Initialization" ticked in Assets/Resources/VuforiaConfiguration.asset.
    /// Key file: Assets/Resources/VuforiaLicense.local.txt (see docs/SECRETS.md),
    /// first non-empty line = App License Key.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class VuforiaLicenseLoader : MonoBehaviour
    {
        // Resources.Load path: file name without the final ".txt".
        public const string KeyResourceName = "VuforiaLicense.local";

#if UNITY_EDITOR
        // In the Editor, VuforiaConfiguration.Instance is the real asset. Restore the blank
        // values after init so the key is never written into the committed .asset file.
        string originalLicenseKey;
        bool keyApplied;
#endif

        void Awake()
        {
            var app = VuforiaApplication.Instance;
            if (app.IsInitialized)
            {
                Debug.LogWarning("[VuforiaLicenseLoader] Vuforia is already initialised; key not applied.");
                return;
            }

            var config = VuforiaConfiguration.Instance;
            if (!config.Vuforia.DelayedInitialization)
            {
                Debug.LogError("[VuforiaLicenseLoader] 'Delayed Initialization' is off in VuforiaConfiguration.asset. " +
                               "Tick it, otherwise Vuforia starts before the key is applied.");
                return;
            }

            var keyFile = Resources.Load<TextAsset>(KeyResourceName);
            if (keyFile == null)
            {
                Debug.LogError($"[VuforiaLicenseLoader] Missing Assets/Resources/{KeyResourceName}.txt. " +
                               "Create it and paste the Vuforia license key (see docs/SECRETS.md).");
                return;
            }

            string licenseKey = null;
            foreach (var raw in keyFile.text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0) continue;
                licenseKey = line;
                break;
            }
            Resources.UnloadAsset(keyFile);

            if (string.IsNullOrEmpty(licenseKey))
            {
                Debug.LogError($"[VuforiaLicenseLoader] {KeyResourceName}.txt has no license key line.");
                return;
            }

#if UNITY_EDITOR
            originalLicenseKey = config.Vuforia.LicenseKey;
            keyApplied = true;
#endif
            config.Vuforia.LicenseKey = licenseKey;

            app.OnVuforiaInitialized += OnVuforiaInitialized;
            app.Initialize();
        }

        void OnDestroy()
        {
            VuforiaApplication.Instance.OnVuforiaInitialized -= OnVuforiaInitialized;
            RestoreEditorConfig();
        }

        void OnVuforiaInitialized(VuforiaInitError error)
        {
            VuforiaApplication.Instance.OnVuforiaInitialized -= OnVuforiaInitialized;
            RestoreEditorConfig();
            if (error == VuforiaInitError.NONE)
                Debug.Log("[VuforiaLicenseLoader] Vuforia initialised.");
            else
                Debug.LogError($"[VuforiaLicenseLoader] Vuforia failed to initialise: {error}. " +
                               "Check the key in VuforiaLicense.local.txt.");
        }

        void RestoreEditorConfig()
        {
#if UNITY_EDITOR
            if (!keyApplied) return;
            var config = VuforiaConfiguration.Instance;
            config.Vuforia.LicenseKey = originalLicenseKey;
            keyApplied = false;
#endif
        }
    }
}
