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
        private const string ManScenePath = "Assets/HeavyHaulers/Scenes/MAN_TGS_8x4_TestDrive.unity";
        private const string ManPrefabPath =
            "Assets/HeavyHaulers/Vehicles/ExternalCandidates/MAN_TGS_8x4/Prefabs/MAN_TGS_8x4.prefab";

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
                // TruckVehicleController configures spring and damper after setting
                // the final Rigidbody mass, using Unity's COM-aware sprungMass.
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

        [MenuItem("Heavy Haulers/Testing/Generate MAN TGS 8x4 Test Drive Scene")]
        public static void CreateManTestScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ManScenePath) != null &&
                !EditorUtility.DisplayDialog("Rebuild MAN test scene?",
                    "The existing MAN TGS 8x4 test drive scene will be replaced. Continue?", "Replace", "Cancel"))
                return;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ManPrefabPath);
            if (prefab == null)
            {
                EditorUtility.DisplayDialog("MAN TGS 8x4 prefab missing",
                    "Install the MAN TGS 8x4 candidate package before generating this scene.", "OK");
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject sun = new GameObject("Sun");
            Light light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Test Ground";
            ground.AddComponent<SurfaceGripSurface>();
            ground.transform.localScale = new Vector3(12f, 1f, 30f);

            GameObject truck = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            truck.name = "MAN TGS 8x4 Test Truck";
            LODGroup lodGroup = truck.GetComponent<LODGroup>();
            if (lodGroup != null)
                lodGroup.ForceLOD(0);

            Renderer[] renderers = truck.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                EditorUtility.DisplayDialog("MAN TGS 8x4 prefab invalid",
                    "The MAN TGS 8x4 prefab has no renderers to place on the test ground.", "OK");
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            truck.transform.position = new Vector3(0f, -bounds.min.y + 0.05f, 0f);

            if (truck.GetComponent<PrototypeKeyboardInput>() == null)
                truck.AddComponent<PrototypeKeyboardInput>();

            GameObject localization = new GameObject("Player Localization");
            localization.AddComponent<PlayerLocalizationBootstrap>();

            GameObject cameraObject = new GameObject("Chase Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            PrototypeCameraFollow follow = cameraObject.AddComponent<PrototypeCameraFollow>();
            follow.SetTarget(truck.transform);
            cameraObject.transform.position = new Vector3(0f, 6f, -12f);

            EditorSceneManager.SaveScene(scene, ManScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeGameObject = truck;
            Debug.Log("Heavy Haulers MAN TGS 8x4 test drive scene created at " + ManScenePath +
                      ". Press Play and use W/Up throttle, A/D steering, Space/Down brake, S handbrake, E/Q shift, R reverse, F first gear, N neutral.");
        }
    }
}
