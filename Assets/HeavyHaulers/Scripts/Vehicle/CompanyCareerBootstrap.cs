using System;
using System.IO;
using UnityEngine;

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

        [Header("New career")]
        [SerializeField] private bool createCareerWhenNoSaveExists;
        [SerializeField, Min(0)] private long startingFunds;
        [SerializeField] private string starterTruckId;

        [Header("Startup")]
        [SerializeField] private bool initializeMaterialStockpiles = true;
        [SerializeField] private bool spawnActiveTruck = true;

        public bool IsInitialized { get; private set; }

        private void Start()
        {
            if (!InitializeCareer(out string error) && !string.IsNullOrEmpty(error))
                Debug.LogError("[CareerBootstrap] " + error, this);
        }

        public bool InitializeCareer(out string error)
        {
            error = string.Empty;
            IsInitialized = false;

            if (companySave == null)
            {
                error = "Assign the scene CompanySaveSystem before starting the career.";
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
                if (garageSpawnService == null)
                {
                    error = "Assign the TruckGarageSpawnService when active-truck spawning is enabled.";
                    return false;
                }

                if (initialTruckSpawnPoint == null)
                {
                    error = "An initial truck spawn point is required when active-truck spawning is enabled.";
                    return false;
                }

                if (!garageSpawnService.TrySpawnActiveTruck(
                    initialTruckSpawnPoint, out _, out error))
                {
                    error = "Could not spawn the company's active truck: " + error;
                    return false;
                }
            }

            IsInitialized = true;
            return true;
        }
    }
}
