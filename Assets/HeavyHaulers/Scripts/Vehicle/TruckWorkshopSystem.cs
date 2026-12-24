using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    public enum TruckPartCategory
    {
        Engine,
        Turbocharger,
        Cooling,
        Intake,
        Exhaust,
        Gearbox,
        Clutch,
        Differential,
        Suspension,
        Dampers,
        AntiRoll,
        ServiceBrakes,
        BrakeLining,
        Tyres,
        Wheels,
        Chassis,
        FuelTank,
        DumpBody,
        MountingAdapter
    }

    public enum TruckGearboxClutchRequirement
    {
        Unspecified = 0,
        RequiresClutch = 1,
        NoClutch = 2
    }

    public enum TruckPartVisualFidelity
    {
        GameplayPrototype,
        ReferenceBased,
        ManufacturerVerified
    }

    [Serializable]
    public sealed class TruckWorkshopPart
    {
        public string partId;
        public string displayName;
        public string slotId;
        public TruckPartCategory category;
        [TextArea] public string description;
        [TextArea] public string fitmentNote;
        public GameObject visualPrefab;
        [Header("3D asset provenance and production requirements")]
        public TruckPartVisualFidelity visualFidelity = TruckPartVisualFidelity.GameplayPrototype;
        [TextArea] public string visualSourceReference;
        public bool requiresVisualPrefabForInstallation;
        public string visualMountPath;
        public string adapterInterfaceId;
        public string[] compatibleTruckIds = Array.Empty<string>();
        public string[] requiredPartIds = Array.Empty<string>();
        public string[] incompatiblePartIds = Array.Empty<string>();
        public TruckPartFitmentRecord[] fitmentRecords = Array.Empty<TruckPartFitmentRecord>();
        [Min(0f)] public float purchaseCost;
        public bool prototypeGameplayPart = true;
        public bool configurationOnly;
        public bool priceRequiresQuote;
        public string marketProductId;
        [Header("Company stock requirement")]
        public string stockInventoryProductId;
        [Min(0f)] public float stockQuantityRequired;
        public bool requiresFuturePhysicsSystem;
        public bool requiresPowertrainConditionSystem;
        public bool requiresTurbochargedEngine;
        public bool requiresFuelSystem;
        public bool addsTurbocharger;
        [Header("Factory powertrain configuration")]
        public string configuredGearboxModel;
        public TruckGearboxClutchRequirement configuredGearboxClutchRequirement;
        public TruckGearboxShiftPatternDefinition gearboxShiftPattern;
        public int configuredForwardGearCount;
        public float[] configuredForwardGearRatios = Array.Empty<float>();
        public float configuredReverseGearRatio;
        public float configuredEnginePowerHp;
        public float configuredEnginePeakTorqueNm;
        public float configuredEnginePeakTorqueRpm;
        public float configuredEngineRedlineRpm;
        public float configuredEngineDisplacementLitres;
        public float configuredEngineClutchDiameterMm;
        public bool configuredEngineTurbocharged;
        public string configuredRearAxleModel;
        public float configuredFinalDriveRatio;

        [Header("Physical and performance effects")]
        public float enginePowerMultiplier = 1f;
        public float engineTorqueMultiplier = 1f;
        public float kerbMassDeltaKg;
        public float centreOfMassHeightDeltaMetres;
        public float trackWidthDeltaMetres;
        public float differentialBiasStrength;
        public float antiRollBarStiffnessNPerMetre;
        public float engineCoolingMultiplier = 1f;
        public float chargeAirCoolingMultiplier = 1f;
        public float clutchCapacityMultiplier = 1f;
        public float tyreGripMultiplier = 1f;
        public float suspensionSpringMultiplier = 1f;
        public float suspensionDampingMultiplier = 1f;
        public float serviceBrakeTorqueMultiplier = 1f;
        public float finalDriveMultiplier = 1f;
        public float engineBrakeMultiplier = 1f;
        public float rollingResistanceMultiplier = 1f;
        public float payloadCapacityDeltaKg;
        public float bodyCapacityDeltaCubicMetres;
        public float fuelCapacityDeltaLitres;
    }

    [Serializable]
    public struct TruckWorkshopModifiers
    {
        public float enginePowerMultiplier;
        public float engineTorqueMultiplier;
        public float kerbMassDeltaKg;
        public float centreOfMassHeightDeltaMetres;
        public float trackWidthDeltaMetres;
        public float tyreGripMultiplier;
        public float suspensionSpringMultiplier;
        public float suspensionDampingMultiplier;
        public float serviceBrakeTorqueMultiplier;
        public float finalDriveMultiplier;
        public float engineBrakeMultiplier;
        public float rollingResistanceMultiplier;
        public float payloadCapacityDeltaKg;
        public float bodyCapacityDeltaCubicMetres;
        public float fuelCapacityDeltaLitres;
        public float differentialBiasStrength;
        public float antiRollBarStiffnessNPerMetre;
        public float engineCoolingMultiplier;
        public float chargeAirCoolingMultiplier;
        public float clutchCapacityMultiplier;
        public bool turbochargerInstalled;

        public static TruckWorkshopModifiers Identity => new TruckWorkshopModifiers
        {
            enginePowerMultiplier = 1f,
            engineTorqueMultiplier = 1f,
            tyreGripMultiplier = 1f,
            suspensionSpringMultiplier = 1f,
            suspensionDampingMultiplier = 1f,
            serviceBrakeTorqueMultiplier = 1f,
            finalDriveMultiplier = 1f,
            engineBrakeMultiplier = 1f,
            rollingResistanceMultiplier = 1f,
            engineCoolingMultiplier = 1f,
            chargeAirCoolingMultiplier = 1f,
            clutchCapacityMultiplier = 1f
        };

        public void Add(TruckWorkshopPart part)
        {
            if (part == null) return;
            enginePowerMultiplier *= SafeMultiplier(part.enginePowerMultiplier);
            engineTorqueMultiplier *= SafeMultiplier(part.engineTorqueMultiplier);
            kerbMassDeltaKg += Safe(part.kerbMassDeltaKg);
            centreOfMassHeightDeltaMetres += Safe(part.centreOfMassHeightDeltaMetres);
            trackWidthDeltaMetres += Safe(part.trackWidthDeltaMetres);
            differentialBiasStrength = Mathf.Clamp01(Mathf.Max(differentialBiasStrength, Safe(part.differentialBiasStrength)));
            antiRollBarStiffnessNPerMetre += Mathf.Max(0f, Safe(part.antiRollBarStiffnessNPerMetre));
            engineCoolingMultiplier *= SafeMultiplier(part.engineCoolingMultiplier);
            chargeAirCoolingMultiplier *= SafeMultiplier(part.chargeAirCoolingMultiplier);
            clutchCapacityMultiplier *= SafeMultiplier(part.clutchCapacityMultiplier);
            turbochargerInstalled |= part.addsTurbocharger;
            tyreGripMultiplier *= SafeMultiplier(part.tyreGripMultiplier);
            suspensionSpringMultiplier *= SafeMultiplier(part.suspensionSpringMultiplier);
            suspensionDampingMultiplier *= SafeMultiplier(part.suspensionDampingMultiplier);
            serviceBrakeTorqueMultiplier *= SafeMultiplier(part.serviceBrakeTorqueMultiplier);
            finalDriveMultiplier *= SafeMultiplier(part.finalDriveMultiplier);
            engineBrakeMultiplier *= SafeMultiplier(part.engineBrakeMultiplier);
            rollingResistanceMultiplier *= SafeMultiplier(part.rollingResistanceMultiplier);
            payloadCapacityDeltaKg += Safe(part.payloadCapacityDeltaKg);
            bodyCapacityDeltaCubicMetres += Safe(part.bodyCapacityDeltaCubicMetres);
            fuelCapacityDeltaLitres += Safe(part.fuelCapacityDeltaLitres);
        }

        private static float Safe(float value) =>
            IsFinite(value) ? value : 0f;

        private static float SafeMultiplier(float value) =>
            IsFinite(value) && value > 0f ? value : 1f;

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }

    [Serializable]
    public sealed class TruckWorkshopMetricDelta
    {
        public string metricId;
        public string label;
        public string unit;
        public float before;
        public float after;
        public float delta;
        public bool higherIsBetter;
        public bool isTradeoff;
        public string interpretation;
    }

    public sealed class TruckWorkshopPreview
    {
        public bool IsValid { get; internal set; }
        public string Error { get; internal set; }
        public string PartId { get; internal set; }
        public string PartName { get; internal set; }
        public string Description { get; internal set; }
        public string FitmentNote { get; internal set; }
        public float PurchaseCost { get; internal set; }
        public long PurchasePriceFundUnits { get; internal set; }
        public bool IsPrototypePart { get; internal set; }
        public bool IsConfigurationOnly { get; internal set; }
        public string ConfigurationEffectSummary { get; internal set; }
        public bool PriceRequiresQuote { get; internal set; }
        public bool ReplacesInstalledPart { get; internal set; }
        public string ReplacedPartName { get; internal set; }
        public TruckWorkshopMetricDelta[] Metrics { get; internal set; } =
            Array.Empty<TruckWorkshopMetricDelta>();
        public TruckWorkshopModifiers Before { get; internal set; }
        public TruckWorkshopModifiers After { get; internal set; }
    }

    /// <summary>
    /// Truck-specific parts installation and before/after engineering preview.
    /// Starter catalogue values are gameplay prototypes, not manufacturer-certified fitments.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckWorkshopSystem : MonoBehaviour
    {
        public const int VehicleStateSchemaVersion = 6;

        [SerializeField] private TruckVehicleController vehicle;
        [SerializeField] private string truckInstanceId;
        [SerializeField] private List<TruckWorkshopPart> catalogue = new List<TruckWorkshopPart>();
        [SerializeField] private List<string> installedPartIds = new List<string>();
        [SerializeField] private bool useStarterPrototypeCatalogue = true;
        [SerializeField] private TruckWorkshopCatalogue authoredCatalogue;
        [SerializeField] private MarketPriceFeedClient marketPriceFeed;
        [SerializeField] private Transform installedVisualsRoot;
        [SerializeField] private string selectedDumpBodyConfigurationId;

        private readonly List<GameObject> spawnedPartVisuals = new List<GameObject>();
        private bool workshopSessionOpen;
        private float persistenceTimer;
        private bool pendingStateRestore;
        private bool persistenceBlocked;
        private WorkshopBuildSave pendingSave;
        [SerializeField] private CompanySaveSystem careerSaveSystem;

        public IReadOnlyList<TruckWorkshopPart> Catalogue => catalogue;
        public IReadOnlyList<string> InstalledPartIds => installedPartIds;
        public bool WorkshopSessionOpen => workshopSessionOpen;
        public bool PersistenceBlocked => persistenceBlocked;
        public string SelectedDumpBodyConfigurationId => selectedDumpBodyConfigurationId;
        public IReadOnlyList<TruckDumpBodyOption> AvailableDumpBodyOptions => GetDumpBodyOptions();

        private void Awake()
        {
            if (marketPriceFeed == null)
                marketPriceFeed = MarketPriceFeedClient.Instance;
            if (vehicle == null) vehicle = GetComponent<TruckVehicleController>();
            if (catalogue == null) catalogue = new List<TruckWorkshopPart>();
            if (installedPartIds == null) installedPartIds = new List<string>();
            if (authoredCatalogue != null)
            {
                if (authoredCatalogue.Validate(out string catalogError))
                {
                    AddAuthoredCatalogue(authoredCatalogue);
                }
                else
                {
                    Debug.LogError("[Workshop] " + name + " has an invalid authored catalogue: " + catalogError, this);
                }
            }
            if (vehicle != null && vehicle.Profile != null &&
                string.Equals(vehicle.Profile.truckId, "daf-1600-f218", StringComparison.OrdinalIgnoreCase))
            {
                TruckWorkshopPart[] dafFactoryParts = CreateDafFactoryConfigurationCatalogue();
                foreach (TruckWorkshopPart dafPart in dafFactoryParts)
                    if (!TryGetPart(dafPart.partId, out _))
                        catalogue.Add(dafPart);
            }
            if (vehicle != null && vehicle.Profile != null &&
                string.Equals(vehicle.Profile.truckId, "man-tgs-8x4-medium-height-tipper", StringComparison.OrdinalIgnoreCase))
            {
                foreach (TruckWorkshopPart manPart in CreateManGearboxOptions())
                    if (!TryGetPart(manPart.partId, out _) && authoredCatalogue == null)
                        catalogue.Add(manPart);
            }
            if (useStarterPrototypeCatalogue)
            {
                TruckWorkshopPart[] starterParts = CreateStarterPrototypeCatalogue();
                foreach (TruckWorkshopPart starterPart in starterParts)
                    if (!TryGetPart(starterPart.partId, out _))
                        catalogue.Add(starterPart);
            }
            RemoveDuplicateInstalledIds();
            EnsureDefaultDumpBodyConfiguration();
        }

        private void AddAuthoredCatalogue(TruckWorkshopCatalogue catalog)
        {
            foreach (TruckWorkshopCatalogueEntry entry in catalog.Entries)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.id))
                    continue;

                if (TryGetPart(entry.id, out _))
                    continue;

                string slotId;
                TruckPartCategory category;
                switch (entry.shelf)
                {
                    case TruckWorkshopCatalogueShelf.Engine:
                        slotId = "engine-assembly";
                        category = TruckPartCategory.Engine;
                        break;
                    case TruckWorkshopCatalogueShelf.Gearbox:
                        slotId = "gearbox-assembly";
                        category = TruckPartCategory.Gearbox;
                        break;
                    case TruckWorkshopCatalogueShelf.Axle:
                        slotId = "rear-axle-assembly";
                        category = TruckPartCategory.Differential;
                        break;
                    case TruckWorkshopCatalogueShelf.Suspension:
                        slotId = "suspension-springs";
                        category = TruckPartCategory.Suspension;
                        break;
                    case TruckWorkshopCatalogueShelf.Brakes:
                        slotId = "service-brakes";
                        category = TruckPartCategory.ServiceBrakes;
                        break;
                    case TruckWorkshopCatalogueShelf.Fuel:
                        slotId = "fuel-tank";
                        category = TruckPartCategory.FuelTank;
                        break;
                    case TruckWorkshopCatalogueShelf.Body:
                        slotId = "dump-body";
                        category = TruckPartCategory.DumpBody;
                        break;
                    default:
                        continue;
                }

                if (vehicle != null && vehicle.Profile != null &&
                    string.Equals(vehicle.Profile.truckId, "man-tgs-8x4-medium-height-tipper", StringComparison.OrdinalIgnoreCase) &&
                    entry.id.StartsWith("daf-", StringComparison.OrdinalIgnoreCase))
                    continue;

                catalogue.Add(new TruckWorkshopPart
                {
                    partId = entry.id,
                    displayName = entry.displayNamePlayerTextKey,
                    description = entry.value,
                    fitmentNote = entry.tier + " | " + entry.sourceStatus,
                    slotId = slotId,
                    category = category,
                    prototypeGameplayPart = true,
                    configurationOnly = true,
                    priceRequiresQuote = entry.sourceStatus == TruckWorkshopCatalogueSourceStatus.LISTING,
                    enginePowerMultiplier = 1f,
                    engineTorqueMultiplier = 1f,
                    engineCoolingMultiplier = 1f,
                    chargeAirCoolingMultiplier = 1f,
                    clutchCapacityMultiplier = 1f,
                    tyreGripMultiplier = 1f,
                    suspensionSpringMultiplier = 1f,
                    suspensionDampingMultiplier = 1f,
                    serviceBrakeTorqueMultiplier = 1f,
                    finalDriveMultiplier = 1f,
                    engineBrakeMultiplier = 1f,
                    rollingResistanceMultiplier = 1f
                });
            }
        }

        private void Start()
        {
            // Start runs after every component Awake, so sourced tank and powertrain baselines are ready.
            if (!ValidateBuild(installedPartIds, out string prefabError))
            {
                Debug.LogError($"[Workshop] {name}: invalid prefab build; clearing it. {prefabError}", this);
                installedPartIds.Clear();
            }

            TruckInstanceIdentity identity = GetComponent<TruckInstanceIdentity>();
            if (identity != null && !identity.IsRuntimeOnlyIdentity &&
                !string.IsNullOrWhiteSpace(identity.PersistentId))
            {
                ConfigureTruckInstanceId(identity.PersistentId);
            }
            else
            {
                if (identity == null)
                    Debug.LogWarning($"[Workshop] {name}: no TruckInstanceIdentity is attached; workshop changes are session-only.", this);
                else
                    Debug.LogWarning($"[Workshop] {name}: a runtime-only truck ID was generated. Assign the stable owned-vehicle record ID before activation to persist this truck across sessions.", this);
                ApplyInstalledBuild();
            }
        }

        private void Update()
        {
            if (string.IsNullOrWhiteSpace(truckInstanceId)) return;
            persistenceTimer += Time.unscaledDeltaTime;
            if (persistenceTimer < 30f) return;
            persistenceTimer = 0f;
            SaveInstalledPartIds();
        }

        private void OnApplicationPause(bool paused)
        {
            // Test-drive trucks without an owned-vehicle ID are intentionally session-only.
            // Do not attempt fallback persistence with an empty key when the app is backgrounded.
            if (paused && !string.IsNullOrWhiteSpace(GetSaveKey()))
                SaveInstalledPartIds();
        }

        private void OnApplicationQuit()
        {
            // Persistent saves are enabled only after the garage assigns a stable ownership ID.
            if (!string.IsNullOrWhiteSpace(GetSaveKey()))
                SaveInstalledPartIds();
        }

        public void BeginWorkshopSession(bool vehicleIsInsideWorkshop)
        {
            // This flag represents trigger presence; installation checks speed at action time.
            workshopSessionOpen = vehicleIsInsideWorkshop && vehicle != null;
        }

        public void EndWorkshopSession()
        {
            workshopSessionOpen = false;
        }

        public IReadOnlyList<TruckDumpBodyOption> GetDumpBodyOptions()
        {
            if (vehicle == null || vehicle.Profile == null ||
                !TruckFleetSpecifications.TryGet(vehicle.Profile.truckId, out TruckFleetSpecification specification))
                return Array.Empty<TruckDumpBodyOption>();
            return specification.DumpBodyOptions;
        }

        public bool TrySelectDumpBodyConfiguration(string configurationId, out string error)
        {
            error = string.Empty;
            if (!workshopSessionOpen || vehicle == null || vehicle.SpeedKph >= 0.1f)
            {
                error = "Dump bodies can only be changed while the truck is stopped inside an active workshop.";
                return false;
            }
            if (vehicle.CurrentPayload != null && vehicle.CurrentPayload.volumeCubicMetres > 0.0001f)
            {
                error = "Unload the truck before changing its dump body.";
                return false;
            }

            TruckDumpBodyController dumpBody = GetComponent<TruckDumpBodyController>();
            if (dumpBody != null && !dumpBody.IsLowered)
            {
                error = "Lower the dump body completely before changing its configuration.";
                return false;
            }

            TruckDumpBodyOption option = FindDumpBodyOption(configurationId);
            if (option == null)
            {
                error = "This dump-body configuration is not verified for the selected truck and gearbox.";
                return false;
            }
            if (!vehicle.TryApplyWorkshopDumpBodyCapacity(option.CapacityCubicMetres, out error))
                return false;

            string previousConfigurationId = selectedDumpBodyConfigurationId;
            selectedDumpBodyConfigurationId = option.ConfigurationId;
            ApplySelectedDumpBodyConfiguration();
            if (!SaveInstalledPartIds())
            {
                selectedDumpBodyConfigurationId = previousConfigurationId;
                ApplySelectedDumpBodyConfiguration();
                error = "The dump-body change could not be saved. The previous configuration has been restored.";
                return false;
            }
            return true;
        }

        private TruckDumpBodyOption FindDumpBodyOption(string configurationId)
        {
            if (string.IsNullOrWhiteSpace(configurationId)) return null;
            IReadOnlyList<TruckDumpBodyOption> options = GetDumpBodyOptions();
            for (int i = 0; i < options.Count; i++)
                if (string.Equals(options[i].ConfigurationId, configurationId, StringComparison.OrdinalIgnoreCase))
                    return options[i];
            return null;
        }

        public string GetSelectedGearboxOptionId()
        {
            if (vehicle == null || vehicle.Profile == null) return string.Empty;
            string truckId = vehicle.Profile.truckId;
            string installed = FindInstalledInSlot("gearbox-assembly");
            if (string.Equals(truckId, "ural-next-55571-5121-74", StringComparison.OrdinalIgnoreCase))
                return string.IsNullOrWhiteSpace(installed) ? "ural-gearbox-zf-9s1310to" : installed;
            if (string.Equals(truckId, "daf-1600-f218", StringComparison.OrdinalIgnoreCase))
                return string.IsNullOrWhiteSpace(installed) ? "daf-gearbox-ak5-35-2" : installed;
            if (string.Equals(truckId, "man-tgs-8x4-medium-height-tipper", StringComparison.OrdinalIgnoreCase))
                return string.IsNullOrWhiteSpace(installed) ? "man-gearbox-tipmatic-12" : installed;
            return string.Empty;
        }

        public string GetSelectedDafEngineOptionId()
        {
            if (vehicle == null || vehicle.Profile == null ||
                !string.Equals(vehicle.Profile.truckId, "daf-1600-f218", StringComparison.OrdinalIgnoreCase))
                return string.Empty;
            string installed = FindInstalledInSlot("engine-assembly");
            return string.IsNullOrWhiteSpace(installed) ? "daf-engine-df615" : installed;
        }

        private void ApplySelectedGearboxConfiguration()
        {
            if (vehicle == null || vehicle.Profile == null) return;
            string truckId = vehicle.Profile.truckId;
            string optionId = GetSelectedGearboxOptionId();
            if (TryGetPart(optionId, out TruckWorkshopPart option) &&
                option.configurationOnly && option.configuredForwardGearCount > 0)
            {
                if (option.configuredGearboxClutchRequirement == TruckGearboxClutchRequirement.Unspecified)
                {
                    Debug.LogError($"[Workshop] {name}: gearbox {option.configuredGearboxModel} has no sourced clutch-control requirement.", this);
                    return;
                }
                if (!vehicle.TryConfigureTransmission(option.configuredForwardGearCount,
                    option.configuredForwardGearRatios, out string error, option.configuredReverseGearRatio))
                {
                    Debug.LogError($"[Workshop] {name}: gearbox configuration could not be applied. {error}", this);
                    return;
                }
                bool requiresClutch = option.configuredGearboxClutchRequirement == TruckGearboxClutchRequirement.RequiresClutch;
                if (!vehicle.ConfigureInstalledGearboxClutch(requiresClutch))
                    Debug.LogError($"[Workshop] {name}: installed gearbox clutch requirement could not be applied while moving.", this);

                TruckGearboxShiftPatternDefinition pattern = option.gearboxShiftPattern;
                if (pattern != null && !string.Equals(pattern.gearboxModel, option.configuredGearboxModel, StringComparison.OrdinalIgnoreCase))
                {
                    Debug.LogWarning($"[Workshop] {name}: selector pattern gearbox ID does not match the selected assembly; guessed pattern binding was rejected.", this);
                    pattern = null;
                }
                if (!vehicle.ConfigureInstalledGearboxShiftPattern(pattern))
                    Debug.LogError($"[Workshop] {name}: selector pattern could not be rebound while moving.", this);
                return;
            }
            if (TruckFleetSpecifications.TryGet(truckId, out TruckFleetSpecification factory) &&
                factory.ForwardGears.HasValue)
            {
                if (!vehicle.TryConfigureTransmission(factory.ForwardGears.Value, null, out string restoreError))
                    Debug.LogError($"[Workshop] {name}: factory gearbox configuration could not be restored. {restoreError}", this);
                else if (!vehicle.ConfigureInstalledGearboxClutch(true))
                    Debug.LogError($"[Workshop] {name}: factory gearbox clutch requirement could not be restored while moving.", this);
                else if (!vehicle.ConfigureInstalledGearboxShiftPattern(null))
                    Debug.LogError($"[Workshop] {name}: factory selector pattern could not be cleared while moving.", this);
            }
        }

        private void ApplySelectedDafEngineConfiguration()
        {
            if (vehicle == null || vehicle.Profile == null ||
                !string.Equals(vehicle.Profile.truckId, "daf-1600-f218", StringComparison.OrdinalIgnoreCase) ||
                !TryGetPart(GetSelectedDafEngineOptionId(), out TruckWorkshopPart engine) ||
                !engine.configurationOnly || engine.configuredEnginePowerHp <= 0f ||
                engine.configuredEnginePeakTorqueNm <= 0f) return;

            if (!vehicle.TryConfigureEngine(engine.configuredEngineDisplacementLitres,
                engine.configuredEnginePowerHp, engine.configuredEnginePeakTorqueNm,
                engine.configuredEnginePeakTorqueRpm, engine.configuredEngineRedlineRpm, out string error))
            {
                Debug.LogError($"[Workshop] {name}: DAF engine configuration could not be applied. {error}", this);
                return;
            }
            TruckPowertrainConditionSystem condition = GetComponent<TruckPowertrainConditionSystem>();
            if (condition != null) condition.ConfigureFactoryEngineTurbocharged(engine.configuredEngineTurbocharged);
        }

        public string GetSelectedDafFinalDriveOptionId()
        {
            if (vehicle == null || vehicle.Profile == null ||
                !string.Equals(vehicle.Profile.truckId, "daf-1600-f218", StringComparison.OrdinalIgnoreCase))
                return string.Empty;
            string installed = FindInstalledInSlot("final-drive-ratio");
            return string.IsNullOrWhiteSpace(installed) ? "daf-final-drive-5-14" : installed;
        }

        public string GetSelectedDafAxleOptionId()
        {
            if (vehicle == null || vehicle.Profile == null ||
                !string.Equals(vehicle.Profile.truckId, "daf-1600-f218", StringComparison.OrdinalIgnoreCase))
                return string.Empty;
            return FindInstalledInSlot("rear-axle-assembly") ?? string.Empty;
        }

        private void ApplySelectedDafFinalDriveConfiguration()
        {
            if (vehicle == null || vehicle.Profile == null ||
                !string.Equals(vehicle.Profile.truckId, "daf-1600-f218", StringComparison.OrdinalIgnoreCase)) return;
            string optionId = FindInstalledInSlot("final-drive-ratio");
            if (string.IsNullOrWhiteSpace(optionId)) optionId = "daf-final-drive-5-14";
            if (TryGetPart(optionId, out TruckWorkshopPart ratio) && ratio.configurationOnly &&
                ratio.configuredFinalDriveRatio > 0f &&
                !vehicle.TryConfigureFinalDrive(ratio.configuredFinalDriveRatio, out string error))
                Debug.LogError($"[Workshop] {name}: DAF final-drive configuration could not be applied. {error}", this);
        }

        private static TruckWorkshopPart CreateDafFactoryOption(string id, string name, string slot,
            TruckPartCategory category, string description, string note)
        {
            return new TruckWorkshopPart
            {
                partId = id, displayName = name, slotId = slot, category = category,
                description = description, fitmentNote = note,
                compatibleTruckIds = new[] { "daf-1600-f218" }, purchaseCost = 0f,
                prototypeGameplayPart = false, configurationOnly = true, priceRequiresQuote = true
            };
        }

        private static TruckWorkshopPart CreateDafEngineOption(string id, string name, float powerHp,
            float torqueNm, float torqueRpm, float redlineRpm, bool turbocharged, string note)
        {
            TruckWorkshopPart part = CreateDafFactoryOption(id, name, "engine-assembly",
                TruckPartCategory.Engine,
                "Factory-documented DAF F1600 engine option. Selecting it updates rated power, peak torque, peak-torque RPM, displacement and redline. The full factory torque curve is unavailable, so the runtime retains its clearly provisional single-peak curve shape.",
                note);
            part.configuredEngineDisplacementLitres = 6.17f;
            part.configuredEngineClutchDiameterMm = turbocharged ? 350f : 310f;
            part.configuredEnginePowerHp = powerHp;
            part.configuredEnginePeakTorqueNm = torqueNm;
            part.configuredEnginePeakTorqueRpm = torqueRpm;
            part.configuredEngineRedlineRpm = redlineRpm;
            part.configuredEngineTurbocharged = turbocharged;
            return part;
        }

        private static TruckWorkshopPart CreateDafGearboxOption(string id, string name, string model, string note)
        {
            TruckWorkshopPart part = CreateDafFactoryOption(id, name, "gearbox-assembly",
                TruckPartCategory.Gearbox,
                "DAF F1600 five-speed gearbox family. Published forward and reverse ratios are applied numerically. The 1.00 fifth is the documented direct set; a separate overdrive fifth is not enabled without its exact ratio and matching F218 build identification.",
                note);
            part.configuredGearboxModel = model;
            part.configuredGearboxClutchRequirement = TruckGearboxClutchRequirement.RequiresClutch;
            part.configuredForwardGearCount = 5;
            part.configuredForwardGearRatios = new[] { 7.65f, 4.03f, 2.26f, 1.42f, 1.00f };
            part.configuredReverseGearRatio = 6.86f;
            return part;
        }

        private static TruckWorkshopPart CreateDafAxleOption(string id, string name, string model)
        {
            TruckWorkshopPart part = CreateDafFactoryOption(id, name, "rear-axle-assembly",
                TruckPartCategory.Differential,
                "Factory-referenced DAF 1635 rear axle selector. Saved as an assembly choice only; axle visuals, load rating and internal differential behavior are not changed.",
                "F1600 parts reference lists 1635 TS and SS variants. Exact F218 axle serial and interface remain unconfirmed.");
            part.configuredRearAxleModel = model;
            return part;
        }

        private static TruckWorkshopPart CreateDafFinalDriveOption(string id, string name, float ratio)
        {
            TruckWorkshopPart part = CreateDafFactoryOption(id, name, "final-drive-ratio",
                TruckPartCategory.Differential,
                "Factory-documented DAF F1600 rear-axle ratio. Selecting it applies the numeric final-drive ratio directly. Exact availability on the selected F218 axle serial remains unconfirmed.",
                "The May 1971 DAF F1600 factory instruction book lists this ratio as an axle option; the selected F218 axle build has not been identified.");
            part.configuredFinalDriveRatio = ratio;
            return part;
        }

        private static TruckWorkshopPart[] CreateManGearboxOptions()
        {
            return new[]
            {
                new TruckWorkshopPart
                {
                    partId = "man-gearbox-tipmatic-12",
                    displayName = "MAN TipMatic 12-speed automated manual",
                    slotId = "gearbox-assembly",
                    category = TruckPartCategory.Gearbox,
                    description = "Factory-selected launch gearbox. Automated clutch control with electronic right-hand stalk; manual override is available through the driving-mode controls.",
                    fitmentNote = "MAN TGS 35.400 8x4 BB CH, May 2022 factory sheet: 12-speed TipMatic automated, ratios 12.92 / 9.98 / 7.67 / 5.94 / 4.57 / 3.53 / 2.83 / 2.19 / 1.68 / 1.30 / 1.00 / 0.77; reverse 12.03 and 9.92. The controller currently models the first reverse ratio only.",
                    compatibleTruckIds = new[] { "man-tgs-8x4-medium-height-tipper" },
                    purchaseCost = 0f,
                    prototypeGameplayPart = false,
                    configurationOnly = true,
                    priceRequiresQuote = true,
                    configuredGearboxModel = "MAN TipMatic 12-speed automated manual",
                    configuredGearboxClutchRequirement = TruckGearboxClutchRequirement.NoClutch,
                    configuredForwardGearCount = 12,
                    configuredForwardGearRatios = new[] { 12.92f, 9.98f, 7.67f, 5.94f, 4.57f, 3.53f, 2.83f, 2.19f, 1.68f, 1.30f, 1.00f, 0.77f },
                    configuredReverseGearRatio = 12.03f
                },
                new TruckWorkshopPart
                {
                    partId = "man-gearbox-zf-16s222-od",
                    displayName = "ZF 16S222 OD - 16-speed manual",
                    slotId = "gearbox-assembly",
                    category = TruckPartCategory.Gearbox,
                    description = "Alternative manual gearbox configuration listed for the TGS 8x4 tipper family. Uses a four-position H-gate with low/high range and splitter states; requires clutch input.",
                    fitmentNote = "MAN's May 2022 TGS 8x4 Medium Height Tipper sheet lists an optional 16-speed manual transmission (+69 kg) but does not identify its exact gearbox code. The ZF 16S222 OD ratios below are taken from MAN's earlier TGS 35.400 8x4 Heavy Duty Tipper specification (13.80 / 11.54 / 9.49 / 7.93 / 6.53 / 5.46 / 4.57 / 3.82 / 3.02 / 2.53 / 2.08 / 1.74 / 1.43 / 1.20 / 1.00 / 0.84; reverse low 12.92, high 10.80). Treat this as the sourced 16S222 OD reference configuration, not proof that every 2022 chassis used this exact gearbox code. The controller models low reverse only; the high reverse is retained in this note. The selected 2022 chassis final-drive baseline remains 3.70 because the 2022 optional-manual sheet does not publish a manual-specific axle ratio.",
                    compatibleTruckIds = new[] { "man-tgs-8x4-medium-height-tipper" },
                    purchaseCost = 0f,
                    prototypeGameplayPart = false,
                    configurationOnly = true,
                    priceRequiresQuote = true,
                    configuredGearboxModel = "ZF 16S222 OD",
                    kerbMassDeltaKg = 69f,
                    configuredGearboxClutchRequirement = TruckGearboxClutchRequirement.RequiresClutch,
                    configuredForwardGearCount = 16,
                    configuredForwardGearRatios = new[] { 13.80f, 11.54f, 9.49f, 7.93f, 6.53f, 5.46f, 4.57f, 3.82f, 3.02f, 2.53f, 2.08f, 1.74f, 1.43f, 1.20f, 1.00f, 0.84f },
                    configuredReverseGearRatio = 12.92f,
                    gearboxShiftPattern = CreateMan16SpeedShiftPattern()
                }
            };
        }

        private static TruckGearboxShiftPatternDefinition CreateMan16SpeedShiftPattern()
        {
            TruckGearboxShiftPosition[] positions = new TruckGearboxShiftPosition[21];
            Vector2[] gate =
            {
                new Vector2(0.30f, 0.72f),
                new Vector2(0.30f, 0.28f),
                new Vector2(0.70f, 0.72f),
                new Vector2(0.70f, 0.28f)
            };
            string[] rangeLabels = { "LOW RANGE", "HIGH RANGE" };
            string[] splitterLabels = { "SPLITTER LOW", "SPLITTER HIGH" };
            int index = 0;
            for (int range = 0; range < 2; range++)
            {
                for (int splitter = 0; splitter < 2; splitter++)
                {
                    for (int slot = 0; slot < 4; slot++)
                    {
                        int gear = range * 8 + splitter * 4 + slot + 1;
                        positions[index++] = new TruckGearboxShiftPosition
                        {
                            positionId = "gear-" + gear,
                            gearNumber = gear,
                            normalizedPosition = gate[slot],
                            rangeIndex = range,
                            splitterIndex = splitter
                        };
                    }
                    positions[index++] = new TruckGearboxShiftPosition
                    {
                        positionId = "neutral-" + range + "-" + splitter,
                        gearNumber = 0,
                        normalizedPosition = new Vector2(0.50f, 0.50f),
                        rangeIndex = range,
                        splitterIndex = splitter
                    };
                }
            }
            positions[index++] = new TruckGearboxShiftPosition
            {
                positionId = "reverse-low",
                gearNumber = -1,
                normalizedPosition = new Vector2(0.12f, 0.28f),
                rangeIndex = 0,
                splitterIndex = 0
            };

            TruckGearboxNeutralCorridor[] corridors = new TruckGearboxNeutralCorridor[2];
            for (int i = 0; i < corridors.Length; i++)
                corridors[i] = new TruckGearboxNeutralCorridor
                {
                    rangeIndex = i,
                    points = new[] { new Vector2(0.30f, 0.50f), new Vector2(0.70f, 0.50f) },
                    normalizedHalfWidth = 0.055f
                };

            return new TruckGearboxShiftPatternDefinition
            {
                gearboxModel = "ZF 16S222 OD",
                selectorTopology = TruckGearboxSelectorTopology.MultiRangePattern,
                evidence = TruckGearboxPatternEvidence.Verified,
                sourceReference = "MAN TGS operator handbook: ZF 16 S manual selector, range-change and splitter controls; MAN TGS 8x4 16S222 OD shift/ratio sheet.",
                evidenceNote = "Four physical H-gate positions are combined with two range states and two splitter states. Range changes require neutral/stationary operation; splitter preselection is represented by its separate control.",
                rangeControlMethod = TruckGearboxRangeControlMethod.KnobSwitch,
                rangeLabels = rangeLabels,
                splitterLabels = splitterLabels,
                hasReverseLock = true,
                supportsManualOverride = true,
                positions = positions,
                gateTracks = new[]
                {
                    new TruckGearboxGateTrack { trackId = "left", start = new Vector2(0.30f, 0.28f), end = new Vector2(0.30f, 0.72f), normalizedWidth = 0.035f },
                    new TruckGearboxGateTrack { trackId = "right", start = new Vector2(0.70f, 0.28f), end = new Vector2(0.70f, 0.72f), normalizedWidth = 0.035f },
                    new TruckGearboxGateTrack { trackId = "cross", start = new Vector2(0.30f, 0.50f), end = new Vector2(0.70f, 0.50f), normalizedWidth = 0.035f },
                    new TruckGearboxGateTrack { trackId = "reverse", start = new Vector2(0.12f, 0.28f), end = new Vector2(0.30f, 0.28f), normalizedWidth = 0.035f }
                },
                neutralCorridors = corridors
            };
        }

        private static TruckWorkshopPart CreateUralGearboxOption(
            string id, string displayName, string gearboxModel, int forwardGears, string fitmentNote)
        {
            return new TruckWorkshopPart
            {
                partId = id,
                displayName = displayName,
                slotId = "gearbox-assembly",
                category = TruckPartCategory.Gearbox,
                description = "Factory-listed gearbox alternative. Replacing the installed option changes the truck's forward gear count in the powertrain controller.",
                fitmentNote = fitmentNote,
                compatibleTruckIds = new[] { "ural-next-55571-5121-74" },
                purchaseCost = 0f,
                prototypeGameplayPart = false,
                configurationOnly = true,
                priceRequiresQuote = true,
                configuredGearboxModel = gearboxModel,
                configuredGearboxClutchRequirement = TruckGearboxClutchRequirement.RequiresClutch,
                configuredForwardGearCount = forwardGears,
                configuredForwardGearRatios = Array.Empty<float>()
            };
        }

        private void EnsureDefaultDumpBodyConfiguration()
        {
            if (!string.IsNullOrWhiteSpace(selectedDumpBodyConfigurationId) &&
                FindDumpBodyOption(selectedDumpBodyConfigurationId) != null)
                return;

            IReadOnlyList<TruckDumpBodyOption> options = GetDumpBodyOptions();
            for (int i = 0; i < options.Count; i++)
            {
                if (Mathf.Approximately(options[i].CapacityCubicMetres, 10f) &&
                    options[i].BodyType == TruckDumpBodyType.Bucket)
                {
                    selectedDumpBodyConfigurationId = options[i].ConfigurationId;
                    return;
                }
            }
            selectedDumpBodyConfigurationId = options.Count > 0 ? options[0].ConfigurationId : string.Empty;
        }

        private void ApplySelectedDumpBodyConfiguration()
        {
            EnsureDefaultDumpBodyConfiguration();
            TruckDumpBodyOption option = FindDumpBodyOption(selectedDumpBodyConfigurationId);
            if (option == null || vehicle == null) return;
            if (!vehicle.TryApplyWorkshopDumpBodyCapacity(option.CapacityCubicMetres, out string error))
            {
                Debug.LogError($"[Workshop] {name}: saved dump-body configuration could not be applied: {error}", this);
                return;
            }

            TruckDumpBodyController dumpBody = GetComponent<TruckDumpBodyController>();
            if (dumpBody != null)
            {
                if (option.MaximumTippingAngleDegrees.HasValue)
                    dumpBody.ConfigureMaximumDumpAngle(option.MaximumTippingAngleDegrees.Value);
                else
                    dumpBody.ResetMaximumDumpAngleToPrefabDefault();
            }
        }

        public bool TryGetPart(string partId, out TruckWorkshopPart part)
        {
            part = null;
            if (string.IsNullOrWhiteSpace(partId) || catalogue == null) return false;
            foreach (TruckWorkshopPart candidate in catalogue)
            {
                if (candidate != null && string.Equals(candidate.partId, partId, StringComparison.OrdinalIgnoreCase))
                {
                    part = candidate;
                    return true;
                }
            }
            return false;
        }

        public TruckWorkshopPreview GetInstallPreview(string partId) => GetInstallPreview(partId, true);

        public TruckWorkshopPreview GetInstallPreview(string partId, bool includeMetrics)
        {
            TruckWorkshopPreview preview = new TruckWorkshopPreview { PartId = partId };
            if (vehicle == null || vehicle.Profile == null)
                return Fail(preview, "Truck physics controller/profile is missing.");
            if (!TryGetPart(partId, out TruckWorkshopPart part))
                return Fail(preview, "Part is not present in this truck's workshop catalogue.");
            if (!IsCompatible(part, out string compatibilityError))
                return Fail(preview, compatibilityError);
            if (part.requiresFuturePhysicsSystem)
                return Fail(preview, "This upgrade is listed for the full workshop catalogue, but its dedicated physics subsystem is not connected yet. It cannot be installed in this build.");
            TruckPowertrainConditionSystem conditionSystem = GetComponent<TruckPowertrainConditionSystem>();
            if (part.requiresPowertrainConditionSystem && conditionSystem == null)                return Fail(preview, "This part requires TruckPowertrainConditionSystem on the truck prefab before it can be installed.");            bool turbochargedBuild = conditionSystem != null && conditionSystem.IsTurbochargedEngine;            turbochargedBuild |= BuildModifiers(null, null).turbochargerInstalled;            if (part.requiresTurbochargedEngine && !turbochargedBuild)                return Fail(preview, "This intercooler requires a turbocharged engine or an installed compatible turbocharger kit.");

            string replacedId = FindInstalledInSlot(part.slotId);
            TruckWorkshopPart replaced = null;
            if (!string.IsNullOrEmpty(replacedId))
                TryGetPart(replacedId, out replaced);
            List<string> candidateBuild = new List<string>(installedPartIds);
            if (!string.IsNullOrEmpty(replacedId)) candidateBuild.RemoveAll(id => string.Equals(id, replacedId, StringComparison.OrdinalIgnoreCase));
            candidateBuild.Add(part.partId);
            if (!ValidateBuild(candidateBuild, out string buildError)) return Fail(preview, buildError);
            TruckWorkshopModifiers before = BuildModifiers(null, null);
            TruckWorkshopModifiers after = BuildModifiers(replacedId, part);
            if (!vehicle.CanApplyWorkshopModifiers(after, out string payloadError))
                return Fail(preview, "Current payload prevents this installation: " + payloadError);
            preview.PartName = part.displayName;
            preview.Description = part.description;
            preview.FitmentNote = BuildFitmentNote(part);
            preview.IsPrototypePart = part.prototypeGameplayPart;
            preview.IsConfigurationOnly = part.configurationOnly;
            preview.ConfigurationEffectSummary = BuildConfigurationEffectSummary(part);
            preview.PriceRequiresQuote = part.priceRequiresQuote && !part.configurationOnly;
            if (!part.configurationOnly)
            {
                if (string.IsNullOrWhiteSpace(part.marketProductId))
                    return Fail(preview, "A verified market product price ID is required before purchasing this replacement part.");
                if (marketPriceFeed == null ||
                    !marketPriceFeed.TryGetProductPrice(part.marketProductId, out long marketPrice))
                    return Fail(preview, "A current verified market quote is unavailable for this part. It cannot be installed at an invented price.");
                preview.PurchasePriceFundUnits = marketPrice;
                preview.PurchaseCost = marketPrice;
                preview.PriceRequiresQuote = false;
            }
            else
            {
                preview.PurchasePriceFundUnits = 0L;
                preview.PurchaseCost = 0f;
            }
            preview.ReplacesInstalledPart = replaced != null;
            preview.ReplacedPartName = replaced == null ? string.Empty : replaced.displayName;
            preview.Before = before;
            preview.After = after;
            TruckFuelSystem fuelSystem = GetComponent<TruckFuelSystem>();
            preview.Metrics = includeMetrics
                ? BuildMetrics(vehicle.FactoryProfile, before, after,
                    fuelSystem == null ? 0f : fuelSystem.FactoryTankCapacityLitres,
                    fuelSystem == null ? 0.832f : fuelSystem.FuelDensityKgPerLitre)
                : Array.Empty<TruckWorkshopMetricDelta>();
            if (includeMetrics && string.Equals(vehicle.Profile.truckId, "daf-1600-f218", StringComparison.OrdinalIgnoreCase))
                preview.Metrics = AddDafConfigurationMetrics(preview.Metrics, part);
            preview.IsValid = true;
            preview.Error = string.Empty;
            return preview;
        }

        public TruckWorkshopPreview GetRemovalPreview(string partId) => GetRemovalPreview(partId, true);

        public TruckWorkshopPreview GetRemovalPreview(string partId, bool includeMetrics)
        {
            TruckWorkshopPreview preview = new TruckWorkshopPreview { PartId = partId };
            if (vehicle == null || vehicle.Profile == null)
                return Fail(preview, "Truck physics controller/profile is missing.");
            if (!IsPartInstalled(partId))
                return Fail(preview, "This part is not installed.");
            if (!TryGetPart(partId, out TruckWorkshopPart part))
                return Fail(preview, "Installed part definition is missing from the catalogue.");
            List<string> candidateBuild = new List<string>(installedPartIds);
            candidateBuild.RemoveAll(id => string.Equals(id, partId, StringComparison.OrdinalIgnoreCase));
            if (!ValidateBuild(candidateBuild, out string buildError)) return Fail(preview, buildError);
            TruckWorkshopModifiers before = BuildModifiers(null, null);
            TruckWorkshopModifiers after = BuildModifiers(partId, null);
            if (!vehicle.CanApplyWorkshopModifiers(after, out string payloadError))
                return Fail(preview, "Current payload prevents this removal: " + payloadError);
            preview.PartName = part.displayName;
            preview.Description = part.description;
            preview.FitmentNote = BuildFitmentNote(part);
            preview.PurchaseCost = part.purchaseCost;
            preview.IsPrototypePart = part.prototypeGameplayPart;
            preview.IsConfigurationOnly = part.configurationOnly;
            preview.ConfigurationEffectSummary = BuildConfigurationRemovalSummary(part);
            preview.PriceRequiresQuote = part.priceRequiresQuote;
            preview.Before = before;
            preview.After = after;
            TruckFuelSystem fuelSystem = GetComponent<TruckFuelSystem>();
            preview.Metrics = includeMetrics
                ? BuildMetrics(vehicle.FactoryProfile, before, after,
                    fuelSystem == null ? 0f : fuelSystem.FactoryTankCapacityLitres,
                    fuelSystem == null ? 0.832f : fuelSystem.FuelDensityKgPerLitre)
                : Array.Empty<TruckWorkshopMetricDelta>();
            preview.IsValid = true;
            preview.Error = string.Empty;
            return preview;
        }

        public bool TryInstallPart(string partId, out string error)
        {
            error = string.Empty;
            if (!workshopSessionOpen || vehicle == null || vehicle.SpeedKph >= 0.1f)
            {
                error = "Parts can only be installed while the truck is stopped inside an active workshop.";
                return false;
            }

            TruckWorkshopPreview preview = GetInstallPreview(partId);
            if (!preview.IsValid)
            {
                error = preview.Error;
                return false;
            }

            if (!vehicle.CanApplyWorkshopModifiers(preview.After, out error))
            {
                error = "This build cannot be installed with the current load: " + error;
                return false;
            }

            TruckWorkshopPart part;
            TryGetPart(partId, out part);
            bool requiresCompanyStock = !string.IsNullOrWhiteSpace(part.stockInventoryProductId) || part.stockQuantityRequired > 0f;
            CompanyBusinessSystem business = CompanyBusinessSystem.Instance;
            if (requiresCompanyStock)
            {
                if (string.IsNullOrWhiteSpace(part.stockInventoryProductId) ||
                    !PayloadMassModel.IsFinite(part.stockQuantityRequired) || part.stockQuantityRequired <= 0f)
                {
                    error = "The workshop part has an invalid company-stock requirement.";
                    return false;
                }
                if (business == null)
                {
                    error = "Company inventory is unavailable for this workshop part.";
                    return false;
                }
                if (!business.TryCanConsumeStock(part.stockInventoryProductId,
                    part.stockQuantityRequired, out bool canConsumeStock, out float availableStock, out error))
                    return false;
                if (!canConsumeStock)
                {
                    error = "Insufficient company stock for " + part.displayName + ". Required: " +
                        part.stockQuantityRequired.ToString("0.###") + ", available: " + availableStock.ToString("0.###") + ".";
                    return false;
                }
            }

            List<string> previousInstalledPartIds = new List<string>(installedPartIds);
            string replacedId = FindInstalledInSlot(part.slotId);
            if (!string.IsNullOrEmpty(replacedId))
                installedPartIds.Remove(replacedId);
            installedPartIds.Add(part.partId);
            if (!ValidateBuild(installedPartIds, out error))
            {
                installedPartIds.Clear();
                installedPartIds.AddRange(previousInstalledPartIds);
                return false;
            }
            bool saved;
            if (preview.PurchasePriceFundUnits > 0L)
            {
                // Commit the funds and the newly installed build in the same career-save transaction.
                saved = TryCommitFundsDelta(-preview.PurchasePriceFundUnits, out error);
            }
            else
            {
                saved = SaveInstalledPartIds();
            }

            if (!saved)
            {
                installedPartIds.Clear();
                installedPartIds.AddRange(previousInstalledPartIds);
                if (string.IsNullOrEmpty(error))
                    error = "The workshop change could not be saved. The previous installed build has been restored.";
                return false;
            }

            if (requiresCompanyStock && !business.TryConsumeStock(part.stockInventoryProductId, part.stockQuantityRequired, out string stockError))
            {
                installedPartIds.Clear();
                installedPartIds.AddRange(previousInstalledPartIds);
                bool restored;
                string restoreError;
                if (UsesCareerSave)
                    restored = TryCommitFundsDelta(preview.PurchasePriceFundUnits, out restoreError);
                else
                {
                    restored = SaveInstalledPartIds();
                    restoreError = restored ? string.Empty : "Previous workshop build could not be saved.";
                }
                error = "The required company stock could not be issued; the workshop installation was rolled back. " + stockError;
                if (!restored) error += " Build/funds rollback also failed: " + restoreError;
                return false;
            }

            ApplyInstalledBuild();
            return true;
        }

        public bool TryRemovePart(string partId, out string error)
        {
            error = string.Empty;
            if (!workshopSessionOpen || vehicle == null || vehicle.SpeedKph >= 0.1f)
            {
                error = "Parts can only be removed while the truck is stopped inside an active workshop.";
                return false;
            }
            TruckWorkshopPreview preview = GetRemovalPreview(partId);
            if (!preview.IsValid)
            {
                error = preview.Error;
                return false;
            }
            if (!vehicle.CanApplyWorkshopModifiers(preview.After, out error))
            {
                error = "Unload or reduce the current payload before removing this part: " + error;
                return false;
            }
            int installedIndex = FindInstalledPartIndex(partId);
            if (installedIndex < 0)
            {
                error = "The requested part is not installed.";
                return false;
            }
            string removedId = installedPartIds[installedIndex];
            installedPartIds.RemoveAt(installedIndex);
            if (!ValidateBuild(installedPartIds, out error))
            {
                installedPartIds.Insert(installedIndex, removedId);
                return false;
            }
            if (!SaveInstalledPartIds())
            {
                installedPartIds.Insert(installedIndex, removedId);
                error = "The workshop change could not be saved. The previous installed build has been restored.";
                return false;
            }
            ApplyInstalledBuild();
            return true;
        }

        public void ApplyInstalledBuild()
        {
            if (vehicle == null) return;
            TruckWorkshopModifiers modifiers = BuildModifiers(null, null);
            vehicle.ApplyWorkshopModifiers(modifiers);
            ApplySelectedGearboxConfiguration();
            ApplySelectedDafEngineConfiguration();
            ApplySelectedDafFinalDriveConfiguration();
            ApplySelectedDumpBodyConfiguration();
            TruckFuelSystem fuel = GetComponent<TruckFuelSystem>();
            if (fuel != null)
                fuel.ApplyWorkshopCapacityDelta(modifiers.fuelCapacityDeltaLitres);

            if (pendingStateRestore && pendingSave != null)
            {
                if (fuel != null && pendingSave.hasVehicleState)
                    fuel.RestorePersistentFuelLevel(pendingSave.fuelLitres);
                TruckPowertrainConditionSystem condition = GetComponent<TruckPowertrainConditionSystem>();
                if (condition != null && pendingSave.hasVehicleState)
                    condition.RestorePersistentCondition(
                        pendingSave.engineTemperatureC,
                        pendingSave.intakeAirTemperatureC,
                        pendingSave.clutchTemperatureC,
                        pendingSave.clutchWear01,
                        pendingSave.engineWear01);

                if (pendingSave.version >= 6)
                {
                    TruckDumpBodyController dumpBody = GetComponent<TruckDumpBodyController>();
                    if (pendingSave.hasPayload)
                    {
                        bool validPayload = PayloadMassModel.IsFinite(pendingSave.payloadVolumeCubicMetres) &&
                            pendingSave.payloadVolumeCubicMetres > 0f &&
                            PayloadMassModel.IsFinite(pendingSave.payloadDensityKgPerCubicMetre) &&
                            pendingSave.payloadDensityKgPerCubicMetre > 0f &&
                            PayloadMassModel.IsFinite(pendingSave.payloadLongitudinalCenterMetres) &&
                            PayloadMassModel.IsFinite(pendingSave.payloadVerticalCenterMetres) &&
                            (!pendingSave.payloadHasMaterialType ||
                             Enum.IsDefined(typeof(PayloadMaterialType), pendingSave.payloadMaterialType));

                        if (validPayload)
                        {
                            var restoredPayload = new PayloadMassModel
                            {
                                volumeCubicMetres = pendingSave.payloadVolumeCubicMetres,
                                densityKgPerCubicMetre = pendingSave.payloadDensityKgPerCubicMetre,
                                materialType = (PayloadMaterialType)pendingSave.payloadMaterialType,
                                hasMaterialType = pendingSave.payloadHasMaterialType,
                                longitudinalCenterMetres = pendingSave.payloadLongitudinalCenterMetres,
                                verticalCenterMetres = pendingSave.payloadVerticalCenterMetres
                            };
                            bool payloadRestored = dumpBody != null
                                ? dumpBody.SetLoad(restoredPayload)
                                : vehicle.SetPayload(restoredPayload);
                            if (!payloadRestored)
                            {
                                persistenceBlocked = true;
                                Debug.LogError($"[Workshop] {name}: saved payload was rejected by the current truck configuration; automatic persistence is blocked to protect the saved state.", this);
                            }
                        }
                        else
                        {
                            persistenceBlocked = true;
                            Debug.LogError($"[Workshop] {name}: saved payload data is invalid and was not restored; automatic persistence is blocked to protect the saved state.", this);
                        }
                    }
                    else if (dumpBody != null)
                    {
                        dumpBody.SetLoad(null);
                    }
                    else
                    {
                        vehicle.SetPayload(null);
                    }
                }

                pendingStateRestore = false;
                pendingSave = null;
            }
            RefreshInstalledPartVisuals();
        }

        private void RefreshInstalledPartVisuals()
        {
            foreach (GameObject visual in spawnedPartVisuals)
                if (visual != null) Destroy(visual);
            spawnedPartVisuals.Clear();

            Transform defaultRoot = installedVisualsRoot != null
                ? installedVisualsRoot
                : transform;

            foreach (string partId in installedPartIds)
            {
                if (!TryGetPart(partId, out TruckWorkshopPart part) || part.visualPrefab == null)
                    continue;

                Transform mount = defaultRoot;
                if (!string.IsNullOrWhiteSpace(part.visualMountPath))
                {
                    Transform configuredMount = transform.Find(part.visualMountPath);
                    if (configuredMount != null) mount = configuredMount;
                    else Debug.LogWarning($"[Workshop] {name}: visual mount '{part.visualMountPath}' for {part.displayName} was not found.", this);
                }

                GameObject visual = Instantiate(part.visualPrefab, mount, false);
                visual.name = $"WorkshopPart_{part.partId}";
                // Workshop visuals must never become physical occupants or add Rigidbody mass.
                foreach (Collider visualCollider in visual.GetComponentsInChildren<Collider>(true))
                    visualCollider.enabled = false;
                foreach (Rigidbody visualBody in visual.GetComponentsInChildren<Rigidbody>(true))
                {
                    visualBody.isKinematic = true;
                    visualBody.detectCollisions = false;
                }
                spawnedPartVisuals.Add(visual);
            }
        }

        public void ConfigureTruckInstanceId(string instanceId)
        {
            if (string.IsNullOrWhiteSpace(instanceId))
            {
                Debug.LogError($"[Workshop] {name}: unique truck instance ID is required for persistence.", this);
                return;
            }

            string normalizedId = instanceId.Trim();
            if (string.Equals(truckInstanceId, normalizedId, StringComparison.Ordinal))
                return;

            List<string> prefabBuild = new List<string>(installedPartIds);
            truckInstanceId = normalizedId;
            pendingSave = null;
            pendingStateRestore = false;
            installedPartIds.Clear();
            installedPartIds.AddRange(prefabBuild);
            LoadInstalledPartIds();
            ApplyInstalledBuild();
        }

        private string GetSaveKey()
        {
            if (string.IsNullOrWhiteSpace(truckInstanceId))
                return null;
            return "HeavyHaulers.WorkshopBuild." + truckInstanceId;
        }

        public bool UsesCareerSave => careerSaveSystem != null && careerSaveSystem.IsInitialized;
        public bool UsesCareerSaveSystem(CompanySaveSystem saveSystem) =>
            UsesCareerSave && ReferenceEquals(careerSaveSystem, saveSystem);

        public void ConfigureCareerSaveSystem(CompanySaveSystem saveSystem)
        {
            if (ReferenceEquals(careerSaveSystem, saveSystem))
                return;

            // Commit pending physical delivery against the old career before changing the truck's save owner.
            CompanyContractBoard[] contractBoards = FindObjectsByType<CompanyContractBoard>(FindObjectsInactive.Include);
            foreach (CompanyContractBoard contractBoard in contractBoards)
            {
                if (contractBoard != null &&
                    !contractBoard.TryFlushPendingDeliveryForTruck(vehicle, out string deliveryError))
                {
                    Debug.LogError($"[Workshop] {name}: career save reassignment was rejected to protect pending delivery progress. {deliveryError}", this);
                    return;
                }
            }

            careerSaveSystem = saveSystem;
            if (careerSaveSystem != null && careerSaveSystem.IsInitialized &&
                !string.IsNullOrWhiteSpace(truckInstanceId))
            {
                LoadInstalledPartIds();
                ApplyInstalledBuild();
            }
        }

        public bool TryCommitFundsDelta(long fundsDelta, out string error)
        {
            if (!CanPersistVehicleState(out error))
                return false;

            if (!UsesCareerSave)
            {
                error = "Central career save is not configured for this truck.";
                return false;
            }

            return careerSaveSystem.TryAdjustFundsAndSetOwnedTruckVehicleState(
                truckInstanceId, fundsDelta, BuildVehicleStateJson(), out error);
        }

        public bool TryCommitStockpileDelta(
            string stockpileId, PayloadMaterialType materialType, float volumeDelta, out string error)
        {
            if (!CanPersistVehicleState(out error))
                return false;

            if (!UsesCareerSave)
            {
                error = "Central career save is not configured for this truck.";
                return false;
            }

            return careerSaveSystem.TryAdjustMaterialStockpileAndSetOwnedTruckVehicleState(
                stockpileId, materialType, volumeDelta, truckInstanceId, BuildVehicleStateJson(), out error);
        }

        public bool TryCommitDeliveryProgress(
            PayloadMaterialType materialType, float deliveredVolumeCubicMetres, out string error)
        {
            if (!CanPersistVehicleState(out error))
                return false;

            if (!UsesCareerSave)
            {
                error = "Central career save is not configured for this truck.";
                return false;
            }

            return careerSaveSystem.TryRecordActiveContractDeliveryAndSetOwnedTruckVehicleState(
                materialType, deliveredVolumeCubicMetres, truckInstanceId, BuildVehicleStateJson(), out error);
        }

        public bool TryCommitContractCompletion(long rewardFunds, out string error)
        {
            if (!CanPersistVehicleState(out error))
                return false;

            if (!UsesCareerSave)
            {
                error = "Central career save is not configured for this truck.";
                return false;
            }

            return careerSaveSystem.TryCompleteActiveContractAndSetOwnedTruckVehicleState(
                rewardFunds, truckInstanceId, BuildVehicleStateJson(), out error);
        }

        public bool TryCommitContractCompletion(
            long rewardFunds, string deliverySiteId, PayloadMaterialType materialType,
            float deliveredVolumeCubicMetres, out string error)
        {
            if (!CanPersistVehicleState(out error))
                return false;

            if (!UsesCareerSave)
            {
                error = "Central career save is not configured for this truck.";
                return false;
            }

            return careerSaveSystem.TryCompleteActiveContractAndSetOwnedTruckVehicleState(
                rewardFunds, truckInstanceId, BuildVehicleStateJson(), deliverySiteId,
                materialType, deliveredVolumeCubicMetres, out error);
        }

        public bool SaveVehicleStateNow(out string error)
        {
            if (!TryFlushPendingDeliveryBeforePersistence(out error))
                return false;

            if (!CanPersistVehicleState(out error))
                return false;

            if (string.IsNullOrEmpty(GetSaveKey()))
            {
                error = "A stable owned-truck ID is required to save vehicle condition.";
                return false;
            }

            try
            {
                return TrySaveVehicleStateJson(BuildVehicleStateJson(), out error);
            }
            catch (Exception exception)
            {
                error = "Could not save vehicle condition: " + exception.Message;
                return false;
            }
        }

        private bool TryFlushPendingDeliveryBeforePersistence(out string error)
        {
            error = string.Empty;
            CompanyContractBoard[] contractBoards = FindObjectsByType<CompanyContractBoard>(FindObjectsInactive.Include);
            foreach (CompanyContractBoard contractBoard in contractBoards)
            {
                if (contractBoard != null &&
                    !contractBoard.TryFlushPendingDeliveryForTruck(vehicle, out error))
                    return false;
            }

            return true;
        }

        private void OnDisable()
        {
            if (!TryFlushPendingDeliveryBeforePersistence(out string error) &&
                !string.IsNullOrEmpty(error))
            {
                Debug.LogError($"[Workshop] {name}: truck was disabled while delivery progress could not be committed. {error}", this);
            }
        }

        private void OnDestroy()
        {
            if (!TryFlushPendingDeliveryBeforePersistence(out string error) &&
                !string.IsNullOrEmpty(error))
            {
                Debug.LogError($"[Workshop] {name}: truck is being destroyed while delivery progress could not be committed. {error}", this);
            }
        }

        private string BuildVehicleStateJson()
        {
            TruckFuelSystem fuel = GetComponent<TruckFuelSystem>();
            TruckPowertrainConditionSystem condition = GetComponent<TruckPowertrainConditionSystem>();
            PayloadMassModel payload = vehicle == null ? null : vehicle.CurrentPayload;
            return JsonUtility.ToJson(new WorkshopBuildSave
            {
                version = VehicleStateSchemaVersion,
                partIds = installedPartIds.ToArray(),
                selectedDumpBodyConfigurationId = selectedDumpBodyConfigurationId,
                hasVehicleState = true,
                fuelLitres = fuel == null ? 0f : fuel.FuelLitres,
                engineTemperatureC = condition == null ? 85f : condition.EngineTemperatureC,
                intakeAirTemperatureC = condition == null ? 30f : condition.IntakeAirTemperatureC,
                clutchTemperatureC = condition == null ? 45f : condition.ClutchTemperatureC,
                clutchWear01 = condition == null ? 0f : condition.ClutchWear01,
                engineWear01 = condition == null ? 0f : condition.EngineWear01,
                hasPayload = payload != null,
                payloadVolumeCubicMetres = payload == null ? 0f : payload.volumeCubicMetres,
                payloadDensityKgPerCubicMetre = payload == null ? 0f : payload.densityKgPerCubicMetre,
                payloadMaterialType = payload == null ? 0 : (int)payload.materialType,
                payloadHasMaterialType = payload != null && payload.hasMaterialType,
                payloadLongitudinalCenterMetres = payload == null ? 0f : payload.longitudinalCenterMetres,
                payloadVerticalCenterMetres = payload == null ? 0f : payload.verticalCenterMetres
            });
        }

        private bool TrySaveVehicleStateJson(string json, out string error)
        {
            error = string.Empty;
            if (UsesCareerSave)
                return careerSaveSystem.TrySetOwnedTruckVehicleStateJson(truckInstanceId, json, out error);

            string key = GetSaveKey();
            if (string.IsNullOrEmpty(key))
            {
                error = "A unique truck instance ID is required for fallback vehicle persistence.";
                return false;
            }

            PlayerPrefs.SetString(key, json);
            PlayerPrefs.Save();
            if (!PlayerPrefs.HasKey(key))
            {
                error = "Vehicle state could not be confirmed in local PlayerPrefs storage.";
                return false;
            }

            return true;
        }

        private bool CanPersistVehicleState(out string error)
        {
            if (!persistenceBlocked)
            {
                error = string.Empty;
                return true;
            }

            error = "Vehicle persistence is blocked because an existing saved build or vehicle state was rejected. Resolve the saved state before committing further vehicle transactions.";
            return false;
        }

        private bool SaveInstalledPartIds()
        {
            // Test-drive instances without an assigned ownership ID are session-only.
            // Skip persistence at the save boundary so every caller is safe.
            if (string.IsNullOrWhiteSpace(GetSaveKey()))
                return true;

            if (!TryFlushPendingDeliveryBeforePersistence(out string deliveryError))
            {
                Debug.LogError($"[Workshop] {name}: automatic vehicle save was blocked to protect pending delivery progress. {deliveryError}", this);
                return false;
            }

            if (persistenceBlocked)
            {
                Debug.LogError($"[Workshop] {name}: persistence is blocked because an existing saved build or vehicle state was rejected. The saved data will not be overwritten.", this);
                return false;
            }

            string key = GetSaveKey();
            bool restoreLocalSave = !UsesCareerSave && !string.IsNullOrEmpty(key);
            bool hadPreviousLocalSave = restoreLocalSave && PlayerPrefs.HasKey(key);
            string previousLocalSave = hadPreviousLocalSave ? PlayerPrefs.GetString(key) : null;

            try
            {
                if (TrySaveVehicleStateJson(BuildVehicleStateJson(), out string error))
                    return true;

                RestoreLocalWorkshopSave(key, restoreLocalSave, hadPreviousLocalSave, previousLocalSave);
                Debug.LogError($"[Workshop] {name}: vehicle state save failed. {error}", this);
                return false;
            }
            catch (Exception exception)
            {
                RestoreLocalWorkshopSave(key, restoreLocalSave, hadPreviousLocalSave, previousLocalSave);
                Debug.LogError($"[Workshop] {name}: vehicle state save failed. {exception.Message}", this);
                return false;
            }
        }

        private void RestoreLocalWorkshopSave(
            string key, bool shouldRestore, bool hadPreviousSave, string previousSave)
        {
            if (!shouldRestore)
                return;

            try
            {
                if (hadPreviousSave)
                    PlayerPrefs.SetString(key, previousSave);
                else
                    PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Workshop] {name}: local save rollback failed. {exception.Message}", this);
            }
        }

        private void LoadInstalledPartIds()
        {
            persistenceBlocked = false;
            string key = GetSaveKey();
            if (string.IsNullOrEmpty(key))
                return;

            string json = null;
            bool loadedFromLegacyPlayerPrefs = false;
            string careerJson = null;
            if (careerSaveSystem != null && careerSaveSystem.IsInitialized &&
                careerSaveSystem.TryGetOwnedTruckVehicleStateJson(truckInstanceId, out careerJson) &&
                !string.IsNullOrWhiteSpace(careerJson))
            {
                json = careerJson;
            }
            else if (PlayerPrefs.HasKey(key))
            {
                json = PlayerPrefs.GetString(key);
                loadedFromLegacyPlayerPrefs = !string.IsNullOrWhiteSpace(json);
            }

            if (string.IsNullOrWhiteSpace(json))
                return;

            WorkshopBuildSave save;
            try
            {
                save = JsonUtility.FromJson<WorkshopBuildSave>(json);
            }
            catch (Exception exception)
            {
                persistenceBlocked = true;
                Debug.LogError($"[Workshop] {name}: invalid saved JSON; keeping prefab build and blocking automatic persistence. {exception.Message}", this);
                return;
            }

            if (save == null || save.partIds == null ||
                save.version < 0 || save.version > VehicleStateSchemaVersion)
            {
                persistenceBlocked = true;
                Debug.LogWarning($"[Workshop] {name}: unsupported saved build; keeping prefab build and blocking automatic persistence.", this);
                return;
            }

            List<string> candidate = new List<string>();
            foreach (string id in save.partIds)
            {
                if (!string.IsNullOrWhiteSpace(id) &&
                    !candidate.Exists(x => string.Equals(x, id, StringComparison.OrdinalIgnoreCase)))
                    candidate.Add(id);
            }

            if (!ValidateBuild(candidate, out string error))
            {
                persistenceBlocked = true;
                Debug.LogError($"[Workshop] {name}: saved build rejected without overwriting it; automatic persistence is blocked: {error}", this);
                return;
            }

            installedPartIds.Clear();
            installedPartIds.AddRange(candidate);
            if (save.version >= 4 && !string.IsNullOrWhiteSpace(save.selectedDumpBodyConfigurationId) &&
                FindDumpBodyOption(save.selectedDumpBodyConfigurationId) != null)
                selectedDumpBodyConfigurationId = save.selectedDumpBodyConfigurationId;
            if (save.version >= 3 && save.hasVehicleState)
            {
                pendingSave = save;
                pendingStateRestore = true;
            }

            if (loadedFromLegacyPlayerPrefs && careerSaveSystem != null && careerSaveSystem.IsInitialized)
                careerSaveSystem.TrySetOwnedTruckVehicleStateJson(truckInstanceId, json, out _);
        }

        [Serializable]
        private sealed class WorkshopBuildSave
        {
            public int version = VehicleStateSchemaVersion;
            public string[] partIds;
            public string selectedDumpBodyConfigurationId;
            public bool hasVehicleState;
            public float fuelLitres;
            public float engineTemperatureC;
            public float intakeAirTemperatureC;
            public float clutchTemperatureC;
            public float clutchWear01;
            public float engineWear01;
            public bool hasPayload;
            public float payloadVolumeCubicMetres;
            public float payloadDensityKgPerCubicMetre;
            public int payloadMaterialType;
            public bool payloadHasMaterialType;
            public float payloadLongitudinalCenterMetres;
            public float payloadVerticalCenterMetres;
        }

        private TruckWorkshopModifiers BuildModifiers(string excludedPartId, TruckWorkshopPart addedPart)
        {
            TruckWorkshopModifiers modifiers = TruckWorkshopModifiers.Identity;
            if (installedPartIds != null)
            {
                foreach (string id in installedPartIds)
                {
                    if (string.Equals(id, excludedPartId, StringComparison.OrdinalIgnoreCase)) continue;
                    if (TryGetPart(id, out TruckWorkshopPart installed)) modifiers.Add(installed);
                }
            }
            if (addedPart != null) modifiers.Add(addedPart);
            return modifiers;
        }

        public static bool ValidateVisualAssetRequirements(TruckWorkshopPart part, out string error)
        {
            error = string.Empty;
            if (part == null)
            { error = "Workshop part definition is missing."; return false; }
            if (part.requiresVisualPrefabForInstallation && part.visualPrefab == null)
            { error = part.displayName + " requires its real 3D visual prefab before installation."; return false; }
            if (part.visualFidelity != TruckPartVisualFidelity.GameplayPrototype &&
                string.IsNullOrWhiteSpace(part.visualSourceReference))
            { error = part.displayName + " needs a source reference for its declared 3D fidelity."; return false; }
            if (part.visualFidelity == TruckPartVisualFidelity.ManufacturerVerified && part.visualPrefab == null)
            { error = part.displayName + " cannot be manufacturer-verified without an assigned 3D asset."; return false; }
            return true;
        }

        private bool ValidateBuild(IList<string> candidateIds, out string error)
        {
            error = string.Empty;
            if (vehicle == null || vehicle.Profile == null) { error = "Truck profile is unavailable for build validation."; return false; }
            if (candidateIds == null) { error = "Build list is missing."; return false; }
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> slots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<TruckWorkshopPart> parts = new List<TruckWorkshopPart>();
            TruckPowertrainConditionSystem condition = GetComponent<TruckPowertrainConditionSystem>();
            bool hasTurbo = condition != null && condition.IsTurbochargedEngine;
            foreach (string id in candidateIds)
            {
                if (!ids.Add(id)) { error = "Build contains duplicate part IDs."; return false; }
                if (!TryGetPart(id, out TruckWorkshopPart part)) { error = "Unknown installed part: " + id; return false; }
                if (!ValidateVisualAssetRequirements(part, out error)) return false;
                if (!IsCompatible(part, out error)) return false;
                if (!slots.Add(part.slotId)) { error = "Duplicate workshop slot: " + part.slotId; return false; }
                if (part.requiresFuturePhysicsSystem) { error = "Required physics subsystem is not connected for " + part.displayName; return false; }
                if (part.requiresPowertrainConditionSystem && condition == null) { error = "Missing powertrain condition system for " + part.displayName; return false; }
                if (part.requiresFuelSystem) { TruckFuelSystem fuel = GetComponent<TruckFuelSystem>(); if (fuel == null || !fuel.IsEnabled || fuel.TankCapacityLitres <= 0f) { error = "A configured factory fuel tank is required for " + part.displayName; return false; } }
                hasTurbo |= part.addsTurbocharger; parts.Add(part);
            }
            foreach (TruckWorkshopPart part in parts)
            {
                if (part.requiresTurbochargedEngine && !hasTurbo) { error = part.displayName + " requires a turbocharged engine."; return false; }
                foreach (string required in part.requiredPartIds ?? Array.Empty<string>()) if (!ids.Contains(required)) { error = part.displayName + " requires " + required; return false; }
                foreach (string conflict in part.incompatiblePartIds ?? Array.Empty<string>()) if (ids.Contains(conflict)) { error = part.displayName + " conflicts with " + conflict; return false; }

                TruckPartFitmentRecord fitment = FindFitmentRecord(part, vehicle.Profile.truckId);
                if (fitment != null && fitment.fitmentType == TruckPartFitmentType.RequiresFabrication)
                {
                    if (!TryGetRequiredFitmentAdapter(fitment, parts, out TruckWorkshopPart adapter, out error))
                    {
                        error = part.displayName + " fitment: " + error;
                        return false;
                    }
                    if (!IsCompatible(adapter, out string adapterError))
                    {
                        error = "Required adapter " + adapter.displayName + " is not compatible: " + adapterError;
                        return false;
                    }
                }
            }
            return true;
        }

        private static TruckPartFitmentRecord FindFitmentRecord(TruckWorkshopPart part, string truckId)
        {
            if (part == null || part.fitmentRecords == null) return null;
            foreach (TruckPartFitmentRecord record in part.fitmentRecords)
                if (record != null && string.Equals(record.truckId, truckId, StringComparison.OrdinalIgnoreCase))
                    return record;
            return null;
        }

        private string BuildConfigurationRemovalSummary(TruckWorkshopPart part)
        {
            if (part == null || !part.configurationOnly) return string.Empty;
            if (part.configuredEnginePowerHp > 0f)
                return "Removing this engine selection restores the default DF615 factory-family configuration (124.3 hp, 382.5 Nm); the full torque curve remains provisional.";
            if (part.configuredForwardGearCount > 0)
                return "Removing this gearbox selection restores the default AK5-35/2 five-speed configuration.";
            if (part.configuredFinalDriveRatio > 0f)
                return "Removing this ratio selection restores the default 5.14:1 final-drive setting.";
            if (!string.IsNullOrWhiteSpace(part.configuredRearAxleModel))
                return "Removing this selector clears the TS/SS axle choice. No axle hardware or differential behavior changes.";
            return BuildConfigurationEffectSummary(part);
        }

        private string BuildConfigurationEffectSummary(TruckWorkshopPart part)
        {
            if (part == null || !part.configurationOnly) return string.Empty;
            if (part.configuredEnginePowerHp > 0f)
                return "Engine power, peak torque, peak-torque RPM, redline and turbo thermal mode are applied. The full torque curve remains provisional; matched clutch diameter is reference metadata, not a separately verified clutch installation.";
            if (part.configuredForwardGearCount > 0)
                return "The selected forward gear count and sourced forward/reverse ratios are applied to the transmission. The optional overdrive fifth is not included.";
            if (part.configuredFinalDriveRatio > 0f)
                return "The selected numeric final-drive ratio is applied to the powertrain and changes wheel torque multiplication and road speed at a given engine RPM.";
            if (!string.IsNullOrWhiteSpace(part.configuredRearAxleModel))
                return "The TS/SS axle selector is saved only. Axle hardware visuals, load rating and internal differential behavior are not changed.";
            if (part.category == TruckPartCategory.Tyres)
                return "Tyre selection is saved only; tyre visuals, WheelCollider radius and tyre-specific grip/rolling-resistance physics are unchanged.";
            return "The factory configuration selection is saved. Only the configuration fields explicitly listed in this part are applied; unmodelled hardware remains unchanged.";
        }

        private string BuildFitmentNote(TruckWorkshopPart part)
        {
            string note = part == null ? string.Empty : part.fitmentNote ?? string.Empty;
            if (part != null && part.configurationOnly)
                return note;
            if (part == null || part.fitmentRecords == null || part.fitmentRecords.Length == 0)
                return string.IsNullOrWhiteSpace(note)
                    ? "Prototype fitment only; measured engineering compatibility has not been verified."
                    : note + " Prototype fitment only; measured engineering compatibility has not been verified.";

            string truckId = vehicle == null || vehicle.Profile == null ? string.Empty : vehicle.Profile.truckId;
            foreach (TruckPartFitmentRecord record in part.fitmentRecords)
            {
                if (record == null || !string.Equals(record.truckId, truckId, StringComparison.OrdinalIgnoreCase))
                    continue;
                TruckPartFitmentCompatibility.IsCompatible(record, out string assessment);
                return string.IsNullOrWhiteSpace(note) ? assessment : note + " " + assessment;
            }

            return string.IsNullOrWhiteSpace(note)
                ? "No engineering fitment record exists for this truck."
                : note + " No engineering fitment record exists for this truck.";
        }

        private bool IsCompatible(TruckWorkshopPart part, out string error)
        {
            error = string.Empty;
            if (part == null || string.IsNullOrWhiteSpace(part.partId) || string.IsNullOrWhiteSpace(part.slotId))
            {
                error = "Part definition is incomplete.";
                return false;
            }

            string truckId = vehicle.Profile.truckId;
            if (part.configurationOnly && !part.prototypeGameplayPart &&
                string.Equals(truckId, "daf-1600-f218", StringComparison.OrdinalIgnoreCase) &&
                part.compatibleTruckIds != null)
            {
                bool listedForDaf = Array.Exists(part.compatibleTruckIds,
                    id => string.Equals(id, truckId, StringComparison.OrdinalIgnoreCase));
                bool knownDafOption = part.partId.StartsWith("daf-engine-", StringComparison.Ordinal) ||
                    part.partId.StartsWith("daf-gearbox-", StringComparison.Ordinal) ||
                    part.partId.StartsWith("daf-axle-", StringComparison.Ordinal) ||
                    part.partId.StartsWith("daf-final-drive-", StringComparison.Ordinal);
                if (listedForDaf && knownDafOption) return true;
            }

            if (part.configurationOnly && part.category == TruckPartCategory.Gearbox)
            {
                bool exactUral = string.Equals(truckId, "ural-next-55571-5121-74", StringComparison.OrdinalIgnoreCase);
                bool knownUralGearboxOption =
                    (string.Equals(part.partId, "ural-gearbox-zf-9s1310to", StringComparison.OrdinalIgnoreCase) &&
                     string.Equals(part.configuredGearboxModel, "ZF 9S1310TO", StringComparison.Ordinal) &&
                     part.configuredForwardGearCount == 9) ||
                    (string.Equals(part.partId, "ural-gearbox-kp-1105", StringComparison.OrdinalIgnoreCase) &&
                     string.Equals(part.configuredGearboxModel, "KP-1105", StringComparison.Ordinal) &&
                     part.configuredForwardGearCount == 5);

                // These two factory-listed Ural alternatives predate measured interface records.
                if (exactUral && knownUralGearboxOption && !part.prototypeGameplayPart)
                    return true;

                // The MAN TGS 8x4 launch and optional gearboxes are factory-listed for this exact
                // chassis in the May 2022 sheet; they carry no separate measured interface record.
                bool exactMan = string.Equals(truckId, "man-tgs-8x4-medium-height-tipper",
                    StringComparison.OrdinalIgnoreCase);
                bool knownManGearboxOption =
                    (string.Equals(part.partId, "man-gearbox-tipmatic-12", StringComparison.OrdinalIgnoreCase) &&
                     string.Equals(part.configuredGearboxModel, "MAN TipMatic 12-speed automated manual", StringComparison.Ordinal) &&
                     part.configuredForwardGearCount == 12) ||
                    (string.Equals(part.partId, "man-gearbox-zf-16s222-od", StringComparison.OrdinalIgnoreCase) &&
                     string.Equals(part.configuredGearboxModel, "ZF 16S222 OD", StringComparison.Ordinal) &&
                     part.configuredForwardGearCount == 16);
                if (exactMan && knownManGearboxOption && !part.prototypeGameplayPart)
                    return true;

                // Other production gearbox configurations must pass the normal per-truck fitment-record path below.
                if (part.prototypeGameplayPart || part.fitmentRecords == null || part.fitmentRecords.Length == 0)
                {
                    error = "A production gearbox configuration needs a matching truck-specific engineering fitment record.";
                    return false;
                }
            }

            if (part.configurationOnly && part.prototypeGameplayPart)
            {
                error = "Configuration-only production parts cannot be marked as gameplay prototypes.";
                return false;
            }

            if (part.prototypeGameplayPart)
            {
                error = "This is a prototype gameplay upgrade, not a verified real-world truck configuration. It cannot be installed until exact fitment and component data are documented.";
                return false;
            }

            if (string.Equals(part.partId, "exhaust-brake-upgrade", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(truckId, "shacman-f3000", StringComparison.OrdinalIgnoreCase))
            {
                error = "This Shacman configuration already includes an exhaust brake.";
                return false;
            }
            if (part.fitmentRecords != null && part.fitmentRecords.Length > 0)
            {
                TruckPartFitmentRecord record = null;
                foreach (TruckPartFitmentRecord candidate in part.fitmentRecords)
                {
                    if (candidate != null && string.Equals(candidate.truckId, truckId, StringComparison.OrdinalIgnoreCase))
                    {
                        record = candidate;
                        break;
                    }
                }
                if (record == null)
                {
                    error = "No engineering fitment record exists for this part on the selected truck.";
                    return false;
                }
                if (!TruckPartFitmentCompatibility.IsCompatible(record, out error))
                    return false;
            }
            else
            {
                if (!part.prototypeGameplayPart)
                {
                    error = "Production workshop parts require a measured engineering fitment record for this truck.";
                    return false;
                }

                if (part.compatibleTruckIds != null && part.compatibleTruckIds.Length > 0)
                {
                    bool match = false;
                    foreach (string compatibleId in part.compatibleTruckIds)
                        if (string.Equals(compatibleId, truckId, StringComparison.OrdinalIgnoreCase)) match = true;
                    if (!match)
                    {
                        error = "This prototype part is not listed for this truck model.";
                        return false;
                    }
                }
            }

            return true;
        }

        private bool IsPartInstalled(string partId) =>
            FindInstalledPartIndex(partId) >= 0;

        private int FindInstalledPartIndex(string partId)
        {
            if (string.IsNullOrWhiteSpace(partId) || installedPartIds == null) return -1;
            for (int i = 0; i < installedPartIds.Count; i++)
                if (string.Equals(installedPartIds[i], partId, StringComparison.OrdinalIgnoreCase))
                    return i;
            return -1;
        }

        public static bool TryGetRequiredFitmentAdapter(
            TruckPartFitmentRecord fitment,
            IEnumerable<TruckWorkshopPart> installedParts,
            out TruckWorkshopPart adapter,
            out string error)
        {
            adapter = null;
            error = string.Empty;
            if (fitment == null || fitment.fitmentType != TruckPartFitmentType.RequiresFabrication)
                return true;

            if (string.IsNullOrWhiteSpace(fitment.requiredAdapterPartId) ||
                string.IsNullOrWhiteSpace(fitment.fabricationAdapterId))
            {
                error = "A fabricated fitment must identify its required adapter part and interface.";
                return false;
            }

            if (installedParts != null)
            {
                foreach (TruckWorkshopPart candidate in installedParts)
                {
                    if (candidate == null ||
                        !string.Equals(candidate.partId, fitment.requiredAdapterPartId, StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (candidate.category != TruckPartCategory.MountingAdapter ||
                        !string.Equals(candidate.adapterInterfaceId, fitment.fabricationAdapterId, StringComparison.OrdinalIgnoreCase))
                    {
                        error = "The installed adapter category or interface does not match the fabricated fitment.";
                        return false;
                    }

                    adapter = candidate;
                    return true;
                }
            }

            error = "The required mounting adapter is not installed in this build.";
            return false;
        }

        public static bool HasDependencyOnPart(
            IEnumerable<TruckWorkshopPart> installedParts, string partId)
        {
            if (installedParts == null || string.IsNullOrWhiteSpace(partId)) return false;
            foreach (TruckWorkshopPart installed in installedParts)
            {
                if (installed == null || installed.requiredPartIds == null) continue;
                foreach (string requiredId in installed.requiredPartIds)
                    if (string.Equals(requiredId, partId, StringComparison.OrdinalIgnoreCase))
                        return true;
            }
            return false;
        }

        private bool HasInstalledDependents(string partId)
        {
            if (installedPartIds == null) return false;
            List<TruckWorkshopPart> installedParts = new List<TruckWorkshopPart>();
            foreach (string installedId in installedPartIds)
            {
                if (string.Equals(installedId, partId, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (TryGetPart(installedId, out TruckWorkshopPart installed))
                    installedParts.Add(installed);
            }
            return HasDependencyOnPart(installedParts, partId);
        }

        private string FindInstalledInSlot(string slotId)
        {
            if (string.IsNullOrWhiteSpace(slotId) || installedPartIds == null) return null;
            foreach (string id in installedPartIds)
            {
                if (TryGetPart(id, out TruckWorkshopPart installed) &&
                    string.Equals(installed.slotId, slotId, StringComparison.OrdinalIgnoreCase))
                    return id;
            }
            return null;
        }

        private void RemoveDuplicateInstalledIds()
        {
            HashSet<string> unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = installedPartIds.Count - 1; i >= 0; i--)
                if (string.IsNullOrWhiteSpace(installedPartIds[i]) || !unique.Add(installedPartIds[i]))
                    installedPartIds.RemoveAt(i);
        }

        private static TruckWorkshopPreview Fail(TruckWorkshopPreview preview, string error)
        {
            preview.IsValid = false;
            preview.Error = error;
            return preview;
        }

        private static TruckWorkshopMetricDelta[] BuildMetrics(
            TruckPhysicsProfile profile,
            TruckWorkshopModifiers before,
            TruckWorkshopModifiers after,
            float factoryFuelCapacityLitres,
            float fuelDensityKgPerLitre)
        {
            float beforeMass = Mathf.Max(100f, profile.kerbMassKg + before.kerbMassDeltaKg);
            float afterMass = Mathf.Max(100f, profile.kerbMassKg + after.kerbMassDeltaKg);
            float beforePower = profile.ratedPowerHp * before.enginePowerMultiplier;
            float afterPower = profile.ratedPowerHp * after.enginePowerMultiplier;
            float beforeTorque = profile.peakTorqueNm * before.engineTorqueMultiplier;
            float afterTorque = profile.peakTorqueNm * after.engineTorqueMultiplier;
            // This value is the downward local-Y offset from the chassis reference, not ground-referenced COM height.
            float beforeCom = Mathf.Max(0.05f, profile.centerOfMassHeightMetres + before.centreOfMassHeightDeltaMetres);
            float afterCom = Mathf.Max(0.05f, profile.centerOfMassHeightMetres + after.centreOfMassHeightDeltaMetres);
            float beforeDampingRatio = before.suspensionDampingMultiplier * Mathf.Sqrt(Mathf.Max(0.01f, before.suspensionSpringMultiplier));
            float afterDampingRatio = after.suspensionDampingMultiplier * Mathf.Sqrt(Mathf.Max(0.01f, after.suspensionSpringMultiplier));
            float beforeAccel = beforePower / beforeMass;
            float afterAccel = afterPower / afterMass;
            float beforeTrack = Mathf.Max(0.1f, profile.trackWidthMetres + before.trackWidthDeltaMetres);
            float afterTrack = Mathf.Max(0.1f, profile.trackWidthMetres + after.trackWidthDeltaMetres);
            // A ground-referenced static stability index is intentionally omitted until chassis origin height is measured per prefab.

            return new[]
            {
                Metric("power", "Engine power", "hp", beforePower, afterPower, true, "More rated power can improve sustained acceleration and grade performance."),
                Metric("torque", "Peak engine torque", "Nm", beforeTorque, afterTorque, true, "More torque can improve pulling force when gearing and traction allow it."),
                Metric("mass", "Kerb mass", "kg", beforeMass, afterMass, false, "Added mass affects acceleration, fuel use, braking demand and axle loads."),
                Metric("power_to_mass", "Power-to-mass index", "hp/t", beforeAccel * 1000f, afterAccel * 1000f, true, "A higher index generally improves acceleration potential; it is not a measured 0-100 time."),
                Metric("track_width", "Wheel track width", "m", beforeTrack, afterTrack, true, "Wider track can improve static lateral stability but changes steering scrub and wheel-bearing loads."),
                Metric("differential_bias", "Differential torque-bias strength", "ratio", before.differentialBiasStrength, after.differentialBiasStrength, true, "Higher bias can improve traction when one driven wheel loses grip; it does not create additional total axle torque."),
                Metric("anti_roll", "Anti-roll stiffness", "N/m", before.antiRollBarStiffnessNPerMetre, after.antiRollBarStiffnessNPerMetre, true, "More roll stiffness reduces body roll but increases lateral load transfer and can reduce rough-road articulation.", true),
                Metric("engine_cooling", "Engine cooling capacity multiplier", "x", before.engineCoolingMultiplier, after.engineCoolingMultiplier, true, "More radiator capacity improves heat rejection under sustained load."),
                Metric("charge_air_cooling", "Charge-air cooling multiplier", "x", before.chargeAirCoolingMultiplier, after.chargeAirCoolingMultiplier, true, "Improved charge-air cooling can restore density on turbocharged engines."),
                Metric("clutch_capacity", "Clutch torque capacity multiplier", "x", before.clutchCapacityMultiplier, after.clutchCapacityMultiplier, true, "Higher capacity reduces clutch slip under high transmitted torque."),
                Metric("com_offset", "COM drop below chassis reference", "m", beforeCom, afterCom, true, "A larger downward local offset lowers the centre of mass relative to the chassis reference; ground-referenced rollover margin still requires prefab geometry."),
                Metric("grip", "Tyre grip multiplier", "x", before.tyreGripMultiplier, after.tyreGripMultiplier, true, "Grip changes affect traction and lateral force limits; terrain and tyre model still matter."),
                Metric("suspension", "Suspension spring-rate multiplier", "x", before.suspensionSpringMultiplier, after.suspensionSpringMultiplier, false, "Stiffer springs reduce deflection but can worsen rough-road compliance.", true),
                Metric("damping", "Effective suspension damping ratio ζ multiplier", "x", beforeDampingRatio, afterDampingRatio, true, "Shows the effective damping-ratio change after both damper and spring-rate multipliers are applied.", true),
                Metric("braking", "Service brake torque multiplier", "x", before.serviceBrakeTorqueMultiplier, after.serviceBrakeTorqueMultiplier, true, "Higher brake torque can shorten stops only while tyre grip and brake temperature allow it."),
                Metric("final_drive", "Wheel tractive-force multiplier", "x", before.finalDriveMultiplier, after.finalDriveMultiplier, true, "Shorter gearing improves wheel tractive force but reduces speed at a given engine RPM.", true),
                Metric("cruise_speed_potential", "Same-RPM road-speed potential", "%", 100f / before.finalDriveMultiplier, 100f / after.finalDriveMultiplier, true, "Ratio-only estimate at the same gear and engine RPM; real top speed depends on power, drag, tyre radius and load."),
                Metric("engine_brake", "Engine-brake torque multiplier", "x", before.engineBrakeMultiplier, after.engineBrakeMultiplier, true, "More engine braking improves downhill speed control without using service brakes as heavily."),
                Metric("rolling", "Rolling-resistance multiplier", "x", before.rollingResistanceMultiplier, after.rollingResistanceMultiplier, false, "Higher rolling resistance reduces efficiency and road speed."),
                Metric("payload", "Payload mass capacity", "kg", profile.maxPayloadMassKg + before.payloadCapacityDeltaKg, profile.maxPayloadMassKg + after.payloadCapacityDeltaKg, true, "Capacity only increases if chassis, axle and legal ratings support the upgrade."),
                Metric("body", "Dump-body volume", "m³", profile.bodyCapacityCubicMetres + before.bodyCapacityDeltaCubicMetres, profile.bodyCapacityCubicMetres + after.bodyCapacityDeltaCubicMetres, true, "A larger body is useful only if payload mass and stability remain within limits."),
                Metric("fuel", "Fuel tank capacity", "L", factoryFuelCapacityLitres + before.fuelCapacityDeltaLitres, factoryFuelCapacityLitres + after.fuelCapacityDeltaLitres, true, "Tank volume increases range but also adds fuel-system mass when full."),
                Metric("full_fuel_mass", "Fuel mass at full tank", "kg", (factoryFuelCapacityLitres + before.fuelCapacityDeltaLitres) * fuelDensityKgPerLitre, (factoryFuelCapacityLitres + after.fuelCapacityDeltaLitres) * fuelDensityKgPerLitre, false, "A larger full tank increases operating mass and axle load.")
            };
        }

        private TruckWorkshopMetricDelta[] AddDafConfigurationMetrics(
            TruckWorkshopMetricDelta[] source, TruckWorkshopPart candidate)
        {
            List<TruckWorkshopMetricDelta> metrics = new List<TruckWorkshopMetricDelta>(source ?? Array.Empty<TruckWorkshopMetricDelta>());
            if (candidate == null) return metrics.ToArray();

            if (candidate.category == TruckPartCategory.Engine && candidate.configuredEnginePowerHp > 0f)
            {
                string currentId = FindInstalledInSlot("engine-assembly");
                if (string.IsNullOrWhiteSpace(currentId)) currentId = "daf-engine-df615";
                if (TryGetPart(currentId, out TruckWorkshopPart current))
                {
                    SetMetric(metrics, "power", current.configuredEnginePowerHp, candidate.configuredEnginePowerHp);
                    SetMetric(metrics, "torque", current.configuredEnginePeakTorqueNm, candidate.configuredEnginePeakTorqueNm);
                    metrics.Add(Metric("daf_peak_torque_rpm", "Peak torque RPM", "rpm",
                        current.configuredEnginePeakTorqueRpm, candidate.configuredEnginePeakTorqueRpm, false,
                        "Factory-published peak-torque engine speed; no complete torque curve is claimed."));
                    metrics.Add(Metric("daf_redline_rpm", "Engine maximum RPM", "rpm",
                        current.configuredEngineRedlineRpm, candidate.configuredEngineRedlineRpm, true,
                        "Factory maximum unloaded engine speed used as the prototype rev limit."));
                    metrics.Add(Metric("daf_displacement", "Engine displacement", "L",
                        current.configuredEngineDisplacementLitres, candidate.configuredEngineDisplacementLitres, false,
                        "Both documented F1600 engine options are 6.17 litres."));
                    metrics.Add(Metric("daf_clutch_diameter", "Matched clutch diameter", "mm",
                        current.configuredEngineClutchDiameterMm, candidate.configuredEngineClutchDiameterMm, false,
                        "The factory book pairs the DF engine with a 310 mm clutch and DTD with a 350 mm clutch; spline and cover interchange remain unverified."));
                }
            }
            else if (candidate.category == TruckPartCategory.Gearbox && candidate.configuredForwardGearCount > 0)
            {
                string currentId = FindInstalledInSlot("gearbox-assembly");
                if (string.IsNullOrWhiteSpace(currentId)) currentId = "daf-gearbox-ak5-35-2";
                if (TryGetPart(currentId, out TruckWorkshopPart current))
                {
                    metrics.Add(Metric("daf_forward_gears", "Forward gear count", "gears",
                        current.configuredForwardGearCount, candidate.configuredForwardGearCount, true,
                        "The selected five-speed factory gearbox configuration replaces the previous gearbox option."));
                    for (int i = 0; i < candidate.configuredForwardGearRatios.Length; i++)
                    {
                        float beforeRatio = current.configuredForwardGearRatios != null &&
                            current.configuredForwardGearRatios.Length > i
                            ? current.configuredForwardGearRatios[i] : 0f;
                        metrics.Add(Metric("daf_gear_ratio_" + (i + 1), "Gear " + (i + 1) + " ratio", ":1",
                            beforeRatio, candidate.configuredForwardGearRatios[i], false,
                            "Sourced F1600 family ratio; exact F218 gearbox code remains unconfirmed."));
                    }
                }
            }
            else if (candidate.slotId == "final-drive-ratio" && candidate.configuredFinalDriveRatio > 0f)
            {
                string currentId = FindInstalledInSlot("final-drive-ratio");
                if (string.IsNullOrWhiteSpace(currentId)) currentId = "daf-final-drive-5-14";
                if (TryGetPart(currentId, out TruckWorkshopPart current))
                    metrics.Add(Metric("daf_final_drive_ratio", "Rear axle final-drive ratio", ":1",
                        current.configuredFinalDriveRatio, candidate.configuredFinalDriveRatio, false,
                        "A higher numeric ratio increases wheel torque multiplication and engine RPM at a given road speed."));
            }
            else if (candidate.slotId == "rear-axle-assembly")
            {
                metrics.Add(Metric("daf_axle_configuration", "Rear axle configuration", "selector",
                    0f, 1f, false,
                    "This is a saved TS/SS assembly selector only. Axle hardware visuals and differential internals are not yet modelled."));
            }

            return metrics.ToArray();
        }

        private static void SetMetric(List<TruckWorkshopMetricDelta> metrics, string id, float before, float after)
        {
            foreach (TruckWorkshopMetricDelta metric in metrics)
            {
                if (metric == null || !string.Equals(metric.metricId, id, StringComparison.OrdinalIgnoreCase))
                    continue;
                metric.before = before;
                metric.after = after;
                metric.delta = after - before;
                return;
            }
        }

        private static TruckWorkshopMetricDelta Metric(
            string id, string label, string unit, float before, float after,
            bool higherIsBetter, string interpretation, bool isTradeoff = false)
        {
            return new TruckWorkshopMetricDelta
            {
                metricId = id,
                label = label,
                unit = unit,
                before = before,
                after = after,
                delta = after - before,
                higherIsBetter = higherIsBetter,
                isTradeoff = isTradeoff,
                interpretation = interpretation
            };
        }

        public static TruckWorkshopPart[] CreateDafFactoryConfigurationCatalogue()
        {
            List<TruckWorkshopPart> dafParts = new List<TruckWorkshopPart>();
            foreach (TruckWorkshopPart part in CreateStarterPrototypeCatalogue())
                if (part != null && part.partId.StartsWith("daf-", StringComparison.Ordinal))
                    dafParts.Add(part);
            return dafParts.ToArray();
        }

        public static TruckWorkshopPart[] CreateStarterPrototypeCatalogue()
        {
            return new[]
            {
                Part("engine-stage1", "Engine rebuild - Stage 1", "engine", TruckPartCategory.Engine,
                    "A balanced rebuild package for stronger low-to-mid-range output.", 1.08f, 1.07f, 65f),
                Part("turbo-upgrade", "Turbocharger upgrade", "forced-induction", TruckPartCategory.Turbocharger,
                    "Higher air delivery; requires matching fuelling, cooling and engine calibration.", 1.16f, 1.20f, 48f,
                    requiresCondition: true, addsTurbo: true),
                Part("high-flow-air-filter", "Heavy-duty high-flow air filter", "air-intake", TruckPartCategory.Intake,
                    "Reduces intake restriction in this prototype model; filtration efficiency and service interval still require tuning.", 1.02f, 1.01f, 5f),
                Part("exhaust-brake-upgrade", "Engine exhaust-brake assembly", "engine-brake", TruckPartCategory.Exhaust,
                    "Raises engine-braking torque for controlled descents; exact exhaust-brake fitment must be verified.", 1f, 1f, 25f,
                    engineBrake: 1.3f),
                Part("intercooler-upgrade", "Charge-air cooler upgrade", "charge-air-cooling", TruckPartCategory.Cooling,
                    "Reduces intake-air temperature under sustained boost and restores charge density on turbocharged engines.", 1f, 1f, 32f,
                    chargeAirCooling: 1.25f, requiresCondition: true, requiresTurbo: true),
                Part("heavy-duty-radiator", "Heavy-duty radiator", "radiator", TruckPartCategory.Cooling,
                    "Adds engine heat-rejection capacity for sustained heavy pulls.", 1f, 1f, 28f,
                    engineCooling: 1.3f, requiresCondition: true),
                CreateUralGearboxOption(
                    "ural-gearbox-zf-9s1310to",
                    "ZF 9S1310TO - 9-speed manual gearbox",
                    "ZF 9S1310TO",
                    9,
                    "Factory-listed option for Ural NEXT 55571-5121-74. Nine forward gears are enabled. Exact individual ratios, reverse ratio, bellhousing/clutch interface and installation hardware still require build-sheet verification."),
                CreateUralGearboxOption(
                    "ural-gearbox-kp-1105",
                    "KP-1105 - 5-speed manual gearbox",
                    "KP-1105",
                    5,
                    "Separate factory-listed alternative for Ural NEXT 55571-5121-74. Selecting it replaces the 9-speed gearbox configuration and enables five forward gears. Exact individual ratios, reverse ratio, bellhousing/clutch interface and installation hardware still require build-sheet verification."),
                CreateDafEngineOption("daf-engine-df615", "DAF DF615 - 6.17 L naturally aspirated",
                    124.3f, 382.46f, 1400f, 2600f, false,
                    "DAF F1600 factory instruction book, May 1971: 126 DIN PS (about 124.3 mechanical hp), 39 mkg (about 382.5 Nm) at 1,400 rpm. Naturally aspirated. Exact F218 engine serial/build match remains unconfirmed."),
                CreateDafEngineOption("daf-engine-dtd615", "DAF DTD615 - 6.17 L turbocharged",
                    134.1f, 451.10f, 1500f, 2800f, true,
                    "DAF F1600 factory instruction book, May 1971: 136 DIN PS (about 134.1 mechanical hp), 46 mkg (about 451.1 Nm) at 1,500 rpm. Turbocharged. Matching 350 mm clutch is specified by the manual; exact F218 engine serial/build match remains unconfirmed."),
                CreateDafGearboxOption("daf-gearbox-ak5-35-2", "DAF AK5-35/2 - 5-speed manual",
                    "AK5-35/2", "DAF F1600 instruction data lists AK 5-35/2. Published ratios: 7.65 / 4.03 / 2.26 / 1.42 / 1.00; reverse 6.86. The manual also mentions a fifth direct-or-overdrive variant; only the sourced 1.00 direct set is applied. Exact F218 gearbox identification remains unconfirmed."),
                CreateDafGearboxOption("daf-gearbox-s5-35-2", "DAF S5-35/2 - 5-speed manual",
                    "S5-35/2", "DAF F1600 technical data lists S5-35/2 as an alternative. The published family ratios are 7.65 / 4.03 / 2.26 / 1.42 / 1.00; reverse 6.86. The S5 version is synchronized; exact F218 gearbox identification remains unconfirmed."),
                CreateDafAxleOption("daf-axle-1635-ts", "DAF 1635 TS rear axle", "1635 TS"),
                CreateDafAxleOption("daf-axle-1635-ss", "DAF 1635 SS rear axle", "1635 SS"),
                CreateDafFinalDriveOption("daf-final-drive-5-14", "DAF rear axle ratio 5.14:1", 5.14f),
                CreateDafFinalDriveOption("daf-final-drive-5-72", "DAF rear axle ratio 5.72:1", 5.72f),
                CreateDafFinalDriveOption("daf-final-drive-6-33", "DAF rear axle ratio 6.33:1", 6.33f),
                Part("heavy-duty-clutch", "Heavy-duty clutch assembly", "clutch", TruckPartCategory.Clutch,
                    "Raises clutch torque capacity and provides more thermal reserve under slip.", 1f, 1f, 24f,
                    clutchCapacity: 1.3f, requiresCondition: true),
                Part("limited-slip-diff", "Limited-slip differential", "differential", TruckPartCategory.Differential,
                    "Biases torque toward the slower driven wheel when opposite wheel speeds diverge.", 1f, 1f, 38f,
                    differentialBias: 0.45f),
                Part("heavy-duty-springs", "Heavy-duty leaf spring pack", "suspension-springs", TruckPartCategory.Suspension,
                    "Higher spring rate supports heavy loads but reduces compliance on rough roads.", 1f, 1f, 95f,
                    spring: 1.22f, damping: 1.08f),
                Part("comfort-springs", "Progressive comfort spring pack", "suspension-springs", TruckPartCategory.Suspension,
                    "Softer initial rate improves empty-truck compliance but increases loaded deflection.", 1f, 1f, 0f,
                    spring: 0.88f, damping: 0.96f),
                Part("heavy-duty-dampers", "Heavy-duty dampers", "dampers", TruckPartCategory.Dampers,
                    "Controls suspension oscillation after bumps and load changes.", 1f, 1f, 18f,
                    damping: 1.25f),
                Part("anti-roll-kit", "Anti-roll bar kit", "anti-roll", TruckPartCategory.AntiRoll,
                    "Adds axle-paired roll stiffness; increases wheel load transfer across an axle.", 1f, 1f, 26f,
                    antiRoll: 18000f),
                Part("high-friction-linings", "High-friction brake lining set", "brake-linings", TruckPartCategory.BrakeLining,
                    "Raises foundation-brake torque potential; fade and temperature limits are not yet modelled.", 1f, 1f, 14f,
                    brake: 1.12f),
                Part("brake-overhaul", "Brake chamber and foundation overhaul", "service-brakes", TruckPartCategory.ServiceBrakes,
                    "Restores brake condition when wear modelling is connected; no artificial brake-torque multiplier is applied.", 1f, 1f, 35f),
                Part("all-terrain-tyres", "All-terrain tyre set", "tyres", TruckPartCategory.Tyres,
                    "Improves loose-surface grip at the cost of higher rolling resistance.", 1f, 1f, 42f,
                    grip: 1.14f, rolling: 1.06f),
                Part("highway-tyres", "Highway tyre set", "tyres", TruckPartCategory.Tyres,
                    "Reduces rolling resistance on paved roads but offers less loose-surface grip.", 1f, 1f, -18f,
                    grip: 0.94f, rolling: 0.94f),
                CreateVerifiedTyrePart(
                    "ural-kama-1260-2-156g",
                    "KAMA-1260-2 425/85R21 156G",
                    "Factory replacement tyre. 18PR, 4,000 kg maximum single-tyre load, 90 km/h speed category, 585 mm static loaded radius, 560 kPa nominal rated pressure.",
                    156, 90f, 0.585f, 1.260f, 0.425f, 560f,
                    "Ural factory change notice lists KAMA-1260-2 as the replacement for KAMA-1260 in 425/85R21; KAMA technical catalogue gives 156G, 4,000 kg, 90 km/h, 585 mm and 5.6 bar."),
                CreateVerifiedTyrePart(
                    "ural-o184-156j",
                    "O-184 425/85R21 156J",
                    "High-mobility tyre. 18PR, 4,000 kg maximum single-tyre load, 100 km/h speed category, 580 mm static loaded radius. Manufacturer tyre pressure at rated maximum load is 490 kPa; follow the truck-specific CTIS pressure chart.",
                    156, 100f, 0.580f, 1.260f, 0.430f, 490f,
                    "O-184 technical data gives 425/85R21, recommended 310-533 rim, load index 156, 4,000 kg, 100 km/h and 580 mm static radius. Ural NEXT family documentation lists O-184 among the 425/85R21 tyre alternatives."),
                CreateVerifiedTyrePart(
                    "ural-hilo-kt666-156",
                    "HILO KT666 425/85R21 156",
                    "Aftermarket off-road tyre. 18PR, 4,000 kg maximum single-tyre load, 90 km/h, 1,260 mm overall diameter, 425 mm section width and 550 kPa standard pressure. Static loaded radius is not published and is not changed in physics.",
                    156, 90f, 0f, 1.260f, 0.425f, 550f,
                    "HILO product technical data gives size 425/85R21, 18PR, load index 156, 4,000 kg, 90 km/h, standard 12.00 rim, 1,260 mm diameter, 425 mm section width and 5.5 bar."),
                Part("wheel-spacer-kit", "Heavy-duty wheel spacer kit", "wheel-offset", TruckPartCategory.Wheels,
                    "Widens the wheel track for a broader stance; increases scrub radius and bearing leverage.", 1f, 1f, 12f,
                    trackWidth: 0.12f),
                Part("lightweight-chassis-kit", "Chassis weight-reduction kit", "chassis", TruckPartCategory.Chassis,
                    "Removes non-structural mass; structural load ratings must remain unchanged.", 1f, 1f, -115f,
                    com: 0.01f),
                Part("reinforced-chassis-kit", "Reinforced chassis members", "chassis", TruckPartCategory.Chassis,
                    "Adds structural mass and stiffness reserve; does not automatically raise legal payload rating.", 1f, 1f, 165f),
                Part("long-range-tank", "Auxiliary fuel tank", "fuel-tank", TruckPartCategory.FuelTank,
                    "Adds fuel capacity without creating fuel; requires a configured factory tank.", 1f, 1f, 32f,
                    fuel: 120f, requiresFuel: true),
                Part("reinforced-dump-body", "Reinforced dump body", "dump-body", TruckPartCategory.DumpBody,
                    "Adds body durability and volume in this prototype configuration, with a mass penalty.", 1f, 1f, 240f,
                    body: 1.5f),
                Part("high-capacity-dump-body", "High-capacity dump body", "dump-body", TruckPartCategory.DumpBody,
                    "Increases body volume; the payload mass limit remains unchanged.", 1f, 1f, 185f,
                    body: 2f)
            };
        }

        private static TruckWorkshopPart CreateVerifiedTyrePart(
            string id, string name, string description, int loadIndex,
            float maximumSpeedKph, float staticLoadedRadiusMetres,
            float overallDiameterMetres, float sectionWidthMetres,
            float nominalPressureKpa, string evidence)
        {
            return new TruckWorkshopPart
            {
                partId = id,
                displayName = name,
                slotId = "tyres",
                category = TruckPartCategory.Tyres,
                description = description,
                fitmentNote = "Measured tyre fitment record; handling coefficients are unchanged until a tyre-specific physics model is implemented.",
                purchaseCost = 0f,
                prototypeGameplayPart = false,
                configurationOnly = true,
                priceRequiresQuote = true,
                tyreGripMultiplier = 1f,
                rollingResistanceMultiplier = 1f,
                compatibleTruckIds = new[] { "ural-next-55571-5121-74" },
                fitmentRecords = new[]
                {
                    new TruckPartFitmentRecord
                    {
                        truckId = "ural-next-55571-5121-74",
                        fitmentType = TruckPartFitmentType.DirectBoltOn,
                        isTyreFitment = true,
                        tyreSize = "425/85R21",
                        requiredTyreSize = "425/85R21",
                        wheelRimSizeId = "310-533",
                        requiredWheelRimSizeId = "310-533",
                        tyreLoadIndex = loadIndex,
                        minimumTyreLoadIndex = 156,
                        tyreMaximumSpeedKph = maximumSpeedKph,
                        minimumTyreSpeedKph = 85f,
                        tyreStaticLoadedRadiusMetres = staticLoadedRadiusMetres,
                        tyreOverallDiameterMetres = overallDiameterMetres,
                        maximumTyreOverallDiameterMetres = 1.279f,
                        tyreSectionWidthMetres = sectionWidthMetres,
                        maximumTyreSectionWidthMetres = 0.430f,
                        tyreNominalPressureKpa = nominalPressureKpa,
                        evidenceSummary = evidence
                    }
                }
            };
        }

        private static string[] GetPrototypeCompatibleTruckIds(string partId)
        {
            string[] allFleet = { "daf-1600-f218", "toyota-da116-1976", "ural-next-55571-5121-74", "shacman-f3000", "renault-kerax-380-34", "hino-700-zs-4041" };
            string[] heavyTurboFleet = { "ural-next-55571-5121-74", "shacman-f3000", "renault-kerax-380-34", "hino-700-zs-4041" };
            string[] confirmedHeavyBrakeFleet = { "ural-next-55571-5121-74", "shacman-f3000", "renault-kerax-380-34", "hino-700-zs-4041" };
            string[] rearDriveFleet = { "shacman-f3000", "renault-kerax-380-34", "hino-700-zs-4041" };

            switch (partId)
            {
                // Turbo and charge-air packages are limited to the confirmed turbocharged launch engines.
                case "turbo-upgrade":
                case "intercooler-upgrade":
                    return heavyTurboFleet;
                // These systems require a confirmed driven tandem and/or confirmed pneumatic brake hardware.
                case "limited-slip-diff":
                case "anti-roll-kit":
                case "high-friction-linings":
                case "brake-overhaul":
                    return partId == "limited-slip-diff" || partId == "anti-roll-kit"
                        ? rearDriveFleet
                        : confirmedHeavyBrakeFleet;
                // Shacman already has a sourced exhaust brake; the other models remain prototype fitments.
                case "exhaust-brake-upgrade":
                    return new[] { "daf-1600-f218", "toyota-da116-1976", "renault-kerax-380-34", "hino-700-zs-4041" };
                default:
                    // Generic gameplay prototypes remain available across the launch roster;
                    // each exact physical fitment still requires prefab and manufacturer verification.
                    return allFleet;
            }
        }

        private static TruckWorkshopPart Part(
            string id, string name, string slot, TruckPartCategory category, string description,
            float power, float torque, float mass,
            float spring = 1f, float damping = 1f, float brake = 1f, float grip = 1f,
            float finalDrive = 1f, float rolling = 1f, float com = 0f,
            float body = 0f, float fuel = 0f, bool futureSystem = false, float trackWidth = 0f,
            float differentialBias = 0f, float antiRoll = 0f,
            float engineCooling = 1f, float chargeAirCooling = 1f, float clutchCapacity = 1f,
            float engineBrake = 1f,
            bool requiresCondition = false, bool requiresTurbo = false, bool addsTurbo = false,
            bool requiresFuel = false)
        {
            return new TruckWorkshopPart
            {
                partId = id,
                displayName = name,
                purchaseCost = Mathf.Max(0f, 500f + Mathf.Abs(mass) * 4f +
                    Mathf.Max(0f, power - 1f) * 20000f + Mathf.Max(0f, torque - 1f) * 12000f +
                    Mathf.Max(0f, brake - 1f) * 4000f + Mathf.Abs(grip - 1f) * 2500f +
                    Mathf.Abs(finalDrive - 1f) * 2500f + body * 1500f + fuel * 8f + antiRoll * 0.05f),
                slotId = slot,
                category = category,
                description = description,
                fitmentNote = "Prototype gameplay part. Verify physical fitment, manufacturer ratings and calibration for this exact truck before production use.",
                enginePowerMultiplier = power,
                engineTorqueMultiplier = torque,
                engineBrakeMultiplier = engineBrake,
                kerbMassDeltaKg = mass,
                centreOfMassHeightDeltaMetres = com,
                trackWidthDeltaMetres = trackWidth,
                differentialBiasStrength = differentialBias,
                antiRollBarStiffnessNPerMetre = antiRoll,
                engineCoolingMultiplier = engineCooling,
                chargeAirCoolingMultiplier = chargeAirCooling,
                clutchCapacityMultiplier = clutchCapacity,
                requiresPowertrainConditionSystem = requiresCondition,
                requiresTurbochargedEngine = requiresTurbo,
                requiresFuelSystem = requiresFuel,
                compatibleTruckIds = GetPrototypeCompatibleTruckIds(id),
                addsTurbocharger = addsTurbo,
                suspensionSpringMultiplier = spring,
                suspensionDampingMultiplier = damping,
                serviceBrakeTorqueMultiplier = brake,
                tyreGripMultiplier = grip,
                finalDriveMultiplier = finalDrive,
                rollingResistanceMultiplier = rolling,
                bodyCapacityDeltaCubicMetres = body,
                fuelCapacityDeltaLitres = fuel,
                requiresFuturePhysicsSystem = futureSystem
            };
        }
    }
}
