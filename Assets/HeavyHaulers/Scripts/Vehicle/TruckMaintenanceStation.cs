using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class TruckMaintenanceStation : MonoBehaviour
    {
        [SerializeField] private CompanySaveSystem companySave;
        [SerializeField, Min(0)] private long engineRepairCostPerFullWearFundUnits;
        [SerializeField, Min(0)] private long clutchRepairCostPerFullWearFundUnits;
        [SerializeField] private MarketPriceFeedClient marketPriceFeed;
        [SerializeField] private string engineRepairMarketProductId;
        [SerializeField] private string clutchRepairMarketProductId;
        [SerializeField, Min(0f)] private float maximumServiceSpeedKph = 0.1f;

        private readonly Dictionary<TruckVehicleController, int> trucksInZone =
            new Dictionary<TruckVehicleController, int>();

        public CompanySaveSystem CompanySave => companySave;

        public long EngineRepairCostPerFullWearFundUnits
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(engineRepairMarketProductId))
                    return marketPriceFeed != null &&
                        marketPriceFeed.TryGetProductPrice(engineRepairMarketProductId, out long marketPrice)
                        ? marketPrice
                        : 0L;
                return engineRepairCostPerFullWearFundUnits;
            }
        }

        public long ClutchRepairCostPerFullWearFundUnits
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(clutchRepairMarketProductId))
                    return marketPriceFeed != null &&
                        marketPriceFeed.TryGetProductPrice(clutchRepairMarketProductId, out long marketPrice)
                        ? marketPrice
                        : 0L;
                return clutchRepairCostPerFullWearFundUnits;
            }
        }

        private void Awake()
        {
            if (marketPriceFeed == null)
                marketPriceFeed = MarketPriceFeedClient.Instance;
            Collider zoneCollider = GetComponent<Collider>();
            if (zoneCollider != null)
                zoneCollider.isTrigger = true;
            maximumServiceSpeedKph = PayloadMassModel.IsFinite(maximumServiceSpeedKph)
                ? Mathf.Max(0f, maximumServiceSpeedKph)
                : 0.1f;
        }

        private void Reset()
        {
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

        public bool TryServicePowertrain(
            TruckVehicleController truck,
            bool repairEngine,
            bool repairClutch,
            out long totalCostFundUnits,
            out string error)
        {
            totalCostFundUnits = 0L;
            error = string.Empty;

            if (companySave == null || !companySave.IsInitialized)
            {
                error = "The company career save must be initialized before maintenance.";
                return false;
            }

            if (truck == null || !trucksInZone.ContainsKey(truck))
            {
                error = "Move the truck into the maintenance bay before servicing it.";
                return false;
            }

            if (truck.SpeedKph > maximumServiceSpeedKph)
            {
                error = "The truck must be fully stopped before maintenance.";
                return false;
            }

            if (!repairEngine && !repairClutch)
            {
                error = "Select at least one powertrain service operation.";
                return false;
            }

            TruckPowertrainConditionSystem condition = truck.GetComponent<TruckPowertrainConditionSystem>();
            TruckWorkshopSystem workshop = truck.GetComponent<TruckWorkshopSystem>();
            if (condition == null || workshop == null)
            {
                error = "The truck requires powertrain condition and workshop persistence components.";
                return false;
            }

            float previousEngineTemperature = condition.EngineTemperatureC;
            float previousIntakeTemperature = condition.IntakeAirTemperatureC;
            float previousClutchTemperature = condition.ClutchTemperatureC;
            float previousEngineWear = condition.EngineWear01;
            float previousClutchWear = condition.ClutchWear01;

            if ((repairEngine && previousEngineWear <= 0f) ||
                (repairClutch && previousClutchWear <= 0f))
            {
                error = "The selected service operation has no recorded wear to repair.";
                return false;
            }

            decimal cost = 0m;
            if (repairEngine)
            {
                if (EngineRepairCostPerFullWearFundUnits <= 0L)
                {
                    error = "Engine repair pricing is not configured.";
                    return false;
                }
                cost += (decimal)previousEngineWear * EngineRepairCostPerFullWearFundUnits;
            }

            if (repairClutch)
            {
                if (ClutchRepairCostPerFullWearFundUnits <= 0L)
                {
                    error = "Clutch repair pricing is not configured.";
                    return false;
                }
                cost += (decimal)previousClutchWear * ClutchRepairCostPerFullWearFundUnits;
            }

            cost = decimal.Ceiling(cost);
            if (cost <= 0m || cost > long.MaxValue)
            {
                error = "Maintenance cost is outside the supported company-fund range.";
                return false;
            }

            long payment = (long)cost;

            if (workshop.UsesCareerSaveSystem(companySave))
            {
                if (!condition.RepairWear(repairEngine, repairClutch))
                {
                    error = "The selected powertrain systems have no repairable wear.";
                    return false;
                }

                if (!workshop.TryCommitFundsDelta(-payment, out error))
                {
                    condition.RestorePersistentCondition(
                        previousEngineTemperature,
                        previousIntakeTemperature,
                        previousClutchTemperature,
                        previousClutchWear,
                        previousEngineWear);
                    workshop.SaveVehicleStateNow(out string rollbackError);
                    if (!string.IsNullOrEmpty(rollbackError))
                        error += " Previous wear state could not be saved: " + rollbackError;
                    return false;
                }
            }
            else
            {
                if (!companySave.TryAdjustFunds(-payment, out error))
                    return false;

                string saveError = string.Empty;
                bool wearRepaired = condition.RepairWear(repairEngine, repairClutch);
                bool vehicleStateSaved = wearRepaired && workshop.SaveVehicleStateNow(out saveError);
                if (!wearRepaired || !vehicleStateSaved)
                {
                    condition.RestorePersistentCondition(
                        previousEngineTemperature,
                        previousIntakeTemperature,
                        previousClutchTemperature,
                        previousClutchWear,
                        previousEngineWear);

                    string rollbackError = string.Empty;
                    workshop.SaveVehicleStateNow(out rollbackError);
                    if (!companySave.TryAdjustFunds(payment, out string refundError))
                        error = "Maintenance save failed and payment refund failed: " + refundError;
                    else
                        error = "Maintenance could not be saved; wear was restored. " + saveError;

                    if (!string.IsNullOrEmpty(rollbackError))
                        error += " Vehicle-state rollback warning: " + rollbackError;
                    return false;
                }
            }

            TruckInstanceIdentity truckIdentity = truck.GetComponent<TruckInstanceIdentity>();
            string ownershipId = truckIdentity != null && !truckIdentity.IsRuntimeOnlyIdentity &&
                !string.IsNullOrWhiteSpace(truckIdentity.PersistentId)
                ? truckIdentity.PersistentId
                : companySave.ActiveTruckOwnershipId;
            if (!companySave.TryRecordTruckMaintenance(
                ownershipId,
                repairEngine,
                repairClutch,
                previousEngineWear,
                previousClutchWear,
                payment,
                out string historyError))
            {
                Debug.LogWarning("[Maintenance] Service completed, but its history could not be saved: " + historyError, this);
            }

            totalCostFundUnits = payment;
            return true;
        }
    }
}