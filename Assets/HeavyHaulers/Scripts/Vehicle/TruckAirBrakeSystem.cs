using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Configurable simplified pneumatic brake reservoir model.
    /// All pressure and flow values are tuning defaults, not manufacturer specifications.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckAirBrakeSystem : MonoBehaviour
    {
        [Header("Reservoir")]
        [SerializeField, Min(0.1f)] private float maximumPressureBar = 10f;
        [SerializeField, Min(0f)] private float initialPressureBar = 10f;
        [SerializeField, Min(0f)] private float compressorChargeBarPerSecond = 0.08f;
        [SerializeField, Min(0f)] private float systemLeakBarPerSecond = 0.005f;

        [Header("Brake thresholds")]
        [SerializeField, Min(0f)] private float minimumServicePressureBar = 4.5f;
        [SerializeField, Min(0f)] private float lowPressureWarningBar = 5.5f;
        [SerializeField, Min(0f)] private float springBrakeApplyPressureBar = 3.5f;
        [SerializeField, Min(0f)] private float serviceBrakeConsumptionBarPerSecond = 0.18f;
        [SerializeField, Range(0f, 1f)] private float parkingBrakeConsumptionFactor = 0.15f;

        private float pressureBar;
        private bool initialized;

        public float AirPressureBar => pressureBar;
        public bool LowPressureWarning => initialized && pressureBar <= lowPressureWarningBar;
        public bool SpringParkingBrakeApplied => initialized && pressureBar <= springBrakeApplyPressureBar;
        public float ServiceBrakeAvailability => !initialized
            ? 0f
            : Mathf.InverseLerp(minimumServicePressureBar, maximumPressureBar, pressureBar);

        private void Awake()
        {
            maximumPressureBar = IsFinite(maximumPressureBar) ? Mathf.Max(0.1f, maximumPressureBar) : 10f;
            initialPressureBar = IsFinite(initialPressureBar)
                ? Mathf.Clamp(initialPressureBar, 0f, maximumPressureBar)
                : maximumPressureBar;
            minimumServicePressureBar = IsFinite(minimumServicePressureBar)
                ? Mathf.Clamp(minimumServicePressureBar, 0f, maximumPressureBar - 0.01f)
                : maximumPressureBar * 0.45f;
            lowPressureWarningBar = IsFinite(lowPressureWarningBar)
                ? Mathf.Clamp(lowPressureWarningBar, minimumServicePressureBar, maximumPressureBar)
                : minimumServicePressureBar;
            springBrakeApplyPressureBar = IsFinite(springBrakeApplyPressureBar)
                ? Mathf.Clamp(springBrakeApplyPressureBar, 0f, minimumServicePressureBar)
                : 0f;
            compressorChargeBarPerSecond = IsFinite(compressorChargeBarPerSecond)
                ? Mathf.Max(0f, compressorChargeBarPerSecond)
                : 0f;
            systemLeakBarPerSecond = IsFinite(systemLeakBarPerSecond)
                ? Mathf.Max(0f, systemLeakBarPerSecond)
                : 0f;
            serviceBrakeConsumptionBarPerSecond = IsFinite(serviceBrakeConsumptionBarPerSecond)
                ? Mathf.Max(0f, serviceBrakeConsumptionBarPerSecond)
                : 0f;
            parkingBrakeConsumptionFactor = IsFinite(parkingBrakeConsumptionFactor)
                ? Mathf.Clamp01(parkingBrakeConsumptionFactor)
                : 0f;
            pressureBar = initialPressureBar;
            initialized = true;
        }

        public void Simulate(float serviceBrakeDemand, bool parkingBrakeCommand, float deltaTime)
        {
            if (!initialized || !IsFinite(deltaTime) || deltaTime <= 0f)
                return;

            float serviceDemand = IsFinite(serviceBrakeDemand) ? Mathf.Clamp01(serviceBrakeDemand) : 0f;
            float parkingDemand = parkingBrakeCommand ? parkingBrakeConsumptionFactor : 0f;
            float consumption = (serviceDemand + parkingDemand) * serviceBrakeConsumptionBarPerSecond;
            float charging = pressureBar < maximumPressureBar ? compressorChargeBarPerSecond : 0f;
            pressureBar = Mathf.Clamp(
                pressureBar + (charging - consumption - systemLeakBarPerSecond) * deltaTime,
                0f,
                maximumPressureBar);
        }

        public void SetReservoirPressureForTesting(float pressure)
        {
            if (!initialized)
                return;
            pressureBar = IsFinite(pressure) ? Mathf.Clamp(pressure, 0f, maximumPressureBar) : 0f;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}