using HeavyHaulers.UI;
using HeavyHaulers.Vehicle;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Generates the reference screen 05 (Contracts) with the exact rectangles from
    /// Docs/UI_Reference/ui_layout_1920x1080.json at a 1920x1080 canvas.
    /// Every rect below is the JSON value minus its parent origin; do not tune by eye.
    /// </summary>
    public static class CompanyContractScreenGenerator
    {
        public const string ScreenId = "05_contracts";
        private const string OutputFolder = "Assets/HeavyHaulers/Generated/UI/Contracts";
        private const string PrefabPath = OutputFolder + "/CompanyContractScreen.prefab";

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
        private static readonly Color Bad = Hex("d9573f");
        private static readonly Color BadText = new Color(243f / 255f, 179f / 255f, 166f / 255f, 1f);

        private const int HeadingSize = 36;
        private const int BodySize = 30;
        private const int MutedSize = 25;
        private const int TagSize = 22;

        [MenuItem("Heavy Haulers/UI/Generate Screen 5 - Contracts")]
        public static void Generate()
        {
            EnsureFolder("Assets/HeavyHaulers/Generated");
            EnsureFolder("Assets/HeavyHaulers/Generated/UI");
            EnsureFolder(OutputFolder);

            GameObject root = new GameObject("CompanyContractScreen", typeof(RectTransform),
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

            // --- Right column: available contracts (JSON 0-11) ---
            RectTransform contractsPanel = PanelAt(background, "ContractsListPanel", 0,
                886f, 43f, 992f, 995f);
            RectTransform contractListRoot = RectAt(contractsPanel, "ContractListRoot",
                0f, 0f, 992f, 995f);
            Text contractsTitle = TextAt(contractListRoot, "ContractsTitle", 1,
                24f, 24f, 942f, 48f, "contracts.screen.available", HeadingSize,
                FontStyle.Bold, TextPrimary, TextAnchor.MiddleRight);

            // JSON 2: Sand contract button (selected), 3: row, 4: TEST_ONLY tag, 5: note.
            Button sandButton = ButtonAt(contractListRoot, "SandContractButton", 2,
                24f, 92f, 942f, 112f, "contracts.screen.sand_volume", BodySize,
                FontStyle.Normal, ButtonBg, Amber, TextPrimary, TextAnchor.MiddleRight,
                out _, out _);
            RectTransform sandRow = RectAt(sandButton.transform, "SandContractRow", 28f, 19f, 887f, 40f);
            sandRow.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, 3);
            RectTransform sandTag = RectAt(sandRow, "SandContractTag", 0f, 0f, 145f, 40f);
            sandTag.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, 4);
            CreateKeyedText(sandTag, "SandContractTagLabel", TagSize, FontStyle.Normal,
                Amber, TextAnchor.MiddleCenter, "contracts.screen.test_only");
            RectTransform sandNote = RectAt(sandRow, "SandContractNote", 0f, 40f, 887f, 34f);
            sandNote.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, 5);
            CreateKeyedText(sandNote, "SandContractNoteLabel", MutedSize, FontStyle.Normal,
                Muted, TextAnchor.MiddleCenter, "Loading station \u2192 Delivery site");

            // JSON 6: Crushed aggregate button, 7: row, 8: TEST_ONLY tag.
            Button crushedButton = ButtonAt(contractListRoot, "CrushedContractButton", 6,
                24f, 222f, 942f, 78f, "contracts.screen.crushed_volume", BodySize,
                FontStyle.Normal, ButtonBg, Amber, TextPrimary, TextAnchor.MiddleRight,
                out _, out _);
            RectTransform crushedRow = RectAt(crushedButton.transform, "CrushedContractRow", 28f, 19f, 887f, 40f);
            crushedRow.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, 7);
            RectTransform crushedTag = RectAt(crushedRow, "CrushedContractTag", 0f, 0f, 145f, 40f);
            crushedTag.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, 8);
            CreateKeyedText(crushedTag, "CrushedContractTagLabel", TagSize, FontStyle.Normal,
                Amber, TextAnchor.MiddleCenter, "contracts.screen.test_only");

            // JSON 9: Concrete button, 10: row, 11: TEST_ONLY tag.
            Button concreteButton = ButtonAt(contractListRoot, "ConcreteContractButton", 9,
                24f, 318f, 942f, 78f, "contracts.screen.concrete_volume", BodySize,
                FontStyle.Normal, ButtonBg, Amber, TextPrimary, TextAnchor.MiddleRight,
                out _, out _);
            RectTransform concreteRow = RectAt(concreteButton.transform, "ConcreteContractRow", 28f, 19f, 887f, 40f);
            concreteRow.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, 10);
            RectTransform concreteTag = RectAt(concreteRow, "ConcreteContractTag", 0f, 0f, 145f, 40f);
            concreteTag.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, 11);
            CreateKeyedText(concreteTag, "ConcreteContractTagLabel", TagSize, FontStyle.Normal,
                Amber, TextAnchor.MiddleCenter, "contracts.screen.test_only");

            // --- Left column: contract details (JSON 12-19) ---
            RectTransform detailsPanel = PanelAt(background, "ContractDetailsPanel", 12,
                43f, 43f, 807f, 995f);
            Text detailsTitle = TextAt(detailsPanel, "ContractDetailsTitle", 13,
                24f, 24f, 758f, 48f, "contracts.screen.details", HeadingSize,
                FontStyle.Bold, TextPrimary, TextAnchor.MiddleRight);

            RectTransform materialRow = RectAt(detailsPanel, "MaterialRow", 24f, 83f, 758f, 34f);
            materialRow.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, 14);
            CreateKeyedText(materialRow, "MaterialLabel", MutedSize, FontStyle.Normal,
                TextPrimary, TextAnchor.UpperLeft, "Material");
            CreateKeyedText(materialRow, "MaterialValue", MutedSize, FontStyle.Normal,
                TextPrimary, TextAnchor.UpperRight, "Sand");

            RectTransform requiredRow = RectAt(detailsPanel, "RequiredRow", 24f, 118f, 758f, 34f);
            requiredRow.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, 15);
            CreateKeyedText(requiredRow, "RequiredLabel", MutedSize, FontStyle.Normal,
                TextPrimary, TextAnchor.UpperLeft, "Required");
            CreateKeyedText(requiredRow, "RequiredValue", MutedSize, FontStyle.Normal,
                TextPrimary, TextAnchor.UpperRight, "6 m3");

            RectTransform rewardRow = RectAt(detailsPanel, "RewardRow", 24f, 152f, 758f, 34f);
            rewardRow.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, 16);
            CreateKeyedText(rewardRow, "RewardLabel", MutedSize, FontStyle.Normal,
                TextPrimary, TextAnchor.UpperLeft, "Reward");
            CreateKeyedText(rewardRow, "RewardValue", MutedSize, FontStyle.Normal,
                TextPrimary, TextAnchor.UpperRight, "8,500 SDG");

            RectTransform contractNote = RectAt(detailsPanel, "ContractNote", 24f, 198f, 758f, 68f);
            contractNote.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, 17);
            CreateShapedParagraph(contractNote, "ContractNoteLabel", MutedSize, FontStyle.Normal,
                Muted, TextAnchor.MiddleCenter, "contracts.screen.note");

            Button acceptButton = ButtonAt(detailsPanel, "AcceptContractButton", 18,
                24f, 796f, 758f, 78f, "Accept contract", BodySize, FontStyle.Bold,
                Amber, Amber, OnAmber, TextAnchor.MiddleRight, out _, out _);
            Button cancelButton = ButtonAt(detailsPanel, "CancelActiveContractButton", 19,
                24f, 883f, 758f, 78f, "Cancel active contract", BodySize, FontStyle.Normal,
                ButtonBg, Bad, BadText, TextAnchor.MiddleRight, out _, out _);

            // --- Live bindings (CompanyContractBoardUI) ---
            // The contract list root is the container of the contract rows.
            // The contract row prefab is kept in a hidden Templates area.
            RectTransform templates = RectAt(root.transform, "Templates", -6000f, -6000f, 10f, 10f);
            Button contractRowPrefab = BuildContractRowPrefab(templates);

            // Off-reference UI objects required by CompanyContractBoardUI.
            Text activeContractText = RectText(root.transform, "ActiveContractText",
                -3000f, -3000f, 10f, 10f, "No active contract.", 20,
                FontStyle.Normal, TextPrimary, TextAnchor.MiddleCenter);
            Text statusText = RectText(root.transform, "StatusText",
                -3000f, -3000f, 10f, 10f, string.Empty, 20,
                FontStyle.Normal, Muted, TextAnchor.MiddleCenter);
            Button returnToHubButton = CreateOffscreenButton(root.transform, "ReturnToHubButton",
                "Back to hub", ButtonBg, Line, TextPrimary, FontStyle.Normal);
            Button nextContractButton = CreateOffscreenButton(root.transform, "NextContractButton",
                "Next contract", Amber, Amber, OnAmber, FontStyle.Bold);
            Button retryDeliveryButton = CreateOffscreenButton(root.transform, "RetryDeliveryButton",
                "Retry delivery save", ButtonBg, Line, TextPrimary, FontStyle.Normal);

            RectTransform deliveryFailureRect = RectAt(root.transform, "DeliveryFailurePanel",
                -3000f, -3000f, 10f, 10f);
            GameObject deliveryFailureGO = deliveryFailureRect.gameObject;
            deliveryFailureGO.SetActive(false);
            Text deliveryFailureText = RectText(deliveryFailureRect, "DeliveryFailureText",
                0f, 0f, 10f, 10f, string.Empty, 20,
                FontStyle.Normal, Muted, TextAnchor.MiddleCenter);

            RectTransform deliveryReceiptRect = RectAt(root.transform, "DeliveryReceiptPanel",
                -3000f, -3000f, 10f, 10f);
            GameObject deliveryReceiptGO = deliveryReceiptRect.gameObject;
            deliveryReceiptGO.SetActive(false);
            Text deliveryTitleText = RectText(deliveryReceiptRect, "DeliveryTitleText",
                0f, 0f, 10f, 10f, "DELIVERY RECEIPT", 32,
                FontStyle.Bold, TextPrimary, TextAnchor.MiddleCenter);
            Text deliveryVolumeText = RectText(deliveryReceiptRect, "DeliveryVolumeText",
                0f, 0f, 10f, 10f, string.Empty, 22,
                FontStyle.Normal, TextPrimary, TextAnchor.MiddleCenter);
            Text deliveryRewardText = RectText(deliveryReceiptRect, "DeliveryRewardText",
                0f, 0f, 10f, 10f, string.Empty, 22,
                FontStyle.Normal, TextPrimary, TextAnchor.MiddleCenter);
            Text deliveryBalanceText = RectText(deliveryReceiptRect, "DeliveryBalanceText",
                0f, 0f, 10f, 10f, string.Empty, 20,
                FontStyle.Normal, TextPrimary, TextAnchor.MiddleCenter);

            CompanyContractBoardUI controller = root.AddComponent<CompanyContractBoardUI>();
            SerializedObject data = new SerializedObject(controller);
            Set(data, "contractListRoot", contractListRoot);
            Set(data, "contractButtonPrefab", contractRowPrefab);
            Set(data, "cancelContractButton", cancelButton);
            Set(data, "nextContractButton", nextContractButton);
            Set(data, "returnToHubButton", returnToHubButton);
            Set(data, "activeContractText", activeContractText);
            Set(data, "statusText", statusText);
            Set(data, "deliveryReceiptPanel", deliveryReceiptGO);
            Set(data, "deliveryFailurePanel", deliveryFailureGO);
            Set(data, "deliveryFailureText", deliveryFailureText);
            Set(data, "retryDeliveryButton", retryDeliveryButton);
            Set(data, "deliveryTitleText", deliveryTitleText);
            Set(data, "deliveryVolumeText", deliveryVolumeText);
            Set(data, "deliveryRewardText", deliveryRewardText);
            Set(data, "deliveryBalanceText", deliveryBalanceText);
            data.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            foreach (CompanyContractBoardUI existing in Object.FindObjectsByType<CompanyContractBoardUI>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (existing != null && existing.gameObject.name == "CompanyContractScreen")
                    Undo.DestroyObjectImmediate(existing.gameObject);
            }
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Generate Heavy Haulers Contracts Screen");

            CompanyContractBoard board = Object.FindAnyObjectByType<CompanyContractBoard>();
            if (board != null)
            {
                SerializedObject controllerData = new SerializedObject(instance.GetComponent<CompanyContractBoardUI>());
                Set(controllerData, "contractBoard", board);
                controllerData.ApplyModifiedProperties();
            }

            CompanyCareerScreenRouter router = Object.FindAnyObjectByType<CompanyCareerScreenRouter>();
            if (router == null)
            {
                EditorUtility.DisplayDialog("Heavy Haulers Contracts",
                    "The contracts screen was generated, but no career router exists. Generate the main menu first, then generate this screen again to connect navigation.",
                    "OK");
                Selection.activeGameObject = instance;
                return;
            }

            router.enabled = false;
            SerializedObject routerData = new SerializedObject(router);
            Set(routerData, "contractBoardUI", instance.GetComponent<CompanyContractBoardUI>());
            Set(routerData, "contractsPanel", instance);
            Set(routerData, "deliveryPanel", instance);
            SerializedProperty panels = routerData.FindProperty("managedPanels");
            if (panels != null)
            {
                bool found = false;
                for (int i = 0; i < panels.arraySize; i++)
                    if (panels.GetArrayElementAtIndex(i).objectReferenceValue == instance)
                        found = true;
                if (!found)
                {
                    int index = panels.arraySize;
                    panels.InsertArrayElementAtIndex(index);
                    panels.GetArrayElementAtIndex(index).objectReferenceValue = instance;
                }
            }
            routerData.ApplyModifiedProperties();
            router.enabled = true;
            instance.SetActive(false);

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("EventSystem",
                    typeof(EventSystem), typeof(StandaloneInputModule));
                Undo.RegisterCreatedObjectUndo(eventSystem, "Create UI Event System");
            }

            Selection.activeGameObject = instance;
            if (board == null)
                Debug.LogWarning("[Heavy Haulers] Contracts UI is ready, but no CompanyContractBoard is present in this scene. Assign the real contract catalog and board before use.", instance);
            else
                Debug.Log("[Heavy Haulers] Contracts and delivery receipt UI generated and connected at " + PrefabPath, instance);
        }

        // ---------- reference geometry helpers ----------

        private static Button BuildContractRowPrefab(Transform templates)
        {
            RectTransform row = RectAt(templates, "ContractButtonTemplate", 0f, 0f, 942f, 112f);
            Image border = AddImage(row, Line, UiSpriteFactory.Button, Image.Type.Sliced);
            border.raycastTarget = false;
            RectTransform fillRect = RectAt(row, "Fill", 1f, 1f, 942f - 2f, 112f - 2f);
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(1f, 1f);
            fillRect.offsetMin = new Vector2(1f, 1f);
            fillRect.offsetMax = new Vector2(-1f, -1f);
            Image fill = AddImage(fillRect, ButtonBg, UiSpriteFactory.Button, Image.Type.Sliced);
            fill.raycastTarget = false;
            Text label = RectText(row, "Label", 27f, 0f, 942f - 54f, 112f, string.Empty,
                BodySize, FontStyle.Bold, TextPrimary, TextAnchor.MiddleRight);
            label.verticalOverflow = VerticalWrapMode.Truncate;
            Button button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            LayoutElement layout = row.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 112f;
            return button;
        }

        private static Text CreateKeyedText(RectTransform parent, string name, int fontSize,
            FontStyle style, Color color, TextAnchor anchor, string key)
        {
            RectTransform rect = RectAt(parent, name, 0f, 0f, parent.rect.width, parent.rect.height);
            Text text = AddText(rect, fontSize, style, color, anchor);
            PlayerTextLocalization.Set(text, key);
            return text;
        }

        // Long paragraphs must be shaped one logical line at a time: shaping the whole
        // paragraph reverses line order when legacy Text wraps it.
        private static Text CreateShapedParagraph(RectTransform parent, string name, int fontSize,
            FontStyle style, Color color, TextAnchor anchor, string key)
        {
            RectTransform rect = RectAt(parent, name, 0f, 0f, parent.rect.width, parent.rect.height);
            Text text = AddText(rect, fontSize, style, color, anchor);
            bool arabic = PlayerTextLocalization.CurrentLanguage == PlayerInterfaceLanguage.Arabic;
            if (arabic)
            {
                Font font = UiFontLibrary.ArabicCapableFont;
                if (font != null)
                    text.font = font;
            }

            int maxChars = arabic ? 42 : 64;
            string logical = PlayerTextLocalization.Resolve(key);
            System.Text.StringBuilder builder = new System.Text.StringBuilder();
            string line = string.Empty;
            foreach (string word in logical.Split(' '))
            {
                if (line.Length == 0)
                {
                    line = word;
                }
                else if (line.Length + 1 + word.Length <= maxChars)
                {
                    line += " " + word;
                }
                else
                {
                    if (builder.Length > 0)
                        builder.Append("\n");
                    builder.Append(PlayerTextLocalization.Display(line));
                    line = word;
                }
            }
            if (line.Length > 0)
            {
                if (builder.Length > 0)
                    builder.Append("\n");
                builder.Append(PlayerTextLocalization.Display(line));
            }
            text.text = builder.ToString();
            return text;
        }

        private static Button CreateOffscreenButton(Transform parent, string name, string key,
            Color fillColor, Color borderColor, Color textColor, FontStyle style)
        {
            RectTransform rect = RectAt(parent, name, -3000f, -3000f, 10f, 10f);
            Image border = AddImage(rect, borderColor, UiSpriteFactory.Button, Image.Type.Sliced);
            border.raycastTarget = false;
            Text label = RectText(rect, "Label", 0f, 0f, 10f, 10f, key, BodySize, style,
                textColor, TextAnchor.MiddleCenter);
            label.verticalOverflow = VerticalWrapMode.Truncate;
            PlayerTextLocalization.Set(label, key);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = null;
            return button;
        }

        // ---------- primitives (shared pattern with WorkshopScreenGenerator) ----------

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

        private static void Set(SerializedObject target, string propertyName, Object value)
        {
            SerializedProperty property = target.FindProperty(propertyName);
            if (property != null)
                property.objectReferenceValue = value;
        }
    }
}
