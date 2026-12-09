using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class TruckFuelStation : MonoBehaviour
    {
        [SerializeField] private CompanySaveSystem companySave;
        [SerializeField, Min(0)] private long pricePerLitreFundUnits;
        [SerializeField, Min(0f)] private float maximumRefuellingSpeedKph = 0.5f;

        private readonly Dictionary<TruckVehicleController, int> trucksInZone =
            new Dictionary<TruckVehicleController, int>();

        public long PricePerLitreFundUnits => pricePerLitreFundUnits;

        private void Awake()
        {
            Collider zoneCollider = GetComponent<Collider>();
            if (zoneCollider != null)
                zoneCollider.isTrigger = true;

            maximumRefuellingSpeedKph = PayloadMassModel.IsFinite(maximumRefuellingSpeedKph)
                ? Mathf.Max(0f, maximumRefuellingSpeedKph)
                : 0.5f;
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

        public bool TryRefuel(
            TruckVehicleController truck,
            float requestedLitres,
            out float refuelledLitres,
            out long totalCostFundUnits,
            out string error)
        {
            refuelledLitres = 0f;
            totalCostFundUnits = 0L;
            error = string.Empty;

            if (companySave == null || !companySave.IsInitialized)
            {
                error = "The company career save must be initialized before purchasing fuel.";
                return false;
            }

            if (pricePerLitreFundUnits <= 0L)
            {
                error = "Fuel price is not configured. Fuel cannot be dispensed for free.";
                return false;
            }

            if (truck == null || !trucksInZone.ContainsKey(truck))
            {
                error = "Move the truck into the fuel station area before refuelling.";
                return false;
            }

            if (!PayloadMassModel.IsFinite(requestedLitres) || requestedLitres <= 0f)
            {
                error = "Requested fuel volume must be finite and greater than zero.";
                return false;
            }

            if (truck.SpeedKph > maximumRefuellingSpeedKph)
            {
                error = "Stop the truck before refuelling.";
                return false;
            }

            TruckFuelSystem fuelSystem = truck.GetComponent<TruckFuelSystem>();
            if (fuelSystem == null || !fuelSystem.IsEnabled)
            {
                error = "This truck has no configured fuel tank.";
                return false;
            }

            float availableCapacity = Mathf.Max(0f, fuelSystem.TankCapacityLitres - fuelSystem.FuelLitres);
            float litres = Mathf.Min(requestedLitres, availableCapacity);
            if (!PayloadMassModel.IsFinite(litres) || litres <= 0.0001f)
            {
                error = "The fuel tank is already full.";
                return false;
            }

            decimal calculatedCost;
            try
            {
                calculatedCost = decimal.Ceiling((decimal)litres * pricePerLitreFundUnits);
            }
            catch (OverflowException)
            {
                error = "Fuel purchase cost is outside the supported company-fund range.";
                return false;
            }

            if (calculatedCost <= 0m || calculatedCost > long.MaxValue)
            {
                error = "Fuel purchase cost is outside the supported company-fund range.";
                return false;
            }

            long cost = (long)calculatedCost;
            if (!companySave.TryAdjustFunds(-cost, out error))
                return false;

            if (!fuelSystem.Refuel(litres))
            {
                if (!companySave.TryAdjustFunds(cost, out string refundError))
                    error = "Fuel could not be dispensed and the payment refund failed: " + refundError;
                else
                    error = "Fuel could not be dispensed; the company payment was refunded.";
                return false;
            }

            refuelledLitres = litres;
            totalCostFundUnits = cost;
            return true;
        }
    }
}