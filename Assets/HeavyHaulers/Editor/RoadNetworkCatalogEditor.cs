using System.Collections.Generic;
using HeavyHaulers.World;
using UnityEditor;
using UnityEngine;

namespace HeavyHaulers.Editor
{
    [CustomEditor(typeof(RoadNetworkCatalog))]
    public sealed class RoadNetworkCatalogEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();

            if (!GUILayout.Button("Validate Road Network"))
                return;

            RoadNetworkCatalog catalog = (RoadNetworkCatalog)target;
            List<string> issues = catalog.Validate();
            if (issues.Count == 0)
            {
                EditorUtility.DisplayDialog("Road Network Validation", "No catalog or section-join issues were found.", "OK");
                return;
            }

            EditorUtility.DisplayDialog("Road Network Validation",
                $"{issues.Count} issue(s) found:\n\n• " + string.Join("\n• ", issues), "OK");
        }
    }
}
