using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    public enum TruckFoundationBrakeType
    {
        Drum,
        Disc
    }

    /// <summary>
    /// Lumped-parameter dual-circuit pneumatic brake model.
    /// Generic calibration values are not manufacturer-specific until sourced per VIN/variant.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckAirBrakeSystem : MonoBehaviour
    {
        [Header("Compressor and governor")]
        [SerializeField, Min(0f)] private float compressorDisplacementLitresPerMinute = 300f;
        [SerializeField, Min(1f)] private float compressorRatedRpm = 1800f;
        [SerializeField, Min(0.1f)] private float governorCutInBar = 8f;
        [SerializeField, Min(0.1f)] private float governorCutOutBar = 10f;
        [SerializeField, Min(0f)] private float compressorDriveEfficiency = 0.9f;
        [SerializeField] private bool compressorOperational = true;

        [Header("Reservoirs (litres)")]
        [SerializeField, Min(0.1f)] private float supplyReservoirLitres = 20f;
        [SerializeField, Min(0.1f)] private float primaryReservoirLitres = 30f;
        [SerializeField, Min(0.1f)] private float secondaryReservoirLitres = 30f;
        [SerializeField, Min(0f)] private float initialPressureBar = 10f;
        [SerializeField, Min(0f)] private float maximumPressureBar = 10f;
        [SerializeField, Min(0f)] private float safetyValvePressureBar = 12f;

        [Header("Air treatment and losses")]
        [SerializeField, Min(0f)] private float airDryerPurgeLossLitres = 0.35f;
        [SerializeField, Min(0f)] private float leakLitresPerMinute = 0.02f;
        [SerializeField, Min(0f)] private float serviceApplicationAirLitres = 0.8f;
        [SerializeField, Min(0f)] private float springReleaseAirLitres = 1.2f;

        [Header("Dual foot valve and relay response")]
        [SerializeField, Min(0.01f)] private float fullPedalDeliveryPressureBar = 6.5f;
        [SerializeField, Min(0.01f)] private float relayApplyTimeSeconds = 0.12f;
        [SerializeField, Min(0.01f)] private float relayReleaseTimeSeconds = 0.18f;
        [SerializeField, Min(0f)] private float frontCircuitLeakLitresPerMinute;
        [SerializeField, Min(0f)] private float rearCircuitLeakLitresPerMinute;

        [Header("Foundation brake geometry - configure drum or disc per axle")]
        [SerializeField, Min(0.0001f)] private float frontChamberEffectiveAreaSquareMetres = 0.008f;
        [SerializeField, Min(0.0001f)] private float rearChamberEffectiveAreaSquareMetres = 0.009f;
        [SerializeField, Min(0.01f)] private float frontSlackAdjusterLengthMetres = 0.17f;
        [SerializeField, Min(0.01f)] private float rearSlackAdjusterLengthMetres = 0.17f;
        [SerializeField, Min(0.1f)] private float frontCamForceRatio = 8f;
        [SerializeField, Min(0.1f)] private float rearCamForceRatio = 8f;
        [SerializeField, Range(0.05f, 0.8f)] private float frontLiningFrictionCoefficient = 0.35f;
        [SerializeField, Range(0.05f, 0.8f)] private float rearLiningFrictionCoefficient = 0.35f;
        [SerializeField, Min(0.05f)] private float frontDrumEffectiveRadiusMetres = 0.205f;
        [SerializeField, Min(0.05f)] private float rearDrumEffectiveRadiusMetres = 0.205f;
        [SerializeField, Range(0.1f, 1f)] private float foundationBrakeEfficiency = 0.85f;
        [SerializeField] private TruckFoundationBrakeType foundationBrakeType = TruckFoundationBrakeType.Drum;
        [SerializeField, Min(0.05f)] private float frontDiscEffectiveRadiusMetres = 0.19f;
        [SerializeField, Min(0.05f)] private float rearDiscEffectiveRadiusMetres = 0.19f;
        [SerializeField, Range(0.05f, 0.8f)] private float frontDiscPadFrictionCoefficient = 0.38f;
        [SerializeField, Range(0.05f, 0.8f)] private float rearDiscPadFrictionCoefficient = 0.38f;

        [Header("Spring brake and warnings")]
        [SerializeField, Min(0f)] private float lowPressureWarningBar = 5.5f;
        [SerializeField, Min(0f)] private float springBrakeApplyBar = 3.5f;
        [SerializeField, Min(0f)] private float springBrakeReleaseBar = 4.5f;
        [SerializeField, Min(0f)] private float springBrakeTorqueNmPerWheel = 12000f;
        [SerializeField] private bool springBrakeAppliesToFrontAxle;

        private float supplyPressureBar;
        private float primaryPressureBar;
        private float secondaryPressureBar;
        private float frontDeliveryPressureBar;
        private float rearDeliveryPressureBar;
        private bool governorLoading;
        private bool dryerPurgeActive;
        private bool parkingCommand;
        private bool springBrakeLatched;
        private bool initialized;

        public TruckFoundationBrakeType FoundationBrakeType => foundationBrakeType;
        public float AirPressureBar => Mathf.Min(primaryPressureBar, secondaryPressureBar);
        public float SupplyPressureBar => supplyPressureBar;
        public float PrimaryPressureBar => primaryPressureBar;
        public float SecondaryPressureBar => secondaryPressureBar;
        public float FrontDeliveryPressureBar => frontDeliveryPressureBar;
        public float RearDeliveryPressureBar => rearDeliveryPressureBar;
        public bool GovernorLoading => governorLoading;
        public bool AirDryerPurging => dryerPurgeActive;
        public bool LowPressureWarning => initialized &&
            (primaryPressureBar <= lowPressureWarningBar || secondaryPressureBar <= lowPressureWarningBar);
        public bool SpringParkingBrakeApplied => initialized && springBrakeLatched;
        public float SpringBrakeTorqueNmPerWheel => springBrakeTorqueNmPerWheel;
        public bool SpringBrakeAppliesToFrontAxle => springBrakeAppliesToFrontAxle;
        public bool FrontCircuitAvailable => primaryPressureBar > 0.1f;
        public bool RearCircuitAvailable => secondaryPressureBar > 0.1f;
        public float ServiceBrakeAvailability => initialized
            ? Mathf.Min(Mathf.InverseLerp(0f, fullPedalDeliveryPressureBar, primaryPressureBar),
                Mathf.InverseLerp(0f, fullPedalDeliveryPressureBar, secondaryPressureBar))
            : 0f;

        private void Awake()
        {
            maximumPressureBar = SafePositive(maximumPressureBar, 10f);
            compressorDisplacementLitresPerMinute = Mathf.Max(0f, IsFinite(compressorDisplacementLitresPerMinute) ? compressorDisplacementLitresPerMinute : 0f);
            compressorRatedRpm = SafePositive(compressorRatedRpm, 1800f);
            compressorDriveEfficiency = Mathf.Clamp01(IsFinite(compressorDriveEfficiency) ? compressorDriveEfficiency : 0.9f);
            fullPedalDeliveryPressureBar = SafePositive(fullPedalDeliveryPressureBar, 6.5f);
            relayApplyTimeSeconds = SafePositive(relayApplyTimeSeconds, 0.12f);
            relayReleaseTimeSeconds = SafePositive(relayReleaseTimeSeconds, 0.18f);
            airDryerPurgeLossLitres = Mathf.Max(0f, IsFinite(airDryerPurgeLossLitres) ? airDryerPurgeLossLitres : 0f);
            leakLitresPerMinute = Mathf.Max(0f, IsFinite(leakLitresPerMinute) ? leakLitresPerMinute : 0f);
            serviceApplicationAirLitres = Mathf.Max(0f, IsFinite(serviceApplicationAirLitres) ? serviceApplicationAirLitres : 0f);
            springReleaseAirLitres = Mathf.Max(0f, IsFinite(springReleaseAirLitres) ? springReleaseAirLitres : 0f);
            frontCircuitLeakLitresPerMinute = Mathf.Max(0f, IsFinite(frontCircuitLeakLitresPerMinute) ? frontCircuitLeakLitresPerMinute : 0f);
            rearCircuitLeakLitresPerMinute = Mathf.Max(0f, IsFinite(rearCircuitLeakLitresPerMinute) ? rearCircuitLeakLitresPerMinute : 0f);
            frontChamberEffectiveAreaSquareMetres = SafePositive(frontChamberEffectiveAreaSquareMetres, 0.008f);
            rearChamberEffectiveAreaSquareMetres = SafePositive(rearChamberEffectiveAreaSquareMetres, 0.009f);
            frontSlackAdjusterLengthMetres = SafePositive(frontSlackAdjusterLengthMetres, 0.17f);
            rearSlackAdjusterLengthMetres = SafePositive(rearSlackAdjusterLengthMetres, 0.17f);
            frontCamForceRatio = SafePositive(frontCamForceRatio, 8f);
            rearCamForceRatio = SafePositive(rearCamForceRatio, 8f);
            frontLiningFrictionCoefficient = Mathf.Clamp(IsFinite(frontLiningFrictionCoefficient) ? frontLiningFrictionCoefficient : 0.35f, 0.05f, 0.8f);
            rearLiningFrictionCoefficient = Mathf.Clamp(IsFinite(rearLiningFrictionCoefficient) ? rearLiningFrictionCoefficient : 0.35f, 0.05f, 0.8f);
            frontDrumEffectiveRadiusMetres = SafePositive(frontDrumEffectiveRadiusMetres, 0.205f);
            rearDrumEffectiveRadiusMetres = SafePositive(rearDrumEffectiveRadiusMetres, 0.205f);
            foundationBrakeEfficiency = Mathf.Clamp01(IsFinite(foundationBrakeEfficiency) ? foundationBrakeEfficiency : 0.85f);
            springBrakeTorqueNmPerWheel = Mathf.Max(0f, IsFinite(springBrakeTorqueNmPerWheel) ? springBrakeTorqueNmPerWheel : 0f);
            safetyValvePressureBar = Mathf.Max(maximumPressureBar, SafePositive(safetyValvePressureBar, 12f));
            supplyReservoirLitres = SafePositive(supplyReservoirLitres, 20f);
            primaryReservoirLitres = SafePositive(primaryReservoirLitres, 30f);
            secondaryReservoirLitres = SafePositive(secondaryReservoirLitres, 30f);
            governorCutInBar = Mathf.Clamp(SafePositive(governorCutInBar, 8f), 0.1f, maximumPressureBar);
            governorCutOutBar = Mathf.Clamp(SafePositive(governorCutOutBar, 10f), governorCutInBar, maximumPressureBar);
            lowPressureWarningBar = Mathf.Clamp(lowPressureWarningBar, 0f, maximumPressureBar);
            springBrakeApplyBar = Mathf.Clamp(springBrakeApplyBar, 0f, lowPressureWarningBar);
            springBrakeReleaseBar = Mathf.Clamp(springBrakeReleaseBar, springBrakeApplyBar, maximumPressureBar);
            float initial = Mathf.Clamp(IsFinite(initialPressureBar) ? initialPressureBar : maximumPressureBar, 0f, maximumPressureBar);
            supplyPressureBar = primaryPressureBar = secondaryPressureBar = initial;
            governorLoading = initial < governorCutOutBar;
            initialized = true;
        }

        public void Simulate(float engineRpm, float throttleDemand, float serviceBrakeDemand, bool parkingBrake, float deltaTime)
        {
            if (!initialized || !IsFinite(deltaTime) || deltaTime <= 0f)
                return;

            parkingCommand = parkingBrake;
            float dt = Mathf.Min(deltaTime, 0.25f);
            float rpmFactor = Mathf.Clamp01(Mathf.Max(0f, engineRpm) / Mathf.Max(1f, compressorRatedRpm));
            float loadFactor = Mathf.Lerp(0.82f, 1f, Mathf.Clamp01(throttleDemand));
            float compressorLitresPerSecond = compressorOperational && governorLoading && !dryerPurgeActive
                ? compressorDisplacementLitresPerMinute / 60f * rpmFactor * loadFactor * compressorDriveEfficiency
                : 0f;

            if (!governorLoading && supplyPressureBar <= governorCutInBar)
                governorLoading = true;
            if (governorLoading && supplyPressureBar >= governorCutOutBar)
            {
                governorLoading = false;
                dryerPurgeActive = true;
                float purgeDrop = airDryerPurgeLossLitres / supplyReservoirLitres;
                supplyPressureBar = Mathf.Max(0f, supplyPressureBar - purgeDrop);
                dryerPurgeActive = false;
            }

            float leakPerSecond = Mathf.Max(0f, leakLitresPerMinute) / 60f;
            float supplyRise = compressorLitresPerSecond / supplyReservoirLitres;
            supplyPressureBar = Mathf.Clamp(supplyPressureBar + (supplyRise - leakPerSecond / supplyReservoirLitres) * dt,
                0f, safetyValvePressureBar);

            // Check valves isolate the two service reservoirs from a failed supply circuit.
            float primaryLeak = (leakPerSecond + Mathf.Max(0f, frontCircuitLeakLitresPerMinute) / 60f) / primaryReservoirLitres;
            float secondaryLeak = (leakPerSecond + Mathf.Max(0f, rearCircuitLeakLitresPerMinute) / 60f) / secondaryReservoirLitres;
            float supplyTransfer = Mathf.Max(0f, supplyPressureBar - Mathf.Max(primaryPressureBar, secondaryPressureBar));
            float transferRate = supplyTransfer * 0.8f;
            primaryPressureBar = Mathf.Clamp(primaryPressureBar + (transferRate - primaryLeak) * dt, 0f, maximumPressureBar);
            secondaryPressureBar = Mathf.Clamp(secondaryPressureBar + (transferRate - secondaryLeak) * dt, 0f, maximumPressureBar);

            float pedal = Mathf.Clamp01(IsFinite(serviceBrakeDemand) ? serviceBrakeDemand : 0f);
            float frontTarget = pedal * fullPedalDeliveryPressureBar *
                Mathf.Clamp01(primaryPressureBar / Mathf.Max(0.1f, fullPedalDeliveryPressureBar));
            float rearTarget = pedal * fullPedalDeliveryPressureBar *
                Mathf.Clamp01(secondaryPressureBar / Mathf.Max(0.1f, fullPedalDeliveryPressureBar));
            float frontAir = pedal * serviceApplicationAirLitres * dt / primaryReservoirLitres;
            float rearAir = pedal * serviceApplicationAirLitres * dt / secondaryReservoirLitres;
            primaryPressureBar = Mathf.Max(0f, primaryPressureBar - frontAir);
            secondaryPressureBar = Mathf.Max(0f, secondaryPressureBar - rearAir);

            frontDeliveryPressureBar = MoveTowardsPressure(frontDeliveryPressureBar, frontTarget, dt);
            rearDeliveryPressureBar = MoveTowardsPressure(rearDeliveryPressureBar, rearTarget, dt);

            // Spring brakes latch on low control pressure and release only after recovery above the release threshold.
            if (parkingCommand || supplyPressureBar <= springBrakeApplyBar)
            {
                springBrakeLatched = true;
            }
            else if (springBrakeLatched && supplyPressureBar >= springBrakeReleaseBar && !parkingCommand)
            {
                springBrakeLatched = false;
                float releaseDemand = springReleaseAirLitres / supplyReservoirLitres;
                supplyPressureBar = Mathf.Max(0f, supplyPressureBar - releaseDemand);
            }
        }

        public void Simulate(float serviceBrakeDemand, bool parkingBrakeCommand, float deltaTime)
        {
            Simulate(compressorRatedRpm, 0f, serviceBrakeDemand, parkingBrakeCommand, deltaTime);
        }

        public float GetWheelBrakeTorqueNm(bool frontCircuit)
        {
            if (!initialized) return 0f;
            float reservoir = frontCircuit ? primaryPressureBar : secondaryPressureBar;
            float delivery = frontCircuit ? frontDeliveryPressureBar : rearDeliveryPressureBar;
            float chamberPressurePa = Mathf.Min(reservoir, delivery) * 100000f;
            float area = frontCircuit ? frontChamberEffectiveAreaSquareMetres : rearChamberEffectiveAreaSquareMetres;
            float slackLength = frontCircuit ? frontSlackAdjusterLengthMetres : rearSlackAdjusterLengthMetres;
            float camRatio = frontCircuit ? frontCamForceRatio : rearCamForceRatio;
            float pushrodForce = chamberPressurePa * Mathf.Max(0.0001f, area);
            if (foundationBrakeType == TruckFoundationBrakeType.Disc)
            {
                float padMu = frontCircuit
                    ? frontDiscPadFrictionCoefficient : rearDiscPadFrictionCoefficient;
                float effectiveRadius = frontCircuit
                    ? frontDiscEffectiveRadiusMetres : rearDiscEffectiveRadiusMetres;
                float caliperClampForce = pushrodForce * slackLength * camRatio * padMu * 2f;
                return caliperClampForce * effectiveRadius * Mathf.Clamp01(foundationBrakeEfficiency);
            }

            float liningMu = frontCircuit ? frontLiningFrictionCoefficient : rearLiningFrictionCoefficient;
            float drumRadius = frontCircuit ? frontDrumEffectiveRadiusMetres : rearDrumEffectiveRadiusMetres;
            float shoeTangentialForce = pushrodForce * slackLength * camRatio * liningMu * 2f;
            return shoeTangentialForce * drumRadius * Mathf.Clamp01(foundationBrakeEfficiency);
        }

        public void ConfigureDiscFoundationBrakes(
            float frontEffectiveRadiusMetres, float rearEffectiveRadiusMetres,
            float frontPadFriction, float rearPadFriction)
        {
            if (!IsFinite(frontEffectiveRadiusMetres) || !IsFinite(rearEffectiveRadiusMetres) ||
                !IsFinite(frontPadFriction) || !IsFinite(rearPadFriction) ||
                frontEffectiveRadiusMetres <= 0f || rearEffectiveRadiusMetres <= 0f ||
                frontPadFriction <= 0f || rearPadFriction <= 0f)
                return;

            foundationBrakeType = TruckFoundationBrakeType.Disc;
            frontDiscEffectiveRadiusMetres = frontEffectiveRadiusMetres;
            rearDiscEffectiveRadiusMetres = rearEffectiveRadiusMetres;
            frontDiscPadFrictionCoefficient = Mathf.Clamp(frontPadFriction, 0.05f, 0.8f);
            rearDiscPadFrictionCoefficient = Mathf.Clamp(rearPadFriction, 0.05f, 0.8f);
        }

        public void ConfigureSpringBrakeFrontAxle(bool enabled) => springBrakeAppliesToFrontAxle = enabled;

        public bool ConfigureSourcedCompressorFlow(float litresPerMinute, float ratedRpm)
        {
            if (!IsFinite(litresPerMinute) || litresPerMinute <= 0f || !IsFinite(ratedRpm) || ratedRpm <= 0f)
                return false;
            compressorDisplacementLitresPerMinute = litresPerMinute;
            compressorRatedRpm = ratedRpm;
            return true;
        }

        public float GetWheelServiceBrakeFactor(bool frontCircuit)
        {
            if (!initialized) return 0f;
            float reservoir = frontCircuit ? primaryPressureBar : secondaryPressureBar;
            float delivery = frontCircuit ? frontDeliveryPressureBar : rearDeliveryPressureBar;
            float supplyFactor = Mathf.InverseLerp(0f, fullPedalDeliveryPressureBar, reservoir);
            float deliveredFactor = Mathf.InverseLerp(0f, fullPedalDeliveryPressureBar, delivery);
            return Mathf.Min(supplyFactor, deliveredFactor);
        }

        public void SetCompressorOperational(bool operational) => compressorOperational = operational;

        public void SetCircuitLeakLitresPerMinute(bool frontCircuit, float leak)
        {
            if (!IsFinite(leak) || leak < 0f) return;
            if (frontCircuit) frontCircuitLeakLitresPerMinute = leak;
            else rearCircuitLeakLitresPerMinute = leak;
        }

        public void SetReservoirPressureForTesting(float pressure)
        {
            if (!initialized) return;
            float value = Mathf.Clamp(IsFinite(pressure) ? pressure : 0f, 0f, maximumPressureBar);
            supplyPressureBar = primaryPressureBar = secondaryPressureBar = value;
            if (value <= springBrakeApplyBar) springBrakeLatched = true;
            else if (value >= springBrakeReleaseBar) springBrakeLatched = false;
        }

        public void SetCircuitPressuresForTesting(float primary, float secondary)
        {
            if (!initialized) return;
            primaryPressureBar = Mathf.Clamp(IsFinite(primary) ? primary : 0f, 0f, maximumPressureBar);
            secondaryPressureBar = Mathf.Clamp(IsFinite(secondary) ? secondary : 0f, 0f, maximumPressureBar);
        }

        private float MoveTowardsPressure(float current, float target, float deltaTime)
        {
            float response = target > current ? relayApplyTimeSeconds : relayReleaseTimeSeconds;
            return Mathf.MoveTowards(current, target, deltaTime * fullPedalDeliveryPressureBar / Mathf.Max(0.01f, response));
        }

        private static float SafePositive(float value, float fallback) =>
            IsFinite(value) && value > 0f ? value : fallback;
        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}