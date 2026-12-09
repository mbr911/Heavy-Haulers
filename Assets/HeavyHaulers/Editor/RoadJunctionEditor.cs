using HeavyHaulers.World;
using UnityEditor;
using UnityEngine;

namespace HeavyHaulers.Editor
{
    [CustomEditor(typeof(RoadJunction))]
    public sealed class RoadJunctionEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();

            if (!GUILayout.Button("Generate / Update Junction Mesh Asset"))
                return;

            RoadJunction junction = (RoadJunction)target;
            Mesh mesh;
            try
            {
                mesh = junction.GenerateMesh();
            }
            catch (System.Exception exception)
            {
                EditorUtility.DisplayDialog("Junction Generation Failed", exception.Message, "OK");
                return;
            }

            const string folder = "Assets/HeavyHaulers/GeneratedRoads";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                if (!AssetDatabase.IsValidFolder("Assets/HeavyHaulers"))
                    AssetDatabase.CreateFolder("Assets", "HeavyHaulers");
                if (!AssetDatabase.IsValidFolder("Assets/HeavyHaulers/GeneratedRoads"))
                    AssetDatabase.CreateFolder("Assets/HeavyHaulers", "GeneratedRoads");
            }

            Mesh currentMesh = junction.GetComponent<MeshFilter>().sharedMesh;
            string currentPath = currentMesh != null ? AssetDatabase.GetAssetPath(currentMesh) : string.Empty;
            if (!string.IsNullOrEmpty(currentPath) && currentPath.StartsWith(folder + "/", System.StringComparison.Ordinal))
            {
                Mesh existingAsset = currentMesh;
                EditorUtility.CopySerialized(mesh, existingAsset);
                Object.DestroyImmediate(mesh);
                mesh = existingAsset;
                EditorUtility.SetDirty(mesh);
            }
            else
            {
                string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{junction.name}_Junction.asset");
                AssetDatabase.CreateAsset(mesh, path);
            }

            junction.AssignGeneratedMesh(mesh);
            EditorUtility.SetDirty(junction);
            AssetDatabase.SaveAssets();
            Selection.activeObject = mesh;
        }
    }
}
