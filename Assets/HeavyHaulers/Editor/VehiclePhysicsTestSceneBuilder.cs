using HeavyHaulers.CameraSystem;
using HeavyHaulers.Vehicle;
using HeavyHaulers.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HeavyHaulers.Editor
{
    public static class VehiclePhysicsTestSceneBuilder
    {
        private const string ScenePath = "Assets/HeavyHaulers/Scenes/VehiclePhysicsTest.unity";

        [MenuItem("Heavy Haulers/Create Vehicle Physics Test Scene")]
        public static void CreateScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Rebuild test scene?", "The existing vehicle physics test scene will be replaced. Continue?", "Replace", "Cancel"))
                return;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject sun = new GameObject("Sun");
            Light light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Test Ground";
            ground.AddComponent<SurfaceGripSurface>();
            ground.transform.localScale = new Vector3(12f, 1f, 30f);

            GameObject truck = new GameObject("Prototype Truck");
            truck.transform.position = new Vector3(0f, 1.1f, 0f);
            Rigidbody body = truck.AddComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            GameObject chassis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chassis.name = "Chassis";
            chassis.transform.SetParent(truck.transform, false);
            chassis.transform.localPosition = Vector3.zero;
            chassis.transform.localScale = new Vector3(2.1f, 0.7f, 4.2f);

            WheelCollider[] colliders = new WheelCollider[4];
            Transform[] meshes = new Transform[4];
            Vector3[] positions =
            {
                new Vector3(-0.95f, -0.65f, 1.4f),
                new Vector3(0.95f, -0.65f, 1.4f),
                new Vector3(-0.95f, -0.65f, -1.4f),
                new Vector3(0.95f, -0.65f, -1.4f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                GameObject wheelObject = new GameObject($"WheelCollider_{i}");
                wheelObject.transform.SetParent(truck.transform, false);
                wheelObject.transform.localPosition = positions[i];

                WheelCollider wheel = wheelObject.AddComponent<WheelCollider>();
                wheel.radius = 0.45f;
                wheel.suspensionDistance = 0.30f;
                wheel.mass = 120f;
                wheel.sprungMass = body.mass / 4f;
                JointSpring suspension = wheel.suspensionSpring;
                suspension.spring = (body.mass * Physics.gravity.magnitude / 4f) / 0.12f;
                suspension.damper = 2f * Mathf.Sqrt(suspension.spring * wheel.sprungMass) * 0.7f;
                suspension.targetPosition = 0.5f;
                wheel.suspensionSpring = suspension;
                wheel.forceAppPointDistance = 0.15f;
                colliders[i] = wheel;

                GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                visual.name = $"WheelVisual_{i}";
                Object.DestroyImmediate(visual.GetComponent<Collider>());
                visual.transform.SetParent(truck.transform, false);
                visual.transform.localScale = new Vector3(0.9f, 0.22f, 0.9f);
                meshes[i] = visual.transform;
            }

            TruckVehicleController controller = truck.AddComponent<TruckVehicleController>();
            truck.AddComponent<PrototypeKeyboardInput>();
            WheelVisualSync visualSync = truck.AddComponent<WheelVisualSync>();

            SerializedObject controllerData = new SerializedObject(controller);
            SerializedProperty drivenWheels = controllerData.FindProperty("drivenWheels");
            SerializedProperty allWheels = controllerData.FindProperty("allWheels");
            SerializedProperty steerableWheels = controllerData.FindProperty("steerableWheels");
            drivenWheels.arraySize = 4;
            allWheels.arraySize = 4;
            steerableWheels.arraySize = 2;
            for (int i = 0; i < 4; i++)
            {
                drivenWheels.GetArrayElementAtIndex(i).objectReferenceValue = colliders[i];
                allWheels.GetArrayElementAtIndex(i).objectReferenceValue = colliders[i];
                if (i < 2)
                    steerableWheels.GetArrayElementAtIndex(i).objectReferenceValue = colliders[i];
            }
            controllerData.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject syncData = new SerializedObject(visualSync);
            SerializedProperty wheelRefs = syncData.FindProperty("wheelColliders");
            SerializedProperty meshRefs = syncData.FindProperty("wheelMeshes");
            wheelRefs.arraySize = 4;
            meshRefs.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                wheelRefs.GetArrayElementAtIndex(i).objectReferenceValue = colliders[i];
                meshRefs.GetArrayElementAtIndex(i).objectReferenceValue = meshes[i];
            }
            syncData.ApplyModifiedPropertiesWithoutUndo();

            GameObject cameraObject = new GameObject("Chase Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            PrototypeCameraFollow follow = cameraObject.AddComponent<PrototypeCameraFollow>();
            follow.SetTarget(truck.transform);
            cameraObject.transform.position = new Vector3(0f, 5f, -8f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            var buildScenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool sceneAlreadyListed = false;
            foreach (EditorBuildSettingsScene buildScene in buildScenes)
                if (buildScene.path == ScenePath) sceneAlreadyListed = true;
            if (!sceneAlreadyListed) buildScenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = buildScenes.ToArray();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeGameObject = truck;
            Debug.Log("Heavy Haulers vehicle physics test scene created. Press Play; use W/Up throttle, A/D steering, Space/Down brake, S handbrake, E/Q shift, R reverse, F first gear, N neutral.");
        }
    }
}
