using HeavyHaulers.Vehicle;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Generates the main-menu screen and connects it to the existing career navigation.
    /// </summary>
    public static class CompanyMainMenuScreenGenerator
    {
        private const string Folder = "Assets/HeavyHaulers/Generated/UI/MainMenu";
        private const string PrefabPath = Folder + "/MainMenuScreen.prefab";

        [MenuItem("Heavy Haulers/UI/Generate Screen 1 - Main Menu")]
        public static void Generate()
        {
            EnsureFolder("Assets/HeavyHaulers/Generated");
            EnsureFolder("Assets/HeavyHaulers/Generated/UI");
            EnsureFolder(Folder);

            GameObject root = new GameObject("MainMenuScreen", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 80;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform background = Rect("Background", root.transform, Vector2.zero,
                Vector2.one, Vector2.zero, Vector2.zero);
            Image backgroundImage = background.gameObject.AddComponent<Image>();
            backgroundImage.sprite = MakeGradientSprite();
            backgroundImage.color = Color.white;

            RectTransform vignette = RectPx(background, "Vignette", 0f, 0f, 1920f, 1080f);
            Image vignetteImage = vignette.gameObject.AddComponent<Image>();
            vignetteImage.sprite = MakeVignetteSprite();
            vignetteImage.color = Color.white;
            vignetteImage.raycastTarget = false;

            BuildTruckSilhouette(background);

            Text titleAmber = MakeText(background, "TitleAmber", "HEAVY", 110,
                TextAnchor.MiddleCenter, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(1224f, -194f), new Vector2(1800f, -76f));
            titleAmber.fontStyle = FontStyle.Bold;
            titleAmber.color = new Color(0.94f, 0.66f, 0.18f, 1f);

            Text title = MakeText(background, "Title", "HAULERS", 110,
                TextAnchor.MiddleCenter, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(1224f, -312f), new Vector2(1800f, -194f));
            title.fontStyle = FontStyle.Bold;
            title.color = new Color(0.95f, 0.92f, 0.86f, 1f);

            Text subtitle = MakeText(background, "Subtitle", "MAN TGS 8×4  |  COMPANY CAREER",
                25, TextAnchor.MiddleCenter, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(1224f, -352f), new Vector2(1800f, -312f));
            subtitle.color = new Color(0.76f, 0.72f, 0.65f, 1f);

            Button continueButton = MakeMenuItem(background, "ContinueButton", "Continue career", 432f, true);
            Button newCareerButton = MakeMenuItem(background, "NewCareerButton", "New career", 538f, false);
            Button settingsButton = MakeMenuItem(background, "SettingsButton", "Settings", 644f, false);
            Button quitButton = MakeMenuItem(background, "QuitButton", "Quit", 750f, false);

            Text lastSave = MakeText(background, "LastSaveText", "Last save: —", 17,
                TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(77f, 86f), new Vector2(577f, 122f));
            Text feedback = MakeText(background, "FeedbackText", "", 16,
                TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(77f, 48f), new Vector2(577f, 84f));
            Text assetCredits = MakeText(background, "ThirdPartyAssetCredits",
                "Articulated Dump Truck — tevy.dev/models/dump-truck (CC0 1.0)\n" +
                "Tipper Truck — vinish.dev/free-3d-models/trucks (CC BY 4.0)\n" +
                "Modified for Heavy Haulers: FBX, LODs and rigging. Licence: creativecommons.org/licenses/by/4.0",
                11, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(77f, 2f), new Vector2(877f, 45f));
            assetCredits.color = new Color(0.66f, 0.64f, 0.6f, 1f);

            RectTransform confirmation = Rect("NewCareerConfirmation", background,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-300f, -145f), new Vector2(300f, 145f));
            Image confirmationImage = confirmation.gameObject.AddComponent<Image>();
            confirmationImage.color = new Color(0.09f, 0.085f, 0.08f, 1f);
            Text confirmationText = MakeText(confirmation, "ConfirmationText",
                "Create a new career? The previous save will be archived.", 22,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.55f),
                new Vector2(0.94f, 0.94f), Vector2.zero, Vector2.zero);
            Button confirmButton = MakeButton(confirmation, "ConfirmButton", "Confirm", 20,
                new Vector2(0.08f, 0.12f), new Vector2(0.48f, 0.48f),
                Vector2.zero, Vector2.zero);
            Button cancelButton = MakeButton(confirmation, "CancelButton", "Cancel", 20,
                new Vector2(0.52f, 0.12f), new Vector2(0.92f, 0.48f),
                Vector2.zero, Vector2.zero);
            confirmation.gameObject.SetActive(false);

            CompanyMainMenuController controller = root.AddComponent<CompanyMainMenuController>();
            SerializedObject serialized = new SerializedObject(controller);
            Set(serialized, "continueButton", continueButton);
            Set(serialized, "newCareerButton", newCareerButton);
            Set(serialized, "settingsButton", settingsButton);
            Set(serialized, "quitButton", quitButton);
            Set(serialized, "lastSaveText", lastSave);
            Set(serialized, "feedbackText", feedback);
            Set(serialized, "confirmationPanel", confirmation.gameObject);
            Set(serialized, "confirmationText", confirmationText);
            Set(serialized, "confirmNewCareerButton", confirmButton);
            Set(serialized, "cancelNewCareerButton", cancelButton);
            SerializedProperty startingFunds = serialized.FindProperty("startingFunds");
            if (startingFunds != null) startingFunds.longValue = 250000L;
            SerializedProperty starterTruckId = serialized.FindProperty("starterTruckId");
            if (starterTruckId != null) starterTruckId.stringValue = "man-tgs-8x4-medium-height-tipper";
            SerializedProperty hubSceneName = serialized.FindProperty("hubSceneName");
            if (hubSceneName != null) hubSceneName.stringValue = string.Empty;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            foreach (Transform existing in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (existing != null && existing.parent == null && existing.gameObject.name == "MainMenuScreen")
                    Undo.DestroyObjectImmediate(existing.gameObject);
            }
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Generate Heavy Haulers Main Menu");

            CompanySaveSystem[] saveSystems = Object.FindObjectsByType<CompanySaveSystem>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (saveSystems.Length > 1)
            {
                EditorUtility.DisplayDialog("Heavy Haulers Main Menu",
                    "More than one CompanySaveSystem exists in this scene. Keep one authoritative career save system, then generate the menu again.",
                    "OK");
                Selection.activeGameObject = instance;
                return;
            }

            CompanySaveSystem careerSave;
            if (saveSystems.Length == 0)
            {
                GameObject saveRoot = new GameObject("Company Career Save");
                Undo.RegisterCreatedObjectUndo(saveRoot, "Create Company Career Save");
                careerSave = saveRoot.AddComponent<CompanySaveSystem>();
            }
            else
            {
                careerSave = saveSystems[0];
            }

            CompanyMainMenuController menuController = instance.GetComponent<CompanyMainMenuController>();
            if (menuController != null)
            {
                SerializedObject menuData = new SerializedObject(menuController);
                Set(menuData, "companySave", careerSave);
                Set(menuData, "careerBootstrap", Object.FindAnyObjectByType<CompanyCareerBootstrap>());
                menuData.ApplyModifiedProperties();
            }

            CompanyCareerScreenRouter router = Object.FindAnyObjectByType<CompanyCareerScreenRouter>();
            bool createdRouter = false;
            if (router == null)
            {
                GameObject routerRoot = new GameObject("Company Career Screen Router");
                routerRoot.SetActive(false);
                Undo.RegisterCreatedObjectUndo(routerRoot, "Create Company Career Screen Router");
                router = routerRoot.AddComponent<CompanyCareerScreenRouter>();
                createdRouter = true;
            }

            SerializedObject routerData = new SerializedObject(router);
            Set(routerData, "mainMenu", menuController);
            Set(routerData, "mainMenuPanel", instance);
            SerializedProperty initialPanel = routerData.FindProperty("initialPanel");
            if (initialPanel != null && initialPanel.objectReferenceValue == null)
                initialPanel.objectReferenceValue = instance;
            SerializedProperty managedPanels = routerData.FindProperty("managedPanels");
            if (managedPanels != null)
            {
                bool alreadyManaged = false;
                for (int i = 0; i < managedPanels.arraySize; i++)
                    if (managedPanels.GetArrayElementAtIndex(i).objectReferenceValue == instance)
                        alreadyManaged = true;
                if (!alreadyManaged)
                {
                    int index = managedPanels.arraySize;
                    managedPanels.InsertArrayElementAtIndex(index);
                    managedPanels.GetArrayElementAtIndex(index).objectReferenceValue = instance;
                }
            }
            routerData.ApplyModifiedProperties();
            SerializedObject finalMenuData = new SerializedObject(menuController);
            Set(finalMenuData, "screenRouter", router);
            finalMenuData.ApplyModifiedProperties();
            if (createdRouter)
                router.gameObject.SetActive(true);

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("EventSystem",
                    typeof(EventSystem), typeof(StandaloneInputModule));
                Undo.RegisterCreatedObjectUndo(eventSystem, "Create UI Event System");
            }

            Selection.activeGameObject = instance;
            Debug.Log("[Heavy Haulers] Screen 1 main menu generated at " + PrefabPath, instance);
        }

        private static void Set(SerializedObject target, string propertyName, Object value)
        {
            SerializedProperty property = target.FindProperty(propertyName);
            if (property != null)
                property.objectReferenceValue = value;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject item = new GameObject(name, typeof(RectTransform));
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return rect;
        }

        private static Text MakeText(Transform parent, string name, string value, int size,
            TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rect = Rect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = alignment;
            text.color = new Color(0.94f, 0.92f, 0.87f, 1f);
            text.text = value;
            text.raycastTarget = false;
            return text;
        }

        private static Button MakeButton(Transform parent, string name, string label, int size,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rect = Rect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.31f, 0.25f, 0.17f, 1f);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text text = MakeText(rect, "Label", label, size, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            text.raycastTarget = false;
            return button;
        }

        private static RectTransform RectPx(Transform parent, string name, float x, float y, float w, float h)
        {
            GameObject item = new GameObject(name, typeof(RectTransform));
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private static void BuildTruckSilhouette(Transform parent)
        {
            RectTransform truck = RectPx(parent, "TruckSilhouette", -58f, 539f, 1267f, 465f);
            Color dark = new Color(0.082f, 0.059f, 0.039f, 1f);
            AddSilhouettePart(truck, "Cab", 34f, 85f, 304f, 211f, dark, null);
            AddSilhouettePart(truck, "TipperBody", 363f, 110f, 785f, 160f, dark, null);
            AddSilhouettePart(truck, "Chassis", 34f, 270f, 1123f, 34f, dark, null);
            AddSilhouettePart(truck, "FrontWheel", 119f, 279f, 169f, 169f, dark, UiSpriteFactory.Circle);
            AddSilhouettePart(truck, "RearWheelA", 820f, 279f, 169f, 169f, dark, UiSpriteFactory.Circle);
            AddSilhouettePart(truck, "RearWheelB", 930f, 279f, 169f, 169f, dark, UiSpriteFactory.Circle);
        }

        private static void AddSilhouettePart(Transform parent, string name, float x, float y, float w, float h, Color color, Sprite sprite)
        {
            RectTransform rect = RectPx(parent, name, x, y, w, h);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
        }

        private static Button MakeMenuItem(Transform parent, string name, string label, float y, bool selected)
        {
            RectTransform rect = RectPx(parent, name, 1224f, y, 576f, 106f);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = MakeChamferSprite();
            image.type = Image.Type.Sliced;
            image.color = selected ? new Color(0.941f, 0.659f, 0.180f, 1f) : new Color(0f, 0f, 0f, 0f);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text text = MakeText(rect, "Label", label, 54, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            text.fontStyle = FontStyle.Bold;
            text.color = selected
                ? new Color(0.141f, 0.090f, 0.012f, 1f)
                : new Color(0.949f, 0.922f, 0.863f, 1f);
            if (!selected)
            {
                RectTransform line = RectPx(rect, "Underline", 8f, 103f, 560f, 2f);
                Image lineImage = line.gameObject.AddComponent<Image>();
                lineImage.color = new Color(1f, 1f, 1f, 0.14f);
                lineImage.raycastTarget = false;
            }
            return button;
        }

        private static Sprite SaveSprite(Texture2D texture, string path, Vector4 border)
        {
            EnsureFolder("Assets/HeavyHaulers/Generated/UI/Sprites");
            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite MakeGradientSprite()
        {
            string path = "Assets/HeavyHaulers/Generated/UI/Sprites/MainMenuGradient.png";
            Sprite loaded = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (loaded != null)
                return loaded;
            Color[] stops =
            {
                new Color(0.153f, 0.196f, 0.239f, 1f),
                new Color(0.435f, 0.357f, 0.298f, 1f),
                new Color(0.831f, 0.604f, 0.369f, 1f),
                new Color(0.478f, 0.353f, 0.231f, 1f),
                new Color(0.263f, 0.200f, 0.122f, 1f),
                new Color(0.114f, 0.094f, 0.063f, 1f)
            };
            float[] positions = { 0f, 0.38f, 0.54f, 0.543f, 0.70f, 1f };
            Texture2D texture = new Texture2D(2, 256, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[2 * 256];
            for (int y = 0; y < 256; y++)
            {
                float t = 1f - y / 255f;
                Color color = stops[stops.Length - 1];
                for (int i = 0; i < positions.Length - 1; i++)
                {
                    if (t >= positions[i] && t <= positions[i + 1])
                    {
                        float span = Mathf.Max(0.0001f, positions[i + 1] - positions[i]);
                        color = Color.Lerp(stops[i], stops[i + 1], (t - positions[i]) / span);
                        break;
                    }
                }
                pixels[y * 2] = color;
                pixels[y * 2 + 1] = color;
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return SaveSprite(texture, path, Vector4.zero);
        }

        private static Sprite MakeVignetteSprite()
        {
            string path = "Assets/HeavyHaulers/Generated/UI/Sprites/MainMenuVignette.png";
            Sprite loaded = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (loaded != null)
                return loaded;
            Texture2D texture = new Texture2D(256, 2, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[256 * 2];
            for (int x = 0; x < 256; x++)
            {
                float d = 1f - x / 255f;
                float alpha;
                if (d < 0.38f)
                    alpha = Mathf.Lerp(0.82f, 0.45f, d / 0.38f);
                else if (d < 0.62f)
                    alpha = Mathf.Lerp(0.45f, 0f, (d - 0.38f) / 0.24f);
                else
                    alpha = 0f;
                Color color = new Color(0.031f, 0.024f, 0.016f, alpha);
                pixels[x] = color;
                pixels[256 + x] = color;
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return SaveSprite(texture, path, Vector4.zero);
        }

        private static Sprite MakeChamferSprite()
        {
            string path = "Assets/HeavyHaulers/Generated/UI/Sprites/Chamfer16.png";
            Sprite loaded = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (loaded != null)
                return loaded;
            const int size = 64;
            const int cut = 16;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Min(x + (size - 1 - y), (size - 1 - x) + y) - cut;
                    float alpha = Mathf.Clamp01(d + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return SaveSprite(texture, path, new Vector4(cut, cut, cut, cut));
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            string folder = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}