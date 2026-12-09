using System.Collections.Generic;
using HeavyHaulers.Vehicle;
using UnityEditor;
using UnityEngine;

namespace HeavyHaulers.Editor
{
    public static class TruckFleetPrefabValidator
    {
        [MenuItem("Heavy Haulers/Validate Production Truck Prefabs")]
        public static void ValidateProductionTruckPrefabs()
        {
            string[] prefabGuids = AssetDatabase.FindAssets(
                "t:Prefab", new[] { "Assets/HeavyHaulers" });

            int checkedControllers = 0;
            int passedControllers = 0;
            List<string> reports = new List<string>();

            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefabRoot = null;

                try
                {
                    prefabRoot = PrefabUtility.LoadPrefabContents(path);
                    TruckVehicleController[] controllers =
                        prefabRoot.GetComponentsInChildren<TruckVehicleController>(true);

                    foreach (TruckVehicleController controller in controllers)
                    {
                        checkedControllers++;
                        bool passed = controller.ValidateProductionSetup(out string report);
                        if (passed)
                            passedControllers++;
                        reports.Add($"{path}\n{report}");
                    }
                }
                catch (System.Exception exception)
                {
                    reports.Add($"{path}\nPrefab validation failed to load: {exception.Message}");
                }
                finally
                {
                    if (prefabRoot != null)
                        PrefabUtility.UnloadPrefabContents(prefabRoot);
                }
            }

            string summary = $"Checked {checkedControllers} truck controller(s); {passedControllers} passed.";
            if (checkedControllers == 0)
                summary += "\nNo truck prefabs with TruckVehicleController were found under Assets/HeavyHaulers.";

            Debug.Log(summary + (reports.Count > 0 ? "\n\n" + string.Join("\n\n", reports) : string.Empty));
            EditorUtility.DisplayDialog("Heavy Haulers Prefab Validation", summary, "OK");
        }
    }
}