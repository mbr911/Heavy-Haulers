using System;
using System.Linq;
using HeavyHaulers.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Creates a disposable, self-contained garage scene for validating Screen 4 with the existing DAF prefab.
    /// This is a test environment, not a production game-world location.
    /// </summary>
    public static class WorkshopScreen4TestSceneGenerator
    {
        private const string SceneFolder = "Assets/HeavyHaulers/Generated/Scenes";
        private const string ScenePath = SceneFolder + "/WorkshopScreen4_Test.unity";
        private const string WorkshopUiPrefabPath =
            "Assets/HeavyHaulers/Generated/UI/Workshop/WorkshopScreen.prefab";

        [MenuItem("Heavy Haulers/Testing/Generate Screen 4 Workshop Test Scene")]
        public static void Generate()
        {
            GameObject truckPrefab = FindDafPrefab();
            GameObject screenPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WorkshopUiPrefabPath);
            if (screenPrefab == null)
            {
                EditorUtility.DisplayDialog("Workshop test scene",
                    "Screen 4 prefab was not found. Generate Screen 4 - Workshop first.", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolder("Assets/HeavyHaulers/Generated");
            EnsureFolder(SceneFolder);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject truck = (GameObject)PrefabUtility.InstantiatePrefab(truckPrefab, scene);
            truck.name = "DAF 1600 F218 - Workshop Test Truck";
            truck.transform.position = Vector3.zero;
            truck.transform.rotation = Quaternion.identity;

            Bounds truckBounds = CalculateBounds(truck);
            float floorY = truckBounds.min.y - 0.08f;
            float truckHeight = Mathf.Max(2.5f, truckBounds.size.y);
            float width = Mathf.Max(12f, truckBounds.size.x + 8f);
            float depth = Mathf.Max(20f, truckBounds.size.z + 12f);
            Vector3 truckCenter = truckBounds.center;

            CreateBlock("Garage Floor", new Vector3(truckCenter.x, floorY - 0.15f, truckCenter.z),
                new Vector3(width, 0.3f, depth), new Color(0.28f, 0.29f, 0.30f));

            float wallHeight = Mathf.Max(6f, truckHeight + 3f);
            float wallThickness = 0.35f;
            float backZ = truckCenter.z + depth * 0.5f;
            float sideX = width * 0.5f;
            CreateBlock("Rear Wall", new Vector3(truckCenter.x, floorY + wallHeight * 0.5f, backZ),
                new Vector3(width, wallHeight, wallThickness), new Color(0.48f, 0.48f, 0.46f));
            CreateBlock("Left Wall", new Vector3(truckCenter.x - sideX, floorY + wallHeight * 0.5f, truckCenter.z),
                new Vector3(wallThickness, wallHeight, depth), new Color(0.42f, 0.43f, 0.43f));
            CreateBlock("Right Wall", new Vector3(truckCenter.x + sideX, floorY + wallHeight * 0.5f, truckCenter.z),
                new Vector3(wallThickness, wallHeight, depth), new Color(0.42f, 0.43f, 0.43f));
            CreateBlock("Garage Roof", new Vector3(truckCenter.x, floorY + wallHeight, truckCenter.z),
                new Vector3(width, 0.35f, depth), new Color(0.22f, 0.23f, 0.24f));

            // The front remains open so the test truck can be driven into the bay.
            float triggerHeight = Mathf.Max(4f, truckHeight + 1.5f);
            GameObject triggerObject = new GameObject("Workshop Entry - Active Trigger");
            triggerObject.transform.position = new Vector3(truckCenter.x, floorY + triggerHeight * 0.5f, truckCenter.z);
            BoxCollider trigger = triggerObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(Mathf.Max(4f, truckBounds.size.x + 2f),
                triggerHeight, Mathf.Max(7f, truckBounds.size.z + 3f));
            TruckWorkshopZone zone = triggerObject.AddComponent<TruckWorkshopZone>();

            GameObject screen = (GameObject)PrefabUtility.InstantiatePrefab(screenPrefab, scene);
            screen.name = "WorkshopScreen - Screen 4";
            screen.SetActive(false);
            SerializedObject zoneSerialized = new SerializedObject(zone);
            zoneSerialized.FindProperty("workshopScreen").objectReferenceValue = screen;
            zoneSerialized.ApplyModifiedPropertiesWithoutUndo();

            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            CreateLightingAndCamera(truckCenter, truckHeight, depth);
            Selection.activeGameObject = truck;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Heavy Haulers] Screen 4 test scene created at " + ScenePath +
                ". It uses the existing DAF prefab and existing TruckWorkshopZone/TruckWorkshopSystem.");
            EditorUtility.DisplayDialog("Workshop test scene ready",
                "Created a temporary garage test scene with the existing DAF 1600 F218 prefab and Screen 4 UI.\n\n" +
                "Open the saved scene and press Play. The truck starts inside the workshop trigger so the UI can be tested immediately.",
                "OK");
        }

        private static GameObject FindDafPrefab()
        {
            string[] matches = AssetDatabase.FindAssets("t:Prefab")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path =>
                {
                    string name = System.IO.Path.GetFileNameWithoutExtension(path);
                    return name.IndexOf("DAF", StringComparison.OrdinalIgnoreCase) >= 0 &&
                           name.IndexOf("1600", StringComparison.OrdinalIgnoreCase) >= 0 &&
                           name.IndexOf("F218", StringComparison.OrdinalIgnoreCase) >= 0;
                })
                .ToArray();

            if (matches.Length == 1)
                return AssetDatabase.LoadAssetAtPath<GameObject>(matches[0]);

            string detail = matches.Length == 0
                ? "No prefab asset name containing DAF, 1600 and F218 was found."
                : "More than one matching prefab was found:\n" + string.Join("\n", matches);
            throw new InvalidOperationException(detail +
                " Rename or select a single canonical DAF 1600 F218 prefab before generating the test scene.");
        }

        private static Bounds CalculateBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return new Bounds(root.transform.position + Vector3.up, new Vector3(4f, 3f, 9f));

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static void CreateBlock(string objectName, Vector3 position, Vector3 scale, Color color)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = objectName;
            block.transform.position = position;
            block.transform.localScale = scale;
            Renderer renderer = block.GetComponent<Renderer>();
            renderer.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit") ??
                                                   Shader.Find("Standard"));
            renderer.sharedMaterial.color = color;
            StaticEditorFlags flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic;
            GameObjectUtility.SetStaticEditorFlags(block, flags);
        }

        private static void CreateLightingAndCamera(Vector3 target, float truckHeight, float depth)
        {
            GameObject lightObject = new GameObject("Workshop Directional Light", typeof(Light));
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            GameObject cameraObject = new GameObject("Workshop Test Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = 55f;
            cameraObject.transform.position = target + new Vector3(0f, Mathf.Max(5f, truckHeight * 1.2f), -depth * 0.72f);
            cameraObject.transform.LookAt(target + Vector3.up * (truckHeight * 0.35f));
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
            string folder = System.IO.Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
