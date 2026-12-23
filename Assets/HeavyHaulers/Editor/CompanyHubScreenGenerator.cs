using HeavyHaulers.UI;
using HeavyHaulers.Vehicle;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Generates the NEW hub screen (Style Preview screen 2) and connects it to the
    /// existing dashboard and career router. The scene router is the only router.
    /// </summary>
    public static class CompanyHubScreenGenerator
    {
        public const string ScreenId = "02_hub";
        private const string OutputFolder = "Assets/HeavyHaulers/Generated/UI/Hub";
        private const string PrefabPath = OutputFolder + "/HubScreen.prefab";

        // Palette: HeavyHaulersTheme (owner-specified exact hex values).
        private static readonly Color Bg = HeavyHaulersTheme.Background;
        private static readonly Color Panel = HeavyHaulersTheme.Panel;
        private static readonly Color PanelAlt = HeavyHaulersTheme.PanelAlt;
        private static readonly Color Line = HeavyHaulersTheme.Line;
        private static readonly Color TextPrimary = HeavyHaulersTheme.Text;
        private static readonly Color Muted = HeavyHaulersTheme.Muted;
        private static readonly Color Accent = HeavyHaulersTheme.Accent;
        private static readonly Color Accent2 = HeavyHaulersTheme.Accent2;
        private static readonly Color ButtonBg = HeavyHaulersTheme.PanelAlt;
        private static readonly Color BarBg = HeavyHaulersTheme.Line;
        private static readonly Color OnAccent = HeavyHaulersTheme.OnAccent;
        private static readonly Color TruckDark = HeavyHaulersTheme.PanelAlt;

        private const int HeadingSize = 36;
        private const int BodySize = 30;
        private const int MutedSize = 25;

        [MenuItem("Heavy Haulers/UI/Generate Screen 2 - Hub")]
        public static void Generate()
        {
            EnsureFolder("Assets/HeavyHaulers/Generated");
            EnsureFolder("Assets/HeavyHaulers/Generated/UI");
            EnsureFolder(OutputFolder);

            GameObject root = new GameObject("HubScreen", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            RectTransform canvasRect = (RectTransform)root.transform;
            canvasRect.anchorMin = Vector2.zero;
            canvasRect.anchorMax = Vector2.one;
            canvasRect.offsetMin = Vector2.zero;
            canvasRect.offsetMax = Vector2.zero;

            RectTransform background = Fullscreen(root.transform, "Background", Bg);
            Image bgImage = background.GetComponent<Image>();
            bgImage.sprite = null;
            bgImage.color = Bg;

            RectTransform vignette = RectPx(background, "Vignette", 0f, 0f, 1920f, 1080f);
            Image vignetteImage = vignette.gameObject.AddComponent<Image>();
            vignetteImage.sprite = MakeLeftVignetteSprite();
            vignetteImage.color = Color.white;
            vignetteImage.raycastTarget = false;

            BuildTruckSilhouette(background);

            // --- Company name (preview top-right) ---
            KeyedText(background, "CompanyName", 1373f, 54f, 470f, 44f, "Your company",
                46, FontStyle.Bold, TextPrimary, TextAnchor.MiddleRight);

            // --- Stat panel (top-left): funds, active truck, fuel, wear ---
            RectTransform statPanel = PanelAt(background, "StatPanel", 0, 60f, 36f, 560f, 176f);
            Text companyFundsText = RectPxText(statPanel, "CompanyFundsText", 24f, 14f, 512f, 44f,
                40, FontStyle.Bold, TextPrimary, TextAnchor.MiddleLeft);
            Text activeTruckText = KeyedText(statPanel, "ActiveTruckText", 24f, 66f, 512f, 34f,
                "No active truck", 24, FontStyle.Normal, Muted, TextAnchor.MiddleLeft);
            Text fuelText = KeyedText(statPanel, "FuelText", 24f, 104f, 512f, 30f,
                "Fuel system unavailable", 22, FontStyle.Normal, Muted, TextAnchor.MiddleLeft);
            Text wearText = KeyedText(statPanel, "WearText", 24f, 136f, 512f, 30f,
                "Powertrain condition unavailable", 22, FontStyle.Normal, Muted, TextAnchor.MiddleLeft);

            MakeTabButton(background, "NavBackButton", "Back", 60f, 220f, 170f, 44f, 24);
            MakeTabButton(background, "NavHomeButton", "Your company", 244f, 220f, 190f, 44f, 24);

            // --- Active contract block (preview right, below the company block) ---
            KeyedText(background, "ActiveContractLabel", 1344f, 324f, 499f, 34f, "Active contract",
                24, FontStyle.Normal, Muted, TextAnchor.MiddleRight);
            Text activeContractText = KeyedText(background, "ActiveContractText", 1344f, 362f, 499f, 110f,
                "No active contract", 32, FontStyle.Bold, Accent, TextAnchor.UpperRight);
            KeyedText(background, "ContractRouteText", 1344f, 478f, 499f, 34f,
                "Loading station \u2192 Delivery site", 24, FontStyle.Normal, Muted, TextAnchor.MiddleRight);

            // --- 2x2 tile grid (bottom-right): Workshop / Contracts / Garage / Settings ---
            Button workshopButton = ButtonAt(background, "WorkshopButton", 1, 1120f, 620f, 340f, 130f,
                "workshop.screen.title", 32, FontStyle.Bold, ButtonBg, Line, TextPrimary,
                TextAnchor.MiddleCenter, out _, out _);
            Button contractsButton = ButtonAt(background, "ContractsButton", 2, 1490f, 620f, 340f, 130f,
                "Contracts", 32, FontStyle.Bold, ButtonBg, Line, TextPrimary,
                TextAnchor.MiddleCenter, out _, out _);
            Button garageButton = ButtonAt(background, "GarageButton", 3, 1120f, 780f, 340f, 130f,
                "Garage", 32, FontStyle.Bold, ButtonBg, Line, TextPrimary,
                TextAnchor.MiddleCenter, out _, out _);
            ButtonAt(background, "SettingsButton", 4, 1490f, 780f, 340f, 130f,
                "Settings", 32, FontStyle.Bold, ButtonBg, Line, TextPrimary,
                TextAnchor.MiddleCenter, out _, out _);

            // --- Primary Start Driving button (bottom-left, Accent fill) ---
            RectTransform startRect = RectPx(background, "StartDrivingButton", 60f, 900f, 400f, 120f);
            Image startImage = startRect.gameObject.AddComponent<Image>();
            startImage.sprite = MakeChamferSprite();
            startImage.type = Image.Type.Sliced;
            startImage.color = Accent;
            Button startDrivingButton = startRect.gameObject.AddComponent<Button>();
            startDrivingButton.targetGraphic = startImage;
            KeyedText(startRect, "Label", 8f, 0f, 384f, 120f, "Start driving",
                44, FontStyle.Bold, OnAccent, TextAnchor.MiddleCenter);

            Text feedbackText = RectPxText(background, "FeedbackText", 60f, 856f, 700f, 34f,
                20, FontStyle.Normal, Muted, TextAnchor.MiddleLeft);

            // --- Live bindings: CompanyHubDashboardUI (same fields as the old hub) ---
            CompanyHubDashboardUI dashboard = root.AddComponent<CompanyHubDashboardUI>();
            SerializedObject dashboardData = new SerializedObject(dashboard);
            SetObject(dashboardData, "companySave", Object.FindAnyObjectByType<CompanySaveSystem>());
            SetObject(dashboardData, "garageSpawnService", Object.FindAnyObjectByType<TruckGarageSpawnService>());
            SetObject(dashboardData, "contractBoard", Object.FindAnyObjectByType<CompanyContractBoard>());
            SetObject(dashboardData, "companyFundsText", companyFundsText);
            SetObject(dashboardData, "activeTruckText", activeTruckText);
            SetObject(dashboardData, "fuelText", fuelText);
            SetObject(dashboardData, "wearText", wearText);
            SetObject(dashboardData, "activeContractText", activeContractText);
            SetObject(dashboardData, "feedbackText", feedbackText);
            SetObject(dashboardData, "workshopButton", workshopButton);
            SetObject(dashboardData, "contractsButton", contractsButton);
            SetObject(dashboardData, "garageButton", garageButton);
            SetObject(dashboardData, "startDrivingButton", startDrivingButton);
            dashboardData.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            foreach (Transform existing in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (existing != null && existing.parent == null &&
                    (existing.gameObject.name == "HubScreen" || existing.gameObject.name == "CompanyHubScreen"))
                    Undo.DestroyObjectImmediate(existing.gameObject);
            }
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Generate Heavy Haulers Hub Screen");
            instance.SetActive(false);

            // Rebind the scene router to the new hub; it stays inactive until shown.
            CompanyCareerScreenRouter router = Object.FindAnyObjectByType<CompanyCareerScreenRouter>();
            if (router == null)
            {
                Debug.LogWarning("[Heavy Haulers] Hub screen generated, but no career router exists in this scene.", instance);
            }
            else
            {
                router.enabled = false;
                SerializedObject routerData = new SerializedObject(router);
                SetObject(routerData, "hubPanel", instance);
                SetObject(routerData, "hubDashboard", instance.GetComponent<CompanyHubDashboardUI>());
                SerializedProperty panels = routerData.FindProperty("managedPanels");
                if (panels != null)
                {
                    bool present = false;
                    bool replaced = false;
                    for (int i = 0; i < panels.arraySize; i++)
                    {
                        Object entry = panels.GetArrayElementAtIndex(i).objectReferenceValue;
                        if (entry == instance)
                        {
                            present = true;
                        }
                        else if (!replaced && (entry == null || entry.name == "CompanyHubScreen"))
                        {
                            panels.GetArrayElementAtIndex(i).objectReferenceValue = instance;
                            replaced = true;
                            present = true;
                        }
                    }
                    if (!present)
                    {
                        int index = panels.arraySize;
                        panels.InsertArrayElementAtIndex(index);
                        panels.GetArrayElementAtIndex(index).objectReferenceValue = instance;
                    }
                }
                routerData.ApplyModifiedProperties();
                router.enabled = true;

                Button settingsButton = null;
                foreach (Transform child in instance.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == "SettingsButton")
                    {
                        settingsButton = child.GetComponent<Button>();
                        break;
                    }
                }
                if (settingsButton != null)
                {
                    UnityEditor.Events.UnityEventTools.AddPersistentListener(
                        settingsButton.onClick, new UnityEngine.Events.UnityAction(router.ShowSettings));
                }

                foreach (Transform child in instance.GetComponentsInChildren<Transform>(true))
                {
                    Button navButton = child.GetComponent<Button>();
                    if (navButton == null)
                        continue;
                    if (child.name == "NavBackButton")
                    {
                        UnityEditor.Events.UnityEventTools.AddPersistentListener(
                            navButton.onClick, new UnityEngine.Events.UnityAction(router.ShowMainMenu));
                    }
                    else if (child.name == "NavHomeButton")
                    {
                        UnityEditor.Events.UnityEventTools.AddPersistentListener(
                            navButton.onClick, new UnityEngine.Events.UnityAction(router.ShowHub));
                    }
                }
            }

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("EventSystem",
                    typeof(EventSystem), typeof(StandaloneInputModule));
                Undo.RegisterCreatedObjectUndo(eventSystem, "Create UI Event System");
            }

            Selection.activeGameObject = instance;
            Debug.Log("[Heavy Haulers] Hub screen generated at " + PrefabPath, instance);
        }

        // ---------- NEW design helpers ----------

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

        private static Text KeyedText(Transform parent, string name, float x, float y, float w, float h,
            string key, int fontSize, FontStyle style, Color color, TextAnchor anchor)
        {
            RectTransform rect = RectPx(parent, name, x, y, w, h);
            Text text = AddText(rect, fontSize, style, color, anchor);
            PlayerTextLocalization.Set(text, key);
            return text;
        }

        private static Text RectPxText(Transform parent, string name, float x, float y, float w, float h,
            int fontSize, FontStyle style, Color color, TextAnchor anchor)
        {
            RectTransform rect = RectPx(parent, name, x, y, w, h);
            return AddText(rect, fontSize, style, color, anchor);
        }

        private static Button MakeTabButton(Transform parent, string name, string key,
            float x, float y, float w, float h, int fontSize)
        {
            RectTransform rect = RectPx(parent, name, x, y, w, h);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = UiSpriteFactory.Button;
            image.type = Image.Type.Sliced;
            image.color = ButtonBg;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            KeyedText(rect, "Label", 8f, 0f, w - 16f, h, key, fontSize, FontStyle.Bold,
                TextPrimary, TextAnchor.MiddleCenter);
            return button;
        }

        private static void BuildTruckSilhouette(Transform parent)
        {
            RectTransform truck = RectPx(parent, "TruckSilhouette", 115f, 483f, 1114f, 408f);
            AddSilhouettePart(truck, "Cab", 30f, 74f, 267f, 186f, TruckDark, null);
            AddSilhouettePart(truck, "TipperBody", 319f, 97f, 691f, 141f, TruckDark, null);
            AddSilhouettePart(truck, "Chassis", 30f, 238f, 988f, 30f, TruckDark, null);
            AddSilhouettePart(truck, "FrontWheel", 104f, 245f, 148f, 148f, TruckDark, UiSpriteFactory.Circle);
            AddSilhouettePart(truck, "RearWheelA", 720f, 245f, 148f, 148f, TruckDark, UiSpriteFactory.Circle);
            AddSilhouettePart(truck, "RearWheelB", 817f, 245f, 148f, 148f, TruckDark, UiSpriteFactory.Circle);
        }

        private static void AddSilhouettePart(Transform parent, string name, float x, float y, float w, float h, Color color, Sprite sprite)
        {
            RectTransform rect = RectPx(parent, name, x, y, w, h);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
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

        private static Sprite MakeLeftVignetteSprite()
        {
            string path = "Assets/HeavyHaulers/Generated/UI/Sprites/HubVignetteL.png";
            Sprite loaded = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (loaded != null)
                return loaded;
            Texture2D texture = new Texture2D(256, 2, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[256 * 2];
            for (int x = 0; x < 256; x++)
            {
                float d = x / 255f;
                float alpha;
                if (d < 0.40f)
                    alpha = Mathf.Lerp(0.85f, 0.50f, d / 0.40f);
                else if (d < 0.66f)
                    alpha = Mathf.Lerp(0.50f, 0f, (d - 0.40f) / 0.26f);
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

        private static void SetObject(SerializedObject data, string field, Object value)
        {
            SerializedProperty property = data.FindProperty(field);
            if (property != null)
                property.objectReferenceValue = value;
        }

        // ---------- reference geometry (shared with WorkshopScreenGenerator) ----------

        private static RectTransform Fullscreen(Transform parent, string name, Color color,
            Sprite sprite = null)
        {
            RectTransform rect = RectAt(parent, name, 0f, 0f, 1920f, 1080f);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            AddImage(rect, color, sprite);
            return rect;
        }

        private static RectTransform PanelAt(Transform parent, string name, int index,
            float x, float y, float w, float h)
        {
            RectTransform outer = RectAt(parent, name, x, y, w, h);
            outer.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, index);
            Image border = AddImage(outer, Line, UiSpriteFactory.Panel, Image.Type.Sliced);
            border.raycastTarget = false;

            RectTransform fillRect = RectAt(outer, "Fill", 1f, 1f, w - 2f, h - 2f);
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(1f, 1f);
            fillRect.offsetMin = new Vector2(1f, 1f);
            fillRect.offsetMax = new Vector2(-1f, -1f);
            Image fill = AddImage(fillRect, Panel, UiSpriteFactory.Panel, Image.Type.Sliced);
            fill.raycastTarget = false;
            return outer;
        }

        private static Button ButtonAt(Transform parent, string name, int index,
            float x, float y, float w, float h, string key, int fontSize, FontStyle style,
            Color fillColor, Color borderColor, Color textColor, TextAnchor anchor,
            out Image borderImage, out Image fillImage)
        {
            RectTransform outer = RectAt(parent, name, x, y, w, h);
            outer.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, index);
            borderImage = AddImage(outer, borderColor, UiSpriteFactory.Button, Image.Type.Sliced);
            borderImage.raycastTarget = false;

            RectTransform fillRect = RectAt(outer, "Fill", 1f, 1f, w - 2f, h - 2f);
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(1f, 1f);
            fillRect.offsetMin = new Vector2(1f, 1f);
            fillRect.offsetMax = new Vector2(-1f, -1f);
            fillImage = AddImage(fillRect, fillColor, UiSpriteFactory.Button, Image.Type.Sliced);

            Text label = RectText(outer, "Label", 27f, 0f, w - 54f, h, string.Empty,
                fontSize, style, textColor, anchor);
            label.verticalOverflow = VerticalWrapMode.Truncate;
            PlayerTextLocalization.Set(label, key);

            Button button = outer.gameObject.AddComponent<Button>();
            button.targetGraphic = fillImage;
            return button;
        }

        private static Text TextAt(Transform parent, string name, int index,
            float x, float y, float w, float h, string key, int fontSize, FontStyle style,
            Color color, TextAnchor anchor)
        {
            RectTransform rect = RectAt(parent, name, x, y, w, h);
            rect.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, index);
            Text text = AddText(rect, fontSize, style, color, anchor);
            PlayerTextLocalization.Set(text, key);
            return text;
        }

        private static Text RectText(Transform parent, string name, float x, float y, float w, float h,
            string value, int fontSize, FontStyle style, Color color, TextAnchor anchor)
        {
            RectTransform rect = RectAt(parent, name, x, y, w, h);
            Text text = AddText(rect, fontSize, style, color, anchor);
            text.text = value;
            return text;
        }

        private static RectTransform RectAt(Transform parent, string name,
            float x, float y, float w, float h)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private static Image AddImage(RectTransform rect, Color color, Sprite sprite = null,
            Image.Type type = Image.Type.Simple)
        {
            Image image = rect.gameObject.GetComponent<Image>();
            if (image == null)
                image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite != null ? type : Image.Type.Simple;
            image.color = color;
            return image;
        }

        private static Text AddText(RectTransform rect, int fontSize, FontStyle style,
            Color color, TextAnchor anchor)
        {
            Text text = rect.gameObject.GetComponent<Text>();
            if (text == null)
                text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = anchor;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.lineSpacing = 1f;
            return text;
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            int split = path.LastIndexOf('/');
            string parent = path.Substring(0, split);
            string leaf = path.Substring(split + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
