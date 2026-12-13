#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using HeavyHaulers.Vehicle;
using HeavyHaulers.Audio;
using HeavyHaulers.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Authors the minimum real runtime services and one playable starter truck for the Atbara opening release.
    /// Truck powertrain and axle fitment values marked provisional are gameplay calibration, not factory claims.
    /// </summary>
    public static class AtbaraMvpRuntimeAuthoring
    {
        private const string RootFolder = "Assets/HeavyHaulers/Generated/MVP";
        private const string AudioRoot = "Assets/HeavyHaulers/Audio/Runtime/";
        private const string ManPrefabPath = "Assets/HeavyHaulers/Vehicles/ExternalCandidates/MAN_TGS_8x4/Prefabs/MAN_TGS_8x4.prefab";
        private const string CatalogPath = RootFolder + "/TruckPrefabCatalog.asset";
        private const string SandPath = RootFolder + "/Materials/Sand.asset";
        private const string ContractPath = RootFolder + "/Contracts/AtbaraSandDelivery.asset";
        private const string RoadCatalogPath = RootFolder + "/AtbaraLoadingRoadNetwork.asset";
        private const string DeliveryRoadCatalogPath = RootFolder + "/AtbaraDeliveryRoadNetwork.asset";
        private const string RoadGripPath = RootFolder + "/Materials/AtbaraRoadGrip.asset";
        private const string SandGripPath = RootFolder + "/Materials/AtbaraLooseSandGrip.asset";
        private const string AsphaltGripPath = RootFolder + "/Materials/AtbaraWornAsphaltGrip.asset";
        private const string GarageOfferCatalogPath = RootFolder + "/AtbaraGarageOffers.asset";
                private const string ManTruckId = "man-tgs-8x4-medium-height-tipper";
        private const string DeliverySiteId = "atbara-site-east-01";
        private const string SupplierSiteId = "atbara-quarry-west-01";

        public static void BuildCurrentScene(Action completed = null)
        {
            GameObject manRuntimePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ManPrefabPath);
            if (manRuntimePrefab == null ||
                manRuntimePrefab.GetComponent<TruckVehicleController>() == null ||
                manRuntimePrefab.GetComponent<TruckWorkshopSystem>() == null)
            {
                TruckCandidateModelInstaller.InstallForReleaseBuild(() => BuildCurrentScene(completed));
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            EnsureFolder("Assets/HeavyHaulers/Generated");
            EnsureFolder(RootFolder);
            EnsureFolder(RootFolder + "/Vehicles");
            EnsureFolder(RootFolder + "/Materials");
            EnsureFolder(RootFolder + "/Contracts");
            EnsureFolder(RootFolder + "/Routes");

            GameObject truckPrefab = manRuntimePrefab;
            TruckPrefabCatalog catalog = CreateTruckCatalog(truckPrefab);
            CreateEmptyGarageOfferCatalog();
            PayloadMaterialDefinition sand = CreateSandDefinition();
            DeliveryContractDefinition contract = CreateStarterContract();

            GameObject services = new GameObject("Atbara MVP Career Services");
            Undo.RegisterCreatedObjectUndo(services, "Create Atbara MVP Career Services");
            WorldAudioAmbience worldAudio = services.AddComponent<WorldAudioAmbience>();
            ConfigureWorldAudioAmbience(worldAudio);
            CompanySaveSystem save = services.AddComponent<CompanySaveSystem>();
            TruckGarageSpawnService garage = services.AddComponent<TruckGarageSpawnService>();
            CompanyContractBoard board = services.AddComponent<CompanyContractBoard>();
            CreateNavigationServices(services.transform);

            GameObject spawnObject = new GameObject("MAN TGS 8x4 Starter Spawn");
            spawnObject.transform.SetParent(services.transform, false);
            spawnObject.transform.position = new Vector3(-20f, 1.15f, -30f);
            spawnObject.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

            GameObject truckParent = new GameObject("Active Truck Runtime");
            truckParent.transform.SetParent(services.transform, false);

            GameObject garageSpawn = new GameObject("GarageSpawnPoint");
            garageSpawn.transform.SetParent(services.transform, false);
            garageSpawn.transform.position = new Vector3(82f, 1.15f, 48f);
            garageSpawn.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            SerializedObject garageData = new SerializedObject(garage);
            SetObject(garageData, "companySave", save);
            SetObject(garageData, "prefabCatalog", catalog);
            SetObject(garageData, "spawnedTruckParent", truckParent.transform);
            garageData.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject boardData = new SerializedObject(board);
            SetObjectArray(boardData, "availableContracts", new UnityEngine.Object[] { contract });
            boardData.ApplyModifiedPropertiesWithoutUndo();

            GameObject supplier = CreateWorkSite("Atbara Sand Supplier", SupplierSiteId,
                WorldWorkSiteKind.Quarry, false, new Vector3(12f, 0f, 96f));
            BoxCollider loadingTrigger = supplier.AddComponent<BoxCollider>();
            loadingTrigger.isTrigger = true;
            loadingTrigger.size = new Vector3(27f, 4f, 16f);
            MaterialLoadingStation station = supplier.AddComponent<MaterialLoadingStation>();
            SerializedObject stationData = new SerializedObject(station);
            SetObject(stationData, "material", sand);
            SetString(stationData, "stockpileId", "atbara-sand-stockpile-01");
            SetObject(stationData, "workSiteIdentity", supplier.GetComponent<WorldWorkSiteIdentity>());
            SetFloat(stationData, "startingStockVolumeCubicMetres", 120f);
            SetLong(stationData, "restockPricePerCubicMetreFundUnits", 0L);
            SetFloat(stationData, "maximumLoadingSpeedKph", 0.5f);
            SetFloat(stationData, "loadedMaterialVerticalCenterMetres", 0.75f);
            stationData.ApplyModifiedPropertiesWithoutUndo();

            GameObject workshopYard = new GameObject("Atbara Physical Workshop Yard");
            workshopYard.transform.position = new Vector3(82f, 0f, 34f);
            BoxCollider workshopTrigger = workshopYard.AddComponent<BoxCollider>();
            workshopTrigger.isTrigger = true;
            workshopTrigger.size = new Vector3(28f, 4f, 18f);
            workshopYard.AddComponent<TruckWorkshopZone>();

            GameObject deliverySite = CreateWorkSite("Atbara East Construction Delivery Site",
                DeliverySiteId, WorldWorkSiteKind.ConstructionSite, true, new Vector3(42f, 0f, 69f));
            BoxCollider deliveryTrigger = deliverySite.AddComponent<BoxCollider>();
            deliveryTrigger.isTrigger = true;
            deliveryTrigger.size = new Vector3(28f, 4f, 24f);
            ContractDeliveryZone deliveryZone = deliverySite.AddComponent<ContractDeliveryZone>();
            SerializedObject deliveryData = new SerializedObject(deliveryZone);
            SetObject(deliveryData, "contractBoard", board);
            SetString(deliveryData, "deliverySiteId", DeliverySiteId);
            SetObject(deliveryData, "deliveryCompleteClip", LoadAudio("UI/delivery_complete.wav"));
            SetObject(deliveryData, "workSiteIdentity", deliverySite.GetComponent<WorldWorkSiteIdentity>());
            deliveryData.ApplyModifiedPropertiesWithoutUndo();

            CompanyCareerBootstrap bootstrap = services.AddComponent<CompanyCareerBootstrap>();
            SerializedObject bootstrapData = new SerializedObject(bootstrap);
            SetObject(bootstrapData, "companySave", save);
            SetObject(bootstrapData, "garageSpawnService", garage);
            SetObject(bootstrapData, "contractBoard", board);
            SetObjectArray(bootstrapData, "materialLoadingStations",
                new UnityEngine.Object[] { station });
            SetObject(bootstrapData, "initialTruckSpawnPoint", spawnObject.transform);
            SetObject(bootstrapData, "deliveryNavigationCatalog",
                AssetDatabase.LoadAssetAtPath<RoadNetworkCatalog>(DeliveryRoadCatalogPath));
            SetString(bootstrapData, "deliveryRouteId", "atbara-delivery-target");
            SetBool(bootstrapData, "initializeOnStart", false);
            SetBool(bootstrapData, "createCareerWhenNoSaveExists", false);
            SetLong(bootstrapData, "startingFunds", 250000L);
            SetString(bootstrapData, "starterTruckId", ManTruckId);
            SetBool(bootstrapData, "initializeMaterialStockpiles", true);
            SetBool(bootstrapData, "spawnActiveTruck", true);
            bootstrapData.ApplyModifiedPropertiesWithoutUndo();

            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                TruckFollowCamera follow = mainCamera.GetComponent<TruckFollowCamera>();
                if (follow == null)
                    follow = mainCamera.gameObject.AddComponent<TruckFollowCamera>();
                follow.Configure(garage);
            }

            CreateSupplierAndDeliveryApproach();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            completed?.Invoke();
        }

        private static GameObject CreateStarterTruckPrefab()
        {
            GameObject manPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ManPrefabPath);
            if (manPrefab == null)
                throw new InvalidOperationException("The MAN TGS 8x4 runtime prefab has not been installed.");
            return manPrefab;
        }

        private static void CreateWheel(Transform parent, string label, float x, float z, Material material,
            List<WheelCollider> all, List<WheelCollider> controlGroup, List<Transform> meshes,
            WheelCollider[] axle, int index)
        {
            GameObject colliderObject = new GameObject(label + " WheelCollider");
            colliderObject.transform.SetParent(parent, false);
            colliderObject.transform.localPosition = new Vector3(x, -0.65f, z);
            WheelCollider wheel = colliderObject.AddComponent<WheelCollider>();
            wheel.radius = 0.45f;
            wheel.mass = 55f;
            wheel.suspensionDistance = 0.24f;
            JointSpring spring = wheel.suspensionSpring;
            spring.spring = 175000f;
            spring.damper = 24000f;
            spring.targetPosition = 0.48f;
            wheel.suspensionSpring = spring;
            WheelFrictionCurve forward = wheel.forwardFriction;
            forward.stiffness = 1.0f;
            wheel.forwardFriction = forward;
            WheelFrictionCurve sideways = wheel.sidewaysFriction;
            sideways.stiffness = 1.05f;
            wheel.sidewaysFriction = sideways;

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            visual.name = label + " Tyre";
            visual.transform.SetParent(parent, false);
            visual.transform.localPosition = colliderObject.transform.localPosition;
            visual.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            visual.transform.localScale = new Vector3(0.88f, 0.20f, 0.88f);
            visual.GetComponent<Renderer>().sharedMaterial = material;
            Collider visualCollider = visual.GetComponent<Collider>();
            if (visualCollider != null) UnityEngine.Object.DestroyImmediate(visualCollider);

            all.Add(wheel);
            controlGroup.Add(wheel);
            meshes.Add(visual.transform);
            axle[index] = wheel;
        }

        private static GameObject CreateWorkSite(string name, string siteId, WorldWorkSiteKind kind,
            bool acceptsDeliveries, Vector3 position)
        {
            GameObject site = new GameObject(name);
            site.transform.position = position;
            WorldWorkSiteIdentity identity = site.AddComponent<WorldWorkSiteIdentity>();
            SerializedObject data = new SerializedObject(identity);
            SetString(data, "siteId", siteId);
            SetString(data, "regionId", "atbara");
            SetEnum(data, "kind", (int)kind);
            SetBool(data, "acceptsContractDeliveries", acceptsDeliveries);
            data.ApplyModifiedPropertiesWithoutUndo();
            return site;
        }

        private static TruckPrefabCatalog CreateTruckCatalog(GameObject manPrefab)
        {
            if (manPrefab == null ||
                manPrefab.GetComponent<TruckVehicleController>() == null ||
                manPrefab.GetComponent<TruckWorkshopSystem>() == null)
                throw new InvalidOperationException("The installed MAN TGS 8x4 prefab is missing required runtime components.");

            TruckPrefabCatalog catalog = AssetDatabase.LoadAssetAtPath<TruckPrefabCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<TruckPrefabCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            SerializedObject data = new SerializedObject(catalog);
            SerializedProperty entries = data.FindProperty("entries");
            entries.arraySize = 1;
            SerializedProperty entry = entries.GetArrayElementAtIndex(0);
            SetString(entry, "truckId", ManTruckId);
            SetObject(entry, "prefab", manPrefab);
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static void CreateEmptyGarageOfferCatalog()
        {
            TruckGarageOfferCatalog catalog =
                AssetDatabase.LoadAssetAtPath<TruckGarageOfferCatalog>(GarageOfferCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<TruckGarageOfferCatalog>();
                AssetDatabase.CreateAsset(catalog, GarageOfferCatalogPath);
            }

            SerializedObject data = new SerializedObject(catalog);
            SerializedProperty offers = data.FindProperty("offers");
            offers.arraySize = 0;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }

        private static PayloadMaterialDefinition CreateSandDefinition()
        {
            PayloadMaterialDefinition material = AssetDatabase.LoadAssetAtPath<PayloadMaterialDefinition>(SandPath);
            if (material == null)
            {
                material = ScriptableObject.CreateInstance<PayloadMaterialDefinition>();
                AssetDatabase.CreateAsset(material, SandPath);
            }
            SerializedObject data = new SerializedObject(material);
            SetEnum(data, "materialType", (int)PayloadMaterialType.Sand);
            SetFloat(data, "bulkDensityKgPerCubicMetre", 1600f);
            SetFloat(data, "visualScale", 1f);
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(material);
            return material;
        }

        private static DeliveryContractDefinition CreateStarterContract()
        {
            DeliveryContractDefinition contract = AssetDatabase.LoadAssetAtPath<DeliveryContractDefinition>(ContractPath);
            if (contract == null)
            {
                contract = ScriptableObject.CreateInstance<DeliveryContractDefinition>();
                AssetDatabase.CreateAsset(contract, ContractPath);
            }
            SerializedObject data = new SerializedObject(contract);
            SetString(data, "contractId", "atbara-sand-001");
            SetString(data, "displayName", "Sand delivery - East Atbara site");
            SetString(data, "deliverySiteId", DeliverySiteId);
            SetString(data, "description", "Load 3.0 m3 of sand from the Atbara supplier and deliver it to the east construction site.");
            SetEnum(data, "requiredMaterial", (int)PayloadMaterialType.Sand);
            SetFloat(data, "requiredVolumeCubicMetres", 3f);
            SetLong(data, "rewardFunds", 8500L);
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(contract);
            return contract;
        }

        private static void CreateNavigationServices(Transform parent)
        {
            SurfaceGrip grip = AssetDatabase.LoadAssetAtPath<SurfaceGrip>(RoadGripPath);
            if (grip == null)
            {
                grip = ScriptableObject.CreateInstance<SurfaceGrip>();
                AssetDatabase.CreateAsset(grip, RoadGripPath);
            }
            grip.material = GroundMaterial.CompactedDirt;
            grip.forwardGrip = 0.92f;
            grip.sidewaysGrip = 0.88f;
            grip.rollingResistance = 0.035f;
            grip.sinkFactor = 0.08f;
            EditorUtility.SetDirty(grip);

            SurfaceGrip sandGrip = CreateSurfaceGrip(SandGripPath, GroundMaterial.LooseSand,
                0.62f, 0.55f, 0.13f, 0.30f);
            SurfaceGrip asphaltGrip = CreateSurfaceGrip(AsphaltGripPath, GroundMaterial.Asphalt,
                1.05f, 1.0f, 0.02f, 0f);
            ApplySceneSurfaceProfiles(grip, sandGrip, asphaltGrip);

            Material roadMaterial = MakeMaterial("AtbaraMvpRoad", new Color(0.27f, 0.25f, 0.21f));
            RoadSurfaceSection loadingTarget = CreateNavigationSection("Atbara Sand Loading Target",
                RootFolder + "/Routes/AtbaraLoadingTarget.prefab", grip, roadMaterial, new[]
                {
                    new Vector3(12f, 0.02f, 95.5f),
                    new Vector3(12f, 0.02f, 96.5f)
                });
            RoadSurfaceSection deliveryTarget = CreateNavigationSection("Atbara East Delivery Target",
                RootFolder + "/Routes/AtbaraDeliveryTarget.prefab", grip, roadMaterial, new[]
                {
                    new Vector3(42f, 0.02f, 68.5f),
                    new Vector3(42f, 0.02f, 69.5f)
                });

            RoadNetworkCatalog loadingCatalog = CreateRoadCatalog(
                RoadCatalogPath, "atbara-loading-target", loadingTarget);
            CreateRoadCatalog(DeliveryRoadCatalogPath, "atbara-delivery-target", deliveryTarget);

            RoadNavigationTracker tracker = parent.gameObject.AddComponent<RoadNavigationTracker>();
            SerializedObject trackerData = new SerializedObject(tracker);
            SetObject(trackerData, "catalog", loadingCatalog);
            SetString(trackerData, "destinationRouteId", "atbara-loading-target");
            SetFloat(trackerData, "roadCaptureDistanceMetres", 12f);
            SetFloat(trackerData, "updateIntervalSeconds", 0.25f);
            trackerData.ApplyModifiedPropertiesWithoutUndo();

            OffRoadTerrainRoutePlanner planner = parent.gameObject.AddComponent<OffRoadTerrainRoutePlanner>();
            SerializedObject plannerData = new SerializedObject(planner);
            SetObject(plannerData, "navigationTracker", tracker);
            SetFloat(plannerData, "automaticRefreshSeconds", 8f);
            SetFloat(plannerData, "minimumTruckMovementForRefreshMetres", 8f);
            plannerData.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RoadNetworkCatalog CreateRoadCatalog(string path, string routeId,
            RoadSurfaceSection section)
        {
            RoadNetworkCatalog catalog = AssetDatabase.LoadAssetAtPath<RoadNetworkCatalog>(path);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<RoadNetworkCatalog>();
                AssetDatabase.CreateAsset(catalog, path);
            }

            SerializedObject data = new SerializedObject(catalog);
            SerializedProperty routes = data.FindProperty("routes");
            routes.arraySize = 1;
            ConfigureRoute(routes.GetArrayElementAtIndex(0), routeId, "atbara", "atbara", section);
            data.FindProperty("connections").arraySize = 0;
            data.FindProperty("junctions").arraySize = 0;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static SurfaceGrip CreateSurfaceGrip(string path, GroundMaterial material,
            float forward, float sideways, float rolling, float sink)
        {
            SurfaceGrip profile = AssetDatabase.LoadAssetAtPath<SurfaceGrip>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<SurfaceGrip>();
                AssetDatabase.CreateAsset(profile, path);
            }
            profile.material = material;
            profile.forwardGrip = forward;
            profile.sidewaysGrip = sideways;
            profile.rollingResistance = rolling;
            profile.sinkFactor = sink;
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void ApplySceneSurfaceProfiles(SurfaceGrip dirt, SurfaceGrip sand, SurfaceGrip asphalt)
        {
            GameObject ground = GameObject.Find("Atbara Ground - visual placeholder");
            AssignSurfaceProfile(ground, sand);
            Renderer[] renderers = UnityEngine.Object.FindObjectsByType<Renderer>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null) continue;
                string objectName = renderer.gameObject.name;
                if (objectName.Contains("Main Dirt-Asphalt Road") ||
                    objectName.Contains("Road shoulder") || objectName.Contains("Broken road patch"))
                    AssignSurfaceProfile(renderer.gameObject, asphalt);
                else if (objectName.Contains("access road") || objectName.Contains("Active construction yard"))
                    AssignSurfaceProfile(renderer.gameObject, dirt);
                else if (objectName.Contains("Sand stockpile"))
                    AssignSurfaceProfile(renderer.gameObject, sand);
            }
        }

        private static void AssignSurfaceProfile(GameObject target, SurfaceGrip profile)
        {
            if (target == null || profile == null || target.GetComponent<Collider>() == null)
                return;
            SurfaceGripSurface surface = target.GetComponent<SurfaceGripSurface>();
            if (surface == null)
                surface = target.AddComponent<SurfaceGripSurface>();
            surface.SetProfile(profile);
            EditorUtility.SetDirty(surface);
        }

        private static RoadSurfaceSection CreateNavigationSection(string name, string prefabPath,
            SurfaceGrip grip, Material material, Vector3[] points)
        {
            GameObject sectionObject = new GameObject(name);
            RoadSurfaceSection section = sectionObject.AddComponent<RoadSurfaceSection>();
            SerializedObject sectionData = new SerializedObject(section);
            SetObject(sectionData, "surfaceProfile", grip);
            SetObject(sectionData, "visualMaterial", material);
            SetBool(sectionData, "generateAtRuntime", false);
            SetInt(sectionData, "longitudinalSegmentsPerSpan", 12);
            SetInt(sectionData, "lateralSegments", 6);
            SerializedProperty controlPoints = sectionData.FindProperty("controlPoints");
            controlPoints.arraySize = points.Length;
            for (int i = 0; i < points.Length; i++)
            {
                SerializedProperty point = controlPoints.GetArrayElementAtIndex(i);
                point.FindPropertyRelative("localPosition").vector3Value = points[i];
                point.FindPropertyRelative("widthMetres").floatValue = 10f;
                point.FindPropertyRelative("crossfallDegrees").floatValue = 0.5f;
            }
            sectionData.ApplyModifiedPropertiesWithoutUndo();

            SurfaceGripSurface gripSurface = section.GetComponent<SurfaceGripSurface>();
            if (gripSurface != null)
            {
                SerializedObject gripData = new SerializedObject(gripSurface);
                SetObject(gripData, "surfaceProfile", grip);
                gripData.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(sectionObject, prefabPath);
            UnityEngine.Object.DestroyImmediate(sectionObject);
            AssetDatabase.SaveAssets();
            GameObject sectionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (sectionPrefab == null)
                throw new InvalidOperationException("Could not create navigation route prefab: " + prefabPath);
            return sectionPrefab.GetComponent<RoadSurfaceSection>();
        }

        private static void ConfigureRoute(SerializedProperty route, string routeId,
            string startRegion, string endRegion, RoadSurfaceSection section)
        {
            SetString(route, "routeId", routeId);
            SetString(route, "startRegionId", startRegion);
            SetString(route, "endRegionId", endRegion);
            SerializedProperty twoWay = route.FindPropertyRelative("isTwoWay");
            if (twoWay != null) twoWay.boolValue = true;
            SerializedProperty sections = route.FindPropertyRelative("sections");
            sections.arraySize = 1;
            sections.GetArrayElementAtIndex(0).objectReferenceValue = section;
        }

        private static void CreateSupplierAndDeliveryApproach()
        {
            // The first prototype road links the existing cross-town road to the two active job sites.
            Material roadMaterial = MakeMaterial("AtbaraMvpRoad", new Color(0.27f, 0.25f, 0.21f));
            SurfaceGrip roadGrip = AssetDatabase.LoadAssetAtPath<SurfaceGrip>(RoadGripPath);
            GameObject connector = GameObject.CreatePrimitive(PrimitiveType.Cube);
            connector.name = "Atbara construction access road";
            connector.transform.position = new Vector3(12f, -0.10f, 34f);
            connector.transform.localScale = new Vector3(10f, 0.22f, 112f);
            connector.GetComponent<Renderer>().sharedMaterial = roadMaterial;
            AssignSurfaceProfile(connector, roadGrip);

            GameObject deliverySpur = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deliverySpur.name = "Atbara east delivery access spur";
            deliverySpur.transform.position = new Vector3(27f, -0.10f, 69f);
            deliverySpur.transform.localScale = new Vector3(30f, 0.22f, 10f);
            deliverySpur.GetComponent<Renderer>().sharedMaterial = roadMaterial;
            AssignSurfaceProfile(deliverySpur, roadGrip);

            GameObject workshopSpur = GameObject.CreatePrimitive(PrimitiveType.Cube);
            workshopSpur.name = "Atbara workshop access spur";
            workshopSpur.transform.position = new Vector3(47f, -0.10f, 34f);
            workshopSpur.transform.localScale = new Vector3(70f, 0.22f, 10f);
            workshopSpur.GetComponent<Renderer>().sharedMaterial = roadMaterial;
            AssignSurfaceProfile(workshopSpur, roadGrip);
        }

        private static void ConfigureAxle(SerializedProperty axle, string id, int role,
            WheelCollider[] wheels, float deflection, float spring, float damping)
        {
            axle.FindPropertyRelative("axleId").stringValue = id;
            axle.FindPropertyRelative("role").enumValueIndex = role;
            axle.FindPropertyRelative("targetStaticDeflectionMetres").floatValue = deflection;
            axle.FindPropertyRelative("springRateMultiplier").floatValue = spring;
            axle.FindPropertyRelative("dampingRatio").floatValue = damping;
            SerializedProperty wheelArray = axle.FindPropertyRelative("wheelColliders");
            wheelArray.arraySize = wheels.Length;
            for (int i = 0; i < wheels.Length; i++)
                wheelArray.GetArrayElementAtIndex(i).objectReferenceValue = wheels[i];
        }

        private static GameObject CreateBoxVisual(Transform parent, string name, Vector3 localPosition,
            Vector3 localScale, Material material)
        {
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = name;
            visual.transform.SetParent(parent, false);
            visual.transform.localPosition = localPosition;
            visual.transform.localScale = localScale;
            visual.GetComponent<Renderer>().sharedMaterial = material;
            Collider collider = visual.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
            return visual;
        }

        private static Material MakeMaterial(string name, Color color)
        {
            string folder = RootFolder + "/Materials";
            EnsureFolder(folder);
            string path = folder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader == null)
                    throw new InvalidOperationException("No supported render shader was found for the MVP truck.");
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void SetObject(SerializedObject data, string name, UnityEngine.Object value)
        {
            SerializedProperty property = data.FindProperty(name);
            if (property != null) property.objectReferenceValue = value;
        }
        private static void SetObject(SerializedProperty data, string name, UnityEngine.Object value)
        {
            SerializedProperty property = data.FindPropertyRelative(name);
            if (property != null) property.objectReferenceValue = value;
        }
        private static void SetObjectArray(SerializedObject data, string name, UnityEngine.Object[] values)
        {
            SerializedProperty property = data.FindProperty(name);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
        private static void SetTransformArray(SerializedObject data, string name, Transform[] values)
        {
            SerializedProperty property = data.FindProperty(name);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
        private static void SetString(SerializedObject data, string name, string value)
        {
            SerializedProperty property = data.FindProperty(name);
            if (property != null) property.stringValue = value;
        }
        private static void SetString(SerializedProperty data, string name, string value)
        {
            SerializedProperty property = data.FindPropertyRelative(name);
            if (property != null) property.stringValue = value;
        }
        private static void SetFloat(SerializedObject data, string name, float value)
        {
            SerializedProperty property = data.FindProperty(name);
            if (property != null) property.floatValue = value;
        }
        private static void SetFloat(SerializedProperty data, string name, float value)
        {
            SerializedProperty property = data.FindPropertyRelative(name);
            if (property != null) property.floatValue = value;
        }
        private static void SetInt(SerializedObject data, string name, int value)
        {
            SerializedProperty property = data.FindProperty(name);
            if (property != null) property.intValue = value;
        }
        private static void SetInt(SerializedProperty data, string name, int value)
        {
            SerializedProperty property = data.FindPropertyRelative(name);
            if (property != null) property.intValue = value;
        }
        private static void SetLong(SerializedObject data, string name, long value)
        {
            SerializedProperty property = data.FindProperty(name);
            if (property != null) property.longValue = value;
        }
        private static void SetBool(SerializedObject data, string name, bool value)
        {
            SerializedProperty property = data.FindProperty(name);
            if (property != null) property.boolValue = value;
        }
        private static void SetEnum(SerializedObject data, string name, int value)
        {
            SerializedProperty property = data.FindProperty(name);
            if (property != null) property.enumValueIndex = value;
        }
        private static void SetEnum(SerializedProperty data, string name, int value)
        {
            SerializedProperty property = data.FindPropertyRelative(name);
            if (property != null) property.enumValueIndex = value;
        }
        private static void SetTorqueCurve(SerializedProperty data, Vector2[] values)
        {
            SerializedProperty property = data.FindPropertyRelative("engineTorqueCurve");
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                SerializedProperty point = property.GetArrayElementAtIndex(i);
                point.FindPropertyRelative("rpm").floatValue = values[i].x;
                point.FindPropertyRelative("torqueNm").floatValue = values[i].y;
            }
        }
        private static void SetFloatArray(SerializedProperty data, string name, float[] values)
        {
            SerializedProperty property = data.FindPropertyRelative(name);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).floatValue = values[i];
        }
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int split = path.LastIndexOf('/');
            string parent = path.Substring(0, split);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(split + 1));
        }

        private static AudioClip LoadAudio(string relativePath)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>(AudioRoot + relativePath);
        }

        private static void ConfigureTruckAudio(TruckAudioController controller)
        {
            SerializedObject data = new SerializedObject(controller);
            SetObject(data, "engineLoop", LoadAudio("Engine/heavy_diesel_idle.mp3"));
            SetObject(data, "engineLoadLoop", LoadAudio("Engine/heavy_diesel_load.mp3"));
            SetObject(data, "engineStartClip", LoadAudio("Engine/heavy_diesel_start.mp3"));
            SetObject(data, "airBrakeReleaseClip", LoadAudio("Effects/air_brake_release.mp3"));
            SetObject(data, "airBrakeBurstClip", LoadAudio("Effects/air_brake_burst.mp3"));
            SetObject(data, "handbrakeClip", LoadAudio("Effects/handbrake_apply.mp3"));
            SetObject(data, "hornClip", LoadAudio("Effects/horn_short.ogg"));
            SetObject(data, "dirtRollingLoop", LoadAudio("Road/heavy_truck_dirt_rolling.mp3"));
            SetObject(data, "looseSandRollingLoop", LoadAudio("Road/heavy_truck_dirt_rolling.mp3"));
            SetObject(data, "gravelRollingLoop", LoadAudio("Road/gravel_rolling.mp3"));
            SetObject(data, "mudRollingLoop", LoadAudio("Road/mud_cabin_rattle.mp3"));
            SetObject(data, "roughRoadImpactClip", LoadAudio("Road/underbody_rocks.mp3"));
            SetObject(data, "hydraulicLoop", LoadAudio("Mechanical/hydraulic_machine_loop.ogg"));
            SetObject(data, "sandDischargeClip", LoadAudio("Materials/flowing_sand_discharge.ogg"));
            SetObject(data, "aggregateDischargeClip", LoadAudio("Materials/gravel_shovel_discharge.ogg"));
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureWorldAudioAmbience(WorldAudioAmbience ambience)
        {
            SerializedObject data = new SerializedObject(ambience);
            SerializedProperty layers = data.FindProperty("layers");
            layers.arraySize = 6;

            SetAmbienceLayer(layers.GetArrayElementAtIndex(0), "Atbara Construction Site Audio",
                "World/construction_site_loop.ogg", 0.28f, 150f, 0.72f, new Vector3(42f, 1f, 69f));
            SetAmbienceLayer(layers.GetArrayElementAtIndex(1), "Atbara Desert Wind",
                "World/desert_wind.mp3", 0.13f, 240f, 0.14f, Vector3.zero);
            SetAmbienceLayer(layers.GetArrayElementAtIndex(2), "African Street Traffic",
                "World/african_street_traffic.mp3", 0.10f, 220f, 0.22f, new Vector3(15f, 1f, 50f));
            SetAmbienceLayer(layers.GetArrayElementAtIndex(3), "African People Ambience",
                "World/african_people_ambience.mp3", 0.045f, 95f, 0.82f, new Vector3(42f, 1f, 69f));
            SetAmbienceLayer(layers.GetArrayElementAtIndex(4), "Atbara Day Insects",
                "World/day_insects.mp3", 0.035f, 150f, 0.10f, new Vector3(5f, 0f, 25f));
            SetAmbienceLayer(layers.GetArrayElementAtIndex(5), "African Market Activity",
                "World/african_market_hawkers.mp3", 0.035f, 90f, 0.88f, new Vector3(42f, 1f, 69f));

            SerializedProperty trafficEvents = data.FindProperty("distantTrafficEventClips");
            trafficEvents.arraySize = 3;
            trafficEvents.GetArrayElementAtIndex(0).objectReferenceValue =
                LoadAudio("Engine/heavy_diesel_pullaway.mp3");
            trafficEvents.GetArrayElementAtIndex(1).objectReferenceValue =
                LoadAudio("World/car_passing_distant.ogg");
            trafficEvents.GetArrayElementAtIndex(2).objectReferenceValue =
                LoadAudio("World/distant_car_horn.mp3");

            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetAmbienceLayer(SerializedProperty layer, string layerName,
            string clipPath, float volume, float maxDistance, float spatialBlend, Vector3 localPosition)
        {
            layer.FindPropertyRelative("layerName").stringValue = layerName;
            layer.FindPropertyRelative("clip").objectReferenceValue = LoadAudio(clipPath);
            layer.FindPropertyRelative("volume").floatValue = volume;
            layer.FindPropertyRelative("maxDistance").floatValue = maxDistance;
            layer.FindPropertyRelative("spatialBlend").floatValue = spatialBlend;
            layer.FindPropertyRelative("dayNightWeight").floatValue = 1f;
            layer.FindPropertyRelative("localPosition").vector3Value = localPosition;
        }

    }
}
#endif
