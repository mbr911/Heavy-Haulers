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
        [SerializeField, Min(0.005f)] private float masterCylinderBoreMetres = 0.0254f;
        [SerializeField, Min(1f)] private float brakePedalRatio = 4f;
        [SerializeField, Min(1f)] private float maximumPedalForceNewtons = 500f;
        [Header("Hydraulic wheel-cylinder and drum geometry - provisional")]
        [SerializeField, Min(0.00001f)] private float frontWheelCylinderPistonAreaSquareMetres = 0.00025f;
        [SerializeField, Min(0.00001f)] private float rearWheelCylinderPistonAreaSquareMetres = 0.00025f;
        [SerializeField, Min(0.1f)] private float frontShoeMechanicalRatio = 8f;
        [SerializeField, Min(0.1f)] private float rearShoeMechanicalRatio = 8f;
        [SerializeField, Range(0.05f, 0.8f)] private float liningFrictionCoefficient = 0.35f;
        [SerializeField, Min(0.05f)] private float frontDrumEffectiveRadiusMetres = 0.18f;
        [SerializeField, Min(0.05f)] private float rearDrumEffectiveRadiusMetres = 0.18f;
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
            masterCylinderBoreMetres = IsFinite(masterCylinderBoreMetres) ? Mathf.Max(0.005f, masterCylinderBoreMetres) : 0.0254f;
            brakePedalRatio = IsFinite(brakePedalRatio) ? Mathf.Max(1f, brakePedalRatio) : 4f;
            maximumPedalForceNewtons = IsFinite(maximumPedalForceNewtons) ? Mathf.Max(1f, maximumPedalForceNewtons) : 500f;
            frontWheelCylinderPistonAreaSquareMetres = IsFinite(frontWheelCylinderPistonAreaSquareMetres) ? Mathf.Max(0.00001f, frontWheelCylinderPistonAreaSquareMetres) : 0.00025f;
            rearWheelCylinderPistonAreaSquareMetres = IsFinite(rearWheelCylinderPistonAreaSquareMetres) ? Mathf.Max(0.00001f, rearWheelCylinderPistonAreaSquareMetres) : 0.00025f;
            frontShoeMechanicalRatio = IsFinite(frontShoeMechanicalRatio) ? Mathf.Max(0.1f, frontShoeMechanicalRatio) : 8f;
            rearShoeMechanicalRatio = IsFinite(rearShoeMechanicalRatio) ? Mathf.Max(0.1f, rearShoeMechanicalRatio) : 8f;
            liningFrictionCoefficient = Mathf.Clamp(IsFinite(liningFrictionCoefficient) ? liningFrictionCoefficient : 0.35f, 0.05f, 0.8f);
            frontDrumEffectiveRadiusMetres = IsFinite(frontDrumEffectiveRadiusMetres) ? Mathf.Max(0.05f, frontDrumEffectiveRadiusMetres) : 0.18f;
            rearDrumEffectiveRadiusMetres = IsFinite(rearDrumEffectiveRadiusMetres) ? Mathf.Max(0.05f, rearDrumEffectiveRadiusMetres) : 0.18f;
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
            float masterArea = Mathf.PI * masterCylinderBoreMetres * masterCylinderBoreMetres * 0.25f;
            float pedalForce = pedal * maximumPedalForceNewtons * brakePedalRatio * assist;
            float target = Mathf.Min(maximumLinePressureBar, pedalForce / Mathf.Max(0.000001f, masterArea) / 100000f);
            float frontTarget = frontCircuitOperational ? target * fluidIntegrity : 0f;
            float rearTarget = rearCircuitOperational ? target * fluidIntegrity : 0f;
            frontLinePressureBar = Mathf.MoveTowards(frontLinePressureBar, frontTarget,
                maximumLinePressureBar * deltaTime / (pedal > 0f ? pressureBuildTimeSeconds : pressureReleaseTimeSeconds));
            rearLinePressureBar = Mathf.MoveTowards(rearLinePressureBar, rearTarget,
                maximumLinePressureBar * deltaTime / (pedal > 0f ? pressureBuildTimeSeconds : pressureReleaseTimeSeconds));
        }

        public float GetWheelBrakeTorqueNm(bool frontCircuit)
        {
            if (!initialized) return 0f;
            float pressureBar = frontCircuit ? frontLinePressureBar : rearLinePressureBar;
            float pistonArea = frontCircuit ? frontWheelCylinderPistonAreaSquareMetres : rearWheelCylinderPistonAreaSquareMetres;
            float mechanicalRatio = frontCircuit ? frontShoeMechanicalRatio : rearShoeMechanicalRatio;
            float drumRadius = frontCircuit ? frontDrumEffectiveRadiusMetres : rearDrumEffectiveRadiusMetres;
            float wheelCylinderForce = pressureBar * 100000f * pistonArea;
            float shoeTangentialForce = wheelCylinderForce * mechanicalRatio * liningFrictionCoefficient * 2f;
            return shoeTangentialForce * drumRadius;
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