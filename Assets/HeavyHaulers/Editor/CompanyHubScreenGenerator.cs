using HeavyHaulers.Vehicle;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Generates the company hub and connects it to the existing career services and screen router.
    /// </summary>
    public static class CompanyHubScreenGenerator
    {
        private const string Folder = "Assets/HeavyHaulers/Generated/UI/Hub";
        private const string PrefabPath = Folder + "/CompanyHubScreen.prefab";

        [MenuItem("Heavy Haulers/UI/Generate Screen 2 - Company Hub")]
        public static void Generate()
        {
            EnsureFolder("Assets/HeavyHaulers/Generated");
            EnsureFolder("Assets/HeavyHaulers/Generated/UI");
            EnsureFolder(Folder);

            GameObject root = new GameObject("CompanyHubScreen", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 70;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Image background = CreateImage("Background", root.transform,
                new Color(0.065f, 0.06f, 0.055f, 1f), Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            RectTransform content = CreateRect("Content", background.transform,
                new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f),
                Vector2.zero, Vector2.zero);
            Image card = CreateImage("HubPanel", content,
                new Color(0.14f, 0.13f, 0.115f, 0.98f), Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);

            Text title = CreateText(card.transform, "Title", "COMPANY HUB", 42,
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.84f),
                new Vector2(0.95f, 0.98f), Color.white);
            title.color = new Color(0.96f, 0.68f, 0.2f, 1f);

            RectTransform summary = CreateRect("CompanySummary", card.transform,
                new Vector2(0.06f, 0.59f), new Vector2(0.94f, 0.82f),
                Vector2.zero, Vector2.zero);
            VerticalLayoutGroup summaryLayout = summary.gameObject.AddComponent<VerticalLayoutGroup>();
            summaryLayout.spacing = 8f;
            summaryLayout.padding = new RectOffset(18, 18, 12, 12);
            summaryLayout.childControlWidth = true;
            summaryLayout.childControlHeight = true;
            summaryLayout.childForceExpandWidth = true;
            summaryLayout.childForceExpandHeight = true;

            Text funds = CreateText(summary, "CompanyFunds", "Company funds: —", 22,
                TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Color.white);
            Text truck = CreateText(summary, "ActiveTruck", "Active truck: —", 20,
                TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Color.white);
            Text fuel = CreateText(summary, "Fuel", "Fuel: —", 18,
                TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Color.white);
            Text wear = CreateText(summary, "Wear", "Vehicle condition: —", 18,
                TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Color.white);
            Text contract = CreateText(summary, "ActiveContract", "Active contract: —", 18,
                TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Color.white);
            Text feedback = CreateText(card.transform, "Feedback", "", 16,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.49f),
                new Vector2(0.94f, 0.57f), new Color(1f, 0.78f, 0.38f, 1f));

            RectTransform actions = CreateRect("HubActions", card.transform,
                new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.46f),
                Vector2.zero, Vector2.zero);
            GridLayoutGroup grid = actions.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.cellSize = new Vector2(560f, 112f);
            grid.spacing = new Vector2(24f, 20f);
            grid.childAlignment = TextAnchor.MiddleCenter;

            Button workshop = CreateButton(actions, "WorkshopButton", "Workshop");
            Button customize = CreateButton(actions, "CustomizationButton", "Truck customization");
            Button contracts = CreateButton(actions, "ContractsButton", "Contracts");
            Button garage = CreateButton(actions, "GarageButton", "Garage");
            Button drive = CreateButton(actions, "StartDrivingButton", "Start driving");
            Button refresh = CreateButton(actions, "RefreshButton", "Refresh");

            CompanyHubDashboardUI dashboard = root.AddComponent<CompanyHubDashboardUI>();
            SerializedObject data = new SerializedObject(dashboard);
            Set(data, "companyFundsText", funds);
            Set(data, "activeTruckText", truck);
            Set(data, "fuelText", fuel);
            Set(data, "wearText", wear);
            Set(data, "activeContractText", contract);
            Set(data, "feedbackText", feedback);
            Set(data, "workshopButton", workshop);
            Set(data, "truckCustomizationButton", customize);
            Set(data, "contractsButton", contracts);
            Set(data, "garageButton", garage);
            Set(data, "startDrivingButton", drive);
            Set(data, "refreshButton", refresh);
            data.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Generate Heavy Haulers Company Hub");

            CompanyCareerScreenRouter router = Object.FindAnyObjectByType<CompanyCareerScreenRouter>();
            if (router == null)
            {
                EditorUtility.DisplayDialog("Heavy Haulers Company Hub",
                    "The hub screen was generated, but no CompanyCareerScreenRouter exists. Generate Screen 1 - Main Menu first, then generate the hub again to connect navigation.",
                    "OK");
                Selection.activeGameObject = instance;
                return;
            }

            router.enabled = false;
            SerializedObject routerData = new SerializedObject(router);
            Set(routerData, "hubDashboard", instance.GetComponent<CompanyHubDashboardUI>());
            Set(routerData, "hubPanel", instance);
            Set(routerData, "feedbackText", feedback);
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
            Debug.Log("[Heavy Haulers] Company hub screen generated and connected to the career router at " + PrefabPath, instance);
        }

        private static void Set(SerializedObject target, string propertyName, Object value)
        {
            SerializedProperty property = target.FindProperty(propertyName);
            if (property != null)
                property.objectReferenceValue = value;
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 min,
            Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject item = new GameObject(name, typeof(RectTransform));
            item.transform.SetParent(parent, false);
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return rect;
        }

        private static Image CreateImage(string name, Transform parent, Color color,
            Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rect = CreateRect(name, parent, min, max, offsetMin, offsetMax);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static Text CreateText(Transform parent, string name, string value, int size,
            TextAnchor alignment, Vector2 min, Vector2 max, Color color)
        {
            RectTransform rect = CreateRect(name, parent, min, max, Vector2.zero, Vector2.zero);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.text = value;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label)
        {
            RectTransform rect = CreateRect(name, parent, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.29f, 0.24f, 0.17f, 1f);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            CreateText(rect, "Label", label, 22, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Color.white);
            return button;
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
