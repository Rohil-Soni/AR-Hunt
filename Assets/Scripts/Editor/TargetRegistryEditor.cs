using ARHunt.AR;
using UnityEditor;
using UnityEngine;

namespace ARHunt.EditorTools
{
    [CustomEditor(typeof(TargetRegistry))]
    public class TargetRegistryEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            if (GUILayout.Button("Collect targets in scene"))
            {
                foreach (var t in targets) ((TargetRegistry)t).CollectTargetsInScene();
            }
        }
    }
}
