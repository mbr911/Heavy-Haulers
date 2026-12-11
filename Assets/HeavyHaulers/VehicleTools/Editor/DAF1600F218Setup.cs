using System;
using System.Collections.Generic;
using HeavyHaulers.CameraSystem;
using HeavyHaulers.Vehicle;
using HeavyHaulers.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class DAF1600F218Setup : EditorWindow
{
    private const int ExpectedPartCount = 24;
    private const string VehicleRoot = "Assets/HeavyHaulers/Vehicles/DAF1600F218";
    private const string PartsFolder = VehicleRoot + "/Models/LOD0_Parts";
    private const string PrefabFolder = VehicleRoot + "/Prefabs";
    private const string PrefabPath = PrefabFolder + "/DAF_1600_F218.prefab";
    private const string CatalogPath = VehicleRoot + "/DAFTruckPrefabCatalog.asset";
    private const string TestScenePath = "Assets/HeavyHaulers/Scenes/DAF1600F218_TestDrive.unity";
    private const float WheelVisualScaleMultiplier = 1.06f;
    private const float DumpBodyLengthScaleMultiplier = 0.93f;

    private float targetWidthMetres = 2.3f;
    private bool createTestScene = true;
    private bool hideSpareWheelRenderer = true;

    // One editable part-to-material table. A null entry preserves the imported material.
    private static readonly string[] PartMaterialKeys =
    {
        "Black", "Black", "Rubber", "Rubber", "MetalGrey", "MetalGrey",
        "Black", "Rubber", "Rubber", "MetalGrey", "Charcoal", "Charcoal",
        "MetalGrey", "Charcoal", "MetalGrey", "Charcoal", "Charcoal", "Charcoal",
        null, "CreamCab", "Rubber", "Black", "CreamDump", "Black"
    };

    private sealed class PartData
    {
        public GameObject asset;
        public Bounds bounds;
    }

    private sealed class WheelSetup
    {
        public string id;
        public Vector3 sourceCenter;
        public float sourceRadius;
        public int[] visualPartIds;
        public bool steerable;
        public bool driven;
    }

    [MenuItem("Heavy Haulers/Vehicle Tools/Build DAF 1600 F218 Production Truck")]
    private static void Open() => GetWindow<DAF1600F218Setup>("DAF 1600 F218");

    public static void BuildForCI()
    {
        DAF1600F218Setup setup = CreateInstance<DAF1600F218Setup>();
        setup.targetWidthMetres = 2.3f;
        setup.createTestScene = true;
        setup.Build();
        DestroyImmediate(setup);

        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null ||
            !System.IO.File.Exists(TestScenePath))
            throw new InvalidOperationException(
                "DAF CI authoring did not produce the expected prefab and test scene. Confirm all 24 OBJ parts are imported under " + PartsFolder + ".");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("DAF 1600 F218 — playable truck setup", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Import the 24 OBJ files from the DAF Unity parts pack into:\n" + PartsFolder +
            "\n\nThis builder creates the truck prefab, wheel physics, animated dump body, fuel/powertrain systems, prefab catalog and an optional mobile test-drive scene.",
            MessageType.Info);

        targetWidthMetres = EditorGUILayout.FloatField("Prototype overall width (m)", targetWidthMetres);
        EditorGUILayout.HelpBox(
            "2.3 m is a provisional visual scale target, not a verified DAF factory dimension. Change it only if the imported model looks incorrectly scaled.",
            MessageType.Warning);
        createTestScene = EditorGUILayout.Toggle("Create mobile test-drive scene", createTestScene);
        hideSpareWheelRenderer = EditorGUILayout.Toggle("Hide part 18 spare-wheel renderer", hideSpareWheelRenderer);

        bool valid = IsFinite(targetWidthMetres) && targetWidthMetres >= 1f && targetWidthMetres <= 4f;
        string buildButtonLabel =
            AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null
                ? "Build DAF truck prefab"
                : "Rebuild DAF truck prefab + orientation";
        using (new EditorGUI.DisabledScope(!valid))
        {
            if (GUILayout.Button(buildButtonLabel, GUILayout.Height(34f)))
                Build();
        }

        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
        {
            EditorGUILayout.HelpBox(
                "Important: model orientation changes are applied when you rebuild the DAF truck prefab. " +
                "Rebuilding only the mobile test-drive scene reuses the existing prefab and will not update its model orientation.",
                MessageType.Warning);
            if (GUILayout.Button("Rebuild DAF mobile test-drive scene"))
                CreateMobileTestScene(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
        }
    }

    private void Build()
    {
        PartData[] parts;
        try
        {
            parts = LoadParts();
        }
        catch (Exception exception)
        {
            if (Application.isBatchMode)
                throw;
            EditorUtility.DisplayDialog("DAF model import", exception.Message, "OK");
            return;
        }

        GameObject root = new GameObject("DAF_1600_F218");
        try
        {
            Bounds sourceBounds = CombineBounds(parts);
            if (sourceBounds.size.z <= 0.001f || sourceBounds.size.y <= 0.001f)
                throw new Exception("The imported DAF parts do not contain usable model bounds.");

            WheelSetup[] wheelSetups = BuildWheelSetups(parts);
            Vector3 sourceFrontAxle = (wheelSetups[0].sourceCenter + wheelSetups[1].sourceCenter) * 0.5f;
            Vector3 sourceRearAxle = (wheelSetups[2].sourceCenter + wheelSetups[3].sourceCenter) * 0.5f;
            Vector3 sourceForward = Vector3.ProjectOnPlane(sourceFrontAxle - sourceRearAxle, Vector3.up);
            Vector3 sourceCabForward = Vector3.ProjectOnPlane(parts[19].bounds.center - sourceFrontAxle, Vector3.up);
            if (sourceForward.sqrMagnitude < 0.0001f)
                throw new Exception("Could not determine the DAF forward direction from its front and rear axle geometry.");
            if (sourceCabForward.sqrMagnitude < 0.0001f ||
                Vector3.Dot(sourceCabForward.normalized, sourceForward.normalized) < 0.5f)
                throw new Exception(
                    "DAF orientation validation failed: the cab geometry does not lie ahead of the configured front axle. " +
                    "Check the imported part assignments before building the truck.");

            // Use the axle vector for orientation and the independent cab geometry as a cross-check.
            Quaternion sourceToUnity = Quaternion.FromToRotation(sourceForward.normalized, Vector3.forward);
            Vector3 verifiedForward = sourceToUnity * sourceForward.normalized;
            Vector3 verifiedCabForward = sourceToUnity * sourceCabForward.normalized;
            if (Vector3.Dot(verifiedForward, Vector3.forward) < 0.999f ||
                Vector3.Dot(verifiedCabForward, Vector3.forward) < 0.5f)
                throw new Exception("The DAF source-to-Unity forward-axis conversion failed its axle/cab validation.");

            Debug.Log(
                "[DAF orientation] Front axle " + sourceFrontAxle +
                ", rear axle " + sourceRearAxle +
                ", cab centre " + parts[19].bounds.center +
                "; verified vehicle forward maps to Unity +Z.");

            float scale = targetWidthMetres / sourceBounds.size.z;
            Vector3 ToTruckSpace(Vector3 sourcePoint) =>
                sourceToUnity * (sourcePoint - sourceBounds.center) * scale;

            Dictionary<string, Material> materials = CreateDafMaterials();

            Rigidbody body = root.AddComponent<Rigidbody>();
            body.mass = 3500f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            BoxCollider chassisCollider = root.AddComponent<BoxCollider>();
            chassisCollider.center = new Vector3(0f, -0.57f, 0f);
            chassisCollider.size = new Vector3(targetWidthMetres * 0.78f, 0.42f, sourceBounds.size.x * scale * 0.88f);

            Transform modelVisuals = new GameObject("ModelVisuals").transform;
            modelVisuals.SetParent(root.transform, false);
            modelVisuals.localPosition = -(sourceToUnity * sourceBounds.center) * scale;
            modelVisuals.localRotation = sourceToUnity;
            modelVisuals.localScale = Vector3.one * scale;
            Debug.Log(
                "[DAF orientation] Imported front-to-rear axle vector " + sourceForward +
                " maps to Unity forward " + verifiedForward + ".");

            HashSet<int> wheelPartIds = new HashSet<int> { 2, 3, 7, 8, 9, 20 };
            const int dumpBodyPartId = 22;

            int cabGlassSurfaceCount = 0;
            for (int i = 0; i < ExpectedPartCount; i++)
            {
                if (wheelPartIds.Contains(i) || i == dumpBodyPartId)
                    continue;

                GameObject part = InstantiatePart(parts[i].asset, modelVisuals, "model_part" + i);
                int appliedGlassSurfaces = ApplyPartMaterial(part, i, materials);
                if (i == 19)
                    cabGlassSurfaceCount += appliedGlassSurfaces;
                if (i == 18 && hideSpareWheelRenderer)
                    SetRenderersEnabled(part, false);
            }

            if (cabGlassSurfaceCount == 0)
            {
                Debug.LogWarning(
                    "[DAF materials] No separately identifiable window/glass renderer was found in cab part 19. " +
                    "The glass material has been generated, but the source cab must expose separate window meshes " +
                    "or material slots named glass/window/windshield before transparent glazing can be assigned.",
                    root);
            }
            else
            {
                Debug.Log("[DAF materials] Applied transparent glazing to " + cabGlassSurfaceCount +
                          " cab renderer(s).", root);
            }

            WheelCollider[] wheelColliders = new WheelCollider[wheelSetups.Length];
            Transform[] wheelVisuals = new Transform[wheelSetups.Length];

            for (int i = 0; i < wheelSetups.Length; i++)
            {
                WheelSetup setup = wheelSetups[i];
                Vector3 wheelPosition = ToTruckSpace(setup.sourceCenter);

                GameObject colliderObject = new GameObject("WheelCollider_" + setup.id);
                colliderObject.transform.SetParent(root.transform, false);
                colliderObject.transform.localPosition = wheelPosition;
                colliderObject.transform.localRotation = Quaternion.identity;

                WheelCollider wheel = colliderObject.AddComponent<WheelCollider>();
                wheel.radius = setup.sourceRadius * scale;
                wheel.suspensionDistance = 0.22f;
                wheel.mass = 95f;
                wheel.forceAppPointDistance = 0.12f;
                wheel.wheelDampingRate = 1.2f;
                wheelColliders[i] = wheel;

                Transform visualRoot = new GameObject("WheelVisual_" + setup.id).transform;
                visualRoot.SetParent(root.transform, false);
                visualRoot.localPosition = wheelPosition;
                visualRoot.localRotation = Quaternion.identity;

                foreach (int partId in setup.visualPartIds)
                {
                    GameObject part = InstantiatePart(parts[partId].asset, visualRoot, "model_part" + partId);
                    float partScale = scale;
                    if (partId == 2 || partId == 3 || partId == 7 || partId == 8 || partId == 20)
                        partScale *= WheelVisualScaleMultiplier;

                    part.transform.localPosition = -(sourceToUnity * setup.sourceCenter) * partScale;
                    part.transform.localRotation = sourceToUnity;
                    part.transform.localScale = Vector3.one * partScale;
                    ApplyPartMaterial(part, partId, materials);
                }

                wheelVisuals[i] = visualRoot;
            }

            Vector3 dumpHingeSource = new Vector3(
                parts[dumpBodyPartId].bounds.max.x - 4f,
                parts[dumpBodyPartId].bounds.min.y + 1f,
                sourceBounds.center.z);
            Transform dumpPivot = new GameObject("DumpBodyPivot").transform;
            dumpPivot.SetParent(root.transform, false);
            dumpPivot.localPosition = ToTruckSpace(dumpHingeSource);
            dumpPivot.localRotation = Quaternion.identity;

            GameObject dumpBody = InstantiatePart(parts[dumpBodyPartId].asset, dumpPivot, "DumpBody_Mesh");
            dumpBody.transform.localPosition = -(sourceToUnity * dumpHingeSource) * scale;
            dumpBody.transform.localRotation = sourceToUnity;
            dumpBody.transform.localScale = new Vector3(
                scale * DumpBodyLengthScaleMultiplier, scale, scale);

            // Scale along source X while translating the mesh so its rear edge remains fixed.
            float rearEdgeCompensation = parts[dumpBodyPartId].bounds.max.x *
                (1f - DumpBodyLengthScaleMultiplier) * scale;
            dumpBody.transform.localPosition +=
                sourceToUnity * Vector3.right * rearEdgeCompensation;

            ApplyPartMaterial(dumpBody, dumpBodyPartId, materials);

            TruckFuelSystem fuel = root.AddComponent<TruckFuelSystem>();
            SetSerializedFloat(fuel, "tankCapacityLitres", 120f);
            SetSerializedFloat(fuel, "initialFillFraction", 0.85f);

            root.AddComponent<TruckPowertrainConditionSystem>();
            TruckWorkshopSystem workshop = root.AddComponent<TruckWorkshopSystem>();
            SetSerializedBool(workshop, "useStarterPrototypeCatalogue", false);
            root.AddComponent<TruckInstanceIdentity>();

            TruckVehicleController controller = root.AddComponent<TruckVehicleController>();
            ConfigureVehicleController(controller, wheelColliders, wheelSetups, scale, sourceToUnity);
            WheelVisualSync visualSync = root.AddComponent<WheelVisualSync>();
            ConfigureWheelVisualSync(visualSync, wheelColliders, wheelVisuals);

            TruckDumpBodyController dumpController = root.AddComponent<TruckDumpBodyController>();
            ConfigureDumpController(dumpController, controller, dumpPivot);

            EnsureFolder(PrefabFolder);
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (savedPrefab == null)
                throw new Exception("Unity did not save the DAF prefab.");

            CreateSingleTruckCatalog(savedPrefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Validate the saved prefab, including its visual heading, rather than only the temporary build object.
            DAF1600F218PhysicsReadinessCheck.Validate();

            bool productionValid = controller.ValidateProductionSetup(out string validationReport);
            Debug.Log(validationReport, savedPrefab);

            if (createTestScene)
                CreateMobileTestScene(savedPrefab);

            Selection.activeObject = savedPrefab;
            string status = productionValid
                ? "DAF prefab created and its configured production checks passed."
                : "DAF prefab created, but the configured validation reported remaining setup items. See the Console.";
            string setupSummary = status +
                "\n\nThe DF615 engine baseline, 120 L tank, 3,500 kg kerb mass, 5,000 kg payload ceiling, direct service-brake torque and 2.3 m width are prototype setup values where the exact F218 build is not confirmed.";
            if (Application.isBatchMode)
                Debug.Log("[DAF CI] " + setupSummary, savedPrefab);
            else
                EditorUtility.DisplayDialog("DAF 1600 F218", setupSummary, "OK");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            if (Application.isBatchMode)
                throw;
            EditorUtility.DisplayDialog("DAF build failed", exception.Message, "OK");
        }
        finally
        {
            DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }

    private PartData[] LoadParts()
    {
        EnsureCalculatedNormals();
        PartData[] result = new PartData[ExpectedPartCount];
        for (int i = 0; i < ExpectedPartCount; i++)
        {
            string path = PartsFolder + "/model_part" + i + ".obj";
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
                throw new Exception("Missing imported part: " + path);

            MeshFilter[] filters = asset.GetComponentsInChildren<MeshFilter>(true);
            if (filters.Length == 0)
                throw new Exception("The imported part has no MeshFilter: " + path);

            result[i] = new PartData { asset = asset, bounds = GetAssetLocalBounds(asset, filters) };
        }

        return result;
    }

    private static Bounds GetAssetLocalBounds(GameObject asset, MeshFilter[] filters)
    {
        bool hasBounds = false;
        Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
        Matrix4x4 assetWorldToLocal = asset.transform.worldToLocalMatrix;

        foreach (MeshFilter filter in filters)
        {
            Mesh mesh = filter.sharedMesh;
            if (mesh == null) continue;

            Matrix4x4 toAsset = assetWorldToLocal * filter.transform.localToWorldMatrix;
            Vector3[] vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 point = toAsset.MultiplyPoint3x4(vertices[i]);
                if (!hasBounds)
                {
                    bounds = new Bounds(point, Vector3.zero);
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(point);
                }
            }
        }

        if (!hasBounds)
            throw new Exception("An imported OBJ part contains no readable mesh vertices.");
        return bounds;
    }

    private static Bounds CombineBounds(PartData[] parts)
    {
        Bounds bounds = parts[0].bounds;
        for (int i = 1; i < parts.Length; i++)
            bounds.Encapsulate(parts[i].bounds);
        return bounds;
    }

    private static WheelSetup[] BuildWheelSetups(PartData[] parts)
    {
        Vector3 rearRightCenter = (parts[7].bounds.center + parts[8].bounds.center) * 0.5f;
        return new[]
        {
            new WheelSetup
            {
                id = "front-left",
                sourceCenter = parts[2].bounds.center,
                sourceRadius = parts[2].bounds.extents.y * WheelVisualScaleMultiplier,
                visualPartIds = new[] { 2 },
                steerable = true,
                driven = false
            },
            new WheelSetup
            {
                id = "front-right",
                sourceCenter = parts[3].bounds.center,
                sourceRadius = parts[3].bounds.extents.y * WheelVisualScaleMultiplier,
                visualPartIds = new[] { 3 },
                steerable = true,
                driven = false
            },
            new WheelSetup
            {
                id = "rear-left-dual",
                sourceCenter = parts[20].bounds.center,
                sourceRadius = parts[20].bounds.extents.y * WheelVisualScaleMultiplier,
                visualPartIds = new[] { 20 },
                steerable = false,
                driven = true
            },
            new WheelSetup
            {
                id = "rear-right-dual",
                sourceCenter = rearRightCenter,
                sourceRadius = (parts[7].bounds.extents.y + parts[8].bounds.extents.y) * 0.5f * WheelVisualScaleMultiplier,
                visualPartIds = new[] { 7, 8, 9 },
                steerable = false,
                driven = true
            }
        };
    }

    private static GameObject InstantiatePart(GameObject asset, Transform parent, string name)
    {
        GameObject instance = PrefabUtility.InstantiatePrefab(asset) as GameObject;
        if (instance == null)
            instance = Instantiate(asset);

        instance.name = name;
        instance.transform.SetParent(parent, false);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;
        return instance;
    }

    private static int ApplyPartMaterial(GameObject part, int partId, Dictionary<string, Material> materials)
    {
        if (partId < 0 || partId >= PartMaterialKeys.Length)
            throw new ArgumentOutOfRangeException(nameof(partId));

        string materialKey = PartMaterialKeys[partId];
        if (string.IsNullOrEmpty(materialKey))
            return 0;

        if (!materials.TryGetValue(materialKey, out Material selected))
            throw new InvalidOperationException("No DAF material is configured for part " + partId + ": " + materialKey);

        Material glass = materials["Glass"];
        int glassSurfaceCount = 0;
        foreach (Renderer renderer in part.GetComponentsInChildren<Renderer>(true))
        {
            Material[] slots = renderer.sharedMaterials;
            bool rendererIsGlass = IsGlassName(renderer.name) || IsGlassName(renderer.gameObject.name);
            bool slotIsGlass = false;

            for (int i = 0; i < slots.Length; i++)
            {
                if (partId == 19 && (rendererIsGlass || IsGlassName(slots[i] != null ? slots[i].name : string.Empty)))
                {
                    slots[i] = glass;
                    slotIsGlass = true;
                }
                else
                {
                    slots[i] = selected;
                }
            }

            if (slots.Length > 0)
                renderer.sharedMaterials = slots;
            else
                renderer.sharedMaterial = rendererIsGlass && partId == 19 ? glass : selected;

            if (partId == 19 && (rendererIsGlass || slotIsGlass))
                glassSurfaceCount++;
        }

        return glassSurfaceCount;
    }

    private static bool IsGlassName(string value)
    {
        if (string.IsNullOrEmpty(value))
            return false;

        string normalized = value.ToLowerInvariant();
        return normalized.Contains("glass") ||
               normalized.Contains("window") ||
               normalized.Contains("windshield") ||
               normalized.Contains("windscreen") ||
               normalized.Contains("wind_screen") ||
               normalized.Contains("quarterlight");
    }

    private static void SetRenderersEnabled(GameObject part, bool enabled)
    {
        foreach (Renderer renderer in part.GetComponentsInChildren<Renderer>(true))
            renderer.enabled = enabled;
    }

    private static Dictionary<string, Material> CreateDafMaterials()
    {
        // The supplied reference RGB values define the cream paint family.
        // Surface response is authored as PBR material data; unverified factory paint codes are not claimed.
        return new Dictionary<string, Material>
        {
            { "CreamCab", CreateMaterial("DAF_Cream_Cab", new Color(220f / 255f, 216f / 255f, 206f / 255f, 1f), 0.02f, 0.72f) },
            { "CreamDump", CreateMaterial("DAF_Cream_DumpBody", new Color(209f / 255f, 205f / 255f, 194f / 255f, 1f), 0.01f, 0.42f) },
            { "Charcoal", CreateMaterial("DAF_Charcoal_Dark", new Color(0.075f, 0.082f, 0.084f, 1f), 0.12f, 0.34f) },
            { "Black", CreateMaterial("DAF_Black_Trim", new Color(0.018f, 0.021f, 0.024f, 1f), 0.08f, 0.28f) },
            { "Rubber", CreateMaterial("DAF_Rubber", new Color(0.026f, 0.029f, 0.031f, 1f), 0.00f, 0.14f) },
            { "MetalGrey", CreateMaterial("DAF_Metal_Grey", new Color(0.40f, 0.42f, 0.43f, 1f), 0.72f, 0.62f) },
            { "Glass", CreateGlassMaterial() }
        };
    }

    private static Material CreateGlassMaterial()
    {
        Shader shader = FindAvailableDafShader();
        if (shader == null)
            throw new Exception("No compatible Unity shader was found for DAF window glass.");

        string path = VehicleRoot + "/Materials/DAF_Window_Glass.mat";
        EnsureFolder(VehicleRoot + "/Materials");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null || material.shader != shader)
        {
            if (material != null)
                AssetDatabase.DeleteAsset(path);
            material = new Material(shader) { name = "DAF_Window_Glass" };
            AssetDatabase.CreateAsset(material, path);
        }

        Color tint = new Color(0.48f, 0.57f, 0.61f, 0.24f);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
        if (material.HasProperty("_Color")) material.SetColor("_Color", tint);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.96f);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.96f);
        if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
        if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
        if (material.HasProperty("_AlphaClip")) material.SetFloat("_AlphaClip", 0f);
        if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
        if (material.HasProperty("_Cull")) material.SetFloat("_Cull", 0f);
        if (material.HasProperty("_Mode")) material.SetFloat("_Mode", 3f);
        if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = (int)RenderQueue.Transparent;
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.EnableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHATEST_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Texture2D EnsureSurfaceTexture(string textureName, float variation, float frequency)
    {
        string textureFolder = VehicleRoot + "/Materials/SurfaceTextures";
        EnsureFolder(textureFolder);
        string path = textureFolder + "/" + textureName + ".png";
        Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null)
            return existing;

        const int size = 256;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGB24, true, false);
        texture.name = textureName;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                float broad = Mathf.PerlinNoise(u * frequency, v * frequency);
                float fine = Mathf.PerlinNoise(u * frequency * 4.7f + 17.3f, v * frequency * 4.7f + 9.1f);
                float grain = (broad * 0.72f + fine * 0.28f - 0.5f) * 2f;
                float value = Mathf.Clamp01(1f + grain * variation);
                texture.SetPixel(x, y, new Color(value, value, value, 1f));
            }
        }

        texture.Apply(true, false);
        System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
        DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Texture2D EnsureNormalTexture(string textureName, float frequency, float strength)
    {
        string textureFolder = VehicleRoot + "/Materials/SurfaceTextures";
        EnsureFolder(textureFolder);
        string path = textureFolder + "/" + textureName + ".png";
        Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null)
            return existing;

        const int size = 256;
        float[,] heights = new float[size, size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                float broad = Mathf.PerlinNoise(u * frequency, v * frequency);
                float fine = Mathf.PerlinNoise(u * frequency * 3.2f + 23.7f,
                    v * frequency * 3.2f + 11.9f);
                heights[x, y] = broad * 0.72f + fine * 0.28f;
            }
        }

        Texture2D texture = new Texture2D(size, size, TextureFormat.RGB24, true, true);
        texture.name = textureName;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int left = (x + size - 1) % size;
                int right = (x + 1) % size;
                int down = (y + size - 1) % size;
                int up = (y + 1) % size;
                float dx = (heights[right, y] - heights[left, y]) * strength;
                float dy = (heights[x, up] - heights[x, down]) * strength;
                Vector3 normal = new Vector3(-dx, -dy, 1f).normalized;
                texture.SetPixel(x, y, new Color(
                    normal.x * 0.5f + 0.5f,
                    normal.y * 0.5f + 0.5f,
                    normal.z * 0.5f + 0.5f, 1f));
            }
        }

        texture.Apply(true, false);
        System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
        DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.sRGBTexture = false;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static void EnsureCalculatedNormals()
    {
        for (int i = 0; i < ExpectedPartCount; i++)
        {
            string path = PartsFolder + "/model_part" + i + ".obj";
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
                throw new InvalidOperationException("Expected OBJ ModelImporter was not found: " + path);

            if (importer.importNormals != ModelImporterNormals.Calculate)
            {
                importer.importNormals = ModelImporterNormals.Calculate;
                importer.SaveAndReimport();
            }
        }
    }

    private static void ConfigureVehicleController(
        TruckVehicleController controller,
        WheelCollider[] wheels,
        WheelSetup[] wheelSetups,
        float scale,
        Quaternion sourceToUnity)
    {
        SerializedObject serialized = new SerializedObject(controller);
        SerializedProperty profile = serialized.FindProperty("profile");
        profile.FindPropertyRelative("truckId").stringValue = "daf-1600-f218";
        profile.FindPropertyRelative("displayName").stringValue = "DAF 1600 F218";
        profile.FindPropertyRelative("engineDisplacementLitres").floatValue = 6.17f;
        profile.FindPropertyRelative("ratedPowerHp").floatValue = 126f;
        profile.FindPropertyRelative("peakTorqueNm").floatValue = 382.4f;
        profile.FindPropertyRelative("idleRpm").floatValue = 650f;
        profile.FindPropertyRelative("peakTorqueRpm").floatValue = 1400f;
        profile.FindPropertyRelative("redlineRpm").floatValue = 2600f;
        profile.FindPropertyRelative("forwardGears").intValue = 5;
        profile.FindPropertyRelative("finalDriveRatio").floatValue = 5.7f;
        profile.FindPropertyRelative("reverseGearRatio").floatValue = 4f;
        profile.FindPropertyRelative("forwardGearRatios").arraySize = 0;
        profile.FindPropertyRelative("engineTorqueCurve").arraySize = 0;
        profile.FindPropertyRelative("kerbMassKg").floatValue = 3500f;
        profile.FindPropertyRelative("maxPayloadMassKg").floatValue = 5000f;
        profile.FindPropertyRelative("bodyCapacityCubicMetres").floatValue = 6f;
        profile.FindPropertyRelative("bodyFillFactor").floatValue = 1f;
        profile.FindPropertyRelative("wheelRadiusMetres").floatValue = wheelSetups[0].sourceRadius * scale;
        Vector3 frontMid = (wheelSetups[0].sourceCenter + wheelSetups[1].sourceCenter) * 0.5f;
        Vector3 rearMid = (wheelSetups[2].sourceCenter + wheelSetups[3].sourceCenter) * 0.5f;
        profile.FindPropertyRelative("wheelbaseMetres").floatValue =
            Mathf.Abs((sourceToUnity * (rearMid - frontMid)).z) * scale;
        profile.FindPropertyRelative("trackWidthMetres").floatValue =
            Mathf.Abs((sourceToUnity * (wheelSetups[0].sourceCenter - wheelSetups[1].sourceCenter)).x) * scale;
        profile.FindPropertyRelative("centerOfMassHeightMetres").floatValue = 0.45f;
        profile.FindPropertyRelative("aerodynamicDragCoefficient").floatValue = 0.8f;
        profile.FindPropertyRelative("frontalAreaSquareMetres").floatValue = 5.5f;
        profile.FindPropertyRelative("drivenAxles").intValue = 1;
        profile.FindPropertyRelative("totalAxles").intValue = 2;

        SetObjectArray(serialized.FindProperty("allWheels"), wheels);
        SetObjectArray(serialized.FindProperty("drivenWheels"), new[] { wheels[2], wheels[3] });
        SetObjectArray(serialized.FindProperty("steerableWheels"), new[] { wheels[0], wheels[1] });

        SerializedProperty axles = serialized.FindProperty("axleGroups");
        axles.arraySize = 2;
        ConfigureAxle(axles.GetArrayElementAtIndex(0), "front", 0, new[] { wheels[0], wheels[1] });
        ConfigureAxle(axles.GetArrayElementAtIndex(1), "rear", 1, new[] { wheels[2], wheels[3] });

        serialized.FindProperty("serviceBrakeTorque").floatValue = 9000f;
        serialized.FindProperty("handbrakeTorque").floatValue = 12000f;
        serialized.FindProperty("engineBrakingTorqueNm").floatValue = 90f;
        serialized.FindProperty("steeringAngle").floatValue = 28f;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureAxle(SerializedProperty axle, string id, int role, WheelCollider[] wheels)
    {
        axle.FindPropertyRelative("axleId").stringValue = id;
        axle.FindPropertyRelative("role").enumValueIndex = role;
        axle.FindPropertyRelative("hasExplicitBrakeCircuit").boolValue = false;
        axle.FindPropertyRelative("usesFrontBrakeCircuit").boolValue = false;
        axle.FindPropertyRelative("wheelColliders").arraySize = wheels.Length;
        axle.FindPropertyRelative("targetStaticDeflectionMetres").floatValue = 0.12f;
        axle.FindPropertyRelative("springRateMultiplier").floatValue = 1f;
        axle.FindPropertyRelative("dampingRatio").floatValue = 0.72f;
        for (int i = 0; i < wheels.Length; i++)
            axle.FindPropertyRelative("wheelColliders").GetArrayElementAtIndex(i).objectReferenceValue = wheels[i];
    }

    private static void SetObjectArray(SerializedProperty array, UnityEngine.Object[] values)
    {
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    private static void ConfigureWheelVisualSync(
        WheelVisualSync sync, WheelCollider[] wheels, Transform[] visuals)
    {
        SerializedObject serialized = new SerializedObject(sync);
        SetObjectArray(serialized.FindProperty("wheelColliders"), wheels);
        SetObjectArray(serialized.FindProperty("wheelMeshes"), visuals);
        serialized.FindProperty("visualRotationOffsetEuler").vector3Value = Vector3.zero;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureDumpController(
        TruckDumpBodyController dump, TruckVehicleController truck, Transform pivot)
    {
        SerializedObject serialized = new SerializedObject(dump);
        serialized.FindProperty("truck").objectReferenceValue = truck;
        serialized.FindProperty("dumpBodyPivot").objectReferenceValue = pivot;
        // Cross(forward, up) evaluates to Vector3.left; keep the explicit axis for clarity.
        serialized.FindProperty("localRotationAxis").vector3Value = Vector3.left;
        serialized.FindProperty("raiseDegreesPerSecond").floatValue = 8f;
        serialized.FindProperty("lowerDegreesPerSecond").floatValue = 12f;
        serialized.FindProperty("maximumDumpAngleDegrees").floatValue = 48f;
        serialized.FindProperty("dischargeStartAngleDegrees").floatValue = 22f;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateSingleTruckCatalog(GameObject prefab)
    {
        EnsureFolder(VehicleRoot);
        TruckPrefabCatalog catalog = AssetDatabase.LoadAssetAtPath<TruckPrefabCatalog>(CatalogPath);
        if (catalog == null)
        {
            catalog = CreateInstance<TruckPrefabCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }

        SerializedObject serialized = new SerializedObject(catalog);
        SerializedProperty entries = serialized.FindProperty("entries");
        entries.arraySize = 1;
        SerializedProperty entry = entries.GetArrayElementAtIndex(0);
        entry.FindPropertyRelative("truckId").stringValue = "daf-1600-f218";
        entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(catalog);
    }

    private void CreateMobileTestScene(GameObject prefab)
    {
        if (prefab == null)
            throw new Exception("The DAF prefab is unavailable. Build the prefab first.");

        // Keep unrelated open scenes untouched; only replace the generated DAF test scene.
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        EditorSceneManager.SetActiveScene(scene);
        try
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.48f, 0.54f, 0.62f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.34f, 0.35f, 0.34f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.15f, 0.13f, 1f);
            RenderSettings.ambientIntensity = 0.9f;
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.62f, 0.65f, 0.66f, 1f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 260f;

            GameObject sun = new GameObject("Sun");
            Light light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.color = new Color(1f, 0.94f, 0.82f, 1f);
            light.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(42f, -32f, 0f);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "DAF Test Ground";
            ground.transform.position = new Vector3(0f, -0.05f, 0f);
            ground.transform.localScale = new Vector3(14f, 1f, 14f);
            Renderer groundRenderer = ground.GetComponent<Renderer>();
            groundRenderer.sharedMaterial = CreateMaterial("DAF_TestGround_DarkEarth",
                new Color(0.28f, 0.25f, 0.20f, 1f), 0.02f, 0.16f);
            ground.AddComponent<SurfaceGripSurface>();

            GameObject truck = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            truck.name = "DAF 1600 F218 — Test Truck";
            TruckVehicleController vehicle = truck.GetComponent<TruckVehicleController>();
            WheelCollider firstWheel = truck.GetComponentInChildren<WheelCollider>();
            float spawnHeight = firstWheel == null ? 1.1f :
                Mathf.Max(0.8f, -firstWheel.transform.localPosition.y + firstWheel.radius + 0.05f);
            truck.transform.position = new Vector3(0f, spawnHeight, 0f);

            if (truck.GetComponent<PrototypeKeyboardInput>() == null)
                truck.AddComponent<PrototypeKeyboardInput>();

            GameObject cameraObject = new GameObject("Chase Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = 58f;
            PrototypeCameraFollow follow = cameraObject.AddComponent<PrototypeCameraFollow>();
            follow.SetTarget(truck.transform);
            cameraObject.transform.position =
                truck.transform.position - truck.transform.forward * 9.5f + Vector3.up * 4.8f;

            CreateEventSystem();
            Canvas canvas = CreateCanvas();
            BuildDrivingHud(canvas, truck, vehicle);
            BuildDafWorkshopTestUI(canvas, truck);

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            EnsureFolder("Assets/HeavyHaulers/Scenes");

            // Close every loaded instance of the destination scene before saving over its asset.
            // If that generated scene has unsaved edits, ask before discarding those edits.
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene openScene = SceneManager.GetSceneAt(i);
                if (!openScene.IsValid() || !openScene.isLoaded ||
                    openScene.path != TestScenePath || openScene == scene)
                    continue;

                if (openScene.isDirty &&
                    !EditorUtility.DisplayDialog(
                        "Replace DAF test-drive scene?",
                        "The currently open DAF test-drive scene has unsaved changes. Replacing it will discard those changes.",
                        "Replace scene",
                        "Cancel"))
                    throw new OperationCanceledException("DAF test-drive scene replacement was cancelled.");

                if (!EditorSceneManager.CloseScene(openScene, true))
                    throw new Exception("Could not close the previously open DAF test-drive scene before replacing it.");
            }

            if (!EditorSceneManager.SaveScene(scene, TestScenePath))
                throw new Exception("Unity could not save the DAF mobile test-drive scene.");

            AddSceneToBuildSettings(TestScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Replace the editor scene setup with the generated scene so Play uses the new HUD.
            Scene generatedScene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
            if (!generatedScene.IsValid() || !generatedScene.isLoaded)
                throw new Exception("The DAF mobile test-drive scene was saved but could not be reopened.");

            Debug.Log("DAF mobile test-drive scene created and opened. Touch controls are active on device; keyboard controls are also available in the Editor.");
        }
        finally
        {
            // OpenScene(Single) unloads the temporary additive scene on success.
            if (scene.IsValid() && scene.isLoaded && SceneManager.sceneCount > 1)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void BuildDafWorkshopTestUI(Canvas canvas, GameObject truck)
    {
        TruckWorkshopSystem workshop = truck.GetComponent<TruckWorkshopSystem>();
        if (workshop == null)
            throw new InvalidOperationException("DAF test truck is missing TruckWorkshopSystem.");

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (font == null) throw new InvalidOperationException("Unity's built-in UI font could not be loaded.");

        Button openButton = CreateButton(canvas.transform, "OpenDafWorkshop", "WORKSHOP",
            new Vector2(1f, 1f), new Vector2(-118f, -18f), new Vector2(210f, 64f), font);

        GameObject panel = CreateHudPanel(canvas.transform, "DafWorkshopTestPanel",
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.025f, 0.04f);
        panelRect.anchorMax = new Vector2(0.975f, 0.96f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().raycastTarget = true;
        panel.SetActive(false);

        Text heading = CreateText(panel.transform, "WorkshopHeading", "DAF 1600 F218 - FACTORY POWERTRAIN OPTIONS",
            font, 24, TextAnchor.MiddleLeft, new Vector2(22f, -12f), new Vector2(690f, 48f), new Vector2(0f, 1f));
        Button closeButton = CreateButton(panel.transform, "CloseDafWorkshop", "CLOSE",
            new Vector2(1f, 1f), new Vector2(-18f, -12f), new Vector2(130f, 52f), font);

        GameObject listPanel = CreateHudPanel(panel.transform, "DafWorkshopPartsPanel",
            new Vector2(0f, 0.5f), new Vector2(18f, -8f), new Vector2(390f, 590f));
        listPanel.GetComponent<Image>().raycastTarget = true;
        GameObject contentObject = new GameObject("PartsContent", typeof(RectTransform),
            typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contentObject.transform.SetParent(listPanel.transform, false);
        RectTransform contentRect = contentObject.GetComponent<RectTransform>();
        contentRect.anchorMin = Vector2.zero;
        contentRect.anchorMax = Vector2.one;
        contentRect.offsetMin = new Vector2(10f, 10f);
        contentRect.offsetMax = new Vector2(-10f, -10f);
        VerticalLayoutGroup layout = contentObject.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 7f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        contentObject.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Button partButtonPrefab = CreateButton(panel.transform, "DafWorkshopPartButtonTemplate", "PART",
            new Vector2(1f, 0f), new Vector2(-1200f, -1200f), new Vector2(2f, 2f), font);
        LayoutElement partButtonLayout = partButtonPrefab.gameObject.AddComponent<LayoutElement>();
        partButtonLayout.minHeight = 54f;
        partButtonLayout.preferredHeight = 54f;
        partButtonLayout.flexibleWidth = 1f;
        partButtonPrefab.GetComponent<Image>().color = new Color(0.12f, 0.18f, 0.23f, 0.96f);

        GameObject detailPanel = CreateHudPanel(panel.transform, "DafWorkshopDetailPanel",
            new Vector2(1f, 0.5f), new Vector2(-18f, -8f), new Vector2(560f, 590f));
        detailPanel.GetComponent<Image>().raycastTarget = true;
        Text partTitle = CreateText(detailPanel.transform, "PartTitle", "Select a factory option",
            font, 22, TextAnchor.MiddleLeft, new Vector2(14f, -12f), new Vector2(520f, 44f), new Vector2(0f, 1f));
        Text partDetails = CreateText(detailPanel.transform, "PartDetails",
            "Stop the truck, open the workshop, choose an engine, gearbox, axle or final-drive option, then inspect its before/after values.",
            font, 16, TextAnchor.UpperLeft, new Vector2(14f, -68f), new Vector2(520f, 390f), new Vector2(0f, 1f));
        partDetails.horizontalOverflow = HorizontalWrapMode.Wrap;
        partDetails.verticalOverflow = VerticalWrapMode.Overflow;
        partDetails.alignment = TextAnchor.UpperLeft;
        Text statusText = CreateText(detailPanel.transform, "WorkshopStatus",
            "Options are factory-family configurations; exact F218 serial fitment is not yet confirmed.",
            font, 14, TextAnchor.MiddleLeft, new Vector2(14f, 92f), new Vector2(520f, 58f), new Vector2(0f, 0f));
        statusText.horizontalOverflow = HorizontalWrapMode.Wrap;

        Button installButton = CreateButton(detailPanel.transform, "InstallDafOption", "APPLY OPTION",
            new Vector2(0f, 0f), new Vector2(14f, 16f), new Vector2(220f, 58f), font);
        Button removeButton = CreateButton(detailPanel.transform, "RemoveDafOption", "RESTORE DEFAULT",
            new Vector2(1f, 0f), new Vector2(-14f, 16f), new Vector2(220f, 58f), font);
        removeButton.interactable = false;

        TruckWorkshopPartListUI partList = panel.AddComponent<TruckWorkshopPartListUI>();
        SerializedObject partListData = new SerializedObject(partList);
        partListData.FindProperty("workshop").objectReferenceValue = workshop;
        partListData.FindProperty("contentRoot").objectReferenceValue = contentObject.transform;
        partListData.FindProperty("partButtonPrefab").objectReferenceValue = partButtonPrefab;
        partListData.ApplyModifiedPropertiesWithoutUndo();

        TruckWorkshopComparisonPanel comparison = panel.AddComponent<TruckWorkshopComparisonPanel>();
        SerializedObject comparisonData = new SerializedObject(comparison);
        comparisonData.FindProperty("workshop").objectReferenceValue = workshop;
        comparisonData.FindProperty("partList").objectReferenceValue = partList;
        comparisonData.FindProperty("partTitle").objectReferenceValue = partTitle;
        comparisonData.FindProperty("partDetails").objectReferenceValue = partDetails;
        comparisonData.FindProperty("statusText").objectReferenceValue = statusText;
        comparisonData.FindProperty("installButton").objectReferenceValue = installButton;
        comparisonData.FindProperty("removeButton").objectReferenceValue = removeButton;
        comparisonData.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject updatedPartListData = new SerializedObject(partList);
        updatedPartListData.FindProperty("comparisonPanel").objectReferenceValue = comparison;
        updatedPartListData.ApplyModifiedPropertiesWithoutUndo();

        openButton.onClick.AddListener(() =>
        {
            workshop.BeginWorkshopSession(true);
            panel.SetActive(true);
            partList.Refresh();
        });
        closeButton.onClick.AddListener(() =>
        {
            workshop.EndWorkshopSession();
            panel.SetActive(false);
        });
    }

    private static void BuildDrivingHud(Canvas canvas, GameObject truck, TruckVehicleController vehicle)
    {
        Transform ui = canvas.transform;
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (font == null)
            throw new Exception("Unity's built-in UI font could not be loaded.");

        // Compact telemetry stays in the upper-left and never competes with the driving controls.
        GameObject telemetryPanel = CreateHudPanel(ui, "TelemetryPanel",
            new Vector2(0f, 1f), new Vector2(80f, -50f), new Vector2(520f, 154f));
        Text speed = CreateText(telemetryPanel.transform, "Speed", "0 km/h", font, 38,
            TextAnchor.MiddleLeft, new Vector2(18f, -8f), new Vector2(220f, 54f), new Vector2(0f, 1f));
        Text rpm = CreateText(telemetryPanel.transform, "RPM", "650 rpm", font, 20,
            TextAnchor.MiddleLeft, new Vector2(18f, -65f), new Vector2(210f, 32f), new Vector2(0f, 1f));
        Text gear = CreateText(telemetryPanel.transform, "Gear", "1 | AUTO", font, 20,
            TextAnchor.MiddleLeft, new Vector2(18f, -105f), new Vector2(210f, 30f), new Vector2(0f, 1f));
        Text fuel = CreateText(telemetryPanel.transform, "Fuel", "Fuel: 102 L", font, 18,
            TextAnchor.MiddleLeft, new Vector2(270f, -12f), new Vector2(230f, 30f), new Vector2(0f, 1f));
        Text payload = CreateText(telemetryPanel.transform, "Payload", "Load: 0 kg", font, 17,
            TextAnchor.MiddleLeft, new Vector2(270f, -48f), new Vector2(230f, 28f), new Vector2(0f, 1f));
        Text engineTemp = CreateText(telemetryPanel.transform, "EngineTemp", "Engine: 85 C", font, 17,
            TextAnchor.MiddleLeft, new Vector2(270f, -82f), new Vector2(230f, 28f), new Vector2(0f, 1f));
        Text clutchTemp = CreateText(telemetryPanel.transform, "ClutchTemp", "Clutch: 45 C", font, 16,
            TextAnchor.MiddleLeft, new Vector2(270f, -116f), new Vector2(230f, 26f), new Vector2(0f, 1f));
        Text air = CreateText(telemetryPanel.transform, "Air", "Air: --", font, 15,
            TextAnchor.MiddleLeft, new Vector2(18f, -132f), new Vector2(210f, 24f), new Vector2(0f, 1f));
        Text warnings = CreateText(telemetryPanel.transform, "Warnings", "", font, 15,
            TextAnchor.MiddleLeft, new Vector2(270f, -138f), new Vector2(230f, 24f), new Vector2(0f, 1f));

        TruckTelemetryHUD telemetry = canvas.gameObject.AddComponent<TruckTelemetryHUD>();
        SerializedObject telemetryData = new SerializedObject(telemetry);
        telemetryData.FindProperty("vehicle").objectReferenceValue = vehicle;
        telemetryData.FindProperty("speedText").objectReferenceValue = speed;
        telemetryData.FindProperty("engineRpmText").objectReferenceValue = rpm;
        telemetryData.FindProperty("gearText").objectReferenceValue = gear;
        telemetryData.FindProperty("fuelText").objectReferenceValue = fuel;
        telemetryData.FindProperty("payloadText").objectReferenceValue = payload;
        telemetryData.FindProperty("engineTemperatureText").objectReferenceValue = engineTemp;
        telemetryData.FindProperty("clutchTemperatureText").objectReferenceValue = clutchTemp;
        telemetryData.FindProperty("airPressureText").objectReferenceValue = air;
        telemetryData.FindProperty("warningsText").objectReferenceValue = warnings;
        telemetryData.ApplyModifiedPropertiesWithoutUndo();

        // Truckers of Europe-style driving layout: wheel on the left, pedals on the right.
        CreateSteeringWheelControl(
            ui, vehicle, new Vector2(245f, 58f), new Vector2(330f, 330f));

        // Pedals are grouped together on the lower-right. Clutch appears only in manual mode.
        Slider clutch = CreateSlider(ui, "Clutch", new Vector2(1f, 0f),
            new Vector2(-415f, 58f), new Vector2(92f, 270f),
            Slider.Direction.BottomToTop, font, "CLUTCH");
        Slider brake = CreateSlider(ui, "ServiceBrake", new Vector2(1f, 0f),
            new Vector2(-280f, 58f), new Vector2(104f, 300f),
            Slider.Direction.BottomToTop, font, "BRAKE");
        Slider throttle = CreateSlider(ui, "Throttle", new Vector2(1f, 0f),
            new Vector2(-145f, 58f), new Vector2(104f, 300f),
            Slider.Direction.BottomToTop, font, "GAS");

        // Gear selection sits between the wheel and pedals, above the lower screen edge.
        GameObject gearPanel = CreateHudPanel(ui, "TransmissionPanel",
            new Vector2(0.5f, 0f), new Vector2(0f, 42f), new Vector2(520f, 180f));
        Button gearUp = CreateButton(gearPanel.transform, "GearUp", "GEAR +",
            new Vector2(0f, 1f), new Vector2(14f, -12f), new Vector2(145f, 66f), font);
        Button gearDown = CreateButton(gearPanel.transform, "GearDown", "GEAR -",
            new Vector2(0f, 1f), new Vector2(170f, -12f), new Vector2(145f, 66f), font);
        Button reverse = CreateButton(gearPanel.transform, "Reverse", "REVERSE",
            new Vector2(0f, 1f), new Vector2(14f, -94f), new Vector2(145f, 66f), font);
        Button neutral = CreateButton(gearPanel.transform, "Neutral", "NEUTRAL",
            new Vector2(0f, 1f), new Vector2(170f, -94f), new Vector2(145f, 66f), font);
        Button mode = CreateButton(gearPanel.transform, "TransmissionMode", "AUTO / MANUAL",
            new Vector2(1f, 1f), new Vector2(-12f, -52f), new Vector2(185f, 66f), font);

        Button handbrake = CreateButton(ui, "ParkingBrake", "PARK BRAKE",
            new Vector2(0f, 0f), new Vector2(515f, 300f), new Vector2(160f, 64f), font);
        Text handbrakeAvailability = CreateText(ui, "ParkingBrakeAvailability", string.Empty, font, 14,
            TextAnchor.MiddleLeft, new Vector2(515f, 270f), new Vector2(260f, 24f), new Vector2(0f, 0f));
        Text handbrakeState = CreateText(ui, "ParkingBrakeState", string.Empty, font, 14,
            TextAnchor.MiddleLeft, new Vector2(515f, 244f), new Vector2(260f, 24f), new Vector2(0f, 0f));

        Button raise = CreateButton(ui, "RaiseDumpBody", "RAISE BODY",
            new Vector2(1f, 1f), new Vector2(-135f, -115f), new Vector2(190f, 64f), font);
        Button lower = CreateButton(ui, "LowerDumpBody", "LOWER BODY",
            new Vector2(1f, 1f), new Vector2(-135f, -192f), new Vector2(190f, 64f), font);
        Text dumpBodyAvailability = CreateText(ui, "DumpBodyAvailability", string.Empty, font, 14,
            TextAnchor.MiddleRight, new Vector2(-135f, -222f), new Vector2(320f, 26f), new Vector2(1f, 1f));

        TruckDumpBodyController dump = truck.GetComponent<TruckDumpBodyController>();
        ContextAwareVehicleHUD contextualHud = truck.AddComponent<ContextAwareVehicleHUD>();
        SerializedObject contextualData = new SerializedObject(contextualHud);
        contextualData.FindProperty("vehicle").objectReferenceValue = vehicle;
        contextualData.FindProperty("dumpBody").objectReferenceValue = dump;
        contextualData.FindProperty("raiseDumpBodyButton").objectReferenceValue = raise;
        contextualData.FindProperty("lowerDumpBodyButton").objectReferenceValue = lower;
        contextualData.FindProperty("parkingBrakeButton").objectReferenceValue = handbrake;
        contextualData.FindProperty("dumpBodyAvailabilityText").objectReferenceValue = dumpBodyAvailability;
        contextualData.FindProperty("parkingBrakeAvailabilityText").objectReferenceValue = handbrakeAvailability;
        contextualData.FindProperty("parkingBrakeStateText").objectReferenceValue = handbrakeState;
        contextualData.ApplyModifiedPropertiesWithoutUndo();

        Text gearFeedback = CreateText(ui, "GearFeedback", "GEAR 1", font, 17,
            TextAnchor.MiddleCenter, new Vector2(0f, 0f), new Vector2(180f, 30f), new Vector2(0.5f, 0f));
        Text modeFeedback = CreateText(ui, "ModeFeedback", "AUTO", font, 17,
            TextAnchor.MiddleCenter, new Vector2(0f, 0f), new Vector2(180f, 28f), new Vector2(0.5f, 0f));
        RectTransform gearFeedbackRect = gearFeedback.rectTransform;
        gearFeedbackRect.anchoredPosition = new Vector2(0f, 12f);
        modeFeedback.rectTransform.anchoredPosition = new Vector2(0f, 42f);

        TruckTouchDrivingInput touch = truck.AddComponent<TruckTouchDrivingInput>();
        SerializedObject touchData = new SerializedObject(touch);
        touchData.FindProperty("vehicle").objectReferenceValue = vehicle;
        touchData.FindProperty("steeringSlider").objectReferenceValue = null;
        touchData.FindProperty("gearUpButton").objectReferenceValue = gearUp;
        touchData.FindProperty("gearDownButton").objectReferenceValue = gearDown;
        touchData.FindProperty("reverseButton").objectReferenceValue = reverse;
        touchData.FindProperty("neutralButton").objectReferenceValue = neutral;
        touchData.FindProperty("transmissionModeButton").objectReferenceValue = mode;
        touchData.FindProperty("gearStatusText").objectReferenceValue = gearFeedback;
        touchData.FindProperty("transmissionModeText").objectReferenceValue = modeFeedback;
        touchData.ApplyModifiedPropertiesWithoutUndo();

        TruckPedalInput pedals = truck.AddComponent<TruckPedalInput>();
        SerializedObject pedalData = new SerializedObject(pedals);
        SerializedProperty bindings = pedalData.FindProperty("pedals");
        bindings.arraySize = 3;
        ConfigurePedal(bindings.GetArrayElementAtIndex(0), TruckPedalKind.Throttle, throttle);
        ConfigurePedal(bindings.GetArrayElementAtIndex(1), TruckPedalKind.ServiceBrake, brake);
        ConfigurePedal(bindings.GetArrayElementAtIndex(2), TruckPedalKind.Clutch, clutch);
        pedalData.FindProperty("vehicle").objectReferenceValue = vehicle;
        pedalData.ApplyModifiedPropertiesWithoutUndo();

    }

    private static GameObject CreateHudPanel(Transform parent, string name,
        Vector2 anchor, Vector2 position, Vector2 size)
    {
        GameObject panel = new GameObject(name,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(anchor.x, anchor.y);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = panel.GetComponent<Image>();
        image.color = new Color(0.025f, 0.04f, 0.055f, 0.78f);
        image.raycastTarget = false;
        return panel;
    }

    private static TruckSteeringWheelTouchInput CreateSteeringWheelControl(
        Transform parent, TruckVehicleController vehicle, Vector2 position, Vector2 size)
    {
        GameObject wheelObject = new GameObject("SteeringWheelTouchArea",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        wheelObject.transform.SetParent(parent, false);
        RectTransform touchArea = wheelObject.GetComponent<RectTransform>();
        touchArea.anchorMin = Vector2.zero;
        touchArea.anchorMax = Vector2.zero;
        touchArea.pivot = new Vector2(0.5f, 0f);
        touchArea.anchoredPosition = position;
        touchArea.sizeDelta = size;

        Image hitArea = wheelObject.GetComponent<Image>();
        hitArea.color = new Color(0f, 0f, 0f, 0.015f);
        hitArea.raycastTarget = true;

        RectTransform wheelVisual = CreateSteeringWheelGraphic(wheelObject.transform);
        TruckSteeringWheelTouchInput touch = wheelObject.AddComponent<TruckSteeringWheelTouchInput>();
        touch.Configure(vehicle, touchArea, wheelVisual);
        return touch;
    }

    private static RectTransform CreateSteeringWheelGraphic(Transform parent)
    {
        GameObject root = new GameObject("SteeringWheelGraphic", typeof(RectTransform));
        root.transform.SetParent(parent, false);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.anchoredPosition = Vector2.zero;
        rootRect.sizeDelta = new Vector2(286f, 286f);

        Sprite knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        CreateWheelDisc(root.transform, "WheelOuter", new Vector2(286f, 286f),
            new Color(0.025f, 0.03f, 0.035f, 0.96f), knob);
        CreateWheelDisc(root.transform, "WheelInner", new Vector2(244f, 244f),
            new Color(0.16f, 0.18f, 0.19f, 1f), knob);
        CreateWheelSpoke(root.transform, "TopSpoke", new Vector2(20f, 100f),
            new Vector2(0f, 58f), 0f);
        CreateWheelSpoke(root.transform, "LeftSpoke", new Vector2(20f, 94f),
            new Vector2(-48f, -40f), 132f);
        CreateWheelSpoke(root.transform, "RightSpoke", new Vector2(20f, 94f),
            new Vector2(48f, -40f), -132f);
        CreateWheelDisc(root.transform, "WheelHub", new Vector2(82f, 82f),
            new Color(0.045f, 0.055f, 0.06f, 1f), knob);
        return rootRect;
    }

    private static void CreateWheelDisc(Transform parent, string name, Vector2 size, Color color, Sprite sprite)
    {
        GameObject imageObject = new GameObject(name,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
        Image image = imageObject.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
    }

    private static void CreateWheelSpoke(Transform parent, string name, Vector2 size,
        Vector2 position, float rotation)
    {
        GameObject imageObject = new GameObject(name,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localRotation = Quaternion.Euler(0f, 0f, rotation);
        Image image = imageObject.GetComponent<Image>();
        image.color = new Color(0.045f, 0.055f, 0.06f, 1f);
        image.raycastTarget = false;
    }

    private static void ConfigurePedal(SerializedProperty binding, TruckPedalKind kind, Slider slider)
    {
        binding.FindPropertyRelative("pedal").enumValueIndex = (int)kind;
        binding.FindPropertyRelative("mode").enumValueIndex = (int)TruckPedalInputMode.Slider;
        binding.FindPropertyRelative("slider").objectReferenceValue = slider;
        binding.FindPropertyRelative("sensitivity").floatValue = 1f;
        binding.FindPropertyRelative("riseRate").floatValue = 4f;
        binding.FindPropertyRelative("releaseRate").floatValue = 8f;
        binding.FindPropertyRelative("clutchBitePoint").floatValue = 0.45f;
        binding.FindPropertyRelative("clutchBiteWidth").floatValue = 0.12f;
    }

    private static Slider CreateSlider(
        Transform parent, string name, Vector2 anchor, Vector2 position,
        Vector2 size, Slider.Direction direction, Font font, string label)
    {
        GameObject sliderObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Slider));
        sliderObject.transform.SetParent(parent, false);
        RectTransform rect = sliderObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image background = sliderObject.GetComponent<Image>();
        background.color = new Color(0.05f, 0.07f, 0.09f, 0.82f);
        // The slider root must receive pointer events when the user presses the track.
        background.raycastTarget = true;

        Slider slider = sliderObject.GetComponent<Slider>();
        // Defer Slider.OnEnable until its fill and handle references are fully assigned.
        slider.enabled = false;
        slider.direction = direction;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0f;
        slider.interactable = true;

        // Use Unity's standard Slider hierarchy so the handle has a real travel area.
        GameObject fillAreaObject = new GameObject("Fill Area", typeof(RectTransform));
        fillAreaObject.transform.SetParent(sliderObject.transform, false);
        RectTransform fillArea = fillAreaObject.GetComponent<RectTransform>();
        fillArea.anchorMin = Vector2.zero;
        fillArea.anchorMax = Vector2.one;
        fillArea.offsetMin = new Vector2(10f, 10f);
        fillArea.offsetMax = new Vector2(-10f, -10f);

        GameObject fillObject = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fillObject.transform.SetParent(fillAreaObject.transform, false);
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        Image fillImage = fillObject.GetComponent<Image>();
        fillImage.color = new Color(0.92f, 0.58f, 0.12f, 0.9f);
        fillImage.raycastTarget = false;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = direction == Slider.Direction.BottomToTop
            ? Image.FillMethod.Vertical
            : Image.FillMethod.Horizontal;
        fillImage.fillOrigin = 0;
        slider.fillRect = fillRect;

        GameObject handleAreaObject = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleAreaObject.transform.SetParent(sliderObject.transform, false);
        RectTransform handleArea = handleAreaObject.GetComponent<RectTransform>();
        handleArea.anchorMin = Vector2.zero;
        handleArea.anchorMax = Vector2.one;
        handleArea.offsetMin = new Vector2(10f, 10f);
        handleArea.offsetMax = new Vector2(-10f, -10f);

        GameObject handleObject = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        handleObject.transform.SetParent(handleAreaObject.transform, false);
        RectTransform handleRect = handleObject.GetComponent<RectTransform>();
        handleRect.anchorMin = new Vector2(0.5f, 0.5f);
        handleRect.anchorMax = new Vector2(0.5f, 0.5f);
        handleRect.sizeDelta = new Vector2(42f, 42f);
        Image handleImage = handleObject.GetComponent<Image>();
        handleImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        handleImage.type = Image.Type.Simple;
        handleImage.color = Color.white;
        handleImage.raycastTarget = true;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImage;

        Text labelText = CreateText(sliderObject.transform, "Label", label, font, 16,
            TextAnchor.MiddleCenter, Vector2.zero, size, new Vector2(0.5f, 0.5f));
        labelText.raycastTarget = false;
        // Keep the white knob visually above the centered label text.
        handleAreaObject.transform.SetAsLastSibling();
        slider.enabled = true;
        slider.SetValueWithoutNotify(0f);
        return slider;
    }

    private static Button CreateButton(
        Transform parent, string name, string label, Vector2 anchor, Vector2 position, Vector2 size, Font font)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, anchor.y >= 0.5f ? 1f : 0f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.08f, 0.11f, 0.14f, 0.88f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;

        Text text = CreateText(buttonObject.transform, "Label", label, font, 18,
            TextAnchor.MiddleCenter, Vector2.zero, size, new Vector2(0.5f, 0.5f));
        text.raycastTarget = false;
        return button;
    }

    private static Text CreateText(
        Transform parent, string name, string value, Font font, int fontSize,
        TextAnchor alignment, Vector2 position, Vector2 size, Vector2 anchor)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(anchor.x, anchor.y);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Text text = textObject.GetComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.text = value;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private static Canvas CreateCanvas()
    {
        GameObject canvasObject = new GameObject("GameplayCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(2400f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    private static void CreateEventSystem()
    {
        // The project is configured for the legacy Input Manager, so use its matching UI module.
        GameObject eventSystemObject = new GameObject(
            "EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        EventSystem eventSystem = eventSystemObject.GetComponent<EventSystem>();
        eventSystem.sendNavigationEvents = true;
    }

    private static void AddSceneToBuildSettings(string path)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = 0; i < scenes.Count; i++)
        {
            if (scenes[i].path != path) continue;
            scenes[i] = new EditorBuildSettingsScene(path, true);
            EditorBuildSettings.scenes = scenes.ToArray();
            return;
        }

        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static Material CreateMaterial(string name, Color color, float metallic, float smoothness)
    {
        string folder = VehicleRoot + "/Materials";
        EnsureFolder(folder);
        string path = folder + "/" + name + ".mat";

        Shader shader = FindAvailableDafShader();
        if (shader == null)
            throw new Exception("No compatible Unity material shader was found.");

        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null && material.shader != shader)
        {
            // Recreate stale materials when the active render-pipeline shader changes.
            AssetDatabase.DeleteAsset(path);
            material = null;
        }

        if (material == null)
        {
            material = new Material(shader);
            material.name = name;
            AssetDatabase.CreateAsset(material, path);
        }

        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);

        float variation = name.Contains("Rubber") ? 0.075f :
                          name.Contains("Metal") ? 0.028f :
                          name.Contains("Charcoal") || name.Contains("Black") ? 0.022f : 0.014f;
        float frequency = name.Contains("Rubber") ? 22f :
                          name.Contains("Metal") ? 15f : 11f;
        Texture2D surfaceTexture = EnsureSurfaceTexture(name + "_Surface", variation, frequency);
        if (surfaceTexture != null)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", surfaceTexture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", surfaceTexture);
        }

        // Subtle procedural normal detail gives paint, rubber and metal a more dimensional response.
        if (!name.Contains("Glass"))
        {
            Texture2D normalTexture = EnsureNormalTexture(name + "_Normal_v2", frequency,
                name.Contains("Rubber") ? 5f : name.Contains("Metal") ? 2f : 0.8f);
            if (normalTexture != null && material.HasProperty("_BumpMap"))
            {
                material.SetTexture("_BumpMap", normalTexture);
                if (material.HasProperty("_BumpScale"))
                    material.SetFloat("_BumpScale", name.Contains("Rubber") ? 0.32f :
                        name.Contains("Metal") ? 0.18f : 0.08f);
                material.EnableKeyword("_NORMALMAP");
            }
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static Shader FindAvailableDafShader()
    {
        bool scriptablePipelineActive = GraphicsSettings.currentRenderPipeline != null;
        string[] candidates = scriptablePipelineActive
            ? new[] { "Universal Render Pipeline/Lit", "Standard", "Diffuse" }
            : new[] { "Standard", "Universal Render Pipeline/Lit", "Diffuse" };

        foreach (string candidate in candidates)
        {
            Shader shader = Shader.Find(candidate);
            if (shader != null)
                return shader;
        }

        return null;
    }

    private static void SetSerializedFloat(Component component, string propertyName, float value)
    {
        SerializedObject serialized = new SerializedObject(component);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
            throw new Exception("Missing serialized property: " + propertyName);
        property.floatValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetSerializedBool(Component component, string propertyName, bool value)
    {
        SerializedObject serialized = new SerializedObject(component);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
            throw new Exception("Missing serialized property: " + propertyName);
        property.boolValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        if (parts.Length == 0 || parts[0] != "Assets")
            throw new Exception("Asset output must be inside the Assets folder.");

        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
            {
                if (AssetDatabase.CreateFolder(current, parts[i]) == string.Empty)
                    throw new Exception("Could not create Unity folder: " + next);
            }
            current = next;
        }
    }

    private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
