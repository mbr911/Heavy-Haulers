using HeavyHaulers.World;
using UnityEditor;
using UnityEngine;

namespace HeavyHaulers.Editor
{
    [CustomEditor(typeof(WorldRegionCatalog))]
    public sealed class WorldRegionCatalogEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space();
            if (!GUILayout.Button("Validate Region Catalog"))
                return;

            WorldRegionCatalog catalog = (WorldRegionCatalog)target;
            if (catalog.Validate(out var errors))
            {
                Debug.Log("[World Regions] Catalog validation passed.", catalog);
                return;
            }

            for (int i = 0; i < errors.Count; i++)
                Debug.LogError("[World Regions] " + errors[i], catalog);
        }
    }
}
