using HeavyHaulers.Vehicle;
using HeavyHaulers.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Generates the contextual loading screen and binds it to an existing material station.
    /// </summary>
    public static class CompanyLoadingScreenGenerator
    {
        private const string Folder = "Assets/HeavyHaulers/Generated/UI/Loading";
        private const string PrefabPath = Folder + "/CompanyLoadingScreen.prefab";
        private const string AudioRoot = "Assets/HeavyHaulers/Audio/Runtime/";

        [MenuItem("Heavy Haulers/UI/Generate Screen 6 - Material Loading")]
        public static void Generate()
        {
            EnsureFolder("Assets/HeavyHaulers/Generated");
            EnsureFolder("Assets/HeavyHaulers/Generated/UI");
            EnsureFolder(Folder);

            GameObject root = new GameObject("CompanyLoadingScreen", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform panel = CreateRect("LoadingPanel", root.transform,
                new Vector2(0.12f, 0.12f), new Vector2(0.88f, 0.88f));
            Image panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.color = new Color(0.12f, 0.115f, 0.10f, 0.97f);

            Text title = CreateText(panel, "Title", "MATERIAL LOADING", 38,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.84f),
                new Vector2(0.94f, 0.97f), Color.white);
            title.color = new Color(0.96f, 0.68f, 0.2f, 1f);

            Text material = CreateText(panel, "MaterialStatus",
                "Loading station status", 23, TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.68f), new Vector2(0.92f, 0.83f), Color.white);
            Text capacity = CreateText(panel, "TruckCapacity",
                "Truck capacity", 20, TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.54f), new Vector2(0.92f, 0.67f), Color.white);
            Slider volume = CreateSlider(panel, "RequestedVolume",
                new Vector2(0.14f, 0.39f), new Vector2(0.86f, 0.48f));
            Text requested = CreateText(panel, "RequestedVolumeLabel",
                "Requested: 0.00 m3", 20, TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.29f), new Vector2(0.92f, 0.38f), Color.white);
            Text feedback = CreateText(panel, "Feedback", "", 18,
                TextAnchor.MiddleCenter, new Vector2(0.08f, 0.20f),
                new Vector2(0.92f, 0.28f), new Color(1f, 0.78f, 0.38f, 1f));
            Button load = CreateButton(panel, "LoadMaterialButton", "Load selected volume",
                new Vector2(0.27f, 0.07f), new Vector2(0.73f, 0.18f));
            Button close = CreateButton(panel, "CloseLoadingButton", "CLOSE",
                new Vector2(0.78f, 0.86f), new Vector2(0.94f, 0.97f));

            MaterialLoadingStationUI loadingUI = panel.gameObject.AddComponent<MaterialLoadingStationUI>();
            SerializedObject uiData = new SerializedObject(loadingUI);
            Set(uiData, "requestedVolumeSlider", volume);
            Set(uiData, "loadButton", load);
            Set(uiData, "materialStatusText", material);
            Set(uiData, "truckCapacityText", capacity);
            Set(uiData, "requestedVolumeText", requested);
            Set(uiData, "feedbackText", feedback);
            Set(uiData, "loadingLoopClip", AssetDatabase.LoadAssetAtPath<AudioClip>(AudioRoot + "Mechanical/machine_loop.ogg"));
            Set(uiData, "loadingCompleteClip", AssetDatabase.LoadAssetAtPath<AudioClip>(AudioRoot + "UI/loading_complete.wav"));
            uiData.ApplyModifiedPropertiesWithoutUndo();

            MaterialLoadingScreenRuntimeBinder binder =
                root.AddComponent<MaterialLoadingScreenRuntimeBinder>();
            SerializedObject binderData = new SerializedObject(binder);
            Set(binderData, "loadingUI", loadingUI);
            Set(binderData, "loadingPanel", panel.gameObject);
            Set(binderData, "closeButton", close);
            binderData.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Generate Heavy Haulers Material Loading Screen");

            MaterialLoadingScreenRuntimeBinder instanceBinder =
                instance.GetComponent<MaterialLoadingScreenRuntimeBinder>();
            SerializedObject instanceData = new SerializedObject(instanceBinder);
            Set(instanceData, "station", Object.FindAnyObjectByType<MaterialLoadingStation>(
                FindObjectsInactive.Include));
            Set(instanceData, "garageSpawnService", Object.FindAnyObjectByType<TruckGarageSpawnService>(
                FindObjectsInactive.Include));
            Set(instanceData, "screenRouter", Object.FindAnyObjectByType<CompanyCareerScreenRouter>(
                FindObjectsInactive.Include));
            instanceData.ApplyModifiedProperties();

            MaterialLoadingStationUI instanceLoadingUI =
                instance.GetComponentInChildren<MaterialLoadingStationUI>(true);
            if (instanceLoadingUI != null)
            {
                SerializedObject loadingUiData = new SerializedObject(instanceLoadingUI);
                Set(loadingUiData, "navigationTracker", Object.FindAnyObjectByType<RoadNavigationTracker>(
                    FindObjectsInactive.Include));
                Set(loadingUiData, "deliveryNavigationCatalog",
                    AssetDatabase.LoadAssetAtPath<RoadNetworkCatalog>(
                        "Assets/HeavyHaulers/Generated/MVP/AtbaraDeliveryRoadNetwork.asset"));
                loadingUiData.ApplyModifiedProperties();
            }

            instance.transform.SetAsLastSibling();
            instance.SetActive(true);
            instance.transform.Find("LoadingPanel").gameObject.SetActive(false);

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("EventSystem",
                    typeof(EventSystem), typeof(StandaloneInputModule));
                Undo.RegisterCreatedObjectUndo(eventSystem, "Create UI Event System");
            }

            Selection.activeGameObject = instance;
            if (Object.FindAnyObjectByType<MaterialLoadingStation>(
                FindObjectsInactive.Include) == null)
                Debug.LogWarning("[Heavy Haulers] Loading UI generated, but this scene has no MaterialLoadingStation to bind. The panel will remain hidden until a station is assigned.", instance);
            else
                Debug.Log("[Heavy Haulers] Contextual material loading screen generated at " + PrefabPath, instance);
        }

        private static void Set(SerializedObject target, string propertyName, Object value)
        {
            SerializedProperty property = target.FindProperty(propertyName);
            if (property != null)
                property.objectReferenceValue = value;
        }

        private static RectTransform CreateRect(string name, Transform parent,
            Vector2 min, Vector2 max)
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

        private static Slider CreateSlider(Transform parent, string name,
            Vector2 min, Vector2 max)
        {
            RectTransform rect = CreateRect(name, parent, min, max);
            Slider slider = rect.gameObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            RectTransform track = CreateRect("Track", rect, Vector2.zero, Vector2.one);
            Image trackImage = track.gameObject.AddComponent<Image>();
            trackImage.color = new Color(0.28f, 0.26f, 0.22f, 1f);
            slider.targetGraphic = trackImage;

            RectTransform fillArea = CreateRect("Fill Area", rect,
                new Vector2(0.02f, 0.25f), new Vector2(0.98f, 0.75f));
            RectTransform fill = CreateRect("Fill", fillArea, Vector2.zero, Vector2.one);
            Image fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = new Color(0.91f, 0.61f, 0.17f, 1f);
            slider.fillRect = fill;

            RectTransform handleArea = CreateRect("Handle Slide Area", rect,
                new Vector2(0.02f, 0f), new Vector2(0.98f, 1f));
            RectTransform handle = CreateRect("Handle", handleArea,
                new Vector2(0.48f, 0.1f), new Vector2(0.52f, 0.9f));
            Image handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = Color.white;
            slider.handleRect = handle;
            return slider;
        }

        private static Button CreateButton(Transform parent, string name, string label,
            Vector2 min, Vector2 max)
        {
            RectTransform rect = CreateRect(name, parent, min, max);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.29f, 0.24f, 0.17f, 1f);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text text = CreateText(rect, "Label", label, 22, TextAnchor.MiddleCenter,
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
