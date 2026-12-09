using HeavyHaulers.Vehicle;
using UnityEditor;
using UnityEngine;

namespace HeavyHaulers.Editor
{
    [CustomEditor(typeof(TruckPrefabCatalog))]
    public sealed class TruckPrefabCatalogEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();

            if (!GUILayout.Button("Validate Complete Launch Fleet"))
                return;

            TruckPrefabCatalog catalog = (TruckPrefabCatalog)target;
            if (catalog.Validate(true, out var errors))
            {
                Debug.Log("[Truck Prefabs] All six approved fleet entries have valid root ownership identity components.", catalog);
                return;
            }

            for (int i = 0; i < errors.Count; i++)
                Debug.LogError("[Truck Prefabs] " + errors[i], catalog);
        }
    }
}
