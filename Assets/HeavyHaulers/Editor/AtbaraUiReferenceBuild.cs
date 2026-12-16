using HeavyHaulers.Vehicle;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Rebuilds the reference-driven screens inside the playable Atbara scene and saves it.
    /// Batch entry point: -executeMethod HeavyHaulers.Editor.AtbaraUiReferenceBuild.Rebuild
    /// </summary>
    public static class AtbaraUiReferenceBuild
    {
        private const string ScenePath = "Assets/HeavyHaulers/Scenes/Atbara_Main.unity";

        [MenuItem("Heavy Haulers/UI/Rebuild Atbara UI Screens")]
        public static void Rebuild()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            CompanyMainMenuScreenGenerator.Generate();
            WorkshopScreenGenerator.Generate();
            CompanyContractScreenGenerator.Generate();
            CompanyHubScreenGenerator.Generate();
            SettingsScreenGenerator.Generate();
            CompanyGarageScreenGenerator.Generate();
            CompanyDrivingHudScreenGenerator.Generate();
            EnsureDefaultContracts();
            // Startup state: MainMenu is the only active screen; never delete it.
            bool mainMenuActivated = false;
            foreach (UnityEngine.Transform rootObject in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(
                         UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
            {
                if (rootObject == null || rootObject.parent != null)
                    continue;
                if (rootObject.gameObject.name == "MainMenuScreen")
                {
                    if (!mainMenuActivated)
                    {
                        rootObject.gameObject.SetActive(true);
                        mainMenuActivated = true;
                    }
                    else
                    {
                        rootObject.gameObject.SetActive(false);
                    }
                }
                else if (rootObject.gameObject.name == "HubScreen" ||
                         rootObject.gameObject.name == "CompanyHubScreen" ||
                         rootObject.gameObject.name == "WorkshopScreen" ||
                         rootObject.gameObject.name == "CompanyContractScreen")
                {
                    rootObject.gameObject.SetActive(false);
                }
            }
            GameObject worldLoadingPanel = BuildWorldLoadingPanel();
            CompanyCareerScreenRouter startupRouter = Object.FindAnyObjectByType<CompanyCareerScreenRouter>();
            if (startupRouter != null)
            {
                startupRouter.enabled = false;
                SerializedObject routerData = new SerializedObject(startupRouter);
                GameObject workshopPanel = FindRootObject("WorkshopScreen");
                if (workshopPanel != null)
                {
                    SetObjectValue(routerData, "workshopPanel", workshopPanel);
                    EnsureManagedPanel(routerData, workshopPanel);
                }
                SetObjectValue(routerData, "worldLoadingPanel", worldLoadingPanel);
                EnsureManagedPanel(routerData, worldLoadingPanel);
                Transform barFill = FindChildDeep(worldLoadingPanel.transform, "LoadingBarFill");
                if (barFill != null)
                    SetObjectValue(routerData, "worldLoadingBar", barFill.GetComponent<Image>());
                Transform percent = FindChildDeep(worldLoadingPanel.transform, "LoadingPercentText");
                if (percent != null)
                    SetObjectValue(routerData, "worldLoadingPercentText", percent.GetComponent<Text>());
                routerData.ApplyModifiedProperties();
                startupRouter.enabled = true;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            UnityEngine.Debug.Log("[Heavy Haulers] Reference screens rebuilt in " + ScenePath);
        }

        private static void EnsureDefaultContracts()
        {
            CompanyContractBoard board = Object.FindAnyObjectByType<CompanyContractBoard>(
                FindObjectsInactive.Include);
            if (board == null)
            {
                Debug.LogWarning("[Heavy Haulers] No contract board in scene; default contracts not ensured.");
                return;
            }
            SerializedObject boardData = new SerializedObject(board);
            SerializedProperty contracts = boardData.FindProperty("availableContracts");
            if (contracts == null || contracts.arraySize >= 3)
                return;

            DeliveryContractDefinition gravel = EnsureContractDefinition(
                "Assets/HeavyHaulers/Generated/MVP/Contracts/AtbaraGravelDelivery.asset",
                "atbara-gravel-001", "Crushed aggregate delivery - East Atbara site",
                PayloadMaterialType.CrushedAggregate, 12f);
            DeliveryContractDefinition cement = EnsureContractDefinition(
                "Assets/HeavyHaulers/Generated/MVP/Contracts/AtbaraConcreteDelivery.asset",
                "atbara-concrete-001", "Concrete delivery - East Atbara site",
                PayloadMaterialType.Concrete, 18f);

            Object existing = contracts.arraySize > 0
                ? contracts.GetArrayElementAtIndex(0).objectReferenceValue
                : null;
            while (contracts.arraySize < 3)
            {
                int index = contracts.arraySize;
                contracts.InsertArrayElementAtIndex(index);
            }
            contracts.GetArrayElementAtIndex(0).objectReferenceValue = existing != null ? existing : gravel;
            contracts.GetArrayElementAtIndex(1).objectReferenceValue = gravel;
            contracts.GetArrayElementAtIndex(2).objectReferenceValue = cement;
            boardData.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(board);
            Debug.Log("[Heavy Haulers] Default contracts ensured: sand, gravel, cement.");
        }

        private static DeliveryContractDefinition EnsureContractDefinition(string path, string contractId,
            string displayName, PayloadMaterialType material, float volume)
        {
            const string folder = "Assets/HeavyHaulers/Generated/MVP/Contracts";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/HeavyHaulers/Generated/MVP", "Contracts");
            DeliveryContractDefinition definition = AssetDatabase.LoadAssetAtPath<DeliveryContractDefinition>(path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<DeliveryContractDefinition>();
                AssetDatabase.CreateAsset(definition, path);
            }
            SerializedObject data = new SerializedObject(definition);
            SetStringField(data, "contractId", contractId);
            SetStringField(data, "displayName", displayName);
            SetStringField(data, "deliverySiteId", "atbara-site-east-01");
            SetStringField(data, "description", displayName + " (TEST_ONLY default contract).");
            SerializedProperty materialProperty = data.FindProperty("requiredMaterial");
            if (materialProperty != null)
                materialProperty.enumValueIndex = (int)material;
            SetFloatField(data, "requiredVolumeCubicMetres", volume);
            // TEST_ONLY placeholder equal to the sand contract until the owner gives real prices.
            SetLongField(data, "rewardFunds", 8500L);
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            return definition;
        }

        private static void SetStringField(SerializedObject data, string field, string value)
        {
            SerializedProperty property = data.FindProperty(field);
            if (property != null)
                property.stringValue = value;
        }

        private static void SetFloatField(SerializedObject data, string field, float value)
        {
            SerializedProperty property = data.FindProperty(field);
            if (property != null)
                property.floatValue = value;
        }

        private static void SetLongField(SerializedObject data, string field, long value)
        {
            SerializedProperty property = data.FindProperty(field);
            if (property != null)
                property.longValue = value;
        }

        private static GameObject BuildWorldLoadingPanel()
        {
            foreach (Transform existing in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (existing != null && existing.parent == null && existing.gameObject.name == "WorldLoadingScreen")
                    Undo.DestroyObjectImmediate(existing.gameObject);
            }

            GameObject root = new GameObject("WorldLoadingScreen", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            Undo.RegisterCreatedObjectUndo(root, "Create Heavy Haulers World Loading Screen");

            RectTransform background = LoadingRectPx(root.transform, "Background", 0f, 0f, 1920f, 1080f);
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.offsetMin = Vector2.zero;
            background.offsetMax = Vector2.zero;
            Image bgImage = background.gameObject.AddComponent<Image>();
            Sprite gradient = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/HeavyHaulers/Generated/UI/Sprites/MainMenuGradient.png");
            bgImage.sprite = gradient;
            bgImage.color = gradient != null
                ? Color.white
                : new Color(0.114f, 0.094f, 0.063f, 1f);

            RectTransform truck = LoadingRectPx(background, "TruckSilhouette", 755f, 330f, 410f, 150f);
            Color dark = new Color(0.082f, 0.059f, 0.039f, 1f);
            AddLoadingPart(truck, "Cab", 11f, 27f, 98f, 61f, dark, null);
            AddLoadingPart(truck, "TipperBody", 112f, 35f, 250f, 46f, dark, null);
            AddLoadingPart(truck, "Chassis", 11f, 87f, 323f, 10f, dark, null);
            AddLoadingPart(truck, "FrontWheel", 38f, 90f, 49f, 49f, dark, UiSpriteFactory.Circle);
            AddLoadingPart(truck, "RearWheelA", 270f, 90f, 49f, 49f, dark, UiSpriteFactory.Circle);
            AddLoadingPart(truck, "RearWheelB", 305f, 90f, 49f, 49f, dark, UiSpriteFactory.Circle);

            RectTransform titleRect = LoadingRectPx(background, "LoadingTitleText", 360f, 520f, 1200f, 70f);
            Text titleText = titleRect.gameObject.AddComponent<Text>();
            titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleText.fontSize = 54;
            titleText.fontStyle = FontStyle.Bold;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.color = new Color(0.95f, 0.92f, 0.86f, 1f);
            titleText.raycastTarget = false;
            PlayerTextLocalization.Set(titleText, "world.loading.title");

            RectTransform track = LoadingRectPx(background, "LoadingBarTrack", 640f, 620f, 640f, 14f);
            Image trackImage = track.gameObject.AddComponent<Image>();
            trackImage.color = new Color(0.23f, 0.21f, 0.18f, 1f);
            trackImage.raycastTarget = false;
            RectTransform fill = LoadingRectPx(track, "LoadingBarFill", 0f, 0f, 640f, 14f);
            Image fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = new Color(0.941f, 0.659f, 0.180f, 1f);
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Right;
            fillImage.fillAmount = 0f;
            fillImage.raycastTarget = false;

            RectTransform percentRect = LoadingRectPx(background, "LoadingPercentText", 860f, 650f, 200f, 40f);
            Text percentText = percentRect.gameObject.AddComponent<Text>();
            percentText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            percentText.fontSize = 28;
            percentText.fontStyle = FontStyle.Bold;
            percentText.alignment = TextAnchor.MiddleCenter;
            percentText.color = new Color(0.941f, 0.659f, 0.180f, 1f);
            percentText.text = "0%";
            percentText.raycastTarget = false;

            root.SetActive(false);
            return root;
        }

        private static void AddLoadingPart(Transform parent, string name, float x, float y, float w, float h, Color color, Sprite sprite)
        {
            RectTransform rect = LoadingRectPx(parent, name, x, y, w, h);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
        }

        private static RectTransform LoadingRectPx(Transform parent, string name, float x, float y, float w, float h)
        {
            GameObject item = new GameObject(name, typeof(RectTransform));
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private static GameObject FindRootObject(string objectName)
        {
            foreach (Transform rootObject in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (rootObject != null && rootObject.parent == null && rootObject.gameObject.name == objectName)
                    return rootObject.gameObject;
            }
            return null;
        }

        private static Transform FindChildDeep(Transform root, string childName)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == childName)
                    return child;
            }
            return null;
        }

        private static void SetObjectValue(SerializedObject data, string field, Object value)
        {
            SerializedProperty property = data.FindProperty(field);
            if (property != null)
                property.objectReferenceValue = value;
        }

        private static void EnsureManagedPanel(SerializedObject routerData, GameObject panel)
        {
            SerializedProperty panels = routerData.FindProperty("managedPanels");
            if (panels == null || panel == null)
                return;
            for (int i = 0; i < panels.arraySize; i++)
            {
                if (panels.GetArrayElementAtIndex(i).objectReferenceValue == panel)
                    return;
            }
            int index = panels.arraySize;
            panels.InsertArrayElementAtIndex(index);
            panels.GetArrayElementAtIndex(index).objectReferenceValue = panel;
        }

        [MenuItem("Heavy Haulers/Debug/Fix MAN Materials")]
        public static void FixManMaterials()
        {
            const string folder = "Assets/HeavyHaulers/Vehicles/ExternalCandidates/MAN_TGS_8x4/Models/Materials";
            int changed = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { folder }))
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
                if (material == null)
                    continue;
                bool dirty = false;
                if (material.IsKeywordEnabled("_NORMALMAP"))
                {
                    material.DisableKeyword("_NORMALMAP");
                    dirty = true;
                }
                if (material.IsKeywordEnabled("_EMISSION"))
                {
                    material.DisableKeyword("_EMISSION");
                    dirty = true;
                }
                string materialName = Path.GetFileNameWithoutExtension(assetPath);
                if ((materialName == "Tyre" || materialName == "Tread_Steer" || materialName == "Tread_Drive" ||
                     materialName == "Sidewall") && material.HasProperty("_Color"))
                {
                    material.SetColor("_Color", new Color(0.05f, 0.05f, 0.05f, 1f));
                    dirty = true;
                }
                if (materialName == "Rim_White" && material.HasProperty("_Color"))
                {
                    material.SetColor("_Color", new Color(0.62f, 0.64f, 0.66f, 1f));
                    dirty = true;
                }
                if (dirty)
                {
                    EditorUtility.SetDirty(material);
                    changed++;
                    Debug.Log("[ManMaterials] fixed " + materialName);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[ManMaterials] changed=" + changed);
        }

        [MenuItem("Heavy Haulers/Debug/Repair MAN Prefab Materials")]
        public static void RepairManPrefabMaterials()
        {
            const string prefabPath = "Assets/HeavyHaulers/Vehicles/ExternalCandidates/MAN_TGS_8x4/Prefabs/MAN_TGS_8x4.prefab";
            const string materialsFolder = "Assets/HeavyHaulers/Vehicles/ExternalCandidates/MAN_TGS_8x4/Models/Materials";
            var byName = new Dictionary<string, Material>();
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { materialsFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat != null && !byName.ContainsKey(mat.name))
                    byName[mat.name] = mat;
            }

            var sourceByRenderer = new Dictionary<string, Material[]>();
            string[] fbxPaths =
            {
                "Assets/HeavyHaulers/Vehicles/ExternalCandidates/MAN_TGS_8x4/Models/tipper-truck.fbx",
                "Assets/HeavyHaulers/Vehicles/ExternalCandidates/MAN_TGS_8x4/Models/tipper-truck_LOD1.fbx",
                "Assets/HeavyHaulers/Vehicles/ExternalCandidates/MAN_TGS_8x4/Models/tipper-truck_LOD2.fbx"
            };
            foreach (string fbxPath in fbxPaths)
            {
                GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (fbxAsset == null)
                    continue;
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
                foreach (MeshRenderer sourceRenderer in instance.GetComponentsInChildren<MeshRenderer>(true))
                    sourceByRenderer[sourceRenderer.gameObject.name] = sourceRenderer.sharedMaterials;
                Object.DestroyImmediate(instance);
            }

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
            int assigned = 0;
            try
            {
                foreach (MeshRenderer renderer in prefabRoot.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Material[] mats = renderer.sharedMaterials;
                    Material[] source = null;
                    sourceByRenderer.TryGetValue(renderer.gameObject.name, out source);
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] != null)
                            continue;
                        Material replacement = null;
                        if (source != null && i < source.Length && source[i] != null)
                            byName.TryGetValue(source[i].name, out replacement);
                        if (replacement == null)
                            replacement = FallbackManMaterial(renderer.gameObject.name, byName);
                        if (replacement != null)
                        {
                            mats[i] = replacement;
                            changed = true;
                            assigned++;
                            Debug.Log("[ManRepair] " + renderer.gameObject.name + " slot " + i + " -> " + replacement.name);
                        }
                    }
                    if (changed)
                        renderer.sharedMaterials = mats;
                }
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[ManRepair] assigned=" + assigned);
        }

        private static Material FallbackManMaterial(string objectName, Dictionary<string, Material> byName)
        {
            string preferred =
                objectName.StartsWith("Bed") || objectName.StartsWith("Tailgate") ? "Bed_Steel" :
                objectName.Contains("Seat") ? "Seat" :
                objectName.Contains("Wheel") ? "Tyre" :
                "Trim_Grey";
            Material material;
            return byName.TryGetValue(preferred, out material) ? material : null;
        }

        [MenuItem("Heavy Haulers/Debug/Capture Truck Preview")]
        public static void CaptureTruckPreview()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/HeavyHaulers/Vehicles/ExternalCandidates/MAN_TGS_8x4/Prefabs/MAN_TGS_8x4.prefab");
            if (prefab == null)
            {
                Debug.LogError("[TruckCapture] MAN prefab not found.");
                return;
            }

            GameObject spawn = FindRootObject("MAN TGS 8x4 Starter Spawn");
            Vector3 truckPos = spawn != null ? spawn.transform.position : Vector3.zero;
            Quaternion truckRot = spawn != null ? spawn.transform.rotation : Quaternion.identity;
            GameObject truck = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            truck.transform.position = truckPos + new Vector3(0f, 0.1f, 0f);
            truck.transform.rotation = truckRot;
            truck.SetActive(true);

            var shaderNames = new System.Collections.Generic.HashSet<string>();
            foreach (MeshRenderer meshRenderer in truck.GetComponentsInChildren<MeshRenderer>(true))
            {
                foreach (Material material in meshRenderer.sharedMaterials)
                {
                    if (material != null)
                        shaderNames.Add(material.name + " -> " + (material.shader != null ? material.shader.name : "NULL"));
                }
            }
            foreach (string shaderName in shaderNames)
                Debug.Log("[TruckCapture] material: " + shaderName);
            foreach (MeshRenderer meshRenderer in truck.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!meshRenderer.enabled || meshRenderer.sharedMaterials.Length == 0)
                    continue;
                Material first = meshRenderer.sharedMaterials[0];
                string keywords = first != null ? string.Join(",", first.shaderKeywords) : "NULLMAT";
                string mainTex = first != null && first.GetTexture("_MainTex") != null
                    ? first.GetTexture("_MainTex").name : "null";
                Debug.Log("[TruckCapture] renderer " + meshRenderer.gameObject.name +
                    " mat0=" + (first != null ? first.name : "NULL") +
                    " mats=" + meshRenderer.sharedMaterials.Length +
                    " keywords=[" + keywords + "] mainTex=" + mainTex +
                    " queue=" + (first != null ? first.renderQueue : -1));
            }

            Directory.CreateDirectory("Docs/UI_Captures");
            int exteriorMagenta = CaptureView(truck, truckPos + truckRot * new Vector3(7f, 2.2f, 8f),
                truckPos + new Vector3(0f, 1.6f, 0f), 55f, "Docs/UI_Captures/Truck_Exterior.png");

            Transform steering = null;
            foreach (Transform child in truck.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "Steering_Wheel")
                {
                    steering = child;
                    break;
                }
            }
            int interiorMagenta = -1;
            if (steering != null)
            {
                Vector3 forward = truck.transform.forward;
                Vector3 camPos = steering.position - forward * 0.55f + Vector3.up * 0.28f;
                Vector3 lookAt = steering.position + forward * 4f + Vector3.down * 0.3f;
                interiorMagenta = CaptureView(truck, camPos, lookAt, 70f, "Docs/UI_Captures/Truck_Interior.png");
            }

            Debug.Log("[TruckCapture] exteriorMagenta=" + exteriorMagenta +
                " interiorMagenta=" + interiorMagenta);
            Object.DestroyImmediate(truck);
        }

        private static int CaptureView(GameObject truck, Vector3 camPos, Vector3 lookAt, float fov, string path)
        {
            GameObject camObject = new GameObject("TruckCaptureCamera", typeof(Camera));
            Camera camera = camObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.35f, 0.42f, 0.52f, 1f);
            camera.fieldOfView = fov;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 1000f;
            camObject.transform.position = camPos;
            camObject.transform.LookAt(lookAt);

            const int width = 1280;
            const int height = 720;
            RenderTexture target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = target;
            camera.Render();

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;

            int magenta = 0;
            Color32[] pixels = texture.GetPixels32();
            foreach (Color32 pixel in pixels)
            {
                if (pixel.r > 200 && pixel.g < 90 && pixel.b > 200)
                    magenta++;
            }
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            camera.targetTexture = null;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(camObject);
            Debug.Log("[TruckCapture] wrote " + path + " magenta=" + magenta);
            return magenta;
        }
    }
}
