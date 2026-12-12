#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Creates a visible, self-contained Atbara environment preview using generated geometry.
    /// Generated geometry is a placeholder until licensed production assets and GIS data are imported.
    /// </summary>
    [InitializeOnLoad]
    public static class AtbaraVisualSliceGenerator
    {
        private const string SceneFolder = "Assets/HeavyHaulers/Scenes";
        private const string ScenePath = SceneFolder + "/Atbara_VisualPreview.unity";
        private const string MainMenuScenePath = SceneFolder + "/MainMenu_Preview.unity";
        private const string DrivingHudScenePath = SceneFolder + "/DrivingHUD_Preview.unity";
        private const string MaterialFolder = "Assets/HeavyHaulers/Generated/VisualMaterials";

        static AtbaraVisualSliceGenerator()
        {
            EditorApplication.delayCall += CreatePreviewIfMissing;
        }

        [MenuItem("Heavy Haulers/World/Generate Atbara Visual Preview")]
        public static void GenerateFromMenu()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Regenerate Atbara preview?",
                    "The existing preview scene will be replaced. Continue?", "Replace", "Cancel"))
                return;

            GenerateScene();
        }

        private static void CreatePreviewIfMissing()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += CreatePreviewIfMissing;
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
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
            scene.name = "Atbara_VisualPreview";

            CreateGround(sand);
            CreateRoad(asphalt, concrete);
            CreateTownBlock(plaster, pale, dark, concrete, brick);
            CreateConstructionSite(dirt, gravel, sand, metal, yellow, concrete);
            CreateStreetDetails(metal, concrete, yellow);
            CreateLightingAndCamera();
            CreatePreviewHud(yellow, dark, pale);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(MainMenuScenePath);
            AddSceneToBuildSettings(ScenePath);
            AddSceneToBuildSettings(DrivingHudScenePath);
            GenerateUiPreviewScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Heavy Haulers] Generated the Atbara visual preview scene. Geometry is procedural placeholder content, not production GIS or licensed vehicle/building models.");
        }

        private static void CreateGround(Material material)
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Atbara Ground - visual placeholder";
            ground.transform.position = new Vector3(0f, -0.35f, 0f);
            ground.transform.localScale = new Vector3(32f, 1f, 32f);
            ground.GetComponent<Renderer>().sharedMaterial = material;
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
                Cube("Loading bay support", new Vector3(12f + x * 11f, 2f, 101f),
                    new Vector3(0.65f, 4f, 0.65f), metal);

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

        private static void CreatePreviewHud(Material accent, Material panel, Material textMaterial)
        {
            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            GameObject canvasObject = new GameObject("Atbara Preview HUD", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Image topBar = UiPanel("TopBar", canvasObject.transform, new Vector2(0f, 0.88f),
                new Vector2(1f, 1f), new Color(0.07f, 0.075f, 0.07f, 0.88f));
            UiText("GameTitle", "HEAVY HAULERS  /  ATBARA", topBar.transform,
                new Vector2(0.04f, 0.1f), new Vector2(0.55f, 0.9f), 28, TextAnchor.MiddleLeft,
                new Color(0.96f, 0.68f, 0.2f));

            Image info = UiPanel("SiteInfo", canvasObject.transform, new Vector2(0.72f, 0.67f),
                new Vector2(0.97f, 0.85f), new Color(0.06f, 0.07f, 0.07f, 0.82f));
            UiText("SiteInfoText", "ACTIVE WORK SITE\nSAND  /  GRAVEL\nLOADING AREA", info.transform,
                new Vector2(0.08f, 0.08f), new Vector2(0.94f, 0.92f), 21, TextAnchor.MiddleLeft,
                Color.white);

            Image bottom = UiPanel("BottomStatus", canvasObject.transform, new Vector2(0.02f, 0.035f),
                new Vector2(0.43f, 0.12f), new Color(0.06f, 0.07f, 0.07f, 0.82f));
            UiText("StatusText", "VISUAL WORLD PREVIEW   |   PROCEDURAL BLOCKOUT", bottom.transform,
                new Vector2(0.04f, 0.1f), new Vector2(0.96f, 0.9f), 18, TextAnchor.MiddleLeft,
                Color.white);
        }

        private static Image UiPanel(string name, Transform parent, Vector2 min, Vector2 max, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static void UiText(string name, string value, Transform parent, Vector2 min, Vector2 max,
            int size, TextAnchor alignment, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Text text = go.GetComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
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
            return cube;
        }

        private static Material MakeMaterial(string name, Color color)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Standard");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }


        private static void GenerateUiPreviewScenes()
        {
            Scene menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            menuScene.name = "MainMenu_Preview";
            CompanyMainMenuScreenGenerator.Generate();
            EditorSceneManager.MarkSceneDirty(menuScene);
            EditorSceneManager.SaveScene(menuScene, MainMenuScenePath);

            Scene hudScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            hudScene.name = "DrivingHUD_Preview";
            CompanyDrivingHudScreenGenerator.Generate();
            EditorSceneManager.MarkSceneDirty(hudScene);
            EditorSceneManager.SaveScene(hudScene, DrivingHudScenePath);
        }

        private static void AddSceneToBuildSettings(string path)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
                if (scenes[i].path == path) return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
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
