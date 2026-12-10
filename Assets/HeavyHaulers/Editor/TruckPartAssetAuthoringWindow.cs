#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using HeavyHaulers.Vehicle;
using UnityEditor;
using UnityEngine;

namespace HeavyHaulers.Editor
{
    public sealed class TruckPartAssetAuthoringWindow : EditorWindow
    {
        private Vector2 scroll;

        [MenuItem("Heavy Haulers/Workshop/Create Part Asset Definition")]
        private static void CreateDefinition()
        {
            string path = EditorUtility.SaveFilePanelInProject(
                "Create Workshop Part Definition", "PartAsset_New", "asset",
                "Choose where to save the truck-specific part definition.");
            if (string.IsNullOrEmpty(path)) return;

            TruckPartAssetDefinition asset = CreateInstance<TruckPartAssetDefinition>();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }

        [MenuItem("Heavy Haulers/Workshop/Validate Part Asset Definitions")]
        private static void ValidateAll()
        {
            string[] guids = AssetDatabase.FindAssets("t:TruckPartAssetDefinition");
            int passed = 0;
            List<string> failures = new List<string>();
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TruckPartAssetDefinition asset = AssetDatabase.LoadAssetAtPath<TruckPartAssetDefinition>(path);
                if (asset == null) continue;
                if (asset.ValidateForProduction(out string error))
                    passed++;
                else
                    failures.Add(path + ": " + error);
            }

            string summary = "Validated " + guids.Length + " workshop part definitions. Passed: " +
                            passed + ". Blocked: " + failures.Count + ".";
            if (failures.Count > 0) summary += "\n\n" + string.Join("\n", failures);
            Debug.Log("[Heavy Haulers] " + summary);
            EditorUtility.DisplayDialog("Workshop Asset Validation", summary, "OK");
        }

        [MenuItem("Heavy Haulers/Workshop/Open Part Asset Authoring Guide")]
        private static void OpenGuide()
        {
            const string guide = "Assets/HeavyHaulers/Docs/3D_ASSET_PRODUCTION_PIPELINE.md";
            Object asset = AssetDatabase.LoadAssetAtPath<Object>(guide);
            if (asset != null) AssetDatabase.OpenAsset(asset);
            else EditorUtility.DisplayDialog("Guide unavailable", "The production guide is not present at: " + guide, "OK");
        }
    }
}
#endif
