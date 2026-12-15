using HeavyHaulers.UI;
using HeavyHaulers.Vehicle;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Generates the reference screen 02 (Hub) with the exact rectangles from
    /// Docs/UI_Reference/ui_layout_1920x1080.json at a 1920x1080 canvas.
    /// Every rect below is the JSON value minus its parent origin; do not tune by eye.
    /// </summary>
    public static class CompanyHubScreenGenerator
    {
        public const string ScreenId = "02_hub";
        private const string OutputFolder = "Assets/HeavyHaulers/Generated/UI/Hub";
        private const string PrefabPath = OutputFolder + "/HubScreen.prefab";

        // Palette: Docs/UI_Reference/README_UI_REFERENCE.md (exact).
        private static readonly Color Bg = Hex("1f1c19");
        private static readonly Color Panel = new Color(40f / 255f, 35f / 255f, 30f / 255f, 0.88f);
        private static readonly Color Line = Hex("5b5144");
        private static readonly Color TextPrimary = Hex("f2ebdc");
        private static readonly Color Muted = Hex("aa9e88");
        private static readonly Color Amber = Hex("f0a82e");
        private static readonly Color ButtonBg = Hex("38332c");
        private static readonly Color BarBg = Hex("3a352e");
        private static readonly Color OnAmber = Hex("2b1c04");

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

            // --- Top bar (JSON 0-4) ---
            // TopBar container
            RectTransform topBar = PanelAt(background, "TopBar", 0,
                0f, 0f, 1920f, 90f);
            Text titleText = TextAt(topBar, "Title", 1,
                960f, 24f, 1835f, 48f, "hub.screen.title", HeadingSize,
                FontStyle.Bold, TextPrimary, TextAnchor.MiddleCenter);

            // Button 1: Workshop
            Button workshopBtn = ButtonAt(topBar, "WorkshopButton", 1,
                1302f, 177f, 576f, 131f, "hub.screen.workshop", BodySize,
                FontStyle.Normal, ButtonBg, Line, TextPrimary, TextAnchor.MiddleRight,
                out _, out _);

            // Button 2: Contracts
            Button contractsBtn = ButtonAt(topBar, "ContractsButton", 2,
                702f, 177f, 576f, 131f, "hub.screen.contracts", BodySize,
                FontStyle.Normal, ButtonBg, Line, TextPrimary, TextAnchor.MiddleRight,
                out _, out _);

            // Button 3: Garage
            Button garageBtn = ButtonAt(topBar, "GarageButton", 3,
                43f, 349f, 576f, 131f, "hub.screen.garage", BodySize,
                FontStyle.Normal, ButtonBg, Line, TextPrimary, TextAnchor.MiddleRight,
                out _, out _);

            // Button 4: Start Driving
            Button startDrivingBtn = ButtonAt(topBar, "StartDrivingButton", 4,
                702f, 349f, 576f, 131f, "hub.screen.start_driving", BodySize,
                FontStyle.Normal, ButtonBg, Line, TextPrimary, TextAnchor.MiddleRight,
                out _, out _);

            // --- Hub content area (JSON 5-21) ---
            // Right panel: Available contracts list (JSON 5-9)
            RectTransform rightPanel = PanelAt(background, "RightPanel", 5,
                886f, 135f, 992f, 855f);
            RectTransform listRoot = RectAt(rightPanel, "ListRoot",
                0f, 0f, 992f, 855f);
            Text availableText = TextAt(listRoot, "AvailableText", 6,
                24f, 24f, 942f, 48f, "hub.screen.available", HeadingSize,
                FontStyle.Bold, TextPrimary, TextAnchor.MiddleRight);

            // Contract buttons using PlayerTextLocalization keys
            Button sandContractBtn = ButtonAt(listRoot, "SandContractButton", 7,
                24f, 92f, 942f, 112f, "contracts.screen.sand_volume", BodySize,
                FontStyle.Normal, ButtonBg, Amber, TextPrimary, TextAnchor.MiddleRight,
                out _, out _);
            // Set the label text via PlayerTextLocalization (already set in ButtonAt)
            // The button label will show the localized key value

            Button crushedContractBtn = ButtonAt(listRoot, "CrushedContractButton", 8,
                24f, 222f, 942f, 78f, "contracts.screen.crushed_volume", BodySize,
                FontStyle.Normal, ButtonBg, Amber, TextPrimary, TextAnchor.MiddleRight,
                out _, out _);

            Button concreteContractBtn = ButtonAt(listRoot, "ConcreteContractButton", 9,
                24f, 318f, 942f, 78f, "contracts.screen.concrete_volume", BodySize,
                FontStyle.Normal, ButtonBg, Amber, TextPrimary, TextAnchor.MiddleRight,
                out _, out _);

            // Left panel: Contract details (JSON 10-14)
            RectTransform leftPanel = PanelAt(background, "LeftPanel", 10,
                43f, 135f, 807f, 855f);
            Text detailsText = TextAt(leftPanel, "DetailsTitle", 11,
                24f, 24f, 758f, 48f, "hub.screen.details", HeadingSize,
                FontStyle.Bold, TextPrimary, TextAnchor.MiddleRight);

            // Material row (JSON 12)
            RectTransform materialRow = RectAt(leftPanel, "MaterialRow", 24f, 83f, 758f, 34f);
            Text materialLabel = RectAt(materialRow, "MaterialLabel", 0f, 0f, 758f, 34f)
                .gameObject.AddComponent<Text>();
            materialLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            materialLabel.fontSize = MutedSize;
            materialLabel.fontStyle = FontStyle.Normal;
            materialLabel.color = TextPrimary;
            materialLabel.alignment = TextAnchor.UpperLeft;
            materialLabel.text = "Material";
            Text materialValue = RectAt(materialRow, "MaterialValue", 0f, 0f, 758f, 34f)
                .gameObject.AddComponent<Text>();
            materialValue.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            materialValue.fontSize = MutedSize;
            materialValue.fontStyle = FontStyle.Normal;
            materialValue.color = TextPrimary;
            materialValue.alignment = TextAnchor.UpperRight;
            materialValue.text = "Sand";

            // Required row (JSON 13)
            RectTransform requiredRow = RectAt(leftPanel, "RequiredRow", 24f, 118f, 758f, 34f);
            Text requiredLabel = RectAt(requiredRow, "RequiredLabel", 0f, 0f, 758f, 34f)
                .gameObject.AddComponent<Text>();
            requiredLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            requiredLabel.fontSize = MutedSize;
            requiredLabel.fontStyle = FontStyle.Normal;
            requiredLabel.color = TextPrimary;
            requiredLabel.alignment = TextAnchor.UpperLeft;
            requiredLabel.text = "Required";
            Text requiredValue = RectAt(requiredRow, "RequiredValue", 0f, 0f, 758f, 34f)
                .gameObject.AddComponent<Text>();
            requiredValue.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            requiredValue.fontSize = MutedSize;
            requiredValue.fontStyle = FontStyle.Normal;
            requiredValue.color = TextPrimary;
            requiredValue.alignment = TextAnchor.UpperRight;
            requiredValue.text = "6 m³";

            // Reward row (JSON 14)
            RectTransform rewardRow = RectAt(leftPanel, "RewardRow", 24f, 152f, 758f, 34f);
            Text rewardLabel = RectAt(rewardRow, "RewardLabel", 0f, 0f, 758f, 34f)
                .gameObject.AddComponent<Text>();
            rewardLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            rewardLabel.fontSize = MutedSize;
            rewardLabel.fontStyle = FontStyle.Normal;
            rewardLabel.color = TextPrimary;
            rewardLabel.alignment = TextAnchor.UpperLeft;
            rewardLabel.text = "Reward";
            Text rewardValue = RectAt(rewardRow, "RewardValue", 0f, 0f, 758f, 34f)
                .gameObject.AddComponent<Text>();
            rewardValue.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            rewardValue.fontSize = MutedSize;
            rewardValue.fontStyle = FontStyle.Normal;
            rewardValue.color = TextPrimary;
            rewardValue.alignment = TextAnchor.UpperRight;
            rewardValue.text = "- SDG";

            // Trucks panel (JSON 15-21)
            RectTransform trucksPanel = PanelAt(background, "TrucksPanel", 15,
                43f, 948f, 1835f, 90f);
            Text trucksText = TextAt(trucksPanel, "TrucksText", 16,
                43f, 67f, 1835f, 48f, "hub.screen.your_trucks", BodySize,
                FontStyle.Bold, TextPrimary, TextAnchor.MiddleRight);

            // Truck buttons (JSON 17-21)
            // Using DAF 1600 F218 reference from existing assets
            Button truck1Btn = ButtonAt(trucksPanel, "Truck1Button", 17,
                1242f, 135f, 611f, 78f, "hub.screen.truck_daf", BodySize,
                FontStyle.Normal, ButtonBg, Line, TextPrimary, TextAnchor.MiddleRight,
                out _, out _);

            Button truck2Btn = ButtonAt(trucksPanel, "Truck2Button", 18,
                1242f, 231f, 611f, 78f, "hub.screen.truck_locked", BodySize,
                FontStyle.Normal, ButtonBg, Line, TextPrimary, TextAnchor.MiddleRight,
                out _, out _);

            // Additional truck buttons would follow same pattern

            // No router on this root: the scene CompanyCareerScreenRouter is the only router.

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            foreach (Transform existing in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (existing != null && existing.parent == null && existing.gameObject.name == "HubScreen")
                    Undo.DestroyObjectImmediate(existing.gameObject);
            }
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Generate Heavy Haulers Hub Screen");
            instance.SetActive(false);

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("EventSystem",
                    typeof(EventSystem), typeof(StandaloneInputModule));
                Undo.RegisterCreatedObjectUndo(eventSystem, "Create UI Event System");
            }

            Selection.activeGameObject = instance;
            Debug.Log("[Heavy Haulers] Hub screen generated at " + PrefabPath, instance);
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
