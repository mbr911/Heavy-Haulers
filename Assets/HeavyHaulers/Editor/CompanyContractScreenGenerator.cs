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

            // NEW preview: darkened scene, title top-right, plain rows in the right column.
            Image bgImage = background.GetComponent<Image>();
            Sprite gradient = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/HeavyHaulers/Generated/UI/Sprites/MainMenuGradient.png");
            bgImage.sprite = gradient;
            bgImage.color = gradient != null ? Color.white : Bg;
            RectTransform shade = RectAt(background, "Shade", 0f, 0f, 1920f, 1080f);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            shade.offsetMin = Vector2.zero;
            shade.offsetMax = Vector2.zero;
            Image shadeImage = shade.gameObject.AddComponent<Image>();
            shadeImage.color = new Color(0.031f, 0.024f, 0.016f, 0.55f);
            shadeImage.raycastTarget = false;

            Text contractsTitle = RectText(background, "ContractsTitle", 1543f, 54f, 300f, 60f, string.Empty,
                52, FontStyle.Bold, TextPrimary, TextAnchor.MiddleRight);
            PlayerTextLocalization.Set(contractsTitle, "contracts.screen.available");
            Text contractsSubtitle = RectText(background, "ContractsSubtitle", 1543f, 120f, 300f, 36f, string.Empty,
                26, FontStyle.Normal, Muted, TextAnchor.MiddleRight);
            PlayerTextLocalization.Set(contractsSubtitle, "Pick a job");

            RectTransform contractListRoot = RectAt(background, "ContractListRoot", 1113f, 216f, 730f, 330f);

            Button sandButton = ButtonAt(contractListRoot, "SandContractButton", 2,
                0f, 0f, 730f, 112f, "contracts.screen.sand_volume", 34,
                FontStyle.Bold, new Color(0f, 0f, 0f, 0f), new Color(0f, 0f, 0f, 0f), TextPrimary, TextAnchor.MiddleRight,
                out _, out Image sandFill);
            sandFill.color = new Color(0.941f, 0.659f, 0.180f, 0.18f);
            RectTransform sandEdge = RectAt(sandButton.transform, "SelectedEdge", 724f, 0f, 6f, 112f);
            Image sandEdgeImage = sandEdge.gameObject.AddComponent<Image>();
            sandEdgeImage.color = Amber;
            sandEdgeImage.raycastTarget = false;
            RectTransform sandRow = RectAt(sandButton.transform, "SandContractRow", 28f, 19f, 676f, 40f);
            sandRow.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, 3);
            RectTransform sandTag = RectAt(sandRow, "SandContractTag", 0f, 0f, 145f, 40f);
            sandTag.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, 4);
            CreateKeyedText(sandTag, "SandContractTagLabel", TagSize, FontStyle.Normal,
                Amber, TextAnchor.MiddleCenter, "contracts.screen.test_only");
            RectTransform sandNote = RectAt(sandRow, "SandContractNote", 0f, 40f, 676f, 34f);
            sandNote.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, 5);
            CreateKeyedText(sandNote, "SandContractNoteLabel", MutedSize, FontStyle.Normal,
                Muted, TextAnchor.MiddleCenter, "Loading station \u2192 Delivery site");

            Button crushedButton = ButtonAt(contractListRoot, "CrushedContractButton", 6,
                0f, 130f, 730f, 78f, "contracts.screen.crushed_volume", 34,
                FontStyle.Bold, new Color(0f, 0f, 0f, 0f), new Color(0f, 0f, 0f, 0f), TextPrimary, TextAnchor.MiddleRight,
                out _, out _);
            RectTransform crushedRow = RectAt(crushedButton.transform, "CrushedContractRow", 28f, 19f, 676f, 40f);
            crushedRow.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, 7);
            RectTransform crushedTag = RectAt(crushedRow, "CrushedContractTag", 0f, 0f, 145f, 40f);
            crushedTag.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, 8);
            CreateKeyedText(crushedTag, "CrushedContractTagLabel", TagSize, FontStyle.Normal,
                Amber, TextAnchor.MiddleCenter, "contracts.screen.test_only");

            Button concreteButton = ButtonAt(contractListRoot, "ConcreteContractButton", 9,
                0f, 226f, 730f, 78f, "contracts.screen.concrete_volume", 34,
                FontStyle.Bold, new Color(0f, 0f, 0f, 0f), new Color(0f, 0f, 0f, 0f), TextPrimary, TextAnchor.MiddleRight,
                out _, out _);
            RectTransform concreteRow = RectAt(concreteButton.transform, "ConcreteContractRow", 28f, 19f, 676f, 40f);
            concreteRow.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, 10);
            RectTransform concreteTag = RectAt(concreteRow, "ConcreteContractTag", 0f, 0f, 145f, 40f);
            concreteTag.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, 11);
            CreateKeyedText(concreteTag, "ConcreteContractTagLabel", TagSize, FontStyle.Normal,
                Amber, TextAnchor.MiddleCenter, "contracts.screen.test_only");

            // NEW preview centre detail: required label, huge quantity, material, dotted route, reward.
            RectTransform detailsPanel = RectAt(background, "ContractDetailsPanel", 96f, 162f, 864f, 760f);

            Text requiredLabel = RectText(detailsPanel, "RequiredLabel", 0f, 28f, 864f, 36f, string.Empty,
                26, FontStyle.Normal, Muted, TextAnchor.MiddleCenter);
            PlayerTextLocalization.Set(requiredLabel, "Required");

            Text requiredValue = RectText(detailsPanel, "RequiredValue", 0f, 68f, 864f, 170f, string.Empty,
                120, FontStyle.Bold, Amber, TextAnchor.MiddleCenter);
            PlayerTextLocalization.Set(requiredValue, "6 m3");

            Text materialValue = RectText(detailsPanel, "MaterialValue", 0f, 248f, 864f, 44f, string.Empty,
                32, FontStyle.Normal, Muted, TextAnchor.MiddleCenter);
            PlayerTextLocalization.Set(materialValue, "Sand");

            BuildDottedRoute(detailsPanel);

            RectTransform rewardDot = RectAt(detailsPanel, "RewardDot", 330f, 346f, 18f, 18f);
            Image rewardDotImage = rewardDot.gameObject.AddComponent<Image>();
            rewardDotImage.sprite = UiSpriteFactory.Circle;
            rewardDotImage.color = Amber;
            rewardDotImage.raycastTarget = false;
            Text rewardValue = RectText(detailsPanel, "RewardValue", 0f, 330f, 864f, 60f, string.Empty,
                46, FontStyle.Bold, TextPrimary, TextAnchor.MiddleCenter);
            PlayerTextLocalization.Set(rewardValue, "8,500 SDG");

            RectTransform acceptRect = RectAt(background, "AcceptContractButton", 790f, 948f, 340f, 78f);
            Image acceptImage = AddImage(acceptRect, Amber,
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HeavyHaulers/Generated/UI/Sprites/Chamfer16.png"),
                Image.Type.Sliced);
            Text acceptLabel = RectText(acceptRect, "Label", 16f, 0f, 308f, 78f, string.Empty,
                43, FontStyle.Bold, OnAmber, TextAnchor.MiddleCenter);
            PlayerTextLocalization.Set(acceptLabel, "Accept contract");
            Button acceptButton = acceptRect.gameObject.AddComponent<Button>();
            acceptButton.targetGraphic = acceptImage;

            RectTransform cancelRect = RectAt(background, "CancelActiveContractButton", 96f, 990f, 300f, 44f);
            Image cancelImage = cancelRect.gameObject.AddComponent<Image>();
            cancelImage.color = new Color(0f, 0f, 0f, 0f);
            Text cancelLabel = RectText(cancelRect, "Label", 8f, 0f, 284f, 44f, string.Empty,
                28, FontStyle.Normal, BadText, TextAnchor.MiddleLeft);
            PlayerTextLocalization.Set(cancelLabel, "Cancel active contract");
            Button cancelButton = cancelRect.gameObject.AddComponent<Button>();
            cancelButton.targetGraphic = cancelImage;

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
            RectTransform returnRect = RectAt(background, "ReturnToHubButton", 96f, 54f, 240f, 54f);
            Image returnImage = returnRect.gameObject.AddComponent<Image>();
            returnImage.color = new Color(0f, 0f, 0f, 0f);
            Text returnLabel = RectText(returnRect, "Label", 8f, 0f, 224f, 54f, string.Empty,
                28, FontStyle.Bold, TextPrimary, TextAnchor.MiddleLeft);
            PlayerTextLocalization.Set(returnLabel, "Back to hub");
            Button returnToHubButton = returnRect.gameObject.AddComponent<Button>();
            returnToHubButton.targetGraphic = returnImage;

            RectTransform contractsCloseRect = RectAt(background, "ContractsCloseButton", 346f, 54f, 54f, 54f);
            Image contractsCloseImage = contractsCloseRect.gameObject.AddComponent<Image>();
            contractsCloseImage.color = new Color(0f, 0f, 0f, 0f);
            Text contractsCloseLabel = RectText(contractsCloseRect, "Label", 0f, 0f, 54f, 54f, "✕",
                28, FontStyle.Bold, TextPrimary, TextAnchor.MiddleCenter);
            Button contractsCloseButton = contractsCloseRect.gameObject.AddComponent<Button>();
            contractsCloseButton.targetGraphic = contractsCloseImage;

            RectTransform contractsHomeRect = RectAt(background, "ContractsHomeButton", 410f, 54f, 200f, 54f);
            Image contractsHomeImage = contractsHomeRect.gameObject.AddComponent<Image>();
            contractsHomeImage.color = new Color(0f, 0f, 0f, 0f);
            Text contractsHomeLabel = RectText(contractsHomeRect, "Label", 8f, 0f, 184f, 54f, string.Empty,
                28, FontStyle.Bold, TextPrimary, TextAnchor.MiddleLeft);
            PlayerTextLocalization.Set(contractsHomeLabel, "Your company");
            Button contractsHomeButton = contractsHomeRect.gameObject.AddComponent<Button>();
            contractsHomeButton.targetGraphic = contractsHomeImage;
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

            Button instanceCloseButton = FindButtonDeep(instance, "ContractsCloseButton");
            if (instanceCloseButton != null)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(
                    instanceCloseButton.onClick, new UnityEngine.Events.UnityAction(router.ShowHub));
            }
            Button instanceHomeButton = FindButtonDeep(instance, "ContractsHomeButton");
            if (instanceHomeButton != null)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(
                    instanceHomeButton.onClick, new UnityEngine.Events.UnityAction(router.ShowHub));
            }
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

        private static Button FindButtonDeep(GameObject rootObject, string buttonName)
        {
            foreach (Transform child in rootObject.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == buttonName)
                    return child.GetComponent<Button>();
            }
            return null;
        }

        private static void BuildDottedRoute(Transform parent)
        {
            const int count = 18;
            for (int i = 0; i < count; i++)
            {
                float fraction = i / (float)(count - 1);
                float x = 154f + fraction * 556f;
                float y = 308f + Mathf.Sin(fraction * Mathf.PI * 2f) * -10f;
                RectTransform dot = RectAt(parent, "RouteDot_" + i, x, y, 10f, 10f);
                Image dotImage = dot.gameObject.AddComponent<Image>();
                dotImage.sprite = UiSpriteFactory.Circle;
                if (i == 0)
                    dotImage.color = Color.white;
                else if (i == count - 1)
                    dotImage.color = Amber;
                else
                    dotImage.color = new Color(1f, 1f, 1f, 0.6f);
                dotImage.raycastTarget = false;
            }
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
