#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Creates the single-scene Atbara opening release blockout and authors its complete MVP runtime/UI setup.
    /// Generated geometry is a mobile-friendly placeholder until production assets and GIS data are imported.
    /// </summary>
    public static class AtbaraVisualSliceGenerator
    {
        private const string SceneFolder = "Assets/HeavyHaulers/Scenes";
        private const string ScenePath = SceneFolder + "/Atbara_MVP.unity";
        private const string MaterialFolder = "Assets/HeavyHaulers/Generated/VisualMaterials";

        [MenuItem("Heavy Haulers/Release/Generate Atbara MVP Scene")]
        public static void GenerateFromMenu()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid() && activeScene.isDirty &&
                !EditorUtility.DisplayDialog("Unsaved scene changes",
                    "The active scene has unsaved changes. Generating the Atbara MVP scene will replace the active scene. Continue?",
                    "Continue", "Cancel"))
                return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Regenerate Atbara MVP scene?",
                    "The existing Atbara MVP scene will be replaced. Continue?", "Replace", "Cancel"))
                return;

            GenerateScene();
        }

        private static void GenerateScene()
        {
            EnsureFolder("Assets/HeavyHaulers/Generated");
            EnsureFolder(MaterialFolder);
            EnsureFolder(SceneFolder);

            Material sand = MakeMaterial("WarmSand", new Color(0.62f, 0.48f, 0.30f));
            Material dirt = MakeMaterial("CompactedDirt", new Color(0.34f, 0.25f, 0.17f));
            Material asphalt = MakeMaterial("WornAsphalt", new Color(0.19f, 0.20f, 0.19f));
            Material concrete = MakeMaterial("Concrete", new Color(0.58f, 0.56f, 0.51f));
            Material plaster = MakeMaterial("SunFadedPlaster", new Color(0.78f, 0.69f, 0.53f));
            Material pale = MakeMaterial("LightPlaster", new Color(0.85f, 0.79f, 0.66f));
            Material dark = MakeMaterial("WindowGlass", new Color(0.12f, 0.20f, 0.23f));
            Material metal = MakeMaterial("WeatheredMetal", new Color(0.25f, 0.27f, 0.26f));
            Material brick = MakeMaterial("Brick", new Color(0.48f, 0.25f, 0.16f));
            Material gravel = MakeMaterial("Gravel", new Color(0.40f, 0.37f, 0.31f));
            Material yellow = MakeMaterial("ConstructionYellow", new Color(0.92f, 0.57f, 0.10f));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Atbara_MVP";

            CreateGround(sand);
            CreateRoad(asphalt, concrete);
            CreateTownBlock(plaster, pale, dark, concrete, brick);
            CreateConstructionSite(dirt, gravel, sand, metal, yellow, concrete);
            CreateStreetDetails(metal, concrete, yellow);
            CreateLightingAndCamera();

            AddSceneToBuildSettings(ScenePath);
            AtbaraMvpRuntimeAuthoring.BuildCurrentScene(() =>
            {
                GenerateCompleteCareerUiInCurrentScene();

                // Save only after MAN installation, runtime authoring, and all UI screens have completed.
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[Heavy Haulers] Generated the Atbara MVP scene with the MAN TGS 8x4 runtime truck and career UI. World geometry remains a temporary blockout pending GIS integration.");
            });
        }

        private static void CreateGround(Material material)
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Atbara Ground - visual placeholder";
            ground.transform.position = new Vector3(0f, -0.35f, 0f);
            ground.transform.localScale = new Vector3(32f, 1f, 32f);
            ground.GetComponent<Renderer>().sharedMaterial = material;
            GameObjectUtility.SetStaticEditorFlags(ground, StaticEditorFlags.BatchingStatic);
        }

        private static void CreateRoad(Material asphalt, Material concrete)
        {
            GameObject road = Cube("Main Dirt-Asphalt Road", new Vector3(0f, -0.02f, -18f),
                new Vector3(320f, 0.22f, 12f), asphalt);
            road.transform.rotation = Quaternion.Euler(0f, -5f, 0f);

            for (int i = -7; i <= 7; i++)
            {
                float x = i * 19f;
                Cube("Road shoulder / patched edge", new Vector3(x, 0.02f, -18f),
                    new Vector3(7f, 0.24f, 0.8f), concrete);
            }

            for (int i = -8; i <= 8; i++)
            {
                float x = i * 18f;
                Cube("Broken road patch", new Vector3(x, 0.105f, -18f + Mathf.Sin(i * 1.7f) * 2f),
                    new Vector3(2.2f, 0.025f, 1.2f), dirtMaterialFallback(asphalt));
            }
        }

        private static Material dirtMaterialFallback(Material asphalt) { return asphalt; }

        private static void CreateTownBlock(Material plaster, Material pale, Material glass, Material concrete, Material brick)
        {
            CreateBuilding("Corner two-storey plaster house", new Vector3(-46f, 0f, 15f), new Vector3(24f, 10f, 18f), plaster, glass, concrete, 2);
            CreateBuilding("Long single-storey market block", new Vector3(-8f, 0f, 23f), new Vector3(39f, 6f, 15f), pale, glass, concrete, 1);
            CreateBuilding("Unfinished reinforced-concrete building", new Vector3(45f, 0f, 21f), new Vector3(25f, 13f, 20f), concrete, glass, brick, 3);
            CreateBuilding("Low workshop building", new Vector3(82f, 0f, 15f), new Vector3(27f, 7f, 17f), plaster, glass, concrete, 1);
            CreateBuilding("Residential block west", new Vector3(-92f, 0f, 25f), new Vector3(25f, 8f, 17f), pale, glass, concrete, 2);
        }

        private static void CreateBuilding(string name, Vector3 position, Vector3 size, Material wall,
            Material glass, Material trim, int floors)
        {
            GameObject root = new GameObject(name);
            root.transform.position = position;
            float floorHeight = size.y / floors;
            Cube("Building shell", position + Vector3.up * (size.y * 0.5f), size, wall, root.transform);
            Cube("Flat roof parapet", position + Vector3.up * (size.y + 0.35f),
                new Vector3(size.x + 0.5f, 0.7f, size.z + 0.5f), trim, root.transform);

            int windowsAcross = Mathf.Max(2, Mathf.FloorToInt(size.x / 4f));
            for (int floor = 0; floor < floors; floor++)
            for (int window = 0; window < windowsAcross; window++)
            {
                float x = -size.x * 0.5f + (window + 0.5f) * size.x / windowsAcross;
                float y = 1.35f + floor * floorHeight;
                Cube("Front window", position + new Vector3(x, y, -size.z * 0.5f - 0.035f),
                    new Vector3(1.25f, 1.05f, 0.08f), glass, root.transform);
                Cube("Window lintel", position + new Vector3(x, y + 0.58f, -size.z * 0.5f - 0.09f),
                    new Vector3(1.55f, 0.13f, 0.15f), trim, root.transform);
            }

            for (int floor = 0; floor < floors; floor++)
            {
                Cube("Side window", position + new Vector3(size.x * 0.5f + 0.04f,
                    1.4f + floor * floorHeight, 0f), new Vector3(0.08f, 1.0f, 1.35f), glass, root.transform);
            }

            if (name.Contains("Unfinished"))
            {
                for (int x = -1; x <= 1; x++)
                    for (int z = -1; z <= 1; z++)
                        Cube("Exposed roof column", position + new Vector3(x * size.x / 3.2f, size.y + 1.2f, z * size.z / 3.2f),
                            new Vector3(0.35f, 2.4f, 0.35f), trim, root.transform);
            }
        }

        private static void CreateConstructionSite(Material dirt, Material gravel, Material sand,
            Material metal, Material yellow, Material concrete)
        {
            Cube("Active construction yard", new Vector3(18f, -0.12f, 76f),
                new Vector3(105f, 0.18f, 66f), dirt);
            Cube("Site boundary wall", new Vector3(18f, 1.2f, 108f),
                new Vector3(105f, 2.4f, 1.2f), concrete);
            Cube("Site boundary left", new Vector3(-34f, 1.2f, 76f),
                new Vector3(1.2f, 2.4f, 64f), concrete);
            Cube("Site boundary right", new Vector3(70f, 1.2f, 76f),
                new Vector3(1.2f, 2.4f, 64f), concrete);

            CreateMaterialPile("Sand stockpile", new Vector3(-5f, 0f, 75f), new Vector3(17f, 5f, 13f), sand);
            CreateMaterialPile("Gravel stockpile", new Vector3(26f, 0f, 82f), new Vector3(16f, 4f, 12f), gravel);
            CreateMaterialPile("Crushed stone stockpile", new Vector3(53f, 0f, 70f), new Vector3(13f, 3.5f, 10f), concrete);

            Cube("Steel loading bay", new Vector3(12f, 4f, 101f), new Vector3(25f, 0.5f, 9f), metal);
            for (int x = -1; x <= 1; x++)
            {
                if (x == 0) continue;
                Cube("Loading bay support", new Vector3(12f + x * 11f, 2f, 101f),
                    new Vector3(0.65f, 4f, 0.65f), metal);
            }

            Cube("Portable site office", new Vector3(57f, 2f, 96f), new Vector3(12f, 4f, 8f), yellow);
            Cube("Office window", new Vector3(57f, 2.4f, 91.9f), new Vector3(3.2f, 1.3f, 0.12f), metal);
            Cube("Material pallet stack", new Vector3(-23f, 0.8f, 94f), new Vector3(7f, 1.6f, 5f), concrete);
            Cube("Construction barrier", new Vector3(-25f, 0.7f, 60f), new Vector3(8f, 1.4f, 0.45f), yellow);
        }

        private static void CreateMaterialPile(string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject pile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pile.name = name;
            pile.transform.position = position + Vector3.up * scale.y * 0.42f;
            pile.transform.localScale = scale;
            pile.GetComponent<Renderer>().sharedMaterial = material;
            GameObjectUtility.SetStaticEditorFlags(pile, StaticEditorFlags.BatchingStatic);
        }

        private static void CreateStreetDetails(Material metal, Material concrete, Material yellow)
        {
            for (int i = -4; i <= 4; i++)
            {
                float x = i * 25f;
                Cube("Utility pole", new Vector3(x, 5f, -7f), new Vector3(0.28f, 10f, 0.28f), metal);
                Cube("Utility crossbar", new Vector3(x, 9.2f, -7f), new Vector3(3.5f, 0.18f, 0.2f), concrete);
                Cube("Streetlight arm", new Vector3(x + 1.2f, 8.5f, -13f), new Vector3(2.8f, 0.16f, 0.16f), metal);
                Cube("Streetlight head", new Vector3(x + 2.5f, 8.35f, -13f), new Vector3(0.9f, 0.22f, 0.4f), yellow);
            }
        }

        private static void CreateLightingAndCamera()
        {
            GameObject lightObject = new GameObject("Atbara late afternoon sun");
            Light sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.25f;
            lightObject.transform.rotation = Quaternion.Euler(42f, -32f, 0f);
            RenderSettings.ambientLight = new Color(0.58f, 0.54f, 0.47f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;

            GameObject cameraObject = new GameObject("Atbara Preview Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
            camera.fieldOfView = 54f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 700f;
            cameraObject.transform.position = new Vector3(-5f, 72f, -112f);
            cameraObject.transform.rotation = Quaternion.Euler(27f, 4f, 0f);
            camera.clearFlags = CameraClearFlags.Skybox;
        }

        private static GameObject Cube(string name, Vector3 position, Vector3 scale, Material material,
            Transform parent = null)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.position = position;
            cube.transform.localScale = scale;
            if (parent != null) cube.transform.SetParent(parent, true);
            cube.GetComponent<Renderer>().sharedMaterial = material;
            GameObjectUtility.SetStaticEditorFlags(cube, StaticEditorFlags.BatchingStatic);
            return cube;
        }

        private static Material MakeMaterial(string name, Color color)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader == null)
                    throw new System.InvalidOperationException("No supported shader was found for Atbara visual materials.");
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }


        private static void GenerateCompleteCareerUiInCurrentScene()
        {
            // Keep all career panels together so the existing screen router can manage navigation.
            CompanyMainMenuScreenGenerator.Generate();
            CompanyHubScreenGenerator.Generate();
            CompanyGarageScreenGenerator.Generate();
            WorkshopScreenGenerator.Generate();
            CompanyContractScreenGenerator.Generate();
            CompanyLoadingScreenGenerator.Generate();
            CompanyDrivingHudScreenGenerator.Generate();
            SettingsScreenGenerator.Generate();

            // All generated canvases start enabled; normalize the scene to the main menu before saving.
            var router = Object.FindAnyObjectByType<HeavyHaulers.Vehicle.CompanyCareerScreenRouter>();
            if (router != null)
            {
                router.RefreshBindings();
                router.ShowMainMenu();
            }
        }

        private static void AddSceneToBuildSettings(string path)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(scene => scene.path == "Assets/HeavyHaulers/Scenes/Atbara_VisualPreview.unity" ||
                scene.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int split = path.LastIndexOf('/');
            string parent = path.Substring(0, split);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(split + 1));
        }
    }
}
#endif
