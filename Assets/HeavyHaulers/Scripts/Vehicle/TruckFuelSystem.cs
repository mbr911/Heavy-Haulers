using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Configurable aggregate fuel tank and consumption model.
    /// Consumption calibration values are gameplay placeholders until verified per engine.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckFuelSystem : MonoBehaviour
    {
        [Header("Tank")]
        [SerializeField, Min(0f)] private float tankCapacityLitres;
        [SerializeField, Min(0f)] private float startingFuelLitres;
        [SerializeField, Range(0f, 1f)] private float initialFillFraction = 1f;

        [Header("Consumption calibration")]
        [SerializeField, Min(0f)] private float specificFuelConsumptionGramsPerKwh = 220f;
        [SerializeField, Min(0.1f)] private float fuelDensityKgPerLitre = 0.832f;
        [SerializeField, Min(0f)] private float idleFuelLitresPerHour = 1.5f;

        private float fuelLitres;
        private float factoryTankCapacityLitres;
        private float workshopCapacityDeltaLitres;
        private float initialFuelMassKg;
        private bool initialized;

        public float FuelLitres => fuelLitres;
        public float FuelLevel01 => tankCapacityLitres <= 0f ? 0f : Mathf.Clamp01(fuelLitres / tankCapacityLitres);
        public float TankCapacityLitres => tankCapacityLitres;
        public float FactoryTankCapacityLitres => factoryTankCapacityLitres;
        public float FuelMassKg => fuelLitres * fuelDensityKgPerLitre;
        public float FuelMassDeltaFromInitialKg => FuelMassKg - initialFuelMassKg;
        public float FuelDensityKgPerLitre => fuelDensityKgPerLitre;
        public bool IsEnabled => tankCapacityLitres > 0f;
        public bool CanRunEngine => !IsEnabled || fuelLitres > 0.0001f;

        private void Awake()
        {
            tankCapacityLitres = IsFinite(tankCapacityLitres) ? Mathf.Max(0f, tankCapacityLitres) : 0f;
            factoryTankCapacityLitres = tankCapacityLitres;
            initialFillFraction = IsFinite(initialFillFraction) ? Mathf.Clamp01(initialFillFraction) : 1f;
            startingFuelLitres = IsFinite(startingFuelLitres)
                ? Mathf.Clamp(startingFuelLitres, 0f, tankCapacityLitres)
                : 0f;
            specificFuelConsumptionGramsPerKwh = IsFinite(specificFuelConsumptionGramsPerKwh)
                ? Mathf.Max(0f, specificFuelConsumptionGramsPerKwh)
                : 0f;
            fuelDensityKgPerLitre = IsFinite(fuelDensityKgPerLitre)
                ? Mathf.Max(0.1f, fuelDensityKgPerLitre)
                : 0.832f;
            idleFuelLitresPerHour = IsFinite(idleFuelLitresPerHour)
                ? Mathf.Max(0f, idleFuelLitresPerHour)
                : 0f;
            if (startingFuelLitres <= 0f && tankCapacityLitres > 0f)
                startingFuelLitres = tankCapacityLitres * initialFillFraction;
            fuelLitres = Mathf.Clamp(startingFuelLitres, 0f, tankCapacityLitres);
            initialFuelMassKg = FuelMassKg;
            initialized = true;
        }

        public void Simulate(float enginePowerKw, float deltaTime)
        {
            if (!initialized || !IsEnabled || !IsFinite(deltaTime) ||
                deltaTime <= 0f || fuelLitres <= 0f)
                return;

            float idleLitresPerSecond = idleFuelLitresPerHour / 3600f;
            float safeEnginePowerKw = IsFinite(enginePowerKw) ? Mathf.Max(0f, enginePowerKw) : 0f;
            float loadedLitresPerSecond = safeEnginePowerKw *
                specificFuelConsumptionGramsPerKwh / 1000f /
                Mathf.Max(0.1f, fuelDensityKgPerLitre) / 3600f;
            float consumed = (idleLitresPerSecond + loadedLitresPerSecond) * deltaTime;
            fuelLitres = Mathf.Max(0f, fuelLitres - consumed);
        }

        public bool ConfigureSourcedTankCapacity(float capacityLitres)
        {
            if (!IsFinite(capacityLitres) || capacityLitres <= 0f)
                return false;

            if (tankCapacityLitres > 0f)
                return Mathf.Abs(tankCapacityLitres - capacityLitres) <=
                       Mathf.Max(0.1f, capacityLitres * 0.01f);

            tankCapacityLitres = capacityLitres;
            factoryTankCapacityLitres = capacityLitres;
            float initialFraction = IsFinite(initialFillFraction)
                ? Mathf.Clamp01(initialFillFraction)
                : 1f;
            startingFuelLitres = tankCapacityLitres * initialFraction;
            if (initialized)
            {
                fuelLitres = startingFuelLitres;
                initialFuelMassKg = FuelMassKg;
            }
            return true;
        }

        public void ApplyWorkshopCapacityDelta(float deltaLitres)
        {
            if (!IsFinite(deltaLitres)) return;
            if (factoryTankCapacityLitres <= 0f)
                factoryTankCapacityLitres = tankCapacityLitres;
            workshopCapacityDeltaLitres = deltaLitres;
            tankCapacityLitres = Mathf.Max(0f, factoryTankCapacityLitres + workshopCapacityDeltaLitres);
            // Capacity changes never create or consume fuel.
            fuelLitres = Mathf.Clamp(fuelLitres, 0f, tankCapacityLitres);
        }

        public bool Refuel(float litres)
        {
            if (!initialized || !IsEnabled || float.IsNaN(litres) || float.IsInfinity(litres) || litres <= 0f)
                return false;

            float before = fuelLitres;
            fuelLitres = Mathf.Min(tankCapacityLitres, fuelLitres + litres);
            return fuelLitres > before;
        }

        public bool SetFuelLevel(float litres)
        {
            if (!initialized || !IsEnabled || !IsFinite(litres) || litres < 0f)
                return false;

            fuelLitres = Mathf.Clamp(litres, 0f, tankCapacityLitres);
            return true;
        }

        public bool RestorePersistentFuelLevel(float litres)
        {
            return SetFuelLevel(litres);
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}