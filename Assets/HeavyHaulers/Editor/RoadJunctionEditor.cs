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

            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{junction.name}_Junction.asset");
            AssetDatabase.CreateAsset(mesh, path);
            junction.AssignGeneratedMesh(mesh);
            EditorUtility.SetDirty(junction);
            AssetDatabase.SaveAssets();
            Selection.activeObject = mesh;
        }
    }
}
