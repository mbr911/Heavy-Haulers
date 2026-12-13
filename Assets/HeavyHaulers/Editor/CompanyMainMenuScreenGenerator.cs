using HeavyHaulers.Vehicle;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Generates the main-menu screen and connects it to the existing career navigation.
    /// </summary>
    public static class CompanyMainMenuScreenGenerator
    {
        private const string Folder = "Assets/HeavyHaulers/Generated/UI/MainMenu";
        private const string PrefabPath = Folder + "/MainMenuScreen.prefab";

        [MenuItem("Heavy Haulers/UI/Generate Screen 1 - Main Menu")]
        public static void Generate()
        {
            EnsureFolder("Assets/HeavyHaulers/Generated");
            EnsureFolder("Assets/HeavyHaulers/Generated/UI");
            EnsureFolder(Folder);

            GameObject root = new GameObject("MainMenuScreen", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 80;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform background = Rect("Background", root.transform, Vector2.zero,
                Vector2.one, Vector2.zero, Vector2.zero);
            Image backgroundImage = background.gameObject.AddComponent<Image>();
            backgroundImage.color = new Color(0.075f, 0.07f, 0.065f, 1f);

            RectTransform panel = Rect("MainPanel", background, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-390f, -440f), new Vector2(390f, 440f));
            Image panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.color = new Color(0.15f, 0.135f, 0.12f, 0.98f);

            Text title = MakeText(panel, "Title", "HEAVY HAULERS", 54,
                TextAnchor.MiddleCenter, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(30f, -150f), new Vector2(-30f, -35f));
            title.color = new Color(0.96f, 0.68f, 0.2f, 1f);

            Text subtitle = MakeText(panel, "Subtitle", "DAF 1600 F218  |  COMPANY CAREER",
                20, TextAnchor.MiddleCenter, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(25f, -205f), new Vector2(-25f, -155f));
            subtitle.color = new Color(0.76f, 0.72f, 0.65f, 1f);

            Button continueButton = MakeButton(panel, "ContinueButton", "Continue career", 28,
                new Vector2(0.16f, 0.5f), new Vector2(0.84f, 0.5f),
                new Vector2(0f, 118f), new Vector2(0f, 190f));
            Button newCareerButton = MakeButton(panel, "NewCareerButton", "New career", 28,
                new Vector2(0.16f, 0.5f), new Vector2(0.84f, 0.5f),
                new Vector2(0f, 30f), new Vector2(0f, 102f));
            Button settingsButton = MakeButton(panel, "SettingsButton", "Settings", 24,
                new Vector2(0.16f, 0.5f), new Vector2(0.49f, 0.5f),
                new Vector2(0f, -62f), new Vector2(0f, 8f));
            Button quitButton = MakeButton(panel, "QuitButton", "Quit", 24,
                new Vector2(0.51f, 0.5f), new Vector2(0.84f, 0.5f),
                new Vector2(0f, -62f), new Vector2(0f, 8f));

            Text lastSave = MakeText(panel, "LastSaveText", "Last save: —", 17,
                TextAnchor.MiddleCenter, new Vector2(0.08f, 0f), new Vector2(0.92f, 0f),
                new Vector2(0f, 62f), new Vector2(0f, 98f));
            Text feedback = MakeText(panel, "FeedbackText", "", 16,
                TextAnchor.MiddleCenter, new Vector2(0.08f, 0f), new Vector2(0.92f, 0f),
                new Vector2(0f, 48f), new Vector2(0f, 76f));
            Text assetCredits = MakeText(panel, "ThirdPartyAssetCredits",
                "Articulated Dump Truck — tevy.dev/models/dump-truck (CC0 1.0)\n" +
                "Tipper Truck — vinish.dev/free-3d-models/trucks (CC BY 4.0)\n" +
                "Modified for Heavy Haulers: FBX, LODs and rigging. Licence: creativecommons.org/licenses/by/4.0",
                11, TextAnchor.MiddleCenter, new Vector2(0.03f, 0f), new Vector2(0.97f, 0f),
                new Vector2(0f, 2f), new Vector2(0f, 45f));
            assetCredits.color = new Color(0.66f, 0.64f, 0.6f, 1f);

            RectTransform confirmation = Rect("NewCareerConfirmation", panel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-300f, -145f), new Vector2(300f, 145f));
            Image confirmationImage = confirmation.gameObject.AddComponent<Image>();
            confirmationImage.color = new Color(0.09f, 0.085f, 0.08f, 1f);
            Text confirmationText = MakeText(confirmation, "ConfirmationText",
                "Create a new career? The previous save will be archived.", 22,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.55f),
                new Vector2(0.94f, 0.94f), Vector2.zero, Vector2.zero);
            Button confirmButton = MakeButton(confirmation, "ConfirmButton", "Confirm", 20,
                new Vector2(0.08f, 0.12f), new Vector2(0.48f, 0.48f),
                Vector2.zero, Vector2.zero);
            Button cancelButton = MakeButton(confirmation, "CancelButton", "Cancel", 20,
                new Vector2(0.52f, 0.12f), new Vector2(0.92f, 0.48f),
                Vector2.zero, Vector2.zero);
            confirmation.gameObject.SetActive(false);

            CompanyMainMenuController controller = root.AddComponent<CompanyMainMenuController>();
            SerializedObject serialized = new SerializedObject(controller);
            Set(serialized, "continueButton", continueButton);
            Set(serialized, "newCareerButton", newCareerButton);
            Set(serialized, "settingsButton", settingsButton);
            Set(serialized, "quitButton", quitButton);
            Set(serialized, "lastSaveText", lastSave);
            Set(serialized, "feedbackText", feedback);
            Set(serialized, "confirmationPanel", confirmation.gameObject);
            Set(serialized, "confirmationText", confirmationText);
            Set(serialized, "confirmNewCareerButton", confirmButton);
            Set(serialized, "cancelNewCareerButton", cancelButton);
            SerializedProperty startingFunds = serialized.FindProperty("startingFunds");
            if (startingFunds != null) startingFunds.longValue = 250000L;
            SerializedProperty starterTruckId = serialized.FindProperty("starterTruckId");
            if (starterTruckId != null) starterTruckId.stringValue = "man-tgs-8x4-medium-height-tipper";
            SerializedProperty hubSceneName = serialized.FindProperty("hubSceneName");
            if (hubSceneName != null) hubSceneName.stringValue = string.Empty;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Generate Heavy Haulers Main Menu");

            CompanySaveSystem[] saveSystems = Object.FindObjectsByType<CompanySaveSystem>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (saveSystems.Length > 1)
            {
                EditorUtility.DisplayDialog("Heavy Haulers Main Menu",
                    "More than one CompanySaveSystem exists in this scene. Keep one authoritative career save system, then generate the menu again.",
                    "OK");
                Selection.activeGameObject = instance;
                return;
            }

            CompanySaveSystem careerSave;
            if (saveSystems.Length == 0)
            {
                GameObject saveRoot = new GameObject("Company Career Save");
                Undo.RegisterCreatedObjectUndo(saveRoot, "Create Company Career Save");
                careerSave = saveRoot.AddComponent<CompanySaveSystem>();
            }
            else
            {
                careerSave = saveSystems[0];
            }

            CompanyMainMenuController menuController = instance.GetComponent<CompanyMainMenuController>();
            if (menuController != null)
            {
                SerializedObject menuData = new SerializedObject(menuController);
                Set(menuData, "companySave", careerSave);
                Set(menuData, "careerBootstrap", Object.FindAnyObjectByType<CompanyCareerBootstrap>());
                menuData.ApplyModifiedProperties();
            }

            CompanyCareerScreenRouter router = Object.FindAnyObjectByType<CompanyCareerScreenRouter>();
            bool createdRouter = false;
            if (router == null)
            {
                GameObject routerRoot = new GameObject("Company Career Screen Router");
                routerRoot.SetActive(false);
                Undo.RegisterCreatedObjectUndo(routerRoot, "Create Company Career Screen Router");
                router = routerRoot.AddComponent<CompanyCareerScreenRouter>();
                createdRouter = true;
            }

            SerializedObject routerData = new SerializedObject(router);
            Set(routerData, "mainMenu", menuController);
            Set(routerData, "mainMenuPanel", instance);
            SerializedProperty initialPanel = routerData.FindProperty("initialPanel");
            if (initialPanel != null && initialPanel.objectReferenceValue == null)
                initialPanel.objectReferenceValue = instance;
            SerializedProperty managedPanels = routerData.FindProperty("managedPanels");
            if (managedPanels != null)
            {
                bool alreadyManaged = false;
                for (int i = 0; i < managedPanels.arraySize; i++)
                    if (managedPanels.GetArrayElementAtIndex(i).objectReferenceValue == instance)
                        alreadyManaged = true;
                if (!alreadyManaged)
                {
                    int index = managedPanels.arraySize;
                    managedPanels.InsertArrayElementAtIndex(index);
                    managedPanels.GetArrayElementAtIndex(index).objectReferenceValue = instance;
                }
            }
            routerData.ApplyModifiedProperties();
            SerializedObject finalMenuData = new SerializedObject(menuController);
            Set(finalMenuData, "screenRouter", router);
            finalMenuData.ApplyModifiedProperties();
            if (createdRouter)
                router.gameObject.SetActive(true);

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("EventSystem",
                    typeof(EventSystem), typeof(StandaloneInputModule));
                Undo.RegisterCreatedObjectUndo(eventSystem, "Create UI Event System");
            }

            Selection.activeGameObject = instance;
            Debug.Log("[Heavy Haulers] Screen 1 main menu generated at " + PrefabPath, instance);
        }

        private static void Set(SerializedObject target, string propertyName, Object value)
        {
            SerializedProperty property = target.FindProperty(propertyName);
            if (property != null)
                property.objectReferenceValue = value;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject item = new GameObject(name, typeof(RectTransform));
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return rect;
        }

        private static Text MakeText(Transform parent, string name, string value, int size,
            TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rect = Rect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = alignment;
            text.color = new Color(0.94f, 0.92f, 0.87f, 1f);
            text.text = value;
            text.raycastTarget = false;
            return text;
        }

        private static Button MakeButton(Transform parent, string name, string label, int size,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rect = Rect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.31f, 0.25f, 0.17f, 1f);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text text = MakeText(rect, "Label", label, size, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(8f, 4f), new Vector2(-8f, -4f));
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