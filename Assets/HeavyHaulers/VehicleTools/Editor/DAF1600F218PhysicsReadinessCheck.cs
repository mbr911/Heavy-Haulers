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

                if (allWheels != null && allWheels.arraySize == 4)
                {
                    WheelCollider frontLeft =
                        allWheels.GetArrayElementAtIndex(0).objectReferenceValue as WheelCollider;
                    WheelCollider frontRight =
                        allWheels.GetArrayElementAtIndex(1).objectReferenceValue as WheelCollider;
                    WheelCollider rearLeft =
                        allWheels.GetArrayElementAtIndex(2).objectReferenceValue as WheelCollider;
                    WheelCollider rearRight =
                        allWheels.GetArrayElementAtIndex(3).objectReferenceValue as WheelCollider;
                    Transform modelVisuals = contents.transform.Find("ModelVisuals");

                    if (frontLeft != null && frontRight != null && rearLeft != null && rearRight != null)
                    {
                        Vector3 frontAxle = (frontLeft.transform.position + frontRight.transform.position) * 0.5f;
                        Vector3 rearAxle = (rearLeft.transform.position + rearRight.transform.position) * 0.5f;
                        Vector3 expectedForward =
                            Vector3.ProjectOnPlane(frontAxle - rearAxle, Vector3.up).normalized;

                        if (modelVisuals == null)
                        {
                            issues.Add("ModelVisuals is missing; the DAF body orientation cannot be validated.");
                        }
                        else if (Vector3.Dot(modelVisuals.forward, expectedForward) < 0.999f)
                        {
                            issues.Add(
                                "ModelVisuals forward does not match the front-to-rear axle direction. " +
                                "Rebuild the DAF truck prefab to apply the current orientation conversion.");
                        }

                        Transform cab = modelVisuals == null ? null : modelVisuals.Find("model_part19");
                        if (cab == null)
                        {
                            issues.Add("The DAF cab mesh (model_part19) is missing from ModelVisuals.");
                        }
                        else
                        {
                            Renderer[] cabRenderers = cab.GetComponentsInChildren<Renderer>(true);
                            bool hasCabBounds = false;
                            Bounds cabBounds = new Bounds();
                            foreach (Renderer renderer in cabRenderers)
                            {
                                if (!hasCabBounds)
                                {
                                    cabBounds = renderer.bounds;
                                    hasCabBounds = true;
                                }
                                else
                                {
                                    cabBounds.Encapsulate(renderer.bounds);
                                }
                            }

                            if (!hasCabBounds)
                            {
                                issues.Add("The DAF cab mesh has no Renderer bounds for orientation validation.");
                            }
                            else
                            {
                                Vector3 cabDirection =
                                    Vector3.ProjectOnPlane(cabBounds.center - frontAxle, Vector3.up);
                                if (cabDirection.sqrMagnitude < 0.0001f ||
                                    Vector3.Dot(cabDirection.normalized, expectedForward) < 0.5f)
                                    issues.Add(
                                        "The DAF cab geometry is not ahead of the configured front axle. " +
                                        "Check the model part assignments and rebuild the prefab.");
                            }
                        }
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
