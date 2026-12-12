using System;
using System.IO;
using UnityEngine;
using HeavyHaulers.World;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Initializes the company career and connects scene-level career services.
    /// Attach this component to the eventual gameplay bootstrap object in the first scene.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class CompanyCareerBootstrap : MonoBehaviour
    {
        [SerializeField] private CompanySaveSystem companySave;
        [SerializeField] private TruckGarageSpawnService garageSpawnService;
        [SerializeField] private CompanyContractBoard contractBoard;
        [SerializeField] private MaterialLoadingStation[] materialLoadingStations =
            Array.Empty<MaterialLoadingStation>();
        [SerializeField] private Transform initialTruckSpawnPoint;
        [SerializeField] private RoadNetworkCatalog deliveryNavigationCatalog;
        [SerializeField] private string deliveryRouteId = "atbara-delivery-target";

        [Header("New career")]
        [SerializeField] private bool createCareerWhenNoSaveExists;
        [SerializeField, Min(0)] private long startingFunds;
        [SerializeField] private string starterTruckId;

        [Header("Startup")]
        [SerializeField] private bool initializeOnStart = true;
        [SerializeField] private bool initializeMaterialStockpiles = true;
        [SerializeField] private bool spawnActiveTruck = true;

        public bool IsInitialized { get; private set; }

        public bool ReinitializeAfterNewCareer(out string error)
        {
            IsInitialized = false;
            if (contractBoard != null)
                contractBoard.ResetForNewCareer();
            if (garageSpawnService != null)
                garageSpawnService.DiscardActiveTruckForNewCareer();
            return InitializeCareer(out error);
        }

        private void Awake()
        {
            // Prevent streamed stations from binding to a previous scene's career before this scene loads its save.
            CompanyCareerRuntimeServices.Configure(null, null);
        }

        private void Start()
        {
            if (initializeOnStart && !InitializeCareer(out string error) && !string.IsNullOrEmpty(error))
                Debug.LogError("[CareerBootstrap] " + error, this);
        }


        private void ConfigureNavigationForRestoredCareer()
        {
            RoadNavigationTracker tracker = FindAnyObjectByType<RoadNavigationTracker>(
                FindObjectsInactive.Include);
            if (tracker == null)
                return;

            TruckVehicleController truck = garageSpawnService != null
                ? garageSpawnService.ActiveVehicle : null;
            if (truck != null)
                tracker.SetTruck(truck.transform);

            DeliveryContractDefinition contract = contractBoard != null
                ? contractBoard.ActiveContract : null;
            PayloadMassModel payload = truck != null ? truck.CurrentPayload : null;
            if (deliveryNavigationCatalog == null || contract == null || payload == null ||
                !payload.hasMaterialType || payload.materialType != contract.RequiredMaterial ||
                payload.volumeCubicMetres + 0.0001f < contract.RequiredVolumeCubicMetres)
                return;

            tracker.SetNetworkAndDestination(deliveryNavigationCatalog, deliveryRouteId);
            NavigationMinimapHUD minimap = FindAnyObjectByType<NavigationMinimapHUD>(
                FindObjectsInactive.Include);
            if (minimap != null)
                minimap.Configure(tracker, deliveryNavigationCatalog, truck.transform);
        }

        private bool ResolveSceneServices(out string error)
        {
            error = string.Empty;
            CompanySaveSystem[] saveSystems = FindObjectsByType<CompanySaveSystem>(
                FindObjectsInactive.Include);
            if (companySave == null)
            {
                if (saveSystems.Length != 1)
                {
                    error = saveSystems.Length == 0
                        ? "No CompanySaveSystem is assigned or available in the scene."
                        : "Multiple CompanySaveSystem instances were found; one central career save must be selected explicitly.";
                    return false;
                }
                companySave = saveSystems[0];
            }
            else
            {
                for (int i = 0; i < saveSystems.Length; i++)
                {
                    if (saveSystems[i] != companySave)
                    {
                        error = "A second CompanySaveSystem exists in the scene; remove the duplicate to prevent split career state.";
                        return false;
                    }
                }
            }

            CompanyContractBoard[] boards = FindObjectsByType<CompanyContractBoard>(
                FindObjectsInactive.Include);
            if (boards.Length > 1)
            {
                error = "Multiple company contract boards were found; the career requires one authoritative board.";
                return false;
            }
            if (contractBoard == null && boards.Length == 1)
                contractBoard = boards[0];
            else if (contractBoard != null && boards.Length == 1 && boards[0] != contractBoard)
            {
                error = "The assigned contract board is not the single board present in the active scene.";
                return false;
            }

            TruckGarageSpawnService[] garages = FindObjectsByType<TruckGarageSpawnService>(
                FindObjectsInactive.Include);
            if (spawnActiveTruck && garages.Length > 1)
            {
                error = "Multiple truck garage spawn services were found; the career requires one authoritative fleet service.";
                return false;
            }
            if (garageSpawnService == null && garages.Length == 1)
                garageSpawnService = garages[0];

            MaterialLoadingStation[] sceneStations = FindObjectsByType<MaterialLoadingStation>(
                FindObjectsInactive.Include);
            var resolvedStations = new System.Collections.Generic.List<MaterialLoadingStation>();
            if (materialLoadingStations != null)
            {
                for (int i = 0; i < materialLoadingStations.Length; i++)
                    if (materialLoadingStations[i] != null && !resolvedStations.Contains(materialLoadingStations[i]))
                        resolvedStations.Add(materialLoadingStations[i]);
            }
            for (int i = 0; i < sceneStations.Length; i++)
                if (sceneStations[i] != null && !resolvedStations.Contains(sceneStations[i]))
                    resolvedStations.Add(sceneStations[i]);
            materialLoadingStations = resolvedStations.ToArray();

            return true;
        }

        public bool InitializeCareer(out string error)
        {
            error = string.Empty;
            if (IsInitialized)
                return true;
            IsInitialized = false;

            // Clear stale scene references before resolving the next career's authoritative services.
            CompanyCareerRuntimeServices.Configure(null, null);

            if (!ResolveSceneServices(out error))
                return false;

            if (companySave == null)
            {
                error = "Assign the scene CompanySaveSystem before starting the career.";
                return false;
            }

            if (spawnActiveTruck && garageSpawnService == null)
            {
                error = "Assign the TruckGarageSpawnService when active-truck spawning is enabled.";
                return false;
            }
            if (spawnActiveTruck && initialTruckSpawnPoint == null)
            {
                error = "An initial truck spawn point is required when active-truck spawning is enabled.";
                return false;
            }

            ContractDeliveryZone[] deliveryZones = FindObjectsByType<ContractDeliveryZone>(
                FindObjectsInactive.Include);
            if (deliveryZones.Length > 0 && contractBoard == null)
            {
                error = "Physical contract delivery zones exist, but no authoritative CompanyContractBoard is available.";
                return false;
            }

            if (!companySave.Load(out string loadError))
            {
                bool primaryExists = File.Exists(companySave.SavePath);
                bool backupExists = File.Exists(companySave.SavePath + ".bak");
                if (primaryExists || backupExists)
                {
                    error = "An existing career or backup could not be loaded. It was preserved; a new career will not be created. " + loadError;
                    return false;
                }

                if (!createCareerWhenNoSaveExists)
                {
                    error = "No career save exists. Enable Create Career When No Save Exists and configure its starting values.";
                    return false;
                }

                if (string.IsNullOrWhiteSpace(starterTruckId))
                {
                    error = "A starter truck ID is required before creating a new career.";
                    return false;
                }

                if (!companySave.CreateNewCareer(startingFunds, starterTruckId, out error))
                    return false;
            }

            if (CompanyBusinessSystem.Instance != null)
                CompanyBusinessSystem.Instance.Configure(companySave, MarketPriceFeedClient.Instance);

            if (garageSpawnService != null)
                garageSpawnService.ConfigureCareerSaveSystem(companySave);
            if (contractBoard != null)
                contractBoard.ConfigureCareerSaveSystem(companySave);

            CompanyCareerRuntimeServices.Configure(companySave, contractBoard);

            for (int i = 0; i < deliveryZones.Length; i++)
                if (deliveryZones[i] != null)
                    deliveryZones[i].ConfigureContractBoard(contractBoard);

            if (initializeMaterialStockpiles && materialLoadingStations != null)
            {
                for (int i = 0; i < materialLoadingStations.Length; i++)
                {
                    MaterialLoadingStation station = materialLoadingStations[i];
                    if (station == null)
                        continue;

                    station.ConfigureCareerSaveSystem(companySave);
                    if (!station.InitializeStockpile(out error))
                    {
                        error = "Could not initialize material loading station '" + station.name + "': " + error;
                        return false;
                    }
                }
            }

            if (spawnActiveTruck)
            {
                if (!garageSpawnService.TrySpawnActiveTruck(
                    initialTruckSpawnPoint, out _, out error))
                {
                    error = "Could not spawn the company's active truck: " + error;
                    return false;
                }
            }

            ConfigureNavigationForRestoredCareer();
            IsInitialized = true;
            return true;
        }
    }
}
