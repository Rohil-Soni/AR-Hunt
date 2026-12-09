using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace ARHunt.Core
{
    /// <summary>
    /// Allowed team names from StreamingAssets/teams.txt (one per line, case-insensitive, '#' = comment).
    /// The file is git-ignored; teams.example.txt shows the format. If it is missing, any non-empty
    /// name is accepted and a warning is logged.
    /// </summary>
    public class TeamList
    {
        public const string FileName = "teams.txt";

        readonly HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public bool Loaded { get; private set; }
        public bool AcceptAnyName { get; private set; }

        public IEnumerator Load()
        {
            string path = Path.Combine(Application.streamingAssetsPath, FileName);
            string text = null;

            // On Android StreamingAssets live inside the APK: read through UnityWebRequest.
            if (path.Contains("://"))
            {
                using (var req = UnityWebRequest.Get(path))
                {
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success) text = req.downloadHandler.text;
                }
            }
            else if (File.Exists(path))
            {
                text = File.ReadAllText(path);
            }

            SetFromText(text);
            Loaded = true;
        }

        public void SetFromText(string text)
        {
            names.Clear();
            if (text != null)
                foreach (var raw in text.Split('\n'))
                {
                    var line = raw.Trim();
                    if (line.Length > 0 && !line.StartsWith("#")) names.Add(line);
                }

            AcceptAnyName = names.Count == 0;
            if (AcceptAnyName)
                Debug.LogWarning($"[TeamList] No team names in StreamingAssets/{FileName}; any non-empty team name is accepted.");
        }

        public bool IsAllowed(string teamName)
        {
            if (string.IsNullOrWhiteSpace(teamName)) return false;
            return AcceptAnyName || names.Contains(teamName.Trim());
        }
    }
}
