using HeavyHaulers.Vehicle;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Generates the contract list and delivery receipt UI without inventing contract data.
    /// </summary>
    public static class CompanyContractScreenGenerator
    {
        private const string Folder = "Assets/HeavyHaulers/Generated/UI/Contracts";
        private const string PrefabPath = Folder + "/CompanyContractScreen.prefab";

        [MenuItem("Heavy Haulers/UI/Generate Screen 5 - Contracts and Delivery")]
        public static void Generate()
        {
            EnsureFolder("Assets/HeavyHaulers/Generated");
            EnsureFolder("Assets/HeavyHaulers/Generated/UI");
            EnsureFolder(Folder);

            GameObject root = new GameObject("CompanyContractScreen", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 75;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Image background = CreateImage("Background", root.transform,
                new Color(0.065f, 0.06f, 0.055f, 1f), Vector2.zero, Vector2.one);
            RectTransform panel = CreateRect("ContractsPanel", background.transform,
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));
            CreateImageOn(panel, new Color(0.14f, 0.13f, 0.115f, 0.98f));

            Text title = CreateText(panel, "Title", "CONTRACTS", 38,
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.87f),
                new Vector2(0.95f, 0.98f), Color.white);
            title.color = new Color(0.96f, 0.68f, 0.2f, 1f);

            Text active = CreateText(panel, "ActiveContract", "No active contract.", 20,
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.76f),
                new Vector2(0.95f, 0.86f), Color.white);
            Text status = CreateText(panel, "Status", "", 17,
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.70f),
                new Vector2(0.95f, 0.76f), new Color(1f, 0.78f, 0.38f, 1f));

            RectTransform listViewport = CreateRect("ContractListViewport", panel,
                new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.68f));
            listViewport.gameObject.AddComponent<RectMask2D>();
            ScrollRect scroll = listViewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            RectTransform listContent = CreateRect("ContractListContent", listViewport,
                new Vector2(0f, 1f), new Vector2(1f, 1f));
            VerticalLayoutGroup listLayout = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
            listLayout.spacing = 10f;
            listLayout.childControlWidth = true;
            listLayout.childControlHeight = true;
            listLayout.childForceExpandWidth = true;
            listLayout.childForceExpandHeight = false;
            ContentSizeFitter listFitter = listContent.gameObject.AddComponent<ContentSizeFitter>();
            listFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = listViewport;
            scroll.content = listContent;

            Button cancel = CreateButton(panel, "CancelContractButton", "Cancel active contract",
                new Vector2(0.08f, 0.17f), new Vector2(0.43f, 0.25f));
            Button back = CreateButton(panel, "ReturnToHubButton", "Back to hub",
                new Vector2(0.57f, 0.17f), new Vector2(0.92f, 0.25f));

            RectTransform templates = CreateRect("Templates", root.transform,
                Vector2.zero, Vector2.zero);
            templates.anchoredPosition = new Vector2(-5000f, -5000f);
            Button rowTemplate = CreateButton(templates, "ContractButtonTemplate",
                "Contract entry", Vector2.zero, Vector2.one);
            LayoutElement rowLayout = rowTemplate.gameObject.AddComponent<LayoutElement>();
            rowLayout.preferredHeight = 76f;

            RectTransform receipt = CreateRect("DeliveryReceiptPanel", panel,
                new Vector2(0.18f, 0.25f), new Vector2(0.82f, 0.82f));
            CreateImageOn(receipt, new Color(0.08f, 0.12f, 0.09f, 0.98f));
            Text receiptTitle = CreateText(receipt, "ReceiptTitle", "DELIVERY RECEIPT", 32,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.78f),
                new Vector2(0.94f, 0.96f), Color.white);
            Text volume = CreateText(receipt, "DeliveredVolume", "Delivered amount: —", 22,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.57f),
                new Vector2(0.94f, 0.75f), Color.white);
            Text reward = CreateText(receipt, "Reward", "Reward: —", 22,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.39f),
                new Vector2(0.94f, 0.56f), Color.white);
            Text balance = CreateText(receipt, "NewBalance", "New balance: —", 20,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.23f),
                new Vector2(0.94f, 0.38f), Color.white);
            Button next = CreateButton(receipt, "NextContractButton", "Next contract",
                new Vector2(0.06f, 0.04f), new Vector2(0.48f, 0.18f));
            Button receiptBack = CreateButton(receipt, "ReceiptBackButton", "Back to hub",
                new Vector2(0.52f, 0.04f), new Vector2(0.94f, 0.18f));

            RectTransform failure = CreateRect("DeliveryFailurePanel", panel,
                new Vector2(0.22f, 0.31f), new Vector2(0.78f, 0.76f));
            CreateImageOn(failure, new Color(0.20f, 0.07f, 0.06f, 0.99f));
            Text failureText = CreateText(failure, "FailureText", "Delivery completion could not be saved.", 20,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.36f),
                new Vector2(0.94f, 0.94f), Color.white);
            Button retry = CreateButton(failure, "RetryDeliveryButton", "Retry delivery save",
                new Vector2(0.18f, 0.08f), new Vector2(0.82f, 0.30f));
            receipt.gameObject.SetActive(false);
            failure.gameObject.SetActive(false);

            CompanyContractBoardUI controller = root.AddComponent<CompanyContractBoardUI>();
            SerializedObject data = new SerializedObject(controller);
            Set(data, "contractListRoot", listContent);
            Set(data, "contractButtonPrefab", rowTemplate);
            Set(data, "cancelContractButton", cancel);
            Set(data, "activeContractText", active);
            Set(data, "statusText", status);
            Set(data, "deliveryReceiptPanel", receipt.gameObject);
            Set(data, "deliveryFailurePanel", failure.gameObject);
            Set(data, "deliveryFailureText", failureText);
            Set(data, "retryDeliveryButton", retry);
            Set(data, "deliveryTitleText", receiptTitle);
            Set(data, "deliveryVolumeText", volume);
            Set(data, "deliveryRewardText", reward);
            Set(data, "deliveryBalanceText", balance);
            Set(data, "nextContractButton", next);
            Set(data, "returnToHubButton", receiptBack);
            data.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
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

        private static void Set(SerializedObject target, string propertyName, Object value)
        {
            SerializedProperty property = target.FindProperty(propertyName);
            if (property != null)
                property.objectReferenceValue = value;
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
            RectTransform rect = CreateRect(name, parent, min, max);
            return CreateImageOn(rect, color);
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
            Text text = CreateText(rect, "Label", label, 19, TextAnchor.MiddleCenter,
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
