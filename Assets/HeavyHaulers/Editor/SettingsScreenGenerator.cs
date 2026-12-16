#if UNITY_EDITOR
using HeavyHaulers.Vehicle;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Generates the approved Settings screen and connects it to the existing runtime systems.
    /// </summary>
    public static class SettingsScreenGenerator
    {
        private const string OutputFolder = "Assets/HeavyHaulers/Generated/UI/Settings";
        private const string PrefabPath = OutputFolder + "/SettingsScreen.prefab";
        private static readonly Color Background = new Color(0.09f, 0.10f, 0.12f, 0.98f);
        private static readonly Color Panel = new Color(0.16f, 0.17f, 0.19f, 0.98f);
        private static readonly Color Accent = new Color(0.92f, 0.65f, 0.20f, 1f);
        private static readonly Color TextColor = new Color(0.95f, 0.95f, 0.93f, 1f);

        [MenuItem("Heavy Haulers/UI/Generate Screen 9 - Settings")]
        public static void Generate()
        {
            EnsureFolder("Assets/HeavyHaulers/Generated");
            EnsureFolder("Assets/HeavyHaulers/Generated/UI");
            EnsureFolder(OutputFolder);

            CompanyCareerScreenRouter router = Object.FindAnyObjectByType<CompanyCareerScreenRouter>();
            MobileGraphicsSettings graphics = Object.FindAnyObjectByType<MobileGraphicsSettings>();

            GameObject root = new GameObject("SettingsScreen", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform backdrop = Rect("Backdrop", root.transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            Image backdropImage = backdrop.gameObject.AddComponent<Image>();
            Sprite gradient = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/HeavyHaulers/Generated/UI/Sprites/MainMenuGradient.png");
            backdropImage.sprite = gradient;
            backdropImage.color = gradient != null ? Color.white : Background;

            RectTransform shade = Rect("Shade", backdrop, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            Image shadeImage = shade.gameObject.AddComponent<Image>();
            shadeImage.color = new Color(0.031f, 0.024f, 0.016f, 0.55f);
            shadeImage.raycastTarget = false;

            RectTransform panel = Rect("SettingsPanel", backdrop, new Vector2(0.08f, 0.06f),
                new Vector2(0.92f, 0.94f), Vector2.zero, Vector2.zero);

            Text title = Label(panel, "SettingsTitle", "Settings / الإعدادات", 52,
                new Vector2(0.62f, 0.90f), new Vector2(0.96f, 0.97f), TextAnchor.MiddleRight);
            title.fontStyle = FontStyle.Bold;

            string[] tabLabels = { "عام", "الرسوم", "الصوت", "التحكم" };
            float[] tabX = { 77f, 210f, 360f, 510f };
            for (int i = 0; i < tabLabels.Length; i++)
            {
                Text tab = Label(backdrop, "SettingsTab_" + i, tabLabels[i], 30,
                    new Vector2(0f, 0f), new Vector2(0f, 0f), TextAnchor.MiddleCenter);
                RectTransform tabRect = tab.rectTransform;
                tabRect.anchorMin = new Vector2(0f, 1f);
                tabRect.anchorMax = new Vector2(0f, 1f);
                tabRect.pivot = new Vector2(0.5f, 1f);
                tabRect.anchoredPosition = new Vector2(tabX[i] + 55f, -54f);
                tabRect.sizeDelta = new Vector2(110f, 44f);
                tab.fontStyle = i == 0 ? FontStyle.Bold : FontStyle.Normal;
                tab.color = i == 0 ? TextColor : new Color(0.76f, 0.72f, 0.65f, 1f);
                if (i == 0)
                {
                    RectTransform underline = Rect("TabUnderline", tabRect, new Vector2(0f, 0f),
                        new Vector2(1f, 0f), new Vector2(10f, 0f), new Vector2(-10f, 4f));
                    underline.gameObject.AddComponent<Image>().color = Accent;
                }
            }

            MakeButton(backdrop, "SettingsCloseButton", "✕",
                new Vector2(0.04f, 0.845f), new Vector2(0.075f, 0.885f), Color.gray);
            MakeButton(backdrop, "SettingsHomeButton", "Home / المركز",
                new Vector2(0.08f, 0.845f), new Vector2(0.18f, 0.885f), Color.gray);

            Text languageTitle = Label(panel, "LanguageTitle", "Language / اللغة", 26,
                new Vector2(0.08f, 0.74f), new Vector2(0.92f, 0.84f), TextAnchor.MiddleCenter);
            Button arabic = MakeButton(panel, "Arabic", "العربية", new Vector2(0.25f, 0.64f),
                new Vector2(0.47f, 0.73f), Accent);
            Button english = MakeButton(panel, "English", "English", new Vector2(0.53f, 0.64f),
                new Vector2(0.75f, 0.73f), Accent);

            Label(panel, "GraphicsTitle", "Graphics quality / جودة الرسوم", 26,
                new Vector2(0.08f, 0.50f), new Vector2(0.92f, 0.60f), TextAnchor.MiddleCenter);
            Button low = MakeButton(panel, "Low", "Low / منخفضة", new Vector2(0.08f, 0.40f),
                new Vector2(0.26f, 0.49f), Color.gray);
            Button medium = MakeButton(panel, "Medium", "Medium / متوسطة", new Vector2(0.30f, 0.40f),
                new Vector2(0.48f, 0.49f), Accent);
            Button high = MakeButton(panel, "High", "High / عالية", new Vector2(0.52f, 0.40f),
                new Vector2(0.70f, 0.49f), Color.gray);
            Button ultra = MakeButton(panel, "Ultra", "Ultra / فائقة", new Vector2(0.74f, 0.40f),
                new Vector2(0.92f, 0.49f), Color.gray);

            Label(panel, "SoundTitle", "Volume / الصوت", 19,
                new Vector2(0.04f, 0.29f), new Vector2(0.20f, 0.38f), TextAnchor.MiddleCenter);
            Slider volume = MakeSlider(panel, "MasterVolume", new Vector2(0.20f, 0.31f),
                new Vector2(0.43f, 0.36f));
            Label(panel, "EngineVolumeLabel", "Engine", 13, new Vector2(0.06f, 0.27f),
                new Vector2(0.15f, 0.30f), TextAnchor.MiddleCenter);
            Slider engineVolume = MakeSlider(panel, "EngineVolume", new Vector2(0.15f, 0.275f),
                new Vector2(0.38f, 0.295f));
            Label(panel, "EffectsVolumeLabel", "Effects", 13, new Vector2(0.39f, 0.27f),
                new Vector2(0.49f, 0.30f), TextAnchor.MiddleCenter);
            Slider effectsVolume = MakeSlider(panel, "EffectsVolume", new Vector2(0.49f, 0.275f),
                new Vector2(0.70f, 0.295f));
            Label(panel, "AmbienceVolumeLabel", "World", 13, new Vector2(0.71f, 0.27f),
                new Vector2(0.81f, 0.30f), TextAnchor.MiddleCenter);
            Slider ambienceVolume = MakeSlider(panel, "AmbienceVolume", new Vector2(0.81f, 0.275f),
                new Vector2(0.94f, 0.295f));
            Label(panel, "FrameRateTitle", "FPS", 19,
                new Vector2(0.45f, 0.31f), new Vector2(0.58f, 0.38f), TextAnchor.MiddleCenter);
            Button fps30 = MakeButton(panel, "FPS30", "30", new Vector2(0.59f, 0.31f),
                new Vector2(0.65f, 0.38f), Color.gray);
            Button fps45 = MakeButton(panel, "FPS45", "45", new Vector2(0.66f, 0.31f),
                new Vector2(0.72f, 0.38f), Color.gray);
            Button fps60 = MakeButton(panel, "FPS60", "60", new Vector2(0.73f, 0.31f),
                new Vector2(0.79f, 0.38f), Accent);
            Button fps90 = MakeButton(panel, "FPS90", "90", new Vector2(0.80f, 0.31f),
                new Vector2(0.86f, 0.38f), Color.gray);
            Button fps120 = MakeButton(panel, "FPS120", "120", new Vector2(0.87f, 0.31f),
                new Vector2(0.94f, 0.38f), Color.gray);
            fps30.GetComponentInChildren<Text>().fontSize = 15;
            fps45.GetComponentInChildren<Text>().fontSize = 15;
            fps60.GetComponentInChildren<Text>().fontSize = 15;
            fps90.GetComponentInChildren<Text>().fontSize = 15;
            fps120.GetComponentInChildren<Text>().fontSize = 15;

            Label(panel, "ControlsTitle", "Driving controls / أزرار القيادة", 24,
                new Vector2(0.08f, 0.19f), new Vector2(0.45f, 0.27f), TextAnchor.MiddleCenter);
            Button editLayout = MakeButton(panel, "EditLayout", "Edit button layout / تعديل الأزرار",
                new Vector2(0.48f, 0.18f), new Vector2(0.72f, 0.28f), Accent);
            Button resetLayout = MakeButton(panel, "ResetLayout", "Reset layout / استعادة الافتراضي",
                new Vector2(0.74f, 0.18f), new Vector2(0.92f, 0.28f), Color.gray);

            Text feedback = Label(panel, "Feedback", string.Empty, 18,
                new Vector2(0.12f, 0.10f), new Vector2(0.88f, 0.16f), TextAnchor.MiddleCenter);
            Button back = MakeButton(panel, "Back", "Back / رجوع", new Vector2(0.38f, 0.015f),
                new Vector2(0.62f, 0.09f), Accent);

            SettingsScreenUI settings = root.AddComponent<SettingsScreenUI>();
            if (graphics == null)
                root.AddComponent<MobileGraphicsSettings>();

            SerializedObject settingsData = new SerializedObject(settings);
            Set(settingsData, "arabicButton", arabic);
            Set(settingsData, "englishButton", english);
            Set(settingsData, "lowGraphicsButton", low);
            Set(settingsData, "mediumGraphicsButton", medium);
            Set(settingsData, "highGraphicsButton", high);
            Set(settingsData, "ultraGraphicsButton", ultra);
            Set(settingsData, "fps30Button", fps30);
            Set(settingsData, "fps45Button", fps45);
            Set(settingsData, "fps60Button", fps60);
            Set(settingsData, "fps90Button", fps90);
            Set(settingsData, "fps120Button", fps120);
            Set(settingsData, "masterVolumeSlider", volume);
            Set(settingsData, "engineVolumeSlider", engineVolume);
            Set(settingsData, "effectsVolumeSlider", effectsVolume);
            Set(settingsData, "ambienceVolumeSlider", ambienceVolume);
            Set(settingsData, "editLayoutButton", editLayout);
            Set(settingsData, "resetLayoutButton", resetLayout);
            Set(settingsData, "feedbackLabel", feedback);
            Set(settingsData, "screenRouter", router);

            HudLayoutCustomizer customizer = Object.FindAnyObjectByType<HudLayoutCustomizer>();
            if (customizer != null)
            {
                BuildHudEditor(root.transform, settingsData, settings);
            }
            else
            {
                editLayout.interactable = false;
                resetLayout.interactable = false;
            }
            settingsData.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            foreach (Transform existing in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (existing != null && existing.parent == null && existing.gameObject.name == "SettingsScreen")
                    Undo.DestroyObjectImmediate(existing.gameObject);
            }
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Generate Heavy Haulers Settings Screen");

            HudLayoutCustomizer sceneCustomizer = Object.FindAnyObjectByType<HudLayoutCustomizer>();
            HudLayoutEditorUI generatedEditor = instance.GetComponentInChildren<HudLayoutEditorUI>(true);
            if (sceneCustomizer != null && generatedEditor != null)
            {
                SerializedObject editorRuntimeData = new SerializedObject(generatedEditor);
                Set(editorRuntimeData, "layoutCustomizer", sceneCustomizer);
                editorRuntimeData.ApplyModifiedPropertiesWithoutUndo();
            }

            instance.SetActive(false);

            SettingsScreenUI instanceSettings = instance.GetComponent<SettingsScreenUI>();
            if (instanceSettings != null)
            {
                Button instanceBack = null;
                foreach (Transform child in instance.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == "Back")
                    {
                        instanceBack = child.GetComponent<Button>();
                        break;
                    }
                }
                if (instanceBack != null)
                {
                    UnityEditor.Events.UnityEventTools.AddPersistentListener(
                        instanceBack.onClick, new UnityEngine.Events.UnityAction(instanceSettings.ReturnToPreviousScreen));
                }
                if (router != null)
                {
                    foreach (string navName in new[] { "SettingsCloseButton", "SettingsHomeButton" })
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
                }
            }

            if (router != null)
            {
                SerializedObject routerData = new SerializedObject(router);
                SerializedProperty panelProperty = routerData.FindProperty("settingsPanel");
                if (panelProperty != null)
                    panelProperty.objectReferenceValue = instance;
                SerializedProperty managed = routerData.FindProperty("managedPanels");
                if (managed != null && managed.isArray)
                {
                    int count = managed.arraySize;
                    managed.InsertArrayElementAtIndex(count);
                    managed.GetArrayElementAtIndex(count).objectReferenceValue = instance;
                }
                routerData.ApplyModifiedProperties();
                EditorUtility.SetDirty(router);
            }

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("EventSystem",
                    typeof(EventSystem), typeof(StandaloneInputModule));
                Undo.RegisterCreatedObjectUndo(eventSystem, "Create UI Event System");
            }

            Selection.activeGameObject = instance;
            Debug.Log("[Heavy Haulers] Settings screen generated at " + PrefabPath);
        }

        private static void BuildHudEditor(Transform parent, SerializedObject settingsData,
            SettingsScreenUI settings)
        {
            HudLayoutCustomizer customizer = Object.FindAnyObjectByType<HudLayoutCustomizer>();
            if (customizer == null) return;

            RectTransform editor = Rect("HudLayoutEditorPanel", parent, new Vector2(0.12f, 0.10f),
                new Vector2(0.88f, 0.90f), Vector2.zero, Vector2.zero);
            editor.gameObject.AddComponent<Image>().color = Panel;
            editor.gameObject.SetActive(false);

            Label(editor, "EditorTitle", "Customize driving controls / تعديل أزرار القيادة",
                28, new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.96f), TextAnchor.MiddleCenter);
            Dropdown selector = editor.gameObject.AddComponent<Dropdown>();
            Place(selector.GetComponent<RectTransform>(), new Vector2(0.25f, 0.70f),
                new Vector2(0.75f, 0.80f));
            Slider width = MakeSlider(editor, "ControlWidth", new Vector2(0.18f, 0.58f),
                new Vector2(0.82f, 0.64f));
            Slider height = MakeSlider(editor, "ControlHeight", new Vector2(0.18f, 0.48f),
                new Vector2(0.82f, 0.54f));
            Slider opacity = MakeSlider(editor, "ControlOpacity", new Vector2(0.18f, 0.38f),
                new Vector2(0.82f, 0.44f));
            width.minValue = height.minValue = 48f;
            width.maxValue = height.maxValue = 320f;
            opacity.minValue = 0f;
            opacity.maxValue = 1f;

            Button left = MakeButton(editor, "MoveLeft", "←", new Vector2(0.24f, 0.23f),
                new Vector2(0.34f, 0.33f), Color.gray);
            Button right = MakeButton(editor, "MoveRight", "→", new Vector2(0.44f, 0.23f),
                new Vector2(0.54f, 0.33f), Color.gray);
            Button up = MakeButton(editor, "MoveUp", "↑", new Vector2(0.34f, 0.34f),
                new Vector2(0.44f, 0.44f), Color.gray);
            Button down = MakeButton(editor, "MoveDown", "↓", new Vector2(0.34f, 0.12f),
                new Vector2(0.44f, 0.22f), Color.gray);
            Button save = MakeButton(editor, "SaveLayout", "Save / حفظ", new Vector2(0.58f, 0.23f),
                new Vector2(0.74f, 0.33f), Accent);
            Button reset = MakeButton(editor, "ResetEditorLayout", "Reset / افتراضي",
                new Vector2(0.76f, 0.23f), new Vector2(0.92f, 0.33f), Color.gray);
            Button finish = MakeButton(editor, "FinishLayout", "Finish / إنهاء",
                new Vector2(0.58f, 0.10f), new Vector2(0.82f, 0.20f), Accent);
            Text feedback = Label(editor, "EditorFeedback", string.Empty, 17,
                new Vector2(0.08f, 0.02f), new Vector2(0.92f, 0.09f), TextAnchor.MiddleCenter);

            HudLayoutEditorUI editorUI = editor.gameObject.AddComponent<HudLayoutEditorUI>();
            SerializedObject editorData = new SerializedObject(editorUI);
            Set(editorData, "controlSelector", selector);
            Set(editorData, "widthSlider", width);
            Set(editorData, "heightSlider", height);
            Set(editorData, "opacitySlider", opacity);
            Set(editorData, "moveLeftButton", left);
            Set(editorData, "moveRightButton", right);
            Set(editorData, "moveUpButton", up);
            Set(editorData, "moveDownButton", down);
            Set(editorData, "saveButton", save);
            Set(editorData, "resetButton", reset);
            Set(editorData, "editModeLabel", feedback);
            Set(editorData, "feedbackLabel", feedback);
            editorData.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject settingsObject = new SerializedObject(settings);
            Set(settingsObject, "hudLayoutEditor", editorUI);
            Set(settingsObject, "hudLayoutEditorPanel", editor.gameObject);
            Set(settingsObject, "closeLayoutButton", finish);
            settingsObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(SerializedObject data, string propertyName, Object value)
        {
            SerializedProperty property = data.FindProperty(propertyName);
            if (property != null)
                property.objectReferenceValue = value;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return rect;
        }

        private static void Place(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Text Label(Transform parent, string name, string value, int size,
            Vector2 min, Vector2 max, TextAnchor alignment)
        {
            RectTransform rect = Rect(name, parent, min, max, Vector2.zero, Vector2.zero);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = TextColor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static Button MakeButton(Transform parent, string name, string value,
            Vector2 min, Vector2 max, Color color)
        {
            RectTransform rect = Rect(name, parent, min, max, Vector2.zero, Vector2.zero);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/HeavyHaulers/Generated/UI/Sprites/Chamfer16.png");
            image.type = Image.Type.Sliced;
            image.color = color == Accent
                ? new Color(0.941f, 0.659f, 0.18f, 1f)
                : new Color(1f, 1f, 1f, 0.14f);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text label = Label(rect, "Label", value, 26, Vector2.zero, Vector2.one,
                TextAnchor.MiddleCenter);
            label.color = Color.white;
            return button;
        }

        private static Slider MakeSlider(Transform parent, string name, Vector2 min, Vector2 max)
        {
            RectTransform root = Rect(name, parent, min, max, Vector2.zero, Vector2.zero);
            Image background = root.gameObject.AddComponent<Image>();
            background.color = new Color(0.28f, 0.29f, 0.31f, 1f);
            Slider slider = root.gameObject.AddComponent<Slider>();
            RectTransform fillArea = Rect("FillArea", root, new Vector2(0f, 0.15f),
                new Vector2(1f, 0.85f), new Vector2(8f, 0f), new Vector2(-8f, 0f));
            RectTransform fill = Rect("Fill", fillArea, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            Image fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = Accent;
            RectTransform handleArea = Rect("HandleArea", root, Vector2.zero, Vector2.one,
                new Vector2(8f, 0f), new Vector2(-8f, 0f));
            RectTransform handle = Rect("Handle", handleArea, new Vector2(0f, 0.1f),
                new Vector2(0f, 0.9f), new Vector2(-10f, 0f), new Vector2(10f, 0f));
            Image handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = TextColor;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int split = path.LastIndexOf('/');
            string parent = path.Substring(0, split);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(split + 1));
        }
    }
}
#endif
