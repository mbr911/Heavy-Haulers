using System.IO;
using HeavyHaulers.World;
using UnityEditor;
using UnityEngine;

namespace HeavyHaulers.Editor
{
    [CustomEditor(typeof(RoadSurfaceSection))]
    public sealed class RoadSurfaceSectionEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            if (GUILayout.Button("Generate / Update Road Mesh Asset"))
                GenerateRoadMesh((RoadSurfaceSection)target);
        }

        private static void GenerateRoadMesh(RoadSurfaceSection section)
        {
            const string folder = "Assets/HeavyHaulers/GeneratedRoads";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/HeavyHaulers", "GeneratedRoads");

            Mesh mesh = section.GenerateMesh();
            string path = AssetDatabase.GenerateUniqueAssetPath(
                folder + "/" + section.gameObject.name.Replace("/", "_") + "_RoadMesh.asset");
            AssetDatabase.CreateAsset(mesh, path);
            section.AssignGeneratedMesh(mesh);
            EditorUtility.SetDirty(section);
            EditorUtility.SetDirty(section.gameObject);
            AssetDatabase.SaveAssets();
            Selection.activeObject = mesh;
            Debug.Log("Generated road mesh: " + path, section);
        }
    }
}
