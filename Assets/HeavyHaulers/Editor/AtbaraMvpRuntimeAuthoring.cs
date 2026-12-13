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
        private const string TruckPrefabPath = RootFolder + "/Vehicles/DAF1600F218_Prototype.prefab";
        private const string CatalogPath = RootFolder + "/TruckPrefabCatalog.asset";
        private const string SandPath = RootFolder + "/Materials/Sand.asset";
        private const string ContractPath = RootFolder + "/Contracts/AtbaraSandDelivery.asset";
        private const string RoadCatalogPath = RootFolder + "/AtbaraLoadingRoadNetwork.asset";
        private const string DeliveryRoadCatalogPath = RootFolder + "/AtbaraDeliveryRoadNetwork.asset";
        private const string RoadGripPath = RootFolder + "/Materials/AtbaraRoadGrip.asset";
        private const string SandGripPath = RootFolder + "/Materials/AtbaraLooseSandGrip.asset";
        private const string AsphaltGripPath = RootFolder + "/Materials/AtbaraWornAsphaltGrip.asset";
        private const string GarageOfferCatalogPath = RootFolder + "/AtbaraGarageOffers.asset";
        private const string TruckId = "daf-1600-f218";
        private const string ManTruckId = "man-tgs-8x4-medium-height-tipper";
        private const string DeliverySiteId = "atbara-site-east-01";
        private const string SupplierSiteId = "atbara-quarry-west-01";

        public static void BuildCurrentScene()
        {
            GameObject manRuntimePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/HeavyHaulers/Vehicles/ExternalCandidates/MAN_TGS_8x4/Prefabs/MAN_TGS_8x4.prefab");
            if (manRuntimePrefab == null ||
                manRuntimePrefab.GetComponent<TruckVehicleController>() == null ||
                manRuntimePrefab.GetComponent<TruckWorkshopSystem>() == null)
            {
                TruckCandidateModelInstaller.InstallForReleaseBuild(BuildCurrentScene);
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            EnsureFolder("Assets/HeavyHaulers/Generated");
            EnsureFolder(RootFolder);
            EnsureFolder(RootFolder + "/Vehicles");
            EnsureFolder(RootFolder + "/Materials");
            EnsureFolder(RootFolder + "/Contracts");
            EnsureFolder(RootFolder + "/Routes");

            GameObject truckPrefab = CreateStarterTruckPrefab();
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
        }

        private static GameObject CreateStarterTruckPrefab()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(TruckPrefabPath);
            if (existing != null)
                AssetDatabase.DeleteAsset(TruckPrefabPath);

            Material chassis = MakeMaterial("DAFPrototypeChassis", new Color(0.76f, 0.77f, 0.74f));
            Material dark = MakeMaterial("DAFPrototypeDark", new Color(0.10f, 0.11f, 0.11f));
            Material glass = MakeMaterial("DAFPrototypeGlass", new Color(0.12f, 0.20f, 0.23f));
            Material amber = MakeMaterial("DAFPrototypeAmber", new Color(0.93f, 0.55f, 0.12f));

            GameObject root = new GameObject("DAF 1600 F218 - Playable Prototype");
            Rigidbody truckBody = root.AddComponent<Rigidbody>();
            truckBody.mass = 7500f;
            truckBody.interpolation = RigidbodyInterpolation.Interpolate;
            truckBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            BoxCollider chassisCollider = root.AddComponent<BoxCollider>();
            chassisCollider.center = new Vector3(0f, 0.05f, -0.05f);
            chassisCollider.size = new Vector3(2.05f, 1.0f, 4.95f);

            CreateBoxVisual(root.transform, "Chassis", new Vector3(0f, -0.12f, -0.05f),
                new Vector3(2.05f, 0.48f, 5.0f), dark);
            CreateBoxVisual(root.transform, "Cab", new Vector3(0f, 0.63f, 1.38f),
                new Vector3(2.02f, 1.62f, 1.62f), chassis);
            CreateBoxVisual(root.transform, "Windshield", new Vector3(0f, 1.02f, 2.205f),
                new Vector3(1.68f, 0.82f, 0.035f), glass);
            CreateBoxVisual(root.transform, "Front Grille", new Vector3(0f, 0.37f, 2.205f),
                new Vector3(0.88f, 0.55f, 0.045f), dark);
            CreateBoxVisual(root.transform, "Front Bumper", new Vector3(0f, -0.10f, 2.42f),
                new Vector3(2.12f, 0.25f, 0.22f), dark);
            CreateBoxVisual(root.transform, "Left Headlamp", new Vector3(-0.76f, 0.38f, 2.23f),
                new Vector3(0.35f, 0.25f, 0.08f), amber);
            CreateBoxVisual(root.transform, "Right Headlamp", new Vector3(0.76f, 0.38f, 2.23f),
                new Vector3(0.35f, 0.25f, 0.08f), amber);
            CreateBoxVisual(root.transform, "Left Mirror", new Vector3(-1.12f, 0.72f, 1.52f),
                new Vector3(0.18f, 0.42f, 0.16f), dark);
            CreateBoxVisual(root.transform, "Right Mirror", new Vector3(1.12f, 0.72f, 1.52f),
                new Vector3(0.18f, 0.42f, 0.16f), dark);

            GameObject dumpPivot = new GameObject("Dump Body Pivot");
            dumpPivot.transform.SetParent(root.transform, false);
            dumpPivot.transform.localPosition = new Vector3(0f, 0.22f, -0.55f);
            CreateBoxVisual(dumpPivot.transform, "Dump Box Floor", new Vector3(0f, 0.18f, -0.82f),
                new Vector3(1.94f, 0.12f, 3.20f), dark);
            CreateBoxVisual(dumpPivot.transform, "Dump Box Left Side", new Vector3(-0.94f, 0.67f, -0.82f),
                new Vector3(0.10f, 0.98f, 3.20f), chassis);
            CreateBoxVisual(dumpPivot.transform, "Dump Box Right Side", new Vector3(0.94f, 0.67f, -0.82f),
                new Vector3(0.10f, 0.98f, 3.20f), chassis);
            CreateBoxVisual(dumpPivot.transform, "Dump Box Front", new Vector3(0f, 0.67f, 0.78f),
                new Vector3(1.94f, 0.98f, 0.10f), chassis);
            CreateBoxVisual(dumpPivot.transform, "Dump Box Tailgate", new Vector3(0f, 0.67f, -2.42f),
                new Vector3(1.94f, 0.98f, 0.10f), chassis);

            var allWheels = new List<WheelCollider>();
            var drivenWheels = new List<WheelCollider>();
            var steerableWheels = new List<WheelCollider>();
            var wheelMeshes = new List<Transform>();
            WheelCollider[] front = new WheelCollider[2];
            WheelCollider[] rear = new WheelCollider[2];
            CreateWheel(root.transform, "Front Left", -0.96f, 1.52f, dark, allWheels, steerableWheels, wheelMeshes, front, 0);
            CreateWheel(root.transform, "Front Right", 0.96f, 1.52f, dark, allWheels, steerableWheels, wheelMeshes, front, 1);
            CreateWheel(root.transform, "Rear Left", -0.96f, -1.48f, dark, allWheels, drivenWheels, wheelMeshes, rear, 0);
            CreateWheel(root.transform, "Rear Right", 0.96f, -1.48f, dark, allWheels, drivenWheels, wheelMeshes, rear, 1);

            // The first playable build uses a documented 120 L DAF F1600 tank option as a provisional fitment.
            TruckFuelSystem fuelSystem = root.AddComponent<TruckFuelSystem>();
            SerializedObject fuelData = new SerializedObject(fuelSystem);
            SetFloat(fuelData, "tankCapacityLitres", 120f);
            SetFloat(fuelData, "startingFuelLitres", 120f);
            SetFloat(fuelData, "initialFillFraction", 1f);
            SetFloat(fuelData, "specificFuelConsumptionGramsPerKwh", 220f);
            SetFloat(fuelData, "fuelDensityKgPerLitre", 0.832f);
            SetFloat(fuelData, "idleFuelLitresPerHour", 1.5f);
            fuelData.ApplyModifiedPropertiesWithoutUndo();

            TruckPowertrainConditionSystem conditionSystem = root.AddComponent<TruckPowertrainConditionSystem>();
            SerializedObject conditionData = new SerializedObject(conditionSystem);
            SetFloat(conditionData, "engineTemperatureC", 85f);
            SetFloat(conditionData, "clutchTemperatureC", 45f);
            SetFloat(conditionData, "clutchTorqueCapacityNm", 2400f);
            SetBool(conditionData, "turbochargedEngine", false);
            conditionData.ApplyModifiedPropertiesWithoutUndo();

            TruckVehicleController vehicle = root.AddComponent<TruckVehicleController>();
            TruckAudioController truckAudio = root.AddComponent<TruckAudioController>();
            ConfigureTruckAudio(truckAudio);
            TruckInstanceIdentity identity = root.AddComponent<TruckInstanceIdentity>();
            TruckWorkshopSystem workshop = root.AddComponent<TruckWorkshopSystem>();
            TruckDumpBodyController dumpBody = root.AddComponent<TruckDumpBodyController>();
            WheelVisualSync wheelSync = root.AddComponent<WheelVisualSync>();

            SerializedObject vehicleData = new SerializedObject(vehicle);
            SerializedProperty profile = vehicleData.FindProperty("profile");
            SetString(profile, "truckId", TruckId);
            SetString(profile, "displayName", "DAF 1600 F218 - MVP prototype calibration");
            SetFloat(profile, "engineDisplacementLitres", 6f);
            SetFloat(profile, "ratedPowerHp", 130f);
            SetFloat(profile, "peakTorqueNm", 400f);
            SetTorqueCurve(profile, new[]
            {
                new Vector2(650f, 260f),
                new Vector2(900f, 350f),
                new Vector2(1350f, 400f),
                new Vector2(1800f, 390f),
                new Vector2(2500f, 370f)
            });
            SetFloat(profile, "idleRpm", 650f);
            SetFloat(profile, "peakTorqueRpm", 1350f);
            SetFloat(profile, "redlineRpm", 2500f);
            SetInt(profile, "forwardGears", 5);
            SetFloat(profile, "finalDriveRatio", 5.72f);
            SetFloat(profile, "reverseGearRatio", 4.0f);
            SetFloatArray(profile, "forwardGearRatios", new[] { 6.5f, 3.5f, 2.1f, 1.35f, 1.0f });
            SetFloat(profile, "kerbMassKg", 7500f);
            SetFloat(profile, "maxPayloadMassKg", 5000f);
            SetFloat(profile, "bodyCapacityCubicMetres", 6f);
            SetFloat(profile, "bodyFillFactor", 1f);
            SetFloat(profile, "wheelRadiusMetres", 0.45f);
            SetFloat(profile, "wheelbaseMetres", 3.0f);
            SetFloat(profile, "trackWidthMetres", 1.92f);
            SetFloat(profile, "centerOfMassHeightMetres", 0.8f);
            SetFloat(profile, "aerodynamicDragCoefficient", 0.85f);
            SetFloat(profile, "frontalAreaSquareMetres", 5.2f);
            SetInt(profile, "drivenAxles", 1);
            SetInt(profile, "totalAxles", 2);
            SetObjectArray(vehicleData, "allWheels", allWheels.ToArray());
            SetObjectArray(vehicleData, "drivenWheels", drivenWheels.ToArray());
            SetObjectArray(vehicleData, "steerableWheels", steerableWheels.ToArray());
            SerializedProperty axles = vehicleData.FindProperty("axleGroups");
            axles.arraySize = 2;
            ConfigureAxle(axles.GetArrayElementAtIndex(0), "front", 0, front, 0.11f, 1f, 0.72f);
            ConfigureAxle(axles.GetArrayElementAtIndex(1), "rear", 1, rear, 0.13f, 1.12f, 0.78f);
            vehicleData.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject dumpData = new SerializedObject(dumpBody);
            SetObject(dumpData, "truck", vehicle);
            SetObject(dumpData, "dumpBodyPivot", dumpPivot.transform);
            SetFloat(dumpData, "raiseDegreesPerSecond", 7f);
            SetFloat(dumpData, "lowerDegreesPerSecond", 10f);
            SetFloat(dumpData, "maximumDumpAngleDegrees", 48f);
            SetFloat(dumpData, "dischargeStartAngleDegrees", 22f);
            SetFloat(dumpData, "maximumDumpOperatingSpeedKph", 0.5f);
            SetFloat(dumpData, "dischargeRateCubicMetresPerSecond", 0.3f);
            dumpData.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject workshopData = new SerializedObject(workshop);
            SetObject(workshopData, "vehicle", vehicle);
            workshopData.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject identityData = new SerializedObject(identity);
            SetString(identityData, "persistentId", "mvp-starter-daf");
            SetBool(identityData, "runtimeOnlyIdentity", false);
            identityData.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject syncData = new SerializedObject(wheelSync);
            SetObjectArray(syncData, "wheelColliders", allWheels.ToArray());
            SetTransformArray(syncData, "wheelMeshes", wheelMeshes.ToArray());
            syncData.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, TruckPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return prefab;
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

        private static TruckPrefabCatalog CreateTruckCatalog(GameObject truckPrefab)
        {
            TruckPrefabCatalog catalog = AssetDatabase.LoadAssetAtPath<TruckPrefabCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<TruckPrefabCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            GameObject manPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/HeavyHaulers/Vehicles/ExternalCandidates/MAN_TGS_8x4/Prefabs/MAN_TGS_8x4.prefab");
            SerializedObject data = new SerializedObject(catalog);
            SerializedProperty entries = data.FindProperty("entries");
            entries.arraySize = manPrefab == null ? 1 : 2;
            SerializedProperty entry = entries.GetArrayElementAtIndex(0);
            SetString(entry, "truckId", TruckId);
            SetObject(entry, "prefab", truckPrefab);
            if (manPrefab != null)
            {
                SerializedProperty manEntry = entries.GetArrayElementAtIndex(1);
                SetString(manEntry, "truckId", "man-tgs-8x4-medium-height-tipper");
                SetObject(manEntry, "prefab", manPrefab);
            }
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
