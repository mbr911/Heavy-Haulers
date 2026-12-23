using System.Collections.Generic;
using HeavyHaulers.World;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class MaterialLoadingStation : MonoBehaviour
    {
        [Header("Inventory")]
        [SerializeField] private CompanySaveSystem companySave;
        [SerializeField] private PayloadMaterialDefinition material;
        [SerializeField] private string stockpileId;
        [SerializeField] private WorldWorkSiteIdentity workSiteIdentity;
        [SerializeField, Min(0f)] private float startingStockVolumeCubicMetres;
        [SerializeField, Min(0)] private long restockPricePerCubicMetreFundUnits;
        [SerializeField] private MarketPriceFeedClient marketPriceFeed;
        [SerializeField] private string marketProductId;

        [Header("Loading constraints")]
        [SerializeField, Min(0f)] private float maximumLoadingSpeedKph = 0.5f;
        [SerializeField] private float loadedMaterialLongitudinalCenterMetres;
        [SerializeField, Min(0f)] private float loadedMaterialVerticalCenterMetres = 0.8f;

        public string StockpileId => stockpileId;
        public WorldWorkSiteIdentity WorkSiteIdentity => workSiteIdentity != null ? workSiteIdentity : GetComponentInParent<WorldWorkSiteIdentity>();
        public PayloadMaterialDefinition Material => material;
        public float MaximumLoadingSpeedKph => maximumLoadingSpeedKph;
        public long RestockPricePerCubicMetreFundUnits
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(marketProductId))
                    return marketPriceFeed != null &&
                        marketPriceFeed.TryGetProductPrice(marketProductId, out long marketPrice)
                        ? marketPrice
                        : 0L;
                return restockPricePerCubicMetreFundUnits;
            }
        }
        public long AvailableCompanyFunds => companySave == null ? 0L : companySave.CompanyFunds;
        public bool IsTruckInsideZone(TruckVehicleController truck) =>
            truck != null && trucksInZone.ContainsKey(truck);
        public bool IsInitialized { get; private set; }

        public void ConfigureCareerSaveSystem(CompanySaveSystem saveSystem)
        {
            companySave = saveSystem;
            IsInitialized = false;
        }

        private readonly Dictionary<TruckVehicleController, int> trucksInZone =
            new Dictionary<TruckVehicleController, int>();

        private void OnEnable()
        {
            CompanyCareerRuntimeServices.ServicesChanged -= HandleCareerServicesChanged;
            CompanyCareerRuntimeServices.ServicesChanged += HandleCareerServicesChanged;
            if (companySave == null)
                companySave = CompanyCareerRuntimeServices.CareerSave;
            TryInitializeFromCareerServices();
        }

        private void OnDisable()
        {
            CompanyCareerRuntimeServices.ServicesChanged -= HandleCareerServicesChanged;
        }

        private void HandleCareerServicesChanged()
        {
            CompanySaveSystem currentSave = CompanyCareerRuntimeServices.CareerSave;
            if (companySave != currentSave)
                ConfigureCareerSaveSystem(currentSave);
            TryInitializeFromCareerServices();
        }

        private void TryInitializeFromCareerServices()
        {
            if (IsInitialized || companySave == null ||
                companySave != CompanyCareerRuntimeServices.CareerSave || !companySave.IsInitialized)
                return;
            if (!InitializeStockpile(out string error) && !string.IsNullOrEmpty(error))
                Debug.LogWarning("[MaterialLoadingStation] " + name + ": " + error, this);
        }

        private void Awake()
        {
            if (workSiteIdentity == null)
                workSiteIdentity = GetComponentInParent<WorldWorkSiteIdentity>();
            if (marketPriceFeed == null)
                marketPriceFeed = MarketPriceFeedClient.Instance;
            Collider zoneCollider = GetComponent<Collider>();
            if (zoneCollider != null)
                zoneCollider.isTrigger = true;

            maximumLoadingSpeedKph = PayloadMassModel.IsFinite(maximumLoadingSpeedKph)
                ? Mathf.Max(0f, maximumLoadingSpeedKph)
                : 0.5f;
            if (!PayloadMassModel.IsFinite(loadedMaterialLongitudinalCenterMetres))
                loadedMaterialLongitudinalCenterMetres = 0f;
            if (!PayloadMassModel.IsFinite(loadedMaterialVerticalCenterMetres))
                loadedMaterialVerticalCenterMetres = 0.8f;
            loadedMaterialVerticalCenterMetres = Mathf.Max(0f, loadedMaterialVerticalCenterMetres);
        }

        public float AvailableVolumeCubicMetres
        {
            get
            {
                return companySave != null &&
                       companySave.TryGetMaterialStockpile(stockpileId, out MaterialStockpileSaveData stockpile)
                    ? stockpile.availableVolumeCubicMetres
                    : 0f;
            }
        }

        private void Reset()
        {
            if (workSiteIdentity == null)
                workSiteIdentity = GetComponentInParent<WorldWorkSiteIdentity>();
            Collider zoneCollider = GetComponent<Collider>();
            if (zoneCollider != null)
                zoneCollider.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            TruckVehicleController truck = other == null ? null : other.GetComponentInParent<TruckVehicleController>();
            if (truck == null)
                return;

            trucksInZone.TryGetValue(truck, out int count);
            trucksInZone[truck] = count + 1;
        }

        private void OnTriggerExit(Collider other)
        {
            TruckVehicleController truck = other == null ? null : other.GetComponentInParent<TruckVehicleController>();
            if (truck == null || !trucksInZone.TryGetValue(truck, out int count))
                return;

            if (count <= 1)
                trucksInZone.Remove(truck);
            else
                trucksInZone[truck] = count - 1;
        }

        public bool InitializeStockpile(out string error)
        {
            error = string.Empty;
            WorldWorkSiteIdentity siteIdentity = WorkSiteIdentity;
            if (siteIdentity == null)
            {
                error = "Assign a shared world work-site identity before initializing supplier inventory.";
                return false;
            }
            if (!siteIdentity.Validate(out string siteError))
            {
                error = "The supplier work-site identity is invalid: " + siteError;
                return false;
            }
            if (siteIdentity.Kind != WorldWorkSiteKind.Supplier && siteIdentity.Kind != WorldWorkSiteKind.Quarry)
            {
                error = "Material loading stations must belong to a supplier or quarry work site.";
                return false;
            }
            IsInitialized = false;
            if (companySave == null || !companySave.IsInitialized)
            {
                error = "The company career save must be initialized before loading-site inventory.";
                return false;
            }

            if (material == null || string.IsNullOrWhiteSpace(stockpileId) ||
                !PayloadMassModel.IsFinite(startingStockVolumeCubicMetres) ||
                startingStockVolumeCubicMetres < 0f)
            {
                error = "Loading-site material, stockpile ID or starting volume is invalid.";
                return false;
            }

            if (companySave.TryGetMaterialStockpile(stockpileId, out MaterialStockpileSaveData existing))
            {
                if (existing.materialType != material.MaterialType)
                {
                    error = "The saved stockpile ID belongs to a different material category.";
                    return false;
                }
            }
            else if (!companySave.TryAdjustMaterialStockpile(
                stockpileId, material.MaterialType, startingStockVolumeCubicMetres, out error))
            {
                return false;
            }

            IsInitialized = true;
            return true;
        }

        public bool TryPurchaseRestock(
            TruckVehicleController truck,
            float volumeCubicMetres,
            out long totalCost,
            out string error)
        {
            return TryPurchaseRestock(
                truck, volumeCubicMetres, RestockPricePerCubicMetreFundUnits,
                out totalCost, out error);
        }

        public bool TryPurchaseRestock(
            TruckVehicleController truck,
            float volumeCubicMetres,
            long pricePerCubicMetre,
            out long totalCost,
            out string error)
        {
            totalCost = 0L;
            error = string.Empty;
            if (!IsInitialized || companySave == null || !companySave.IsInitialized || material == null)
            {
                error = "Initialize the loading site after loading the company career.";
                return false;
            }

            if (truck == null || !trucksInZone.ContainsKey(truck))
            {
                error = "A truck must be inside the supplier area to purchase material.";
                return false;
            }

            if (truck.SpeedKph > maximumLoadingSpeedKph)
            {
                error = "Stop the truck before purchasing a material stockpile restock.";
                return false;
            }

            return companySave.TryPurchaseMaterialStockpile(
                stockpileId, material.MaterialType, volumeCubicMetres,
                pricePerCubicMetre, out totalCost, out error);
        }

        public bool TryLoad(
            TruckVehicleController truck,
            TruckDumpBodyController dumpBody,
            float requestedVolumeCubicMetres,
            out float loadedVolumeCubicMetres,
            out string error)
        {
            loadedVolumeCubicMetres = 0f;
            error = string.Empty;

            if (!IsInitialized || companySave == null || !companySave.IsInitialized)
            {
                error = "Initialize the loading site after loading the company career.";
                return false;
            }

            CompanyContractBoard board = FindAnyObjectByType<CompanyContractBoard>(FindObjectsInactive.Include);
            if (board != null && !board.IsLoadingStationForActiveContract(this, truck, out string activeContractError))
            {
                error = activeContractError;
                return false;
            }

            if (material == null || truck == null || dumpBody == null ||
                dumpBody.GetComponentInParent<TruckVehicleController>() != truck)
            {
                error = "A valid material, truck and matching dump-body controller are required.";
                return false;
            }

            if (!PayloadMassModel.IsFinite(requestedVolumeCubicMetres) || requestedVolumeCubicMetres <= 0f)
            {
                error = "Requested loading volume must be finite and greater than zero.";
                return false;
            }

            if (!trucksInZone.ContainsKey(truck))
            {
                error = "Move the truck into the loading station area before loading.";
                return false;
            }

            if (truck.SpeedKph > maximumLoadingSpeedKph || !dumpBody.IsLowered)
            {
                error = "Stop the truck and fully lower the dump body before loading.";
                return false;
            }

            TruckPhysicsProfile profile = truck.Profile;
            TruckWorkshopSystem workshop = truck.GetComponent<TruckWorkshopSystem>();
            if (profile == null || workshop == null)
            {
                error = "Truck physics profile and workshop persistence component are required.";
                return false;
            }

            PayloadMassModel current = truck.CurrentPayload;
            if (current != null && (!current.HasValidPhysicalValues ||
                !current.hasMaterialType || current.materialType != material.MaterialType))
            {
                error = "Only a valid payload of the same material category can be topped up.";
                return false;
            }

            float density = material.BulkDensityKgPerCubicMetre;
            if (!PayloadMassModel.IsFinite(density) || density <= 0f)
            {
                error = "The material bulk density is invalid.";
                return false;
            }

            float currentVolume = current == null ? 0f : current.volumeCubicMetres;
            float currentMass = current == null ? 0f : current.MassKg;
            float bodyCapacity = Mathf.Max(0f, profile.bodyCapacityCubicMetres * profile.bodyFillFactor);
            float remainingBodyVolume = Mathf.Max(0f, bodyCapacity - currentVolume);
            float remainingPayloadMass = Mathf.Max(0f, profile.maxPayloadMassKg - currentMass);
            float maximumByMass = remainingPayloadMass / density;
            float availableStock = AvailableVolumeCubicMetres;

            float loadVolume = Mathf.Min(
                requestedVolumeCubicMetres,
                availableStock,
                remainingBodyVolume,
                maximumByMass);

            if (!PayloadMassModel.IsFinite(loadVolume) || loadVolume <= 0.0001f)
            {
                error = "No material can be loaded: the stockpile may be empty or the truck may be at capacity.";
                return false;
            }

            float addedMass = loadVolume * density;
            float totalVolume = currentVolume + loadVolume;
            float totalMass = currentMass + addedMass;
            var combinedPayload = new PayloadMassModel
            {
                volumeCubicMetres = totalVolume,
                densityKgPerCubicMetre = totalMass / Mathf.Max(0.0001f, totalVolume),
                materialType = material.MaterialType,
                hasMaterialType = true,
                longitudinalCenterMetres = totalMass <= Mathf.Epsilon
                    ? loadedMaterialLongitudinalCenterMetres
                    : ((current == null ? 0f : current.LocalCenterOfMass.z * currentMass) +
                       loadedMaterialLongitudinalCenterMetres * addedMass) / totalMass,
                verticalCenterMetres = totalMass <= Mathf.Epsilon
                    ? loadedMaterialVerticalCenterMetres
                    : ((current == null ? 0f : current.LocalCenterOfMass.y * currentMass) +
                       loadedMaterialVerticalCenterMetres * addedMass) / totalMass
            };

            if (!TruckVehicleController.TryValidatePayload(profile, combinedPayload, out string payloadError))
            {
                error = "Truck payload limits rejected the load: " + payloadError;
                return false;
            }

            if (!workshop.UsesCareerSaveSystem(companySave))
            {
                error = "The truck must be owned by this career and use the same central save as the supplier inventory.";
                return false;
            }

            if (!dumpBody.SetLoad(combinedPayload))
            {
                error = "The truck rejected the load.";
                return false;
            }

            if (!workshop.TryCommitStockpileDelta(
                stockpileId, material.MaterialType, -loadVolume, out error))
            {
                if (!dumpBody.SetLoad(current))
                    error += " Previous truck payload could not be restored in memory.";
                return false;
            }

            loadedVolumeCubicMetres = loadVolume;
            return true;
        }
    }
}