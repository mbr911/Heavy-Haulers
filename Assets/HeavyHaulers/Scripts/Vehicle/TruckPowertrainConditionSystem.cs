using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Lumped thermal and wear model for engine cooling, charge-air cooling and clutch capacity.
    /// Values are calibration placeholders until matched to the installed components.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckPowertrainConditionSystem : MonoBehaviour
    {
        [Header("Engine thermal model")]
        [SerializeField] private float engineTemperatureC = 85f;
        [SerializeField, Min(0.1f)] private float engineThermalCapacityKjPerC = 120f;
        [SerializeField, Min(0f)] private float radiatorCoolingCapacityKw = 85f;
        [SerializeField, Range(0f, 1f)] private float engineHeatFraction = 0.38f;
        [SerializeField, Min(0f)] private float overheatWarningC = 105f;
        [SerializeField, Min(0f)] private float criticalTemperatureC = 125f;

        [Header("Charge-air cooling")]
        [SerializeField] private bool turbochargedEngine;
        [SerializeField] private float intakeAirTemperatureC = 30f;
        [SerializeField, Min(0.1f)] private float chargeAirThermalCapacityKjPerC = 8f;
        [SerializeField, Min(0f)] private float intercoolerCoolingCapacityKw = 35f;
        [SerializeField, Min(0f)] private float boostAirHeatKwAtFullLoad = 32f;

        [Header("Clutch capacity and wear")]
        [SerializeField, Min(1f)] private float clutchTorqueCapacityNm = 2400f;
        [SerializeField, Min(0.1f)] private float clutchThermalCapacityKjPerC = 24f;
        [SerializeField, Min(0f)] private float clutchCoolingCapacityKw = 4f;
        [SerializeField] private float clutchTemperatureC = 45f;
        [SerializeField] private float ambientTemperatureC = 25f;
        [SerializeField, Range(0f, 1f)] private float clutchWear01;

        [Header("Engine wear calibration")]
        [SerializeField, Range(0f, 1f)] private float engineWear01;
        [SerializeField, Min(0f)] private float engineWearRatePerHourAtHighLoad;
        [SerializeField, Range(0f, 1f)] private float engineWearLoadThreshold = 0.85f;
        [SerializeField, Min(0f)] private float engineWearTemperatureThresholdC = 105f;

        private float engineCoolingMultiplier = 1f;
        private float chargeAirCoolingMultiplier = 1f;
        private float clutchCapacityMultiplier = 1f;
        private bool workshopTurbochargerInstalled;

        public bool IsTurbochargedEngine => turbochargedEngine || workshopTurbochargerInstalled;
        public float EngineTemperatureC => engineTemperatureC;
        public float IntakeAirTemperatureC => intakeAirTemperatureC;
        public float ClutchTemperatureC => clutchTemperatureC;
        public float ClutchWear01 => clutchWear01;
        public float EngineWear01 => engineWear01;
        public bool EngineOverheatWarning => engineTemperatureC >= overheatWarningC;
        public bool EngineCriticalTemperature => engineTemperatureC >= criticalTemperatureC;
        public float EngineTorqueAvailability
        {
            get
            {
                float thermalAvailability = engineTemperatureC <= overheatWarningC
                    ? 1f
                    : Mathf.Lerp(1f, 0.55f,
                        Mathf.InverseLerp(overheatWarningC, criticalTemperatureC, engineTemperatureC));
                float wearAvailability = Mathf.Lerp(1f, 0.65f, engineWear01);
                return thermalAvailability * wearAvailability;
            }
        }
        public float ChargeAirTorqueAvailability => !IsTurbochargedEngine
            ? 1f
            : Mathf.Clamp(1f - Mathf.Max(0f, intakeAirTemperatureC - 30f) * 0.01f, 0.80f, 1f);
        public float ClutchTorqueCapacityNm => clutchTorqueCapacityNm * clutchCapacityMultiplier *
            Mathf.Lerp(1f, 0.3f, clutchWear01) *
            Mathf.Lerp(1f, 0.55f, Mathf.InverseLerp(110f, 190f, clutchTemperatureC));

        private void Awake()
        {
            engineWear01 = IsFinite(engineWear01) ? Mathf.Clamp01(engineWear01) : 0f;
            clutchWear01 = IsFinite(clutchWear01) ? Mathf.Clamp01(clutchWear01) : 0f;
            engineWearRatePerHourAtHighLoad = IsFinite(engineWearRatePerHourAtHighLoad)
                ? Mathf.Max(0f, engineWearRatePerHourAtHighLoad)
                : 0f;
            engineWearLoadThreshold = IsFinite(engineWearLoadThreshold)
                ? Mathf.Clamp01(engineWearLoadThreshold)
                : 0.85f;
            engineWearTemperatureThresholdC = IsFinite(engineWearTemperatureThresholdC)
                ? Mathf.Max(0f, engineWearTemperatureThresholdC)
                : 105f;
        }

        public void ConfigureFactoryEngineTurbocharged(bool turbocharged)
        {
            turbochargedEngine = turbocharged;
            if (!turbocharged)
                intakeAirTemperatureC = Mathf.Min(intakeAirTemperatureC, ambientTemperatureC + 5f);
        }

        public void ApplyWorkshopUpgrades(
            float coolingMultiplier,
            float chargeAirMultiplier,
            float clutchCapacityUpgradeMultiplier,
            bool turbochargerInstalled)
        {
            engineCoolingMultiplier = Mathf.Clamp(coolingMultiplier, 0.5f, 2.5f);
            chargeAirCoolingMultiplier = Mathf.Clamp(chargeAirMultiplier, 0.5f, 2.5f);
            clutchCapacityMultiplier = Mathf.Clamp(clutchCapacityUpgradeMultiplier, 0.5f, 2.5f);
            workshopTurbochargerInstalled = turbochargerInstalled;
        }

        public void Simulate(
            float enginePowerKw,
            float engineRpm,
            float throttle,
            float clutchEngagement01,
            float vehicleSpeedKph,
            float ambientTemperatureC,
            float deltaTime,
            float drivelineInputRpm = float.NaN)
        {
            if (!IsFinite(deltaTime) || deltaTime <= 0f) return;
            float ambient = IsFinite(ambientTemperatureC) ? ambientTemperatureC : 25f;
            this.ambientTemperatureC = ambient;
            float power = IsFinite(enginePowerKw) ? Mathf.Max(0f, enginePowerKw) : 0f;
            float safeThrottle = Mathf.Clamp01(IsFinite(throttle) ? throttle : 0f);
            float speedFactor = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(Mathf.Max(0f, vehicleSpeedKph) / 70f));

            float engineHeatKw = power * engineHeatFraction + Mathf.Max(0f, engineRpm) * 0.0008f;
            float engineCoolingKw = radiatorCoolingCapacityKw * engineCoolingMultiplier *
                Mathf.Clamp01((engineTemperatureC - ambient) / 65f) * speedFactor;
            engineTemperatureC += (engineHeatKw - engineCoolingKw) *
                deltaTime / Mathf.Max(0.1f, engineThermalCapacityKjPerC);
            engineTemperatureC = Mathf.Clamp(engineTemperatureC, ambient - 5f, 180f);

            bool hasTurbocharger = IsTurbochargedEngine;
            float intakeTarget = hasTurbocharger
                ? ambient + boostAirHeatKwAtFullLoad * safeThrottle
                : ambient + 2f * safeThrottle;
            float intakeHeatKw = (intakeTarget - intakeAirTemperatureC) *
                chargeAirThermalCapacityKjPerC * 0.5f;
            float intercoolerKw = hasTurbocharger
                ? intercoolerCoolingCapacityKw * chargeAirCoolingMultiplier *
                    Mathf.Clamp01((intakeAirTemperatureC - ambient) / 30f) * speedFactor
                : 0f;
            intakeAirTemperatureC += (intakeHeatKw - intercoolerKw) *
                deltaTime / Mathf.Max(0.1f, chargeAirThermalCapacityKjPerC);
            intakeAirTemperatureC = Mathf.Clamp(intakeAirTemperatureC, ambient - 5f, 160f);

            float engagement = Mathf.Clamp01(IsFinite(clutchEngagement01) ? clutchEngagement01 : 1f);
            float safeEngineRpm = Mathf.Max(0f, IsFinite(engineRpm) ? engineRpm : 0f);
            float safeInputRpm = IsFinite(drivelineInputRpm)
                ? Mathf.Abs(drivelineInputRpm)
                : safeEngineRpm;
            float estimatedTransmittedTorqueNm = power * 9550f / Mathf.Max(100f, safeEngineRpm) * engagement;
            float slipAngularSpeedRadPerSecond = Mathf.Abs(safeEngineRpm - safeInputRpm) * (Mathf.PI * 2f / 60f);
            float slipFraction = safeEngineRpm > 1f
                ? Mathf.Clamp01(Mathf.Abs(safeEngineRpm - safeInputRpm) / safeEngineRpm)
                : 0f;
            float clutchSlipHeatKw = estimatedTransmittedTorqueNm * slipAngularSpeedRadPerSecond / 1000f;
            float clutchCoolingKw = clutchCoolingCapacityKw *
                Mathf.Clamp01((clutchTemperatureC - ambient) / 90f);
            clutchTemperatureC += (clutchSlipHeatKw - clutchCoolingKw) *
                deltaTime / Mathf.Max(0.1f, clutchThermalCapacityKjPerC);
            clutchTemperatureC = Mathf.Clamp(clutchTemperatureC, ambient - 5f, 240f);

            if (slipFraction > 0.05f && clutchTemperatureC > 120f)
                clutchWear01 = Mathf.Clamp01(clutchWear01 +
                    (clutchTemperatureC - 120f) * slipFraction * deltaTime * 0.0000025f);

            if (engineWearRatePerHourAtHighLoad > 0f &&
                safeThrottle >= engineWearLoadThreshold &&
                engineTemperatureC > engineWearTemperatureThresholdC)
            {
                float thermalStress = Mathf.Clamp01(
                    (engineTemperatureC - engineWearTemperatureThresholdC) / 45f);
                float loadStress = Mathf.InverseLerp(engineWearLoadThreshold, 1f, safeThrottle);
                engineWear01 = Mathf.Clamp01(engineWear01 +
                    engineWearRatePerHourAtHighLoad * thermalStress * loadStress * deltaTime / 3600f);
            }
        }

        public float LimitTransmittedTorque(float requestedEngineTorqueNm)
        {
            if (!IsFinite(requestedEngineTorqueNm)) return 0f;
            float requested = Mathf.Max(0f, requestedEngineTorqueNm);
            return Mathf.Min(requested, ClutchTorqueCapacityNm);
        }

        public void SetConditionForTesting(float engineTempC, float clutchTempC, float wear01)
        {
            engineTemperatureC = engineTempC;
            clutchTemperatureC = clutchTempC;
            clutchWear01 = Mathf.Clamp01(wear01);
        }

        public bool RepairWear(bool repairEngine, bool repairClutch)
        {
            bool repaired = false;
            if (repairEngine && engineWear01 > 0f)
            {
                engineWear01 = 0f;
                repaired = true;
            }

            if (repairClutch && clutchWear01 > 0f)
            {
                clutchWear01 = 0f;
                repaired = true;
            }

            return repaired;
        }

        public void RestorePersistentCondition(
            float engineTempC,
            float intakeTempC,
            float clutchTempC,
            float wear01,
            float engineWear = 0f)
        {
            if (IsFinite(engineTempC)) engineTemperatureC = Mathf.Clamp(engineTempC, -20f, 180f);
            if (IsFinite(intakeTempC)) intakeAirTemperatureC = Mathf.Clamp(intakeTempC, -20f, 160f);
            if (IsFinite(clutchTempC)) clutchTemperatureC = Mathf.Clamp(clutchTempC, -20f, 240f);
            if (IsFinite(wear01)) clutchWear01 = Mathf.Clamp01(wear01);
            if (IsFinite(engineWear)) engineWear01 = Mathf.Clamp01(engineWear);
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}