using HeavyHaulers.Vehicle;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Generates the garage screen and binds it to the existing company and truck services.
    /// </summary>
    public static class CompanyGarageScreenGenerator
    {
        private const string Folder = "Assets/HeavyHaulers/Generated/UI/Garage";
        private const string PrefabPath = Folder + "/CompanyGarageScreen.prefab";

        [MenuItem("Heavy Haulers/UI/Generate Screen 3 - Garage")]
        public static void Generate()
        {
            EnsureFolder("Assets/HeavyHaulers/Generated");
            EnsureFolder("Assets/HeavyHaulers/Generated/UI");
            EnsureFolder(Folder);

            GameObject root = new GameObject("CompanyGarageScreen", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 76;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Image background = CreateImage("Background", root.transform,
                new Color(0.065f, 0.06f, 0.055f, 1f), Vector2.zero, Vector2.one);
            RectTransform panel = CreateRect("GaragePanel", background.transform,
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));
            CreateImageOn(panel, new Color(0.14f, 0.13f, 0.115f, 0.98f));

            Text title = CreateText(panel, "Title", "GARAGE", 40,
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.88f),
                new Vector2(0.95f, 0.98f), Color.white);
            title.color = new Color(0.96f, 0.68f, 0.2f, 1f);

            Text funds = CreateText(panel, "CompanyFunds", "Company funds: —", 22,
                TextAnchor.MiddleLeft, new Vector2(0.08f, 0.80f),
                new Vector2(0.92f, 0.87f), Color.white);
            Text status = CreateText(panel, "Status", "", 17,
                TextAnchor.MiddleCenter, new Vector2(0.08f, 0.18f),
                new Vector2(0.92f, 0.27f), new Color(1f, 0.78f, 0.38f, 1f));

            RectTransform viewport = CreateRect("TruckListViewport", panel,
                new Vector2(0.08f, 0.30f), new Vector2(0.92f, 0.78f));
            viewport.gameObject.AddComponent<RectMask2D>();
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.viewport = viewport;

            RectTransform content = CreateRect("TruckListContent", viewport,
                new Vector2(0f, 1f), new Vector2(1f, 1f));
            VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12f;
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;

            RectTransform templates = CreateRect("Templates", root.transform,
                Vector2.zero, Vector2.zero);
            templates.anchoredPosition = new Vector2(-5000f, -5000f);
            Button rowTemplate = CreateButton(templates, "TruckButtonTemplate",
                "Truck entry", Vector2.zero, Vector2.one);
            rowTemplate.gameObject.AddComponent<LayoutElement>().preferredHeight = 92f;

            Button back = CreateButton(panel, "ReturnToHubButton", "Back to hub",
                new Vector2(0.34f, 0.06f), new Vector2(0.66f, 0.15f));
            CreateButton(panel, "GarageCloseButton", "✕",
                new Vector2(0.06f, 0.90f), new Vector2(0.12f, 0.96f));
            CreateButton(panel, "GarageHomeButton", "Home",
                new Vector2(0.13f, 0.90f), new Vector2(0.24f, 0.96f));

            TruckGarageUI garage = root.AddComponent<TruckGarageUI>();
            SerializedObject garageData = new SerializedObject(garage);
            Set(garageData, "companyFundsText", funds);
            Set(garageData, "statusText", status);
            Set(garageData, "contentRoot", content);
            Set(garageData, "truckButtonPrefab", rowTemplate);
            garageData.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            foreach (Transform existing in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (existing != null && existing.parent == null && existing.gameObject.name == "CompanyGarageScreen")
                    Undo.DestroyObjectImmediate(existing.gameObject);
            }
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Generate Heavy Haulers Garage Screen");

            TruckGarageUI instanceGarage = instance.GetComponent<TruckGarageUI>();
            SerializedObject boundGarage = new SerializedObject(instanceGarage);
            Set(boundGarage, "companySave", Object.FindAnyObjectByType<CompanySaveSystem>(
                FindObjectsInactive.Include));
            Set(boundGarage, "spawnService", Object.FindAnyObjectByType<TruckGarageSpawnService>(
                FindObjectsInactive.Include));
            Set(boundGarage, "offerCatalog", FindGarageOfferCatalog());
            Set(boundGarage, "marketPriceFeed", Object.FindAnyObjectByType<MarketPriceFeedClient>(
                FindObjectsInactive.Include));
            Set(boundGarage, "prefabCatalog", FindTruckPrefabCatalog());
            GameObject spawnPoint = GameObject.Find("GarageSpawnPoint");
            Set(boundGarage, "spawnPoint", spawnPoint != null ? spawnPoint.transform : null);
            boundGarage.ApplyModifiedProperties();

            CompanyCareerScreenRouter router = Object.FindAnyObjectByType<CompanyCareerScreenRouter>();
            if (router == null)
            {
                EditorUtility.DisplayDialog("Heavy Haulers Garage",
                    "The garage screen was generated, but no career router exists. Generate Screen 1 - Main Menu first, then generate the garage again to connect navigation.",
                    "OK");
                Selection.activeGameObject = instance;
                return;
            }

            router.enabled = false;
            SerializedObject routerData = new SerializedObject(router);
            Set(routerData, "garagePanel", instance);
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
            Button[] backButtons = routerData.FindProperty("backToHubButtons") is SerializedProperty backArray
                ? ReadButtons(backArray, back) : new[] { back };
            SetArray(routerData, "backToHubButtons", backButtons);
            routerData.ApplyModifiedProperties();
            router.enabled = true;

            foreach (string navName in new[] { "GarageCloseButton", "GarageHomeButton" })
            {
                Button navButton = null;
                foreach (Transform child in instance.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == navName)
                    {
                        navButton = child.GetComponent<Button>();
                        break;
                    }
                }
                if (navButton != null)
                {
                    UnityEditor.Events.UnityEventTools.AddPersistentListener(
                        navButton.onClick, new UnityEngine.Events.UnityAction(router.ShowHub));
                }
            }
            instance.SetActive(false);

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("EventSystem",
                    typeof(EventSystem), typeof(StandaloneInputModule));
                Undo.RegisterCreatedObjectUndo(eventSystem, "Create UI Event System");
            }

            Selection.activeGameObject = instance;
            if (spawnPoint == null)
                Debug.LogWarning("[Heavy Haulers] Garage UI is connected, but no GarageSpawnPoint exists. Truck switching and purchases remain unavailable until a valid garage spawn point is assigned.", instance);
            else
                Debug.Log("[Heavy Haulers] Garage screen generated and connected at " + PrefabPath, instance);
        }

        private static TruckPrefabCatalog FindTruckPrefabCatalog()
        {
            string[] matches = AssetDatabase.FindAssets("t:TruckPrefabCatalog");
            return matches.Length == 0
                ? null
                : AssetDatabase.LoadAssetAtPath<TruckPrefabCatalog>(
                    AssetDatabase.GUIDToAssetPath(matches[0]));
        }

        private static TruckGarageOfferCatalog FindGarageOfferCatalog()
        {
            string[] matches = AssetDatabase.FindAssets("t:TruckGarageOfferCatalog");
            return matches.Length == 0
                ? null
                : AssetDatabase.LoadAssetAtPath<TruckGarageOfferCatalog>(
                    AssetDatabase.GUIDToAssetPath(matches[0]));
        }

        private static Button[] ReadButtons(SerializedProperty property, Button button)
        {
            int count = property != null ? property.arraySize : 0;
            Button[] result = new Button[count + 1];
            for (int i = 0; i < count; i++)
                result[i] = property.GetArrayElementAtIndex(i).objectReferenceValue as Button;
            result[count] = button;
            return result;
        }

        private static void Set(SerializedObject target, string propertyName, Object value)
        {
            SerializedProperty property = target.FindProperty(propertyName);
            if (property != null)
                property.objectReferenceValue = value;
        }

        private static void SetArray(SerializedObject target, string propertyName, Button[] values)
        {
            SerializedProperty property = target.FindProperty(propertyName);
            if (property == null)
                return;
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            GameObject item = new GameObject(name, typeof(RectTransform));
            item.transform.SetParent(parent, false);
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static Image CreateImage(string name, Transform parent, Color color,
            Vector2 min, Vector2 max)
        {
            return CreateImageOn(CreateRect(name, parent, min, max), color);
        }

        private static Image CreateImageOn(RectTransform rect, Color color)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static Text CreateText(Transform parent, string name, string value, int size,
            TextAnchor alignment, Vector2 min, Vector2 max, Color color)
        {
            RectTransform rect = CreateRect(name, parent, min, max);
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

        private static Button CreateButton(Transform parent, string name, string label,
            Vector2 min, Vector2 max)
        {
            RectTransform rect = CreateRect(name, parent, min, max);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.29f, 0.24f, 0.17f, 1f);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text text = CreateText(rect, "Label", label, 20, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Color.white);
            text.raycastTarget = false;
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
