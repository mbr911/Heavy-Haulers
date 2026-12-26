using HeavyHaulers.UI;
using HeavyHaulers.Vehicle;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Generates the reference screen 04 (Workshop) with the exact rectangles from
    /// Docs/UI_Reference/ui_layout_1920x1080.json at a 1920x1080 canvas.
    /// Every rect below is the JSON value minus its parent origin; do not tune by eye.
    /// </summary>
    public static class WorkshopScreenGenerator
    {
        public const string ScreenId = "04_workshop";
        private const string OutputFolder = "Assets/HeavyHaulers/Generated/UI/Workshop";
        private const string PrefabPath = OutputFolder + "/WorkshopScreen.prefab";

        // Palette: HeavyHaulersTheme (approved flat palette, no gold or gradients).
        private static readonly Color Bg = HeavyHaulersTheme.Background;
        private static readonly Color Panel = HeavyHaulersTheme.Panel;
        private static readonly Color Line = HeavyHaulersTheme.Line;
        private static readonly Color TextPrimary = HeavyHaulersTheme.Text;
        private static readonly Color Muted = HeavyHaulersTheme.Muted;
        private static readonly Color Accent = HeavyHaulersTheme.Accent;
        private static readonly Color ButtonBg = HeavyHaulersTheme.PanelAlt;
        private static readonly Color BarBg = HeavyHaulersTheme.PanelAlt;
        private static readonly Color OnAccent = HeavyHaulersTheme.OnAccent;
        private static readonly Color Truck = new Color(232f / 255f, 241f / 255f, 245f / 255f, 0.35f);

        private const int HeadingSize = 36;
        private const int BodySize = 30;
        private const int MutedSize = 25;
        private const int TagSize = 22;
        private const int PinSize = 27;

        [MenuItem("Heavy Haulers/UI/Generate Screen 4 - Workshop")]
        public static void Generate()
        {
            EnsureFolder("Assets/HeavyHaulers/Generated");
            EnsureFolder("Assets/HeavyHaulers/Generated/UI");
            EnsureFolder(OutputFolder);

            GameObject root = new GameObject("WorkshopScreen", typeof(RectTransform),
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
            RectTransform shade = RectAt(background, "Shade", 0f, 0f, 1920f, 1080f);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            shade.offsetMin = Vector2.zero;
            shade.offsetMax = Vector2.zero;
            Image shadeImage = shade.gameObject.AddComponent<Image>();
            shadeImage.color = new Color(0f, 0f, 0f, 0f);
            shadeImage.raycastTarget = false;

            Text title = RectText(background, "WorkshopTitle", 1500f, 10f, 343f, 36f, string.Empty,
                28, FontStyle.Bold, Muted, TextAnchor.MiddleRight);
            PlayerTextLocalization.Set(title, "workshop.screen.title");

            // --- NEW preview tabs row (top-right, text tabs with teal underline) ---
            string[] categoryKeys =
            {
                "workshop.screen.category.engine",
                "workshop.screen.category.gearbox",
                "workshop.screen.category.axle",
                "workshop.screen.category.final_drive",
                "workshop.screen.category.suspension",
                "workshop.screen.category.brakes",
                "workshop.screen.category.fuel",
                "workshop.screen.category.body"
            };
            float[] tabX = { 1660f, 1510f, 1360f, 1210f, 1060f, 910f, 760f, 610f };
            float[] tabW = { 183f, 140f, 140f, 140f, 140f, 140f, 140f, 140f };
            Button[] categoryButtons = new Button[8];
            for (int i = 0; i < categoryButtons.Length; i++)
            {
                RectTransform tab = RectAt(background, "Category_" + i, tabX[i], 54f, tabW[i], 54f);
                RectTransform fillRect = RectAt(tab, "Fill", 0f, 0f, tabW[i], 54f);
                fillRect.anchorMin = new Vector2(0f, 0f);
                fillRect.anchorMax = new Vector2(1f, 1f);
                fillRect.offsetMin = Vector2.zero;
                fillRect.offsetMax = Vector2.zero;
                Image fill = AddImage(fillRect, new Color(0f, 0f, 0f, 0f), UiSpriteFactory.Button, Image.Type.Sliced);
                RectTransform underline = RectAt(tab, "Underline", 0f, 50f, tabW[i], 4f);
                Image border = AddImage(underline, Line);
                Text label = RectText(tab, "Label", 8f, 0f, tabW[i] - 16f, 50f, string.Empty,
                    32, FontStyle.Bold, TextPrimary, TextAnchor.MiddleCenter);
                PlayerTextLocalization.Set(label, categoryKeys[i]);
                Button button = tab.gameObject.AddComponent<Button>();
                button.targetGraphic = fill;
                categoryButtons[i] = button;
                WorkshopCategoryButtonStyle style = tab.gameObject.AddComponent<WorkshopCategoryButtonStyle>();
                SetObject(style, "borderImage", border);
                SetObject(style, "fillImage", fill);
                SetObject(style, "label", label);
                SetColor(style, "borderColor", new Color(0f, 0f, 0f, 0f));
                SetColor(style, "selectedBorderColor", Accent);
                SetColor(style, "textColor", TextPrimary);
                SetColor(style, "selectedTextColor", TextPrimary);
            }

            RectTransform backRect = RectAt(background, "BackButton", 77f, 120f, 170f, 44f);
            Image backImage = backRect.gameObject.AddComponent<Image>();
            backImage.color = new Color(0f, 0f, 0f, 0f);
            Button backButton = backRect.gameObject.AddComponent<Button>();
            backButton.targetGraphic = backImage;
            Text backLabel = RectText(backRect, "Label", 8f, 0f, 154f, 44f, string.Empty,
                24, FontStyle.Normal, TextPrimary, TextAnchor.MiddleLeft);
            PlayerTextLocalization.Set(backLabel, "Back to hub");

            RectTransform homeRect = RectAt(background, "HomeButton", 257f, 120f, 170f, 44f);
            Image homeImage = homeRect.gameObject.AddComponent<Image>();
            homeImage.color = new Color(0f, 0f, 0f, 0f);
            Button homeButton = homeRect.gameObject.AddComponent<Button>();
            homeButton.targetGraphic = homeImage;
            Text homeLabel = RectText(homeRect, "Label", 8f, 0f, 154f, 44f, string.Empty,
                24, FontStyle.Normal, TextPrimary, TextAnchor.MiddleLeft);
            PlayerTextLocalization.Set(homeLabel, "Your company");
            // --- Centre truck preview (NEW preview centre) ---
            RectTransform preview = RectAt(background, "PreviewPanel", 653f, 238f, 614f, 225f);
            BuildTruckSketch(preview);

            // --- Right option list (NEW preview right column, no panel) ---
            RectTransform listPanel = RectAt(background, "PartsListPanel", 1267f, 255f, 576f, 640f);
            Text listTitle = RectText(listPanel, "PartsListTitle", 0f, 0f, 576f, 40f, string.Empty,
                28, FontStyle.Bold, Muted, TextAnchor.MiddleRight);
            PlayerTextLocalization.Set(listTitle, "workshop.screen.category.engine");

            RectTransform viewport = RectAt(listPanel, "PartsViewport", 0f, 50f, 576f, 590f);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = RectAt(viewport, "PartsContent", 0f, 0f, 576f, 0f);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            content.anchoredPosition = Vector2.zero;
            VerticalLayoutGroup listLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            listLayout.spacing = 9f;
            listLayout.childControlWidth = true;
            listLayout.childControlHeight = false;
            listLayout.childForceExpandWidth = true;
            listLayout.childForceExpandHeight = false;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ScrollRect scroll = listPanel.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            // --- Left comparison column (NEW preview, no panel) ---
            RectTransform comparison = RectAt(background, "ComparisonPanel", 77f, 205f, 499f, 640f);
            Text comparisonTitle = RectText(comparison, "ComparisonTitle", 24f, 0f, 451f, 40f, string.Empty,
                30, FontStyle.Bold, TextPrimary, TextAnchor.MiddleRight);
            PlayerTextLocalization.Set(comparisonTitle, "workshop.screen.comparison");

            RectTransform metrics = RectAt(comparison, "MetricsRoot", 24f, 60f, 451f, 320f);
            metrics.gameObject.AddComponent<RectMask2D>();
            VerticalLayoutGroup metricsLayout = metrics.gameObject.AddComponent<VerticalLayoutGroup>();
            metricsLayout.spacing = 0f;
            metricsLayout.childControlWidth = false;
            metricsLayout.childControlHeight = false;
            metricsLayout.childForceExpandWidth = false;
            metricsLayout.childForceExpandHeight = false;
            metricsLayout.childAlignment = TextAnchor.UpperLeft;
            Text partDetails = RectText(comparison, "PartDetails", 24f, 330f, 451f, 105f, string.Empty,
                16, FontStyle.Normal, Muted, TextAnchor.UpperRight);
            partDetails.lineSpacing = 1.08f;
            PlayerTextLocalization.Set(partDetails, "workshop.screen.select_part_hint");
            partDetails.horizontalOverflow = HorizontalWrapMode.Wrap;
            partDetails.verticalOverflow = VerticalWrapMode.Truncate;

            Text status = RectText(comparison, "StatusText", 24f, 445f, 451f, 60f, string.Empty,
                TagSize, FontStyle.Normal, Muted, TextAnchor.MiddleRight);
            status.horizontalOverflow = HorizontalWrapMode.Wrap;
            status.verticalOverflow = VerticalWrapMode.Overflow;
            status.lineSpacing = 1.08f;

            Button applyButton = MakeBottomButton(background, "ApplyButton", 790f, 948f, 250f,
                "workshop.screen.apply", Accent, OnAccent);
            Button restoreButton = MakeBottomButton(background, "RestoreDefaultButton", 1060f, 948f, 280f,
                "workshop.screen.restore_default", new Color(1f, 1f, 1f, 0.14f), TextPrimary);

            // --- Dynamic prefabs (kept outside the canvas) ---
            RectTransform templates = RectAt(root.transform, "Templates", -6000f, -6000f, 10f, 10f);
            Button partRowPrefab = BuildPartRowPrefab(templates);
            TruckWorkshopMetricRowUI metricRowPrefab = BuildMetricRowPrefab(templates);

            TruckWorkshopComparisonPanel comparisonPanel =
                comparison.gameObject.AddComponent<TruckWorkshopComparisonPanel>();
            TruckWorkshopPartListUI partList =
                listPanel.gameObject.AddComponent<TruckWorkshopPartListUI>();
            WorkshopScreenController controller = root.AddComponent<WorkshopScreenController>();

            SetObject(comparisonPanel, "rowsRoot", metrics);
            SetObject(comparisonPanel, "metricRowPrefab", metricRowPrefab);
            SetObject(comparisonPanel, "partDetails", partDetails);
            SetObject(comparisonPanel, "statusText", status);
            SetObject(comparisonPanel, "installButton", applyButton);
            SetObject(comparisonPanel, "removeButton", null);

            SetObject(controller, "partList", partList);
            SetObject(controller, "comparisonPanel", comparisonPanel);
            SetObject(controller, "closeButton", null);
            SetObject(controller, "restoreDefaultButton", restoreButton);
            SetObject(controller, "partRowsRoot", content);
            SetObject(controller, "partButtonPrefab", partRowPrefab);
            SetObject(controller, "statusText", status);
            SetObject(controller, "partsListTitle", listTitle);
            SetArray(controller, "categoryButtons", categoryButtons);
            SetArray(controller, "localizedTexts", new[]
            {
                title,
                categoryButtons[0].GetComponentInChildren<Text>(),
                categoryButtons[1].GetComponentInChildren<Text>(),
                categoryButtons[2].GetComponentInChildren<Text>(),
                categoryButtons[3].GetComponentInChildren<Text>(),
                categoryButtons[4].GetComponentInChildren<Text>(),
                categoryButtons[5].GetComponentInChildren<Text>(),
                categoryButtons[6].GetComponentInChildren<Text>(),
                categoryButtons[7].GetComponentInChildren<Text>(),
                comparisonTitle, applyButton.GetComponentInChildren<Text>(),
                restoreButton.GetComponentInChildren<Text>()
            });
            SetStringArray(controller, "localizationKeys", new[]
            {
                "workshop.screen.title",
                categoryKeys[0], categoryKeys[1], categoryKeys[2], categoryKeys[3],
                categoryKeys[4], categoryKeys[5], categoryKeys[6], categoryKeys[7],
                "workshop.screen.comparison", "workshop.screen.apply",
                "workshop.screen.restore_default"
            });

            SetObject(partList, "contentRoot", content);
            SetObject(partList, "partButtonPrefab", partRowPrefab);
            SetObject(partList, "comparisonPanel", comparisonPanel);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            string listTitleName = listTitle.name;
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            foreach (WorkshopScreenController existing in Object.FindObjectsByType<WorkshopScreenController>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (existing != null && existing.gameObject.name == "WorkshopScreen")
                    Undo.DestroyObjectImmediate(existing.gameObject);
            }
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Generate Heavy Haulers Workshop Screen");

            // The screen must never cover gameplay on its own; the physical workshop trigger opens it.
            instance.SetActive(false);

            TruckWorkshopZone zone = Object.FindAnyObjectByType<TruckWorkshopZone>();
            if (zone != null)
            {
                Undo.RecordObject(zone, "Assign Heavy Haulers Workshop Screen");
                SerializedObject zoneData = new SerializedObject(zone);
                zoneData.FindProperty("workshopScreen").objectReferenceValue = instance;
                zoneData.ApplyModifiedProperties();
            }
            else
            {
                Debug.LogWarning(
                    "[Heavy Haulers] Screen 4 was generated inactive because this scene has no " +
                    "TruckWorkshopZone. Add a physical workshop trigger before testing.", instance);
            }

            CompanyCareerScreenRouter workshopRouter = Object.FindAnyObjectByType<CompanyCareerScreenRouter>();
            if (workshopRouter != null)
            {
                workshopRouter.enabled = false;
                SerializedObject routerData = new SerializedObject(workshopRouter);
                SerializedProperty workshopPanelProperty = routerData.FindProperty("workshopPanel");
                if (workshopPanelProperty != null)
                    workshopPanelProperty.objectReferenceValue = instance;

                SerializedProperty managedPanels = routerData.FindProperty("managedPanels");
                if (managedPanels != null)
                {
                    bool found = false;
                    for (int i = 0; i < managedPanels.arraySize; i++)
                    {
                        if (managedPanels.GetArrayElementAtIndex(i).objectReferenceValue == instance)
                            found = true;
                    }
                    if (!found)
                    {
                        int index = managedPanels.arraySize;
                        managedPanels.InsertArrayElementAtIndex(index);
                        managedPanels.GetArrayElementAtIndex(index).objectReferenceValue = instance;
                    }
                }
                routerData.ApplyModifiedProperties();
                workshopRouter.enabled = true;

                Button workshopBackButton = FindButtonDeep(instance, "BackButton");
                if (workshopBackButton != null)
                {
                    UnityEditor.Events.UnityEventTools.AddPersistentListener(
                        workshopBackButton.onClick, new UnityEngine.Events.UnityAction(workshopRouter.ShowHub));
                }
                Button workshopHomeButton = FindButtonDeep(instance, "HomeButton");
                if (workshopHomeButton != null)
                {
                    UnityEditor.Events.UnityEventTools.AddPersistentListener(
                        workshopHomeButton.onClick, new UnityEngine.Events.UnityAction(workshopRouter.ShowHub));
                }
            }

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("EventSystem",
                    typeof(EventSystem), typeof(StandaloneInputModule));
                Undo.RegisterCreatedObjectUndo(eventSystem, "Create UI Event System");
            }

            Selection.activeGameObject = instance;
            Debug.Log("[Heavy Haulers] Reference screen 04 generated at " + PrefabPath +
                " (" + listTitleName + ").", instance);
        }

        // ---------- reference geometry ----------

        private static Button FindButtonDeep(GameObject rootObject, string buttonName)
        {
            foreach (Transform child in rootObject.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == buttonName)
                    return child.GetComponent<Button>();
            }
            return null;
        }

        private static Button MakeBottomButton(Transform parent, string name, float x, float y, float w,
            string key, Color fillColor, Color textColor)
        {
            RectTransform rect = RectAt(parent, name, x, y, w, 78f);
            Image image = AddImage(rect, fillColor,
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HeavyHaulers/Generated/UI/Sprites/Chamfer16.png"),
                Image.Type.Sliced);
            Text label = RectText(rect, "Label", 16f, 0f, w - 32f, 78f, string.Empty,
                BodySize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            PlayerTextLocalization.Set(label, key);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            return button;
        }

        private static void BuildTruckSketch(RectTransform preview)
        {
            RectTransform sketch = RectAt(preview, "TruckSketch", 0f, 0f, 614f, 225f);
            sketch.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, 8);
            sketch.gameObject.AddComponent<RectMask2D>();
            sketch.GetComponent<RectTransform>().sizeDelta = new Vector2(614f, 225f);

            // SVG symbol 300x110 rendered into the 614x225 box.
            const float scale = 614f / 300f;
            const float offsetY = (225f - 110f * scale) * 0.5f;
            CreateShape(sketch, "Cab", 8f, 20f, 72f, 50f, scale, offsetY);
            CreateShape(sketch, "Body", 86f, 26f, 186f, 38f, scale, offsetY);
            CreateShape(sketch, "Chassis", 8f, 64f, 266f, 8f, scale, offsetY);
            CreateWheel(sketch, "FrontWheel", 48f, 86f, 20f, scale, offsetY);
            CreateWheel(sketch, "RearWheelA", 214f, 86f, 20f, scale, offsetY);
            CreateWheel(sketch, "RearWheelB", 240f, 86f, 20f, scale, offsetY);

            CreatePin(preview, "EnginePin", 9, 80f, 135f, "1");
            CreatePin(preview, "GearboxPin", 10, 209f, 176f, "2");
            CreatePin(preview, "AxlePin", 11, 491f, 189f, "3");
            CreatePin(preview, "FinalDrivePin", 12, 405f, 140f, "4");
        }

        private static void CreateShape(Transform parent, string name, float x, float y,
            float w, float h, float scale, float offsetY)
        {
            RectTransform rect = RectAt(parent, name, x * scale, y * scale + offsetY, w * scale, h * scale);
            AddImage(rect, Truck, UiSpriteFactory.Button, Image.Type.Sliced);
        }

        private static void CreateWheel(Transform parent, string name, float cx, float cy, float r,
            float scale, float offsetY)
        {
            RectTransform rect = RectAt(parent, name, (cx - r) * scale, (cy - r) * scale + offsetY,
                r * 2f * scale, r * 2f * scale);
            AddImage(rect, Truck, UiSpriteFactory.Circle, Image.Type.Simple);
        }

        private static void CreatePin(Transform parent, string name, int index, float x, float y, string label)
        {
            RectTransform pin = RectAt(parent, name, x, y, 43f, 43f);
            pin.gameObject.AddComponent<UiReferenceLayoutMarker>().Configure(ScreenId, index);
            AddImage(pin, Accent, UiSpriteFactory.Circle, Image.Type.Simple);
            Text text = RectText(pin, "PinLabel", 0f, 0f, 43f, 43f, label, PinSize,
                FontStyle.Bold, OnAccent, TextAnchor.MiddleCenter);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private static Button BuildPartRowPrefab(Transform templates)
        {
            RectTransform row = RectAt(templates, "PartRowTemplate", 0f, 0f, 778f, 112f);
            // Flat row: theme panel fill + 1px line border (no decorative textured overlay).
            Image border = AddImage(row, Line, null, Image.Type.Simple);
            border.raycastTarget = false;

            RectTransform fillRect = Fullscreen(row, "Fill", Panel);
            Image fill = fillRect.GetComponent<Image>();
            fillRect.offsetMin = new Vector2(1f, 1f);
            fillRect.offsetMax = new Vector2(-1f, -1f);

            Text nameText = RectText(row, "Name", 26f, 12f, 540f, 46f, string.Empty,
                22, FontStyle.Bold, TextPrimary, TextAnchor.MiddleRight);
            nameText.horizontalOverflow = HorizontalWrapMode.Wrap;
            nameText.verticalOverflow = VerticalWrapMode.Truncate;
            Text detailText = RectText(row, "Detail", 28f, 62f, 722f, 42f, string.Empty,
                17, FontStyle.Normal, Muted, TextAnchor.MiddleRight);
            detailText.horizontalOverflow = HorizontalWrapMode.Wrap;
            detailText.verticalOverflow = VerticalWrapMode.Truncate;
            detailText.resizeTextForBestFit = false;

            RectTransform tag = RectAt(row, "InstalledTag", 575f, 26f, 77f, 32f);
            Image tagBorder = AddImage(tag, Accent, UiSpriteFactory.Bar, Image.Type.Sliced);
            tagBorder.raycastTarget = false;
            RectTransform tagFill = Fullscreen(tag, "Fill", new Color(0f, 0f, 0f, 0f));
            tagFill.offsetMin = new Vector2(1f, 1f);
            tagFill.offsetMax = new Vector2(-1f, -1f);
            tagFill.GetComponent<Image>().raycastTarget = false;
            Text tagText = RectText(tag, "Label", 0f, 0f, 77f, 32f, string.Empty,
                TagSize, FontStyle.Normal, Accent, TextAnchor.MiddleCenter);
            PlayerTextLocalization.Set(tagText, "workshop.screen.installed");
            tag.gameObject.SetActive(false);

            Button button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            WorkshopPartRowStyle style = row.gameObject.AddComponent<WorkshopPartRowStyle>();
            SetObject(style, "borderImage", border);
            SetObject(style, "fillImage", fill);
            SetObject(style, "nameText", nameText);
            SetObject(style, "detailText", detailText);
            SetObject(style, "installedTag", tag.gameObject);
            SetObject(style, "installedTagText", tagText);
            return button;
        }

        private static TruckWorkshopMetricRowUI BuildMetricRowPrefab(Transform templates)
        {
            // JSON pitch: label at 0..34, bar at 40..58, next row 73 px lower.
            RectTransform row = RectAt(templates, "MetricRowTemplate", 0f, 0f, 451f, 73f);
            Text label = RectText(row, "MetricLabel", 0f, 0f, 451f, 34f, string.Empty,
                MutedSize, FontStyle.Normal, Muted, TextAnchor.MiddleRight);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            RectTransform bar = RectAt(row, "MetricBar", 0f, 40f, 451f, 18f);
            AddImage(bar, BarBg, UiSpriteFactory.Bar, Image.Type.Sliced);
            RectTransform fillRect = RectAt(bar, "Fill", 0f, 0f, 451f, 18f);
            Image fill = AddImage(fillRect, Accent, UiSpriteFactory.Bar, Image.Type.Filled);
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Right; // RTL bar grows from the right
            fill.fillAmount = 0f;

            TruckWorkshopMetricRowUI metric = row.gameObject.AddComponent<TruckWorkshopMetricRowUI>();
            SetObject(metric, "metricLabel", label);
            SetObject(metric, "deltaBar", fill);
            // Exact reference palette instead of the older prototype colours.
            SetColor(metric, "beneficialColor", Hex("8ab870"));
            SetColor(metric, "adverseColor", Hex("d9573f"));
            SetColor(metric, "neutralColor", Accent);
            return metric;
        }

        // ---------- primitives ----------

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
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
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
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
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

        private static void SetObject(Object target, string field, Object value)
        {
            SerializedObject data = new SerializedObject(target);
            SerializedProperty property = data.FindProperty(field);
            if (property == null)
                throw new System.InvalidOperationException("Missing serialized field " + field +
                    " on " + target.GetType().Name);
            property.objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(Object target, string field, Object[] values)
        {
            SerializedObject data = new SerializedObject(target);
            SerializedProperty property = data.FindProperty(field);
            if (property == null)
                throw new System.InvalidOperationException("Missing serialized field " + field +
                    " on " + target.GetType().Name);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetStringArray(Object target, string field, string[] values)
        {
            SerializedObject data = new SerializedObject(target);
            SerializedProperty property = data.FindProperty(field);
            if (property == null)
                throw new System.InvalidOperationException("Missing serialized field " + field +
                    " on " + target.GetType().Name);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).stringValue = values[i];
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetColor(Object target, string field, Color value)
        {
            SerializedObject data = new SerializedObject(target);
            SerializedProperty property = data.FindProperty(field);
            if (property == null)
                throw new System.InvalidOperationException("Missing serialized field " + field +
                    " on " + target.GetType().Name);
            property.colorValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
