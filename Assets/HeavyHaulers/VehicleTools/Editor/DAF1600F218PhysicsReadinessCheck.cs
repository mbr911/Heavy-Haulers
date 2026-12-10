using System.Collections.Generic;
using HeavyHaulers.Vehicle;
using UnityEditor;
using UnityEngine;

public static class DAF1600F218PhysicsReadinessCheck
{
    private const string PrefabPath =
        "Assets/HeavyHaulers/Vehicles/DAF1600F218/Prefabs/DAF_1600_F218.prefab";

    [MenuItem("Heavy Haulers/Vehicle Tools/Validate DAF 1600 F218 Physics Readiness")]
    public static void Validate()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogError(
                "[DAF Physics] Production prefab is missing. Import all 24 DAF OBJ parts, then run Build DAF 1600 F218 Production Truck first.");
            return;
        }

        GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            List<string> issues = new List<string>();
            Rigidbody rootBody = contents.GetComponent<Rigidbody>();
            TruckVehicleController controller = contents.GetComponent<TruckVehicleController>();

            if (rootBody == null)
                issues.Add("Root Rigidbody is missing.");
            if (controller == null)
                issues.Add("TruckVehicleController is missing.");

            if (controller != null)
            {
                SerializedObject serialized = new SerializedObject(controller);
                SerializedProperty profile = serialized.FindProperty("profile");
                SerializedProperty allWheels = serialized.FindProperty("allWheels");
                SerializedProperty drivenWheels = serialized.FindProperty("drivenWheels");
                SerializedProperty steerableWheels = serialized.FindProperty("steerableWheels");
                SerializedProperty axleGroups = serialized.FindProperty("axleGroups");

                if (profile == null ||
                    profile.FindPropertyRelative("truckId").stringValue != "daf-1600-f218")
                    issues.Add("Truck identity is not daf-1600-f218.");

                ValidateArrayCount(allWheels, 4, "all WheelColliders", issues);
                ValidateArrayCount(drivenWheels, 2, "driven rear WheelColliders", issues);
                ValidateArrayCount(steerableWheels, 2, "steerable front WheelColliders", issues);
                ValidateArrayCount(axleGroups, 2, "axle groups", issues);

                if (allWheels != null && rootBody != null)
                {
                    for (int i = 0; i < allWheels.arraySize; i++)
                    {
                        WheelCollider wheel =
                            allWheels.GetArrayElementAtIndex(i).objectReferenceValue as WheelCollider;
                        if (wheel == null)
                        {
                            issues.Add("allWheels contains a missing reference at index " + i + ".");
                            continue;
                        }

                        if (wheel.attachedRigidbody != rootBody)
                            issues.Add(wheel.name + " is not owned by the production root Rigidbody.");
                    }
                }

                if (axleGroups != null)
                {
                    for (int i = 0; i < axleGroups.arraySize; i++)
                    {
                        SerializedProperty axle = axleGroups.GetArrayElementAtIndex(i);
                        SerializedProperty axleWheels = axle.FindPropertyRelative("wheelColliders");
                        if (axleWheels == null || axleWheels.arraySize != 2)
                            issues.Add("Axle group " + i + " must contain exactly two wheel-end colliders.");
                    }
                }
            }

            TruckArticulatedChassisExperiment experiment =
                contents.GetComponent<TruckArticulatedChassisExperiment>();
            if (experiment != null && experiment.ExperimentEnabled)
                issues.Add("The articulation experiment must remain disabled on the production DAF prefab.");

            if (issues.Count == 0)
            {
                Debug.Log(
                    "[DAF Physics] Baseline structure passed: 4 wheel ends, 2 steerable front wheels, " +
                    "2 driven rear wheel ends, and 2 axle groups. This confirms the single-body DAF setup only; " +
                    "it does not certify articulation readiness or runtime handling.",
                    prefab);
            }
            else
            {
                Debug.LogError(
                    "[DAF Physics] Readiness check found " + issues.Count + " issue(s):\n- " +
                    string.Join("\n- ", issues),
                    prefab);
            }

            Debug.Log(
                "[DAF Articulation] NOT READY: the current controller routes drivetrain torque, braking, " +
                "anti-roll forces, payload mass and centre of mass through the root Rigidbody. " +
                "A dedicated multi-body controller integration is required before a split chassis can be enabled.",
                prefab);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static void ValidateArrayCount(
        SerializedProperty property, int expected, string label, List<string> issues)
    {
        if (property == null || property.arraySize != expected)
            issues.Add(label + " must contain exactly " + expected + " entries.");
    }
}
