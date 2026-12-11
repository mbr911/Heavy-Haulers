using System.Collections.Generic;
using HeavyHaulers.Vehicle;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Generates the approved screen 4 workshop UI prefab and wires the existing workshop components.
    /// </summary>
    public static class WorkshopScreenGenerator
    {
        private const string OutputFolder = "Assets/HeavyHaulers/Generated/UI/Workshop";
        private const string PrefabPath = OutputFolder + "/WorkshopScreen.prefab";
        private static readonly Color Background = new Color(0.12f, 0.11f, 0.10f, 0.98f);
        private static readonly Color Panel = new Color(0.19f, 0.17f, 0.15f, 0.96f);
        private static readonly Color Border = new Color(0.36f, 0.32f, 0.27f, 1f);
        private static readonly Color Amber = new Color(0.94f, 0.66f, 0.18f, 1f);
        private static readonly Color TextColor = new Color(0.95f, 0.92f, 0.86f, 1f);
        private static readonly Color Muted = new Color(0.68f, 0.63f, 0.55f, 1f);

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
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform background = CreateRect("Background", root.transform,
                new Vector2(0f, 0f), Vector2.one, Vector2.zero, Vector2.zero);
            AddImage(background, Background);

            RectTransform header = CreateRect("Header", background,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -112f), new Vector2(-24f, -20f));
            AddImage(header, Panel);
            Text title = CreateText(header, "WorkshopTitle", "workshop.screen.title",
                40, TextAnchor.MiddleRight, TextColor);
            Stretch(title.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(18f, 0f), new Vector2(-190f, 0f));
            Button closeButton = CreateButton(header, "CloseButton", "workshop.screen.close", 24);
            Anchor(closeButton.GetComponent<RectTransform>(), new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f), new Vector2(18f, -27f), new Vector2(170f, 27f));

            RectTransform body = CreateRect("Body", background,
                Vector2.zero, Vector2.one, new Vector2(24f, 24f), new Vector2(-24f, -132f));
            HorizontalLayoutGroup bodyLayout = body.gameObject.AddComponent<HorizontalLayoutGroup>();
            bodyLayout.spacing = 16f;
            bodyLayout.padding = new RectOffset(0, 0, 0, 0);
            bodyLayout.childControlWidth = true;
            bodyLayout.childControlHeight = true;
            bodyLayout.childForceExpandWidth = false;
            bodyLayout.childForceExpandHeight = true;

            RectTransform categories = CreatePanel("Categories", body, 250f);
            VerticalLayoutGroup categoryLayout = categories.gameObject.AddComponent<VerticalLayoutGroup>();
            ConfigureVertical(categoryLayout, 12);
            Text categoriesTitle = CreateText(categories, "CategoriesTitle", "workshop.screen.categories", 24,
                TextAnchor.MiddleRight, TextColor, 62f);
            Button[] categoryButtons = new Button[4];
            string[] categoryKeys =
            {
                "workshop.screen.category.engine",
                "workshop.screen.category.gearbox",
                "workshop.screen.category.axle",
                "workshop.screen.category.final_drive"
            };
            for (int i = 0; i < categoryButtons.Length; i++)
            {
                categoryButtons[i] = CreateButton(categories, "Category_" + i, categoryKeys[i], 22);
                categoryButtons[i].GetComponent<LayoutElement>().preferredHeight = 76f;
            }

            RectTransform centre = CreatePanel("PartSelection", body, 790f);
            LayoutElement centreElement = centre.gameObject.AddComponent<LayoutElement>();
            centreElement.flexibleWidth = 1f;
            VerticalLayoutGroup centreLayout = centre.gameObject.AddComponent<VerticalLayoutGroup>();
            ConfigureVertical(centreLayout, 12);

            RectTransform preview = CreatePanel("TruckPreview", centre, -1f);
            preview.gameObject.AddComponent<LayoutElement>().preferredHeight = 350f;
            VerticalLayoutGroup previewLayout = preview.gameObject.AddComponent<VerticalLayoutGroup>();
            ConfigureVertical(previewLayout, 6);
            CreateText(preview, "TruckName", "workshop.screen.truck_name", 30,
                TextAnchor.MiddleCenter, TextColor, 58f);
            Text previewNote = CreateText(preview, "TruckPreviewNote", "workshop.screen.preview_note",
                19, TextAnchor.MiddleCenter, Muted, 42f);
            Text factoryReference = CreateText(preview, "FactoryReference", "workshop.screen.factory_reference", 16,
                TextAnchor.MiddleCenter, Muted, 34f);
            CreateTruckSketch(preview);

            RectTransform listPanel = CreatePanel("PartsListPanel", centre, -1f);
            LayoutElement listElement = listPanel.gameObject.AddComponent<LayoutElement>();
            listElement.flexibleHeight = 1f;
            VerticalLayoutGroup listLayout = listPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            ConfigureVertical(listLayout, 10);
            Text partsListTitle = CreateText(listPanel, "PartsListTitle", "workshop.screen.options", 24,
                TextAnchor.MiddleRight, TextColor, 54f);
            RectTransform viewport = CreateRect("PartsViewport", listPanel,
                Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -64f));
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            ScrollRect scroll = listPanel.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            RectTransform content = CreateRect("PartsContent", viewport,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 0f));
            VerticalLayoutGroup contentLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            ConfigureVertical(contentLayout, 8);
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;

            RectTransform comparison = CreatePanel("Comparison", body, 690f);
            VerticalLayoutGroup comparisonLayout = comparison.gameObject.AddComponent<VerticalLayoutGroup>();
            ConfigureVertical(comparisonLayout, 10);
            Text comparisonTitle = CreateText(comparison, "ComparisonTitle", "workshop.screen.comparison", 28,
                TextAnchor.MiddleRight, TextColor, 58f);
            Text partTitle = CreateText(comparison, "PartTitle", "workshop.screen.select_part",
                23, TextAnchor.MiddleRight, Amber, 56f);
            Text partDetails = CreateText(comparison, "PartDetails", "workshop.screen.select_part_hint",
                17, TextAnchor.UpperRight, TextColor, 150f);
            RectTransform metricViewport = CreateRect("MetricViewport", comparison,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            metricViewport.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            VerticalLayoutGroup metricLayout = metricViewport.gameObject.AddComponent<VerticalLayoutGroup>();
            ConfigureVertical(metricLayout, 8);
            Text status = CreateText(comparison, "Status", "workshop.screen.not_in_workshop",
                16, TextAnchor.MiddleRight, Muted, 62f);
            RectTransform actions = CreateRect("Actions", comparison,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            actions.gameObject.AddComponent<LayoutElement>().preferredHeight = 76f;
            HorizontalLayoutGroup actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 10f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;
            actionLayout.childForceExpandHeight = true;
            Button applyButton = CreateButton(actions, "ApplyButton", "workshop.screen.apply", 19);
            Button removeButton = CreateButton(actions, "RemoveButton", "workshop.screen.remove", 19);
            Button restoreButton = CreateButton(actions, "RestoreDefaultButton", "workshop.screen.restore_default", 19);

            RectTransform templates = CreateRect("Templates", root.transform,
                Vector2.zero, Vector2.zero, new Vector2(-5000f, -5000f), new Vector2(-4600f, -4600f));
            Button partButtonPrefab = CreateButton(templates, "PartButtonTemplate", "Available", 18);
            partButtonPrefab.GetComponent<LayoutElement>().preferredHeight = 72f;
            TruckWorkshopMetricRowUI metricRowPrefab = CreateMetricRow(templates);

            TruckWorkshopComparisonPanel comparisonPanel =
                comparison.gameObject.AddComponent<TruckWorkshopComparisonPanel>();
            TruckWorkshopPartListUI partList =
                listPanel.gameObject.AddComponent<TruckWorkshopPartListUI>();
            WorkshopScreenController controller = root.AddComponent<WorkshopScreenController>();

            SetObject(comparisonPanel, "rowsRoot", metricViewport);
            SetObject(comparisonPanel, "metricRowPrefab", metricRowPrefab);
            SetObject(comparisonPanel, "partTitle", partTitle);
            SetObject(comparisonPanel, "partDetails", partDetails);
            SetObject(comparisonPanel, "statusText", status);
            SetObject(comparisonPanel, "installButton", applyButton);
            SetObject(comparisonPanel, "removeButton", removeButton);

            SetObject(controller, "partList", partList);
            SetObject(controller, "comparisonPanel", comparisonPanel);
            SetObject(controller, "closeButton", closeButton);
            SetObject(controller, "restoreDefaultButton", restoreButton);
            SetObject(controller, "partRowsRoot", content);
            SetObject(controller, "partButtonPrefab", partButtonPrefab);
            SetObject(controller, "statusText", status);
            SetArray(controller, "categoryButtons", categoryButtons);
            SetArray(controller, "localizedTexts", new[]
            {
                title, closeButton.GetComponentInChildren<Text>(), categoriesTitle,
                categoryButtons[0].GetComponentInChildren<Text>(), categoryButtons[1].GetComponentInChildren<Text>(),
                categoryButtons[2].GetComponentInChildren<Text>(), categoryButtons[3].GetComponentInChildren<Text>(),
                preview.GetComponentInChildren<Text>(), previewNote, factoryReference, partsListTitle,
                comparisonTitle, partTitle, partDetails, applyButton.GetComponentInChildren<Text>(),
                removeButton.GetComponentInChildren<Text>(), restoreButton.GetComponentInChildren<Text>()
            });
            SetStringArray(controller, "localizationKeys", new[]
            {
                "workshop.screen.title", "workshop.screen.close", "workshop.screen.categories",
                categoryKeys[0], categoryKeys[1], categoryKeys[2], categoryKeys[3],
                "workshop.screen.truck_name", "workshop.screen.preview_note",
                "workshop.screen.factory_reference", "workshop.screen.options",
                "workshop.screen.comparison", "workshop.screen.select_part",
                "workshop.screen.select_part_hint", "workshop.screen.apply", "workshop.screen.remove",
                "workshop.screen.restore_default"
            });

            SetObject(partList, "contentRoot", content);
            SetObject(partList, "partButtonPrefab", partButtonPrefab);
            SetObject(partList, "comparisonPanel", comparisonPanel);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Generate Heavy Haulers Workshop Screen");

            // The workshop UI must never cover gameplay when the scene starts.
            // Only the physical workshop trigger is allowed to open it.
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
                    "[Heavy Haulers] Screen 4 was generated inactive because this scene has no TruckWorkshopZone. " +
                    "Add/assign a physical workshop trigger before testing installation.", instance);
            }

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("EventSystem",
                    typeof(EventSystem), typeof(StandaloneInputModule));
                Undo.RegisterCreatedObjectUndo(eventSystem, "Create UI Event System");
            }
            Selection.activeGameObject = instance;
            Debug.Log("[Heavy Haulers] Screen 4 workshop prefab generated and added to the open scene at " + PrefabPath);
        }

        private static void CreateTruckSketch(Transform parent)
        {
            RectTransform sketch = CreateRect("DAF1600F218Sketch", parent,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            sketch.gameObject.AddComponent<LayoutElement>().preferredHeight = 130f;

            Color truckColor = new Color(0.78f, 0.70f, 0.55f, 1f);
            Color dark = new Color(0.10f, 0.10f, 0.09f, 1f);
            CreateShape(sketch, "Chassis", new Vector2(0.53f, 0.36f), new Vector2(660f, 10f), dark);
            CreateShape(sketch, "DumpBody", new Vector2(0.65f, 0.61f), new Vector2(420f, 46f), truckColor);
            CreateShape(sketch, "Cab", new Vector2(0.24f, 0.59f), new Vector2(150f, 66f), truckColor);
            CreateShape(sketch, "CabRoof", new Vector2(0.22f, 0.84f), new Vector2(88f, 20f), truckColor);
            CreateShape(sketch, "FrontBumper", new Vector2(0.13f, 0.34f), new Vector2(42f, 12f), dark);
            CreateOverlayText(sketch, "FrontWheel", "●", new Vector2(0.20f, 0.16f), new Vector2(54f, 54f), 54, dark);
            CreateOverlayText(sketch, "RearWheelA", "●", new Vector2(0.64f, 0.16f), new Vector2(54f, 54f), 54, dark);
            CreateOverlayText(sketch, "RearWheelB", "●", new Vector2(0.78f, 0.16f), new Vector2(54f, 54f), 54, dark);
            CreatePin(sketch, "EnginePin", "1", new Vector2(0.24f, 0.76f));
            CreatePin(sketch, "GearboxPin", "2", new Vector2(0.42f, 0.43f));
            CreatePin(sketch, "AxlePin", "3", new Vector2(0.68f, 0.43f));
            CreatePin(sketch, "FinalDrivePin", "4", new Vector2(0.82f, 0.72f));
        }

        private static void CreateShape(Transform parent, string name, Vector2 anchor,
            Vector2 size, Color color)
        {
            RectTransform rect = CreateRect(name, parent, anchor, anchor, Vector2.zero, Vector2.zero);
            rect.sizeDelta = size;
            Image image = AddImage(rect, color);
            image.raycastTarget = false;
        }

        private static void CreateOverlayText(Transform parent, string name, string value,
            Vector2 anchor, Vector2 size, int fontSize, Color color)
        {
            RectTransform rect = CreateRect(name, parent, anchor, anchor, Vector2.zero, Vector2.zero);
            rect.sizeDelta = size;
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.text = value;
            text.raycastTarget = false;
        }

        private static void CreatePin(Transform parent, string name, string number, Vector2 anchor)
        {
            RectTransform pin = CreateRect(name, parent, anchor, anchor, Vector2.zero, Vector2.zero);
            pin.sizeDelta = new Vector2(38f, 38f);
            Image image = AddImage(pin, Amber);
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            CreateOverlayText(pin, "Number", number, new Vector2(0.5f, 0.5f),
                new Vector2(38f, 38f), 18, new Color(0.15f, 0.12f, 0.08f, 1f));
        }

        private static TruckWorkshopMetricRowUI CreateMetricRow(Transform parent)
        {
            RectTransform row = CreateRect("MetricRowTemplate", parent,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
            Text label = CreateText(row, "MetricLabel", "Engine", 15, TextAnchor.MiddleRight, TextColor);
            Text beforeAfter = CreateText(row, "BeforeAfter", "— → —", 15, TextAnchor.MiddleCenter, TextColor);
            Text delta = CreateText(row, "Delta", "—", 15, TextAnchor.MiddleCenter, Amber);
            Text interpretation = CreateText(row, "Interpretation", "", 13, TextAnchor.MiddleRight, Muted);
            GameObject barObject = new GameObject("DeltaBar", typeof(RectTransform), typeof(Image));
            barObject.transform.SetParent(row, false);
            Image bar = barObject.GetComponent<Image>();
            bar.type = Image.Type.Filled;
            bar.fillMethod = Image.FillMethod.Horizontal;
            TruckWorkshopMetricRowUI metric = row.gameObject.AddComponent<TruckWorkshopMetricRowUI>();
            SetObject(metric, "metricLabel", label);
            SetObject(metric, "beforeAfterLabel", beforeAfter);
            SetObject(metric, "deltaLabel", delta);
            SetObject(metric, "interpretationText", interpretation);
            SetObject(metric, "deltaBar", bar);
            return metric;
        }

        private static RectTransform CreatePanel(string name, Transform parent, float preferredWidth)
        {
            RectTransform rect = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            AddImage(rect, Panel);
            if (preferredWidth > 0f)
                rect.gameObject.AddComponent<LayoutElement>().preferredWidth = preferredWidth;
            return rect;
        }

        private static Button CreateButton(Transform parent, string name, string key, int fontSize)
        {
            RectTransform rect = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image image = AddImage(rect, new Color(0.22f, 0.20f, 0.17f, 1f));
            image.raycastTarget = true;
            rect.gameObject.AddComponent<LayoutElement>();
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.22f, 0.20f, 0.17f, 1f);
            colors.highlightedColor = new Color(0.31f, 0.28f, 0.22f, 1f);
            colors.selectedColor = Amber;
            colors.pressedColor = Amber;
            button.colors = colors;
            CreateText(rect, "Label", key, fontSize, TextAnchor.MiddleCenter, TextColor);
            return button;
        }

        private static Text CreateText(Transform parent, string name, string initialText,
            int size, TextAnchor alignment, Color color, float preferredHeight = -1f)
        {
            RectTransform rect = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.text = initialText;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.supportRichText = false;
            if (preferredHeight > 0f)
                rect.gameObject.AddComponent<LayoutElement>().preferredHeight = preferredHeight;
            return text;
        }

        private static RectTransform CreateRect(string name, Transform parent,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return rect;
        }

        private static Image AddImage(RectTransform rect, Color color)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static void ConfigureVertical(VerticalLayoutGroup layout, int spacing)
        {
            layout.spacing = spacing;
            layout.padding = new RectOffset(14, 14, 14, 14);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            Stretch(rect, min, max, offsetMin, offsetMax);
        }

        private static void SetObject(Object target, string propertyName, Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray<T>(Object target, string propertyName, T[] values) where T : Object
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetStringArray(Object target, string propertyName, string[] values)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).stringValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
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
