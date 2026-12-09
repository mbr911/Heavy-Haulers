using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Conventional hydraulic service-brake foundation for vehicles whose exact brake
    /// architecture has been verified as hydraulic. Calibration is vehicle-specific.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckHydraulicBrakeSystem : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float maximumLinePressureBar = 120f;
        [SerializeField, Min(0.01f)] private float pressureBuildTimeSeconds = 0.08f;
        [SerializeField, Min(0.01f)] private float pressureReleaseTimeSeconds = 0.12f;
        [SerializeField, Min(0f)] private float boosterAssist = 1f;
        [SerializeField, Min(0f)] private float fluidLeakPerSecond;
        [SerializeField] private bool boosterOperational = true;
        [SerializeField] private bool frontCircuitOperational = true;
        [SerializeField] private bool rearCircuitOperational = true;

        private float frontLinePressureBar;
        private float rearLinePressureBar;
        private float fluidIntegrity = 1f;
        private bool initialized;

        public float FrontLinePressureBar => frontLinePressureBar;
        public float RearLinePressureBar => rearLinePressureBar;
        public bool BrakeWarning => initialized && fluidIntegrity < 0.5f;
        public float FluidIntegrity => fluidIntegrity;

        private void Awake()
        {
            maximumLinePressureBar = IsFinite(maximumLinePressureBar) ? Mathf.Max(0.1f, maximumLinePressureBar) : 120f;
            pressureBuildTimeSeconds = IsFinite(pressureBuildTimeSeconds) ? Mathf.Max(0.01f, pressureBuildTimeSeconds) : 0.08f;
            pressureReleaseTimeSeconds = IsFinite(pressureReleaseTimeSeconds) ? Mathf.Max(0.01f, pressureReleaseTimeSeconds) : 0.12f;
            boosterAssist = IsFinite(boosterAssist) ? Mathf.Max(0f, boosterAssist) : 1f;
            fluidLeakPerSecond = IsFinite(fluidLeakPerSecond) ? Mathf.Max(0f, fluidLeakPerSecond) : 0f;
            initialized = true;
        }

        public void Simulate(float pedalDemand, float deltaTime)
        {
            if (!initialized || !IsFinite(deltaTime) || deltaTime <= 0f) return;
            float pedal = Mathf.Clamp01(IsFinite(pedalDemand) ? pedalDemand : 0f);
            fluidIntegrity = Mathf.Clamp01(fluidIntegrity - fluidLeakPerSecond * deltaTime);
            float assist = boosterOperational ? 1f + boosterAssist : 1f;
            float target = maximumLinePressureBar * pedal * assist / (1f + boosterAssist);
            float frontTarget = frontCircuitOperational ? target * fluidIntegrity : 0f;
            float rearTarget = rearCircuitOperational ? target * fluidIntegrity : 0f;
            frontLinePressureBar = Mathf.MoveTowards(frontLinePressureBar, frontTarget,
                maximumLinePressureBar * deltaTime / (pedal > 0f ? pressureBuildTimeSeconds : pressureReleaseTimeSeconds));
            rearLinePressureBar = Mathf.MoveTowards(rearLinePressureBar, rearTarget,
                maximumLinePressureBar * deltaTime / (pedal > 0f ? pressureBuildTimeSeconds : pressureReleaseTimeSeconds));
        }

        public float GetWheelBrakeFactor(bool frontCircuit)
        {
            if (!initialized) return 0f;
            float pressure = frontCircuit ? frontLinePressureBar : rearLinePressureBar;
            bool circuitOperational = frontCircuit ? frontCircuitOperational : rearCircuitOperational;
            return circuitOperational ? Mathf.Clamp01(pressure / maximumLinePressureBar) : 0f;
        }

        public void SetBoosterOperational(bool operational) => boosterOperational = operational;
        public void SetCircuitOperational(bool frontCircuit, bool operational)
        {
            if (frontCircuit) frontCircuitOperational = operational;
            else rearCircuitOperational = operational;
        }
        public void SetLeakRate(float leakPerSecond)
        {
            if (IsFinite(leakPerSecond) && leakPerSecond >= 0f) fluidLeakPerSecond = leakPerSecond;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}