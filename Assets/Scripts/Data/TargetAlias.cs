using System;
using UnityEngine;

namespace ARHunt.Data
{
    /// <summary>
    /// Maps a name as it is in the Vuforia database to the riddle's targetId, for a database
    /// that still has a typo. Remove the alias once the database is fixed.
    /// </summary>
    [Serializable]
    public class TargetAlias
    {
        [Tooltip("Name in the Vuforia database, e.g. \"Chota_madir_3\".")]
        public string databaseName;
        [Tooltip("Riddle targetId it stands for, e.g. \"Chota_mandir_3\".")]
        public string targetId;
    }
}
