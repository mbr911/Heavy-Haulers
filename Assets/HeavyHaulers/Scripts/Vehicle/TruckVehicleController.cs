using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using HeavyHaulers.World;

namespace HeavyHaulers.Vehicle
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class TruckVehicleController : MonoBehaviour
    {
        [SerializeField] private TruckPhysicsProfile profile = new TruckPhysicsProfile
        {
            truckId = "prototype-truck",
            displayName = "Prototype Truck",
            ratedPowerHp = 150f,
            peakTorqueNm = 600f
        };
        [SerializeField] private WheelCollider[] drivenWheels = new WheelCollider[0];
        [SerializeField] private WheelCollider[] allWheels = new WheelCollider[0];
        [SerializeField] private WheelCollider[] steerableWheels = new WheelCollider[0];
        [SerializeField] private TruckArticulatedSteeringController articulatedSteering;
        [SerializeField] private TruckAxlePhysicsGroup[] axleGroups = new TruckAxlePhysicsGroup[0];
        [SerializeField] private TruckAirBrakeSystem airBrakeSystem;
        [SerializeField] private TruckHydraulicBrakeSystem hydraulicBrakeSystem;
        [SerializeField] private TruckAbsController absController;
        [SerializeField] private TruckFuelSystem fuelSystem;
        [SerializeField] private TruckPowertrainConditionSystem powertrainConditionSystem;
        [SerializeField] private PayloadMassModel startingPayload;
        [SerializeField, Range(0f, 1f)] private float throttle;
        [SerializeField, Range(0f, 1f)] private float brake;
        [SerializeField, Range(-1f, 1f)] private float steering;
        [SerializeField] private float engineRpm = 700f;
        [SerializeField] private int currentGear = 1;
        [FormerlySerializedAs("automaticTransmission")]
        [SerializeField] private bool easyModeEnabled = true;
        [SerializeField] private bool installedGearboxRequiresClutch = true;
        [SerializeField] private EasyDriveProfile easyDriveProfile = EasyDriveProfile.Economy;
        private TruckGearboxShiftPatternDefinition installedGearboxShiftPattern;
        private int selectedGearboxRangeIndex;
        private int selectedGearboxSplitterIndex;
        [SerializeField, Range(0f, 1f)] private float clutchInput;
        [SerializeField, Range(0.5f, 0.98f)] private float automaticUpshiftRpmFraction = 0.84f;
        [SerializeField, Range(0.1f, 0.8f)] private float automaticDownshiftRpmFraction = 0.38f;
        [SerializeField, Range(0.1f, 1f)] private float drivetrainEfficiency = 0.82f;
        [SerializeField, Min(0f)] private float serviceBrakeTorque = 9000f;
        [SerializeField, Min(0f)] private float handbrakeTorque = 12000f;
        [SerializeField, Min(0f)] private float engineBrakingTorqueNm = 90f;
        [SerializeField, Min(0f)] private float steeringAngle = 28f;
        [SerializeField, Min(1f)] private float steeringResponseDegreesPerSecond = 70f;
        private float currentSteerAngle;
        [SerializeField, Min(0f)] private float shiftDuration = 0.35f;
        [SerializeField, Min(0f)] private float reverseEngageSpeedKph = 1.5f;
        [SerializeField, Range(0f, 0.03f)] private float rollingResistanceCoefficient = 0.008f;
        [SerializeField] private bool handbrake;
        [SerializeField] private bool logSuspensionDiagnostics = false;
        [SerializeField, Range(0f, 1f)] private float suspensionTargetPosition = 0.5f;
        [SerializeField, Min(0f)] private float revLimiterCutRpm = 75f;
        [SerializeField, Min(0f)] private float revLimiterResumeRpm = 175f;
        private Rigidbody body;
        private TruckPhysicsProfile factoryProfile;
        private float? workshopDumpBodyCapacityOverride;
        private float workshopBodyCapacityDelta;
        private float workshopGripMultiplier = 1f;
        private float workshopSpringMultiplier = 1f;
        private float workshopDampingMultiplier = 1f;
        private float workshopBrakeMultiplier = 1f;
        private float workshopEngineBrakeMultiplier = 1f;
        private float workshopRollingResistanceMultiplier = 1f;
        private float workshopDifferentialBiasStrength;
        private float workshopAntiRollBarStiffnessNPerMetre;
        private float nextPayloadSuspensionRefreshTime;
        private const float PayloadSuspensionRefreshIntervalSeconds = 0.1f;
        private float shiftTimer;
        private bool revLimiterActive;
        private bool suspensionPhysicsReady;
        private PayloadMassModel currentPayload;
        private SurfaceGripSurface[] activeSurfaces;
        private WheelFrictionCurve[] defaultForwardFriction;
        private WheelFrictionCurve[] defaultSidewaysFriction;
        private Vector3[] factoryWheelLocalPositions;

        public float EngineRpm => engineRpm;
        public float ThrottleInput => throttle;
        public float BrakeInput => brake;
        public bool HasPneumaticBrakes => airBrakeSystem != null;

        public GroundMaterial GetDominantGroundMaterial()
        {
            int asphalt = 0;
            int dirt = 0;
            int sand = 0;
            int gravel = 0;
            int mud = 0;

            if (allWheels != null)
            {
                foreach (WheelCollider wheel in allWheels)
                {
                    if (wheel == null || !wheel.GetGroundHit(out WheelHit hit) || hit.collider == null)
                        continue;

                    SurfaceGripSurface surface = hit.collider.GetComponent<SurfaceGripSurface>();
                    if (surface == null || surface.Profile == null)
                        continue;

                    switch (surface.Profile.material)
                    {
                        case GroundMaterial.Asphalt: asphalt++; break;
                        case GroundMaterial.CompactedDirt: dirt++; break;
                        case GroundMaterial.LooseSand: sand++; break;
                        case GroundMaterial.Gravel: gravel++; break;
                        case GroundMaterial.Mud: mud++; break;
                    }
                }
            }

            int highest = Mathf.Max(asphalt, dirt, sand, gravel, mud);
            if (highest == 0) return GroundMaterial.CompactedDirt;
            if (asphalt == highest) return GroundMaterial.Asphalt;
            if (sand == highest) return GroundMaterial.LooseSand;
            if (gravel == highest) return GroundMaterial.Gravel;
            if (mud == highest) return GroundMaterial.Mud;
            return GroundMaterial.CompactedDirt;
        }
        public int CurrentGear => currentGear;
        public TruckDrivingMode DrivingMode => easyModeEnabled ? TruckDrivingMode.Easy : TruckDrivingMode.Realistic;
        public bool IsEasyMode => easyModeEnabled;
        public bool RequiresClutchInput => installedGearboxRequiresClutch;
        public EasyDriveProfile CurrentEasyDriveProfile => easyDriveProfile;
        public TruckGearboxShiftPatternDefinition ActiveGearboxShiftPattern => installedGearboxShiftPattern;
        public int SelectedGearboxRangeIndex => selectedGearboxRangeIndex;
        public int SelectedGearboxSplitterIndex => selectedGearboxSplitterIndex;
        public bool HasVerifiedGearboxShiftPattern => installedGearboxShiftPattern != null &&
            installedGearboxShiftPattern.TryValidateForRuntime(out _);
        public bool HasVerifiedManualOverride => HasVerifiedGearboxShiftPattern &&
            installedGearboxShiftPattern.supportsManualOverride;
        [System.Obsolete("Use IsEasyMode. The selected mode does not change the physical gearbox type.")]
        public bool IsAutomaticTransmission => easyModeEnabled;
        public bool IsHandbrakeApplied => handbrake;
        public float ClutchInput => clutchInput;
        public bool IsDumpBodyGearLocked
        {
            get
            {
                TruckDumpBodyController dumpBody = GetComponent<TruckDumpBodyController>();
                return dumpBody != null && dumpBody.IsRaisedOrRaising;
            }
        }
        public float SpeedKph => body == null ? 0f : body.linearVelocity.magnitude * 3.6f;
        public float LateralSpeedKph => body == null ? 0f : Mathf.Abs(transform.InverseTransformDirection(body.linearVelocity).x) * 3.6f;
        public bool SteeringAxleGrounded
        {
            get
            {
                if (steerableWheels == null) return false;
                foreach (WheelCollider wheel in steerableWheels)
                {
                    if (wheel != null && wheel.GetGroundHit(out WheelHit hit))
                        return true;
                }
                return false;
            }
        }
        public TruckPhysicsProfile Profile => profile;
        public TruckPhysicsProfile FactoryProfile => factoryProfile;
        public float PayloadMassKg => currentPayload == null ? 0f : currentPayload.MassKg;
        public PayloadMassModel CurrentPayload => currentPayload;
        public float AirPressureBar => airBrakeSystem == null ? 0f : airBrakeSystem.AirPressureBar;
        public bool LowAirPressureWarning => airBrakeSystem != null && airBrakeSystem.LowPressureWarning;
        public float FuelLitres => fuelSystem == null ? 0f : fuelSystem.FuelLitres;
        public float FuelLevel01 => fuelSystem == null ? 0f : fuelSystem.FuelLevel01;
        public float EngineTemperatureC => powertrainConditionSystem == null ? 0f : powertrainConditionSystem.EngineTemperatureC;
        public float ClutchTemperatureC => powertrainConditionSystem == null ? 0f : powertrainConditionSystem.ClutchTemperatureC;
        public bool EngineOverheatWarning => powertrainConditionSystem != null && powertrainConditionSystem.EngineOverheatWarning;
        public bool HasFuel => fuelSystem == null || fuelSystem.CanRunEngine;
        public int AxleGroupCount => axleGroups == null ? 0 : axleGroups.Length;

        public void ConfigureWheelRig(
            WheelCollider[] configuredAllWheels,
            WheelCollider[] configuredDrivenWheels,
            WheelCollider[] configuredSteerableWheels,
            TruckAxlePhysicsGroup[] configuredAxleGroups)
        {
            allWheels = configuredAllWheels ?? new WheelCollider[0];
            drivenWheels = configuredDrivenWheels ?? new WheelCollider[0];
            steerableWheels = configuredSteerableWheels ?? new WheelCollider[0];
            axleGroups = configuredAxleGroups ?? new TruckAxlePhysicsGroup[0];
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            if (articulatedSteering == null)
                articulatedSteering = GetComponent<TruckArticulatedSteeringController>();
            if (airBrakeSystem == null)
                airBrakeSystem = GetComponent<TruckAirBrakeSystem>();
            if (hydraulicBrakeSystem == null)
                hydraulicBrakeSystem = GetComponent<TruckHydraulicBrakeSystem>();
            if (absController == null)
                absController = GetComponent<TruckAbsController>();
            if (airBrakeSystem != null && hydraulicBrakeSystem != null)
                Debug.LogError($"[BrakeSetup] {name}: both pneumatic and hydraulic brake systems are assigned. Configure only the verified brake architecture for this vehicle.", this);
            if (fuelSystem == null)
                fuelSystem = GetComponent<TruckFuelSystem>();
            if (powertrainConditionSystem == null)
                powertrainConditionSystem = GetComponent<TruckPowertrainConditionSystem>();
            TruckCandidateRigDescriptor candidateRig = GetComponent<TruckCandidateRigDescriptor>();
            if (candidateRig != null)
                candidateRig.ConfigureVehicleController(this);
            if (profile == null)
                return;

            factoryProfile = profile.Clone();
            ValidateFleetSpecification();
            ConfigureFuelTankFromFleetSpecification();
            ConfigureBrakeSystemFromFleetSpecification();
            ValidateAxleGroups();
            body.mass = Mathf.Max(100f, profile.kerbMassKg + (fuelSystem == null ? 0f : fuelSystem.FuelMassDeltaFromInitialKg));
            body.centerOfMass = new Vector3(0f, -profile.centerOfMassHeightMetres, 0f);
            engineRpm = profile.idleRpm;
            CacheWheelFrictionDefaults();
            if (startingPayload != null)
                SetPayload(startingPayload);

            // WheelCollider sprung masses become reliable after the first physics step.
            StartCoroutine(InitializeSuspensionAfterPhysicsStep());
        }

        private void ValidateFleetSpecification()
        {
            if (!TruckFleetSpecifications.TryGet(profile.truckId, out TruckFleetSpecification specification))
                return;

            if (specification.TotalAxles.HasValue && profile.totalAxles != specification.TotalAxles.Value)
            {
                Debug.LogWarning(
                    $"[FleetSpec] {name}: configured axle count ({profile.totalAxles}) does not match the approved {specification.DisplayName} specification ({specification.TotalAxles.Value}).",
                    this);
            }

            if (specification.DrivenAxles.HasValue && profile.drivenAxles != specification.DrivenAxles.Value)
            {
                Debug.LogWarning(
                    $"[FleetSpec] {name}: configured driven axle count ({profile.drivenAxles}) does not match the sourced {specification.DisplayName} specification ({specification.DrivenAxles.Value}).",
                    this);
            }

            ValidateWheelColliderCount("all", allWheels, specification.WheelColliderCount);
            ValidateWheelColliderCount("driven", drivenWheels, specification.DrivenWheelColliderCount);
            ValidateWheelColliderCount("steerable", steerableWheels, specification.SteerableWheelColliderCount);

            if (specification.BodyCapacityCubicMetres.HasValue &&
                !Mathf.Approximately(profile.bodyCapacityCubicMetres, specification.BodyCapacityCubicMetres.Value))
            {
                Debug.LogWarning(
                    $"[FleetSpec] {name}: configured body capacity ({profile.bodyCapacityCubicMetres:F1} m³) does not match the approved {specification.DisplayName} capacity ({specification.BodyCapacityCubicMetres.Value:F1} m³).",
                    this);
            }

            ValidateSourcedPowertrainValue("engine displacement", profile.engineDisplacementLitres,
                specification.EngineDisplacementLitres, "L");
            ValidateSourcedPowertrainValue("rated engine power", profile.ratedPowerHp,
                specification.RatedPowerHp, "hp");
            ValidateSourcedPowertrainValue("peak engine torque", profile.peakTorqueNm,
                specification.PeakTorqueNm, "Nm");

            if (specification.ForwardGears.HasValue &&
                profile.forwardGears != specification.ForwardGears.Value)
            {
                Debug.LogWarning(
                    $"[FleetSpec] {name}: configured forward gear count ({profile.forwardGears}) does not match the sourced {specification.DisplayName} gearbox ({specification.ForwardGears.Value}).",
                    this);
            }

            if (profile.forwardGearRatios == null || profile.forwardGearRatios.Length == 0)
            {
                Debug.LogWarning(
                    $"[Powertrain] {name}: {specification.DisplayName} is using the provisional prototype gear-ratio spread. Exact ratios must be sourced before production calibration.",
                    this);
            }
        }

        private void ConfigureBrakeSystemFromFleetSpecification()
        {
            if (airBrakeSystem == null || profile == null ||
                !TruckFleetSpecifications.TryGet(profile.truckId, out TruckFleetSpecification specification))
                return;

            airBrakeSystem.ConfigureSpringBrakeFrontAxle(specification.SpringBrakeOnFrontAxle);
            if (!specification.CompressorFlowLitresPerMinute.HasValue ||
                !specification.CompressorRatedRpm.HasValue)
                return;

            if (!airBrakeSystem.ConfigureSourcedCompressorFlow(
                    specification.CompressorFlowLitresPerMinute.Value,
                    specification.CompressorRatedRpm.Value))
            {
                Debug.LogWarning(
                    $"[Brake] {name}: sourced compressor calibration could not be applied for {specification.DisplayName}.",
                    this);
            }
        }

        private void ConfigureFuelTankFromFleetSpecification()
        {
            if (fuelSystem == null || profile == null ||
                !TruckFleetSpecifications.TryGet(profile.truckId, out TruckFleetSpecification specification) ||
                !specification.FuelTankLitres.HasValue)
                return;

            if (!fuelSystem.ConfigureSourcedTankCapacity(specification.FuelTankLitres.Value))
            {
                Debug.LogWarning(
                    $"[Fuel] {name}: configured tank capacity ({fuelSystem.TankCapacityLitres:F1} L) differs from the sourced {specification.DisplayName} capacity ({specification.FuelTankLitres.Value:F1} L).",
                    this);
            }
        }

        private void ValidateSourcedPowertrainValue(
            string label,
            float configuredValue,
            float? sourcedValue,
            string unit)
        {
            if (!sourcedValue.HasValue)
                return;

            float tolerance = Mathf.Max(0.01f, Mathf.Abs(sourcedValue.Value) * 0.01f);
            if (Mathf.Abs(configuredValue - sourcedValue.Value) > tolerance)
            {
                Debug.LogWarning(
                    $"[FleetSpec] {name}: configured {label} ({configuredValue:F2} {unit}) differs from the sourced {profile.displayName} value ({sourcedValue.Value:F2} {unit}).",
                    this);
            }
        }

        private void ValidateWheelColliderCount(string wheelRole, WheelCollider[] wheels, int? expectedCount)
        {
            if (!expectedCount.HasValue)
                return;

            int actualCount = wheels == null ? 0 : wheels.Length;
            if (actualCount != expectedCount.Value)
            {
                Debug.LogWarning(
                    $"[FleetSpec] {name}: {wheelRole} WheelCollider count is {actualCount}; {profile.displayName} expects {expectedCount.Value} using one collider per wheel end.",
                    this);
            }
        }

        private void ValidateAxleGroups()
        {
            if (axleGroups == null || axleGroups.Length == 0)
            {
                if (profile != null && TruckFleetSpecifications.TryGet(profile.truckId, out TruckFleetSpecification knownTruck))
                    Debug.LogWarning($"[AxleSetup] {name}: {knownTruck.DisplayName} has no explicit axle groups; legacy all-wheel suspension settings are active. Configure axle groups before production use.", this);
                return;
            }

            HashSet<WheelCollider> groupedWheels = new HashSet<WheelCollider>();
            HashSet<WheelCollider> expectedDrivenWheels = new HashSet<WheelCollider>();
            HashSet<WheelCollider> expectedSteerableWheels = new HashSet<WheelCollider>();
            HashSet<string> axleIds = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            int drivenAxleCount = 0;
            int steerableAxleCount = 0;

            for (int axleIndex = 0; axleIndex < axleGroups.Length; axleIndex++)
            {
                TruckAxlePhysicsGroup axle = axleGroups[axleIndex];
                if (axle == null)
                {
                    Debug.LogWarning($"[AxleSetup] {name}: axle group at index {axleIndex} is null.", this);
                    continue;
                }

                if (string.IsNullOrWhiteSpace(axle.axleId) || !axleIds.Add(axle.axleId))
                    Debug.LogWarning($"[AxleSetup] {name}: axle group {axleIndex} has an empty or duplicate axle ID.", this);

                if (axle.IsDriven) drivenAxleCount++;
                if (axle.IsSteerable) steerableAxleCount++;

                if (axle.wheelColliders == null || axle.wheelColliders.Length == 0)
                {
                    Debug.LogWarning($"[AxleSetup] {name}/{axle.axleId}: axle has no WheelColliders.", this);
                    continue;
                }

                foreach (WheelCollider wheel in axle.wheelColliders)
                {
                    if (wheel == null)
                    {
                        Debug.LogWarning($"[AxleSetup] {name}/{axle.axleId}: axle contains a null WheelCollider.", this);
                        continue;
                    }

                    if (!groupedWheels.Add(wheel))
                        Debug.LogWarning($"[AxleSetup] {name}/{axle.axleId}: WheelCollider {wheel.name} is assigned to more than one axle.", wheel);

                    if (axle.IsDriven) expectedDrivenWheels.Add(wheel);
                    if (axle.IsSteerable) expectedSteerableWheels.Add(wheel);

                    if (allWheels == null || !System.Array.Exists(allWheels, candidate => candidate == wheel))
                        Debug.LogWarning($"[AxleSetup] {name}/{axle.axleId}: WheelCollider {wheel.name} is not present in allWheels.", wheel);
                }
            }

            int configuredWheelCount = 0;
            if (allWheels != null)
            {
                foreach (WheelCollider wheel in allWheels)
                    if (wheel != null) configuredWheelCount++;
            }

            if (groupedWheels.Count != configuredWheelCount)
            {
                Debug.LogWarning(
                    $"[AxleSetup] {name}: axle groups cover {groupedWheels.Count} unique wheel colliders, but allWheels contains {configuredWheelCount}. Every physics wheel must belong to exactly one axle group.",
                    this);
            }

            ValidateWheelRoleMembership("driven", drivenWheels, expectedDrivenWheels);
            ValidateWheelRoleMembership("steerable", steerableWheels, expectedSteerableWheels);

            if (profile != null && TruckFleetSpecifications.TryGet(profile.truckId, out TruckFleetSpecification specification))
            {
                if (specification.TotalAxles.HasValue && axleGroups.Length != specification.TotalAxles.Value)
                    Debug.LogWarning($"[AxleSetup] {name}: configured axle groups ({axleGroups.Length}) do not match {specification.DisplayName} ({specification.TotalAxles.Value} axles).", this);

                if (specification.DrivenAxles.HasValue && drivenAxleCount != specification.DrivenAxles.Value)
                    Debug.LogWarning($"[AxleSetup] {name}: driven axle groups ({drivenAxleCount}) do not match {specification.DisplayName} ({specification.DrivenAxles.Value} driven axles).", this);

                if (specification.TotalAxles.HasValue && specification.SteerableWheelColliderCount.HasValue &&
                    steerableAxleCount == 0)
                    Debug.LogWarning($"[AxleSetup] {name}: {specification.DisplayName} has no axle marked as steerable.", this);
            }
        }

        private void ValidateWheelRoleMembership(
            string wheelRole,
            WheelCollider[] configuredWheels,
            HashSet<WheelCollider> expectedWheels)
        {
            HashSet<WheelCollider> actualWheels = new HashSet<WheelCollider>();
            if (configuredWheels != null)
            {
                foreach (WheelCollider wheel in configuredWheels)
                {
                    if (wheel != null && !actualWheels.Add(wheel))
                        Debug.LogWarning($"[AxleSetup] {name}: {wheelRole} wheel list contains duplicate WheelCollider {wheel.name}.", wheel);
                }
            }

            if (!actualWheels.SetEquals(expectedWheels))
                Debug.LogWarning($"[AxleSetup] {name}: {wheelRole} WheelCollider list does not match the wheel membership declared by axle roles.", this);
        }

        public bool ValidateProductionSetup(out string report)
        {
            List<string> issues = new List<string>();
            TruckFuelSystem configuredFuelSystem = fuelSystem != null
                ? fuelSystem
                : GetComponent<TruckFuelSystem>();

            TruckPhysicsProfile configuredProfile = profile;
            if (configuredProfile == null)
                issues.Add("Missing TruckPhysicsProfile.");
            else
            {
                if (!configuredProfile.IsValid(out string profileError))
                    issues.Add($"Invalid truck profile: {profileError}");

                if (TruckFleetSpecifications.TryGet(configuredProfile.truckId, out TruckFleetSpecification specification))
                {
                    if (specification.TotalAxles.HasValue &&
                        (axleGroups == null || axleGroups.Length != specification.TotalAxles.Value))
                        issues.Add($"Expected {specification.TotalAxles.Value} configured axle groups.");

                    if (specification.DrivenAxles.HasValue && axleGroups != null)
                    {
                        int configuredDrivenAxles = 0;
                        foreach (TruckAxlePhysicsGroup axle in axleGroups)
                            if (axle != null && axle.IsDriven) configuredDrivenAxles++;
                        if (configuredDrivenAxles != specification.DrivenAxles.Value)
                            issues.Add($"Expected {specification.DrivenAxles.Value} driven axle groups.");
                    }

                    ValidateProductionWheelCount(issues, "all", allWheels, specification.WheelColliderCount);
                    ValidateProductionWheelCount(issues, "driven", drivenWheels, specification.DrivenWheelColliderCount);
                    ValidateProductionWheelCount(issues, "steerable", steerableWheels, specification.SteerableWheelColliderCount);

                    if (specification.BodyCapacityCubicMetres.HasValue &&
                        !Mathf.Approximately(configuredProfile.bodyCapacityCubicMetres, specification.BodyCapacityCubicMetres.Value))
                        issues.Add($"Body capacity must match the fleet specification ({specification.BodyCapacityCubicMetres.Value:F1} m³).");

                    if (specification.BrakeArchitectureConfirmed &&
                        !string.IsNullOrEmpty(specification.Brakes) &&
                        (specification.TruckId == "shacman-f3000" || specification.TruckId == "renault-kerax-380-34" || specification.TruckId == "hino-700-zs-4041") &&
                        GetComponent<TruckAirBrakeSystem>() == null)
                        issues.Add("This truck has a confirmed pneumatic brake architecture but no TruckAirBrakeSystem component.");

                    if ((specification.TruckId == "renault-kerax-380-34" || specification.TruckId == "hino-700-zs-4041") &&
                        GetComponent<TruckAbsController>() == null)
                        issues.Add("This truck's sourced brake specification includes ABS/EBS, but no TruckAbsController foundation is assigned.");

                    if (GetComponent<TruckAirBrakeSystem>() != null &&
                        GetComponent<TruckHydraulicBrakeSystem>() != null)
                        issues.Add("Both pneumatic and hydraulic brake systems are assigned; select only the verified vehicle architecture.");

                    if (specification.FuelTankLitres.HasValue && configuredFuelSystem != null &&
                        configuredFuelSystem.TankCapacityLitres > 0f &&
                        Mathf.Abs(configuredFuelSystem.TankCapacityLitres - specification.FuelTankLitres.Value) >
                        Mathf.Max(0.1f, specification.FuelTankLitres.Value * 0.01f))
                        issues.Add($"Fuel tank capacity differs from sourced value ({specification.FuelTankLitres.Value:F0} L).");
                }
            }

            if (GetComponent<Rigidbody>() == null)
                issues.Add("Missing Rigidbody.");
            if (allWheels == null || allWheels.Length == 0)
                issues.Add("No WheelColliders are assigned.");
            if (axleGroups == null || axleGroups.Length == 0)
                issues.Add("No explicit axle groups are assigned.");
            if (GetComponent<TruckDumpBodyController>() == null)
                issues.Add("Missing TruckDumpBodyController component.");
            else if (!GetComponent<TruckDumpBodyController>().HasConfiguredPivot)
                issues.Add("TruckDumpBodyController has no dump-body pivot assigned.");
            if (configuredFuelSystem == null)
                issues.Add("Missing TruckFuelSystem component.");
            else if (!configuredFuelSystem.IsEnabled)
                issues.Add("Fuel tank capacity is not configured.");

            if (GetComponent<TruckWorkshopSystem>() == null)
                issues.Add("Missing TruckWorkshopSystem component for per-truck part customization.");
            TruckInstanceIdentity identity = GetComponent<TruckInstanceIdentity>();
            if (identity == null)
                issues.Add("Missing TruckInstanceIdentity; the garage/spawn system must inject a stable owned-truck ID before activation.");
            else if (!string.IsNullOrWhiteSpace(identity.PersistentId))
                issues.Add("A production prefab contains a shared truck instance ID; keep prefab IDs empty and inject a unique ownership-record ID at spawn.");
            if (GetComponent<TruckPowertrainConditionSystem>() == null)
                issues.Add("Missing TruckPowertrainConditionSystem component for engine, charge-air and clutch thermal behaviour.");

            if (allWheels != null)
            {
                HashSet<WheelCollider> uniqueWheels = new HashSet<WheelCollider>();
                foreach (WheelCollider wheel in allWheels)
                {
                    if (wheel == null)
                        issues.Add("allWheels contains a null WheelCollider.");
                    else if (!uniqueWheels.Add(wheel))
                        issues.Add($"allWheels contains duplicate WheelCollider {wheel.name}.");
                }
            }

            HashSet<WheelCollider> axleWheels = new HashSet<WheelCollider>();
            HashSet<WheelCollider> expectedDrivenWheels = new HashSet<WheelCollider>();
            HashSet<WheelCollider> expectedSteerableWheels = new HashSet<WheelCollider>();
            if (axleGroups != null)
            {
                foreach (TruckAxlePhysicsGroup axle in axleGroups)
                {
                    if (axle == null || axle.wheelColliders == null)
                    {
                        issues.Add("An axle group or its wheel list is missing.");
                        continue;
                    }

                    if (GetComponent<TruckAirBrakeSystem>() != null && !axle.hasExplicitBrakeCircuit)
                        issues.Add($"Axle {axle.axleId} has no explicit front/rear pneumatic brake-circuit assignment.");

                    foreach (WheelCollider wheel in axle.wheelColliders)
                    {
                        if (wheel == null)
                        {
                            issues.Add($"Axle {axle.axleId} contains a null WheelCollider.");
                            continue;
                        }

                        if (!axleWheels.Add(wheel))
                            issues.Add($"WheelCollider {wheel.name} is assigned to multiple axle groups.");
                        if (axle.IsDriven) expectedDrivenWheels.Add(wheel);
                        if (axle.IsSteerable) expectedSteerableWheels.Add(wheel);
                    }
                }
            }

            if (allWheels != null && !axleWheels.SetEquals(new HashSet<WheelCollider>(allWheels)))
                issues.Add("Axle groups do not cover exactly the WheelColliders in allWheels.");
            ValidateProductionWheelMembership(issues, "driven", drivenWheels, expectedDrivenWheels);
            ValidateProductionWheelMembership(issues, "steerable", steerableWheels, expectedSteerableWheels);

            report = issues.Count == 0
                ? $"{name}: production setup validation passed."
                : $"{name}: production setup has {issues.Count} issue(s):\n- " + string.Join("\n- ", issues);
            return issues.Count == 0;
        }

        private static void ValidateProductionWheelMembership(
            List<string> issues,
            string label,
            WheelCollider[] configuredWheels,
            HashSet<WheelCollider> expectedWheels)
        {
            HashSet<WheelCollider> actualWheels = new HashSet<WheelCollider>();
            if (configuredWheels != null)
            {
                foreach (WheelCollider wheel in configuredWheels)
                {
                    if (wheel == null)
                        continue;
                    if (!actualWheels.Add(wheel))
                        issues.Add($"The {label} wheel list contains duplicate WheelCollider {wheel.name}.");
                }
            }

            if (!actualWheels.SetEquals(expectedWheels))
                issues.Add($"The {label} wheel list does not match the axle role assignments.");
        }

        private static void ValidateProductionWheelCount(
            List<string> issues,
            string label,
            WheelCollider[] wheels,
            int? expectedCount)
        {
            if (!expectedCount.HasValue)
                return;

            int actualCount = 0;
            if (wheels != null)
                foreach (WheelCollider wheel in wheels)
                    if (wheel != null) actualCount++;

            if (actualCount != expectedCount.Value)
                issues.Add($"{label} WheelCollider count is {actualCount}; expected {expectedCount.Value}.");
        }

        public bool TryGetAxleSprungMassKg(string axleId, out float sprungMassKg)
        {
            sprungMassKg = 0f;
            if (string.IsNullOrWhiteSpace(axleId) || axleGroups == null)
                return false;

            foreach (TruckAxlePhysicsGroup axle in axleGroups)
            {
                if (axle == null || !string.Equals(axle.axleId, axleId, System.StringComparison.OrdinalIgnoreCase))
                    continue;

                sprungMassKg = axle.TotalSprungMassKg;
                return true;
            }

            return false;
        }

        public bool TryGetAxleLoadShare(string axleId, out float loadShare)
        {
            loadShare = 0f;
            if (!TryGetAxleSprungMassKg(axleId, out float axleMass))
                return false;

            float totalSprungMass = 0f;
            if (axleGroups != null)
            {
                foreach (TruckAxlePhysicsGroup axle in axleGroups)
                    if (axle != null) totalSprungMass += axle.TotalSprungMassKg;
            }

            if (totalSprungMass <= Mathf.Epsilon)
                return false;

            loadShare = axleMass / totalSprungMass;
            return true;
        }

        private bool TryGetAxleSettings(WheelCollider wheel, out float targetDeflection, out float springMultiplier, out float dampingRatio)
        {
            if (axleGroups != null)
            {
                foreach (TruckAxlePhysicsGroup axle in axleGroups)
                {
                    if (axle == null || axle.wheelColliders == null)
                        continue;

                    foreach (WheelCollider axleWheel in axle.wheelColliders)
                    {
                        if (axleWheel != wheel)
                            continue;

                        targetDeflection = Mathf.Max(0.02f, axle.targetStaticDeflectionMetres);
                        springMultiplier = Mathf.Max(0.1f, axle.springRateMultiplier);
                        dampingRatio = Mathf.Clamp(axle.dampingRatio, 0.1f, 2f);
                        return true;
                    }
                }
            }

            targetDeflection = 0.12f;
            springMultiplier = 1f;
            dampingRatio = 0.7f;
            return false;
        }

        private void FixedUpdate()
        {
            if (profile == null || !profile.IsValid(out _))
                return;

            if (shiftTimer > 0f)
                shiftTimer = Mathf.Max(0f, shiftTimer - Time.fixedDeltaTime);

            UpdateEngineModel();
            UpdateEasyTransmission();
            if (powertrainConditionSystem != null)
            {
                bool drivelineCanLoadClutch = currentGear != 0 && shiftTimer <= 0f;
                float clutchEngagement = !installedGearboxRequiresClutch || easyModeEnabled ? 1f : 1f - clutchInput;
                float thermalClutchEngagement = !drivelineCanLoadClutch
                    ? 0f
                    : !installedGearboxRequiresClutch
                        ? 1f
                        : easyModeEnabled
                            ? Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(SpeedKph / 8f))
                            : clutchEngagement;
                float drivelineInputRpm = drivelineCanLoadClutch ? GetCoupledEngineRpm() : engineRpm;
                powertrainConditionSystem.Simulate(
                    GetRequestedEnginePowerKw(), engineRpm, throttle, thermalClutchEngagement,
                    SpeedKph, 25f, Time.fixedDeltaTime, drivelineInputRpm);
            }
            if (fuelSystem != null)
            {
                fuelSystem.Simulate(GetRequestedEnginePowerKw(), Time.fixedDeltaTime);
                UpdateVehicleMassFromFuel();
            }
            if (airBrakeSystem != null)
                airBrakeSystem.Simulate(engineRpm, throttle, brake, handbrake, Time.fixedDeltaTime);
            else if (hydraulicBrakeSystem != null)
                hydraulicBrakeSystem.Simulate(brake, Time.fixedDeltaTime);
            ApplySteering();
            ApplyBrakes();
            ApplyDriveTorque();
            ApplyAntiRollBarForces();
            ApplySurfaceGrip();
            ApplyRoadLoads();

        }

        public bool CanApplyWorkshopModifiers(TruckWorkshopModifiers modifiers, out string reason)
        {
            reason = string.Empty;
            if (factoryProfile == null)
            {
                reason = "Factory truck profile is unavailable.";
                return false;
            }

            TruckPhysicsProfile candidate = factoryProfile.Clone();
            candidate.maxPayloadMassKg = Mathf.Max(0f, candidate.maxPayloadMassKg + modifiers.payloadCapacityDeltaKg);
            candidate.bodyCapacityCubicMetres = Mathf.Max(0f,
                (workshopDumpBodyCapacityOverride ?? candidate.bodyCapacityCubicMetres) +
                modifiers.bodyCapacityDeltaCubicMetres);
            return TryValidatePayload(candidate, currentPayload, out reason);
        }

        public bool TryApplyWorkshopDumpBodyCapacity(float capacityCubicMetres, out string reason)
        {
            reason = string.Empty;
            if (factoryProfile == null)
            {
                reason = "Factory truck profile is unavailable.";
                return false;
            }
            if (float.IsNaN(capacityCubicMetres) || float.IsInfinity(capacityCubicMetres) ||
                capacityCubicMetres <= 0f)
            {
                reason = "Dump-body capacity must be a finite positive value.";
                return false;
            }

            TruckPhysicsProfile candidate = profile == null ? factoryProfile.Clone() : profile.Clone();
            candidate.bodyCapacityCubicMetres = capacityCubicMetres + workshopBodyCapacityDelta;
            if (!TryValidatePayload(candidate, currentPayload, out reason))
                return false;

            workshopDumpBodyCapacityOverride = capacityCubicMetres;
            if (profile != null)
                profile.bodyCapacityCubicMetres = candidate.bodyCapacityCubicMetres;
            return true;
        }

        public void ApplyWorkshopModifiers(TruckWorkshopModifiers modifiers)
        {
            if (factoryProfile == null || body == null)
                return;

            profile = factoryProfile.Clone();
            profile.ratedPowerHp *= Mathf.Max(0.1f, modifiers.enginePowerMultiplier);
            profile.peakTorqueNm *= Mathf.Max(0.1f, modifiers.engineTorqueMultiplier);
            if (profile.engineTorqueCurve != null)
            {
                for (int i = 0; i < profile.engineTorqueCurve.Length; i++)
                {
                    EngineTorquePoint point = profile.engineTorqueCurve[i];
                    point.torqueNm *= Mathf.Max(0.1f, modifiers.engineTorqueMultiplier);
                    profile.engineTorqueCurve[i] = point;
                }
            }
            profile.kerbMassKg = Mathf.Max(100f, profile.kerbMassKg + modifiers.kerbMassDeltaKg);
            profile.centerOfMassHeightMetres = Mathf.Max(0.05f,
                profile.centerOfMassHeightMetres + modifiers.centreOfMassHeightDeltaMetres);
            profile.trackWidthMetres = Mathf.Max(0.1f, profile.trackWidthMetres + modifiers.trackWidthDeltaMetres);
            profile.finalDriveRatio *= Mathf.Max(0.1f, modifiers.finalDriveMultiplier);
            profile.maxPayloadMassKg = Mathf.Max(0f, profile.maxPayloadMassKg + modifiers.payloadCapacityDeltaKg);
            workshopBodyCapacityDelta = modifiers.bodyCapacityDeltaCubicMetres;
            profile.bodyCapacityCubicMetres = Mathf.Max(0f,
                (workshopDumpBodyCapacityOverride ?? profile.bodyCapacityCubicMetres) +
                modifiers.bodyCapacityDeltaCubicMetres);

            workshopGripMultiplier = Mathf.Clamp(modifiers.tyreGripMultiplier, 0.25f, 2.5f);
            workshopSpringMultiplier = Mathf.Clamp(modifiers.suspensionSpringMultiplier, 0.5f, 2f);
            workshopDampingMultiplier = Mathf.Clamp(modifiers.suspensionDampingMultiplier, 0.5f, 2f);
            workshopBrakeMultiplier = Mathf.Clamp(modifiers.serviceBrakeTorqueMultiplier, 0.5f, 2f);
            workshopEngineBrakeMultiplier = Mathf.Clamp(modifiers.engineBrakeMultiplier, 0.5f, 2f);
            workshopRollingResistanceMultiplier = Mathf.Clamp(modifiers.rollingResistanceMultiplier, 0.5f, 2f);
            workshopDifferentialBiasStrength = Mathf.Clamp01(modifiers.differentialBiasStrength);
            workshopAntiRollBarStiffnessNPerMetre = Mathf.Clamp(modifiers.antiRollBarStiffnessNPerMetre, 0f, 100000f);
            if (powertrainConditionSystem != null)
                powertrainConditionSystem.ApplyWorkshopUpgrades(
                    modifiers.engineCoolingMultiplier,
                    modifiers.chargeAirCoolingMultiplier,
                    modifiers.clutchCapacityMultiplier,
                    modifiers.turbochargerInstalled);

            float payloadMass = currentPayload == null ? 0f : currentPayload.MassKg;
            float fuelMass = fuelSystem == null ? 0f : fuelSystem.FuelMassDeltaFromInitialKg;
            float baseMassWithFuel = profile.kerbMassKg + fuelMass;
            body.mass = Mathf.Max(100f, baseMassWithFuel + payloadMass);
            Vector3 baseCom = new Vector3(0f, -profile.centerOfMassHeightMetres, 0f);
            body.centerOfMass = currentPayload == null
                ? baseCom
                : currentPayload.CalculateCombinedCenterOfMass(baseMassWithFuel, baseCom);

            if (activeSurfaces != null)
                for (int i = 0; i < activeSurfaces.Length; i++) activeSurfaces[i] = null;
            ApplyWorkshopWheelTrackWidth(modifiers.trackWidthDeltaMetres);
            RefreshWorkshopGrip();
            if (suspensionPhysicsReady)
                ConfigureSuspensionForCurrentMass();
        }

        private void ApplyWorkshopWheelTrackWidth(float totalTrackDeltaMetres)
        {
            if (allWheels == null || factoryWheelLocalPositions == null) return;
            float halfTrackDelta = totalTrackDeltaMetres * 0.5f;
            for (int i = 0; i < allWheels.Length && i < factoryWheelLocalPositions.Length; i++)
            {
                WheelCollider wheel = allWheels[i];
                if (wheel == null) continue;
                Vector3 position = factoryWheelLocalPositions[i];
                float side = Mathf.Sign(position.x);
                position.x += side * halfTrackDelta;
                wheel.transform.localPosition = position;
            }
        }

        private void RefreshWorkshopGrip()
        {
            if (allWheels == null) return;
            for (int i = 0; i < allWheels.Length; i++)
            {
                WheelCollider wheel = allWheels[i];
                if (wheel == null) continue;
                SurfaceGripSurface surface = null;
                if (wheel.GetGroundHit(out WheelHit hit))
                    surface = hit.collider.GetComponent<SurfaceGripSurface>();
                WheelFrictionCurve forward = defaultForwardFriction[i];
                WheelFrictionCurve sideways = defaultSidewaysFriction[i];
                if (surface != null && surface.Profile != null)
                {
                    forward.stiffness = surface.Profile.forwardGrip;
                    sideways.stiffness = surface.Profile.sidewaysGrip;
                }
                forward.stiffness *= workshopGripMultiplier;
                sideways.stiffness *= workshopGripMultiplier;
                wheel.forwardFriction = forward;
                wheel.sidewaysFriction = sideways;
                if (activeSurfaces != null && i < activeSurfaces.Length)
                    activeSurfaces[i] = surface;
            }
        }

        public void SetControls(float throttleInput, float brakeInput)
        {
            throttle = IsFinite(throttleInput) ? Mathf.Clamp01(throttleInput) : 0f;
            brake = IsFinite(brakeInput) ? Mathf.Clamp01(brakeInput) : 0f;
        }

        public void SetSteering(float steeringInput) =>
            steering = IsFinite(steeringInput) ? Mathf.Clamp(steeringInput, -1f, 1f) : 0f;

        public void SetHandbrake(bool enabled) => handbrake = enabled;

        public void SetClutch(float clutchPedalInput) =>
            clutchInput = installedGearboxRequiresClutch && IsFinite(clutchPedalInput)
                ? Mathf.Clamp01(clutchPedalInput)
                : 0f;

        public bool ConfigureInstalledGearboxClutch(bool requiresClutch)
        {
            if (SpeedKph >= 0.1f)
                return false;
            installedGearboxRequiresClutch = requiresClutch;
            clutchInput = 0f;
            return true;
        }

        public bool ConfigureInstalledGearboxShiftPattern(TruckGearboxShiftPatternDefinition pattern)
        {
            if (SpeedKph >= 0.1f)
                return false;
            installedGearboxShiftPattern = pattern;
            selectedGearboxRangeIndex = 0;
            selectedGearboxSplitterIndex = 0;
            return true;
        }

        public bool TrySetGearboxRange(int rangeIndex)
        {
            if (SpeedKph >= 0.1f || currentGear != 0 || !HasVerifiedGearboxShiftPattern ||
                installedGearboxShiftPattern.rangeControlMethod == TruckGearboxRangeControlMethod.None ||
                installedGearboxShiftPattern.rangeLabels == null ||
                rangeIndex < 0 || rangeIndex >= installedGearboxShiftPattern.rangeLabels.Length)
                return false;

            if (selectedGearboxRangeIndex == rangeIndex)
                return true;

            selectedGearboxRangeIndex = rangeIndex;
            if (currentGear > 0 && !IsGearAvailableInSelectedRange(currentGear))
            {
                currentGear = 0;
                shiftTimer = 0f;
            }
            return true;
        }

        public bool TrySetGearboxSplitter(int splitterIndex)
        {
            if (!HasVerifiedGearboxShiftPattern ||
                installedGearboxShiftPattern.splitterLabels == null ||
                splitterIndex < 0 || splitterIndex >= installedGearboxShiftPattern.splitterLabels.Length)
                return false;
            if (selectedGearboxSplitterIndex == splitterIndex)
                return true;
            if (currentGear > 0 && installedGearboxRequiresClutch && !easyModeEnabled && clutchInput < 0.5f)
                return false;

            int previousSplitter = selectedGearboxSplitterIndex;
            selectedGearboxSplitterIndex = splitterIndex;
            if (currentGear == -1 && splitterIndex != 0)
            {
                currentGear = 0;
                shiftTimer = 0f;
            }
            else if (currentGear > 0)
            {
                TruckGearboxShiftPosition previousPosition = null;
                TruckGearboxShiftPosition[] positions = installedGearboxShiftPattern.positions;
                for (int i = 0; i < positions.Length; i++)
                {
                    TruckGearboxShiftPosition candidate = positions[i];
                    if (candidate != null && candidate.gearNumber == currentGear &&
                        candidate.rangeIndex == selectedGearboxRangeIndex &&
                        candidate.splitterIndex == previousSplitter)
                    {
                        previousPosition = candidate;
                        break;
                    }
                }

                bool shifted = false;
                if (previousPosition != null)
                {
                    for (int i = 0; i < positions.Length; i++)
                    {
                        TruckGearboxShiftPosition candidate = positions[i];
                        if (candidate != null && candidate.rangeIndex == selectedGearboxRangeIndex &&
                            candidate.splitterIndex == splitterIndex &&
                            Vector2.SqrMagnitude(candidate.normalizedPosition - previousPosition.normalizedPosition) < 0.0001f)
                        {
                            currentGear = candidate.gearNumber;
                            shiftTimer = shiftDuration;
                            shifted = true;
                            break;
                        }
                    }
                }
                if (!shifted)
                {
                    currentGear = 0;
                    shiftTimer = 0f;
                }
            }
            return true;
        }

        private bool IsGearAvailableInSelectedRange(int gear)
        {
            if (!HasVerifiedGearboxShiftPattern ||
                installedGearboxShiftPattern.rangeControlMethod == TruckGearboxRangeControlMethod.None)
                return true;

            TruckGearboxShiftPosition[] positions = installedGearboxShiftPattern.positions;
            for (int i = 0; i < positions.Length; i++)
            {
                TruckGearboxShiftPosition position = positions[i];
                if (position != null && position.gearNumber == gear &&
                    position.rangeIndex == selectedGearboxRangeIndex &&
                    (position.splitterIndex < 0 || position.splitterIndex == selectedGearboxSplitterIndex))
                    return true;
            }
            return false;
        }

        public bool SetDrivingMode(TruckDrivingMode mode)
        {
            if (mode != TruckDrivingMode.Realistic && mode != TruckDrivingMode.Easy)
                return false;
            easyModeEnabled = mode == TruckDrivingMode.Easy;
            clutchInput = 0f;
            return true;
        }

        public bool SetEasyDriveProfile(EasyDriveProfile driveProfile)
        {
            if (!easyModeEnabled || (driveProfile != EasyDriveProfile.Economy && driveProfile != EasyDriveProfile.HighPerformance))
                return false;
            easyDriveProfile = driveProfile;
            return true;
        }

        [System.Obsolete("Use SetDrivingMode. This setting is a player assist mode, not a gearbox type.")]
        public void SetTransmissionMode(bool automatic) =>
            SetDrivingMode(automatic ? TruckDrivingMode.Easy : TruckDrivingMode.Realistic);

        public bool TryConfigureTransmission(int forwardGearCount, float[] sourcedForwardRatios, out string error,
            float sourcedReverseRatio = 0f)
        {
            error = string.Empty;
            if (profile == null)
            {
                error = "Truck powertrain profile is unavailable.";
                return false;
            }
            if (SpeedKph >= 0.1f)
            {
                error = "Transmission configuration can only change while the truck is fully stopped.";
                return false;
            }
            if (!profile.TryConfigureForwardGears(forwardGearCount, sourcedForwardRatios, out error))
                return false;
            if (sourcedReverseRatio > 0f)
            {
                if (!IsFinite(sourcedReverseRatio))
                {
                    error = "Sourced reverse ratio must be finite and positive.";
                    return false;
                }
                profile.reverseGearRatio = sourcedReverseRatio;
            }

            currentGear = 0;
            shiftTimer = 0f;
            return true;
        }

        public bool TryConfigureEngine(float displacementLitres, float ratedPowerHp,
            float peakTorqueNm, float peakTorqueRpm, float redlineRpm, out string error)
        {
            error = string.Empty;
            if (profile == null)
            {
                error = "Truck powertrain profile is unavailable.";
                return false;
            }
            if (SpeedKph >= 0.1f)
            {
                error = "Engine configuration can only change while the truck is fully stopped.";
                return false;
            }
            if (!IsFinite(displacementLitres) || !IsFinite(ratedPowerHp) ||
                !IsFinite(peakTorqueNm) || !IsFinite(peakTorqueRpm) || !IsFinite(redlineRpm) ||
                displacementLitres <= 0f || ratedPowerHp <= 0f || peakTorqueNm <= 0f ||
                peakTorqueRpm <= 0f || redlineRpm <= peakTorqueRpm)
            {
                error = "The sourced engine configuration contains invalid ratings.";
                return false;
            }

            profile.engineDisplacementLitres = displacementLitres;
            profile.ratedPowerHp = ratedPowerHp;
            profile.peakTorqueNm = peakTorqueNm;
            profile.peakTorqueRpm = peakTorqueRpm;
            profile.redlineRpm = redlineRpm;
            profile.engineTorqueCurve = System.Array.Empty<EngineTorquePoint>();
            engineRpm = Mathf.Clamp(engineRpm, profile.idleRpm, profile.redlineRpm);
            return true;
        }

        public bool TryConfigureFinalDrive(float ratio, out string error)
        {
            error = string.Empty;
            if (profile == null || !IsFinite(ratio) || ratio <= 0f)
            {
                error = "A valid positive final-drive ratio is required.";
                return false;
            }
            if (SpeedKph >= 0.1f)
            {
                error = "Final-drive configuration can only change while the truck is fully stopped.";
                return false;
            }
            profile.finalDriveRatio = ratio;
            currentGear = 0;
            return true;
        }

        public bool TrySetGear(int gear)
        {
            if (profile == null || gear < -1 || gear > profile.forwardGears)
                return false;
            if (gear > 0 && !IsGearAvailableInSelectedRange(gear))
                return false;
            // While the dump body is raised, allow neutral and low-speed recovery gears only.
            if (IsDumpBodyGearLocked && gear != 0 && gear != 1 && gear != -1)
                return false;
            if ((gear == -1 || currentGear == -1 && gear > 0) && SpeedKph > reverseEngageSpeedKph)
                return false;
            // Re-selecting the active gear must not restart the shift timer.
            if (gear == currentGear)
                return true;
            if (installedGearboxRequiresClutch && !easyModeEnabled && clutchInput < 0.5f)
                return false;

            currentGear = gear;
            shiftTimer = shiftDuration;
            return true;
        }

        public void SetGear(int gear) => TrySetGear(gear);

        public static bool TryValidatePayload(TruckPhysicsProfile truckProfile, PayloadMassModel payload, out string reason)
        {
            if (truckProfile == null)
            {
                reason = "Truck physics profile is missing.";
                return false;
            }

            if (payload == null)
            {
                reason = string.Empty;
                return true;
            }

            if (!payload.HasValidPhysicalValues)
            {
                reason = "Payload volume and density must be finite and non-negative, centre-of-mass offsets must be finite, and a non-empty load must have positive density.";
                return false;
            }

            if (payload.volumeCubicMetres <= Mathf.Epsilon)
            {
                reason = string.Empty;
                return true;
            }

            if (!payload.FitsCapacity(truckProfile.maxPayloadMassKg))
            {
                reason = $"Payload mass {payload.MassKg:F0} kg exceeds the {truckProfile.maxPayloadMassKg:F0} kg limit.";
                return false;
            }

            float maximumVolume = truckProfile.bodyCapacityCubicMetres * truckProfile.bodyFillFactor;
            if (!payload.FitsBodyVolume(truckProfile.bodyCapacityCubicMetres, truckProfile.bodyFillFactor))
            {
                reason = $"Payload volume {payload.volumeCubicMetres:F2} m³ exceeds the {maximumVolume:F2} m³ body limit.";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public bool SetPayload(PayloadMassModel payload)
        {
            if (body == null || profile == null)
            {
                Debug.LogWarning($"[Payload] {name}: cannot apply payload because the truck Rigidbody or physics profile is missing.", this);
                return false;
            }

            if (!TryValidatePayload(profile, payload, out string rejectionReason))
            {
                Debug.LogWarning($"[Payload] {name}: payload rejected. {rejectionReason}", this);
                return false;
            }

            // A zero-mass payload is an empty bed, regardless of whether its data object exists.
            currentPayload = payload == null || payload.volumeCubicMetres <= Mathf.Epsilon
                ? null
                : payload;
            float payloadMass = currentPayload == null ? 0f : currentPayload.MassKg;
            float fuelMass = fuelSystem == null ? 0f : fuelSystem.FuelMassDeltaFromInitialKg;
            float baseTruckMass = Mathf.Max(100f, profile.kerbMassKg + fuelMass);
            Vector3 baseTruckCenterOfMass = new Vector3(0f, -profile.centerOfMassHeightMetres, 0f);

            // Keep Rigidbody mass and the weighted centre of mass based on the same kerb-mass baseline.
            body.mass = baseTruckMass + payloadMass;
            body.centerOfMass = currentPayload == null
                ? baseTruckCenterOfMass
                : currentPayload.CalculateCombinedCenterOfMass(baseTruckMass, baseTruckCenterOfMass);
            if (suspensionPhysicsReady && Time.fixedTime >= nextPayloadSuspensionRefreshTime)
            {
                ConfigureSuspensionForCurrentMass();
                nextPayloadSuspensionRefreshTime =
                    Time.fixedTime + PayloadSuspensionRefreshIntervalSeconds;
                if (logSuspensionDiagnostics)
                    StartCoroutine(LogSuspensionAfterPhysicsStep("After payload change physics step"));
            }
            return true;
        }

        private void UpdateVehicleMassFromFuel()
        {
            if (body == null || profile == null || fuelSystem == null) return;
            float payloadMass = currentPayload == null ? 0f : currentPayload.MassKg;
            float baseMass = Mathf.Max(100f, profile.kerbMassKg + fuelSystem.FuelMassDeltaFromInitialKg);
            float targetMass = baseMass + payloadMass;
            Vector3 baseCom = new Vector3(0f, -profile.centerOfMassHeightMetres, 0f);
            Vector3 targetCom = currentPayload == null
                ? baseCom
                : currentPayload.CalculateCombinedCenterOfMass(baseMass, baseCom);
            if (Mathf.Abs(body.mass - targetMass) > 0.05f)
                body.mass = targetMass;
            if ((body.centerOfMass - targetCom).sqrMagnitude > 0.000001f)
                body.centerOfMass = targetCom;
        }

        private void CacheWheelFrictionDefaults()
        {
            int count = allWheels == null ? 0 : allWheels.Length;
            activeSurfaces = new SurfaceGripSurface[count];
            defaultForwardFriction = new WheelFrictionCurve[count];
            defaultSidewaysFriction = new WheelFrictionCurve[count];
            factoryWheelLocalPositions = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                if (allWheels[i] == null) continue;
                factoryWheelLocalPositions[i] = allWheels[i].transform.localPosition;
                defaultForwardFriction[i] = allWheels[i].forwardFriction;
                defaultSidewaysFriction[i] = allWheels[i].sidewaysFriction;
            }
        }

        private void ApplySurfaceGrip()
        {
            if (allWheels == null || activeSurfaces == null) return;
            for (int i = 0; i < allWheels.Length; i++)
            {
                WheelCollider wheel = allWheels[i];
                if (wheel == null) continue;

                bool grounded = wheel.GetGroundHit(out WheelHit hit);
                SurfaceGripSurface surface = grounded && hit.collider != null
                    ? hit.collider.GetComponent<SurfaceGripSurface>()
                    : null;
                activeSurfaces[i] = surface;

                SurfaceGrip surfaceProfile = surface == null ? null : surface.Profile;
                WheelFrictionCurve forward = defaultForwardFriction[i];
                WheelFrictionCurve sideways = defaultSidewaysFriction[i];
                if (surfaceProfile != null)
                {
                    forward.stiffness = surfaceProfile.forwardGrip;
                    sideways.stiffness = surfaceProfile.sidewaysGrip;
                }

                float slipGripMultiplier = grounded
                    ? SurfaceGripPhysics.GetSlipGripMultiplier(
                        surfaceProfile, hit.forwardSlip, hit.sidewaysSlip)
                    : 1f;
                forward.stiffness *= workshopGripMultiplier * slipGripMultiplier;
                sideways.stiffness *= workshopGripMultiplier * slipGripMultiplier;
                wheel.forwardFriction = forward;
                wheel.sidewaysFriction = sideways;
            }
        }

        private IEnumerator InitializeSuspensionAfterPhysicsStep()
        {
            yield return new WaitForFixedUpdate();
            yield return new WaitForEndOfFrame();
            suspensionPhysicsReady = true;
            ConfigureSuspensionForCurrentMass();
            LogSuspensionSnapshot("After first physics step");
        }

        private IEnumerator LogSuspensionAfterPhysicsStep(string phase)
        {
            yield return new WaitForFixedUpdate();
            yield return new WaitForEndOfFrame();
            LogSuspensionSnapshot(phase);
        }

        private void ConfigureSuspensionForCurrentMass()
        {
            if (!suspensionPhysicsReady || allWheels == null || allWheels.Length == 0 || body == null)
                return;

            // Reset once per vehicle. Unity then recomputes every wheel from the
            // current Rigidbody mass, wheel positions, and center of mass.
            WheelCollider resetSource = null;
            foreach (WheelCollider wheel in allWheels)
            {
                if (wheel == null) continue;
                if (resetSource == null) resetSource = wheel;
            }

            if (resetSource == null)
                return;

            resetSource.ResetSprungMasses();

            // Do not configure springs from guessed equal-share masses. If Unity has
            // not produced valid values yet, keep the current spring setup and report it.
            foreach (WheelCollider wheel in allWheels)
            {
                if (wheel == null) continue;
                if (wheel.sprungMass <= 0f)
                {
                    Debug.LogWarning($"[Suspension] {name}/{wheel.name}: sprungMass is still non-positive after the first physics step and ResetSprungMasses(). Spring configuration was skipped.", this);
                    return;
                }
            }

            foreach (WheelCollider wheel in allWheels)
            {
                if (wheel == null) continue;

                TryGetAxleSettings(wheel, out float targetDeflection, out float springMultiplier, out float dampingRatio);
                float sprungMass = wheel.sprungMass;
                JointSpring spring = wheel.suspensionSpring;
                spring.spring = sprungMass * Physics.gravity.magnitude /
                                targetDeflection * springMultiplier * workshopSpringMultiplier;
                spring.damper = 2f * Mathf.Sqrt(spring.spring * sprungMass) * dampingRatio * workshopDampingMultiplier;
                spring.targetPosition = suspensionTargetPosition;
                wheel.suspensionSpring = spring;
            }
        }

        private void LogSuspensionSnapshot(string phase)
        {
            if (!logSuspensionDiagnostics || allWheels == null || body == null)
                return;

            float totalSprungMass = 0f;
            float rearSprungMass = 0f;
            int validWheelCount = 0;
            System.Text.StringBuilder report = new System.Text.StringBuilder();
            bool hasPayload = PayloadMassKg > 0f;
            report.Append($"[Suspension] {name} | {phase} | payload={(hasPayload ? "loaded" : "empty")} " +
                          $"({PayloadMassKg:F0} kg) | Rigidbody={body.mass:F0} kg");

            foreach (WheelCollider wheel in allWheels)
            {
                if (wheel == null) continue;
                float mass = wheel.sprungMass;
                totalSprungMass += mass;
                if (wheel.transform.localPosition.z < 0f)
                    rearSprungMass += mass;
                validWheelCount++;
                report.Append($" | {wheel.name}: {mass:F1} kg");
            }

            report.Append($" | sum={totalSprungMass:F1} kg | delta={totalSprungMass - body.mass:+0.0;-0.0;0.0} kg");
            if (validWheelCount > 0)
                report.Append($" | rear={rearSprungMass:F1} kg");

            if (axleGroups != null)
            {
                foreach (TruckAxlePhysicsGroup axle in axleGroups)
                {
                    if (axle == null) continue;
                    float axleMass = axle.TotalSprungMassKg;
                    float share = totalSprungMass > Mathf.Epsilon ? axleMass / totalSprungMass : 0f;
                    report.Append($" | axle[{axle.axleId}:{axle.role}]={axleMass:F1} kg ({share:P1})");
                }
            }

            Debug.Log(report.ToString(), this);
        }

        private void UpdateEngineModel()
        {
            float idle = profile.idleRpm;
            float redline = Mathf.Max(profile.redlineRpm, idle + 1f);
            float coupledRpm = GetCoupledEngineRpm();
            float freeRevTarget = Mathf.Lerp(idle, profile.peakTorqueRpm, throttle);
            float clutchSlip = currentGear == 0 || shiftTimer > 0f
                ? 1f
                : !installedGearboxRequiresClutch || easyModeEnabled
                    ? Mathf.Clamp01(1f - SpeedKph / 8f)
                    : clutchInput;
            float targetRpm = Mathf.Lerp(Mathf.Clamp(coupledRpm, idle, redline), freeRevTarget, clutchSlip);
            engineRpm = Mathf.MoveTowards(engineRpm, targetRpm, 900f * Time.fixedDeltaTime);
            engineRpm = Mathf.Clamp(engineRpm, idle, redline);
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private void UpdateEasyTransmission()
        {
            if (IsDumpBodyGearLocked)
            {
                // Hydraulic body operation must not trigger drivetrain shifts.
                // Preserve the driver's neutral, first-gear, or reverse selection.
                return;
            }

            if (!easyModeEnabled || shiftTimer > 0f || profile == null)
                return;

            // Forward engagement is an explicit EASY selector action; throttle alone must never leave Neutral.
            if (currentGear == 0)
                return;

            if (currentGear < 1)
                return;

            float payloadFraction = profile.maxPayloadMassKg <= 0f
                ? 0f
                : Mathf.Clamp01(PayloadMassKg / profile.maxPayloadMassKg);
            Vector3 upDirection = Physics.gravity.sqrMagnitude > 0.001f ? -Physics.gravity.normalized : Vector3.up;
            float uphillDemand = Mathf.Clamp01(Vector3.Dot(transform.forward, upDirection) * 1.5f);
            float demand = Mathf.Clamp01(Mathf.Max(throttle, payloadFraction * 0.55f, uphillDemand * 0.65f));

            // These are assist-strategy tuning bands, not claimed factory shift points.
            float upshiftBase = easyDriveProfile == EasyDriveProfile.Economy
                ? Mathf.Clamp(automaticUpshiftRpmFraction - 0.12f, 0.65f, 0.86f)
                : Mathf.Clamp(automaticUpshiftRpmFraction + 0.06f, 0.78f, 0.96f);
            float upshiftThreshold = profile.redlineRpm * Mathf.Lerp(upshiftBase, Mathf.Min(0.98f, upshiftBase + 0.10f), demand);
            float downshiftBase = easyDriveProfile == EasyDriveProfile.Economy
                ? automaticDownshiftRpmFraction - 0.08f
                : automaticDownshiftRpmFraction + 0.08f;
            float downshiftFraction = Mathf.Clamp01(downshiftBase + demand * 0.25f);
            float downshiftThreshold = Mathf.Lerp(profile.idleRpm, profile.peakTorqueRpm, downshiftFraction);

            if (engineRpm >= upshiftThreshold && currentGear < profile.forwardGears)
                TrySetGear(currentGear + 1);
            else if (engineRpm <= downshiftThreshold && (throttle > 0.2f || demand > 0.45f) && currentGear > 1)
                TrySetGear(currentGear - 1);
        }

        private float EvaluateEngineTorque()
        {
            if (fuelSystem != null && !fuelSystem.CanRunEngine)
                return 0f;

            float torque = profile.EvaluateEngineTorqueNm(engineRpm);
            float angularVelocity = Mathf.Max(1f, engineRpm * 2f * Mathf.PI / 60f);
            float powerLimitTorque = profile.ratedPowerHp * 745.7f / angularVelocity;
            return Mathf.Min(torque, powerLimitTorque) * throttle;
        }

        private float GetRequestedEnginePowerKw()
        {
            if (profile == null || throttle <= 0f ||
                (fuelSystem != null && !fuelSystem.CanRunEngine))
                return 0f;

            float torque = profile.EvaluateEngineTorqueNm(engineRpm) * throttle;
            float angularVelocity = engineRpm * 2f * Mathf.PI / 60f;
            float powerKw = torque * angularVelocity / 1000f;
            return Mathf.Clamp(powerKw, 0f, profile.ratedPowerHp * 0.7457f);
        }

        private float GetCurrentGearRatio()
        {
            if (currentGear == -1) return -profile.reverseGearRatio;
            if (currentGear == 0) return 0f;
            return profile.GetForwardGearRatio(currentGear);
        }

        private float GetCoupledEngineRpm()
        {
            float ratio = GetCurrentGearRatio();
            if (Mathf.Approximately(ratio, 0f) || profile == null)
                return 0f;
            return Mathf.Abs(GetAverageDrivenWheelRpm() * ratio * profile.finalDriveRatio);
        }

        private float GetAverageDrivenWheelRpm()
        {
            if (drivenWheels == null || drivenWheels.Length == 0)
                return 0f;
            float sum = 0f;
            int count = 0;
            foreach (WheelCollider wheel in drivenWheels)
            {
                if (wheel == null) continue;
                sum += wheel.rpm;
                count++;
            }
            return count == 0 ? 0f : sum / count;
        }

        private void ApplyDriveTorque()
        {
            if (drivenWheels == null || drivenWheels.Length == 0)
                return;

            float ratio = GetCurrentGearRatio();
            float limiterRpm = Mathf.Max(engineRpm, GetCoupledEngineRpm());
            float cutAtRpm = Mathf.Max(profile.idleRpm, profile.redlineRpm - revLimiterCutRpm);
            float resumeAtRpm = Mathf.Max(profile.idleRpm, profile.redlineRpm - revLimiterResumeRpm);
            if (!revLimiterActive && limiterRpm >= cutAtRpm)
                revLimiterActive = true;
            else if (revLimiterActive && limiterRpm <= resumeAtRpm)
                revLimiterActive = false;

            float engineTorque = throttle > 0.001f
                ? (revLimiterActive ? 0f : EvaluateEngineTorque())
                : Mathf.Min(engineBrakingTorqueNm * workshopEngineBrakeMultiplier, engineRpm * 0.08f);
            float clutchEngagement = !installedGearboxRequiresClutch || easyModeEnabled ? 1f : 1f - clutchInput;
            if (powertrainConditionSystem != null && throttle > 0.001f)
            {
                engineTorque *= powertrainConditionSystem.EngineTorqueAvailability *
                                powertrainConditionSystem.ChargeAirTorqueAvailability;
                engineTorque = powertrainConditionSystem.LimitTransmittedTorque(engineTorque);
            }
            float wheelTorque = engineTorque * Mathf.Abs(ratio) * profile.finalDriveRatio *
                                drivetrainEfficiency * clutchEngagement / drivenWheels.Length;
            bool shifting = shiftTimer > 0f;
            foreach (WheelCollider wheel in drivenWheels)
            {
                if (wheel == null) continue;
                if (shifting || currentGear == 0) wheel.motorTorque = 0f;
                else if (throttle > 0.001f) wheel.motorTorque = Mathf.Sign(ratio) * wheelTorque * GetDifferentialTorqueMultiplier(wheel);
                else
                {
                    // Avoid Mathf.Sign(0) applying a constant reverse torque at rest.
                    wheel.motorTorque = Mathf.Abs(wheel.rpm) > 1f
                        ? -Mathf.Sign(wheel.rpm) * wheelTorque
                        : 0f;
                }
            }
        }

        private float GetDifferentialTorqueMultiplier(WheelCollider targetWheel)
        {
            if (workshopDifferentialBiasStrength <= 0f || axleGroups == null)
                return 1f;

            foreach (TruckAxlePhysicsGroup axle in axleGroups)
            {
                if (axle == null || !axle.IsDriven || axle.wheelColliders == null) continue;
                bool containsWheel = false;
                for (int wheelIndex = 0; wheelIndex < axle.wheelColliders.Length; wheelIndex++)
                    if (axle.wheelColliders[wheelIndex] == targetWheel) { containsWheel = true; break; }
                if (!containsWheel) continue;

                float leftRpm = 0f;
                float rightRpm = 0f;
                int leftCount = 0;
                int rightCount = 0;
                foreach (WheelCollider wheel in axle.wheelColliders)
                {
                    if (wheel == null) continue;
                    if (transform.InverseTransformPoint(wheel.transform.position).x < 0f)
                    {
                        leftRpm += Mathf.Abs(wheel.rpm);
                        leftCount++;
                    }
                    else
                    {
                        rightRpm += Mathf.Abs(wheel.rpm);
                        rightCount++;
                    }
                }

                if (leftCount == 0 || rightCount == 0) return 1f;
                leftRpm /= leftCount;
                rightRpm /= rightCount;
                float speedDifference = Mathf.Abs(leftRpm - rightRpm) /
                    Mathf.Max(50f, Mathf.Max(leftRpm, rightRpm));
                float bias = Mathf.Clamp(workshopDifferentialBiasStrength * speedDifference, 0f, 0.45f);
                bool targetIsLeft = transform.InverseTransformPoint(targetWheel.transform.position).x < 0f;
                bool leftIsSlower = leftRpm <= rightRpm;
                return targetIsLeft == leftIsSlower ? 1f + bias : 1f - bias;
            }
            return 1f;
        }

        private void ApplyAntiRollBarForces()
        {
            if (workshopAntiRollBarStiffnessNPerMetre <= 0f || axleGroups == null || body == null)
                return;

            foreach (TruckAxlePhysicsGroup axle in axleGroups)
            {
                if (axle == null || axle.wheelColliders == null) continue;
                float leftTravel = 0f;
                float rightTravel = 0f;
                int leftCount = 0;
                int rightCount = 0;
                Vector3 leftPosition = Vector3.zero;
                Vector3 rightPosition = Vector3.zero;

                foreach (WheelCollider wheel in axle.wheelColliders)
                {
                    if (wheel == null) continue;
                    wheel.GetWorldPose(out Vector3 wheelPosition, out _);
                    float travel = Vector3.Dot(wheel.transform.position - wheelPosition, transform.up);
                    if (transform.InverseTransformPoint(wheel.transform.position).x < 0f)
                    {
                        leftTravel += travel;
                        leftPosition += wheelPosition;
                        leftCount++;
                    }
                    else
                    {
                        rightTravel += travel;
                        rightPosition += wheelPosition;
                        rightCount++;
                    }
                }

                if (leftCount == 0 || rightCount == 0) continue;
                leftTravel /= leftCount;
                rightTravel /= rightCount;
                leftPosition /= leftCount;
                rightPosition /= rightCount;
                float antiRollForce = (leftTravel - rightTravel) * workshopAntiRollBarStiffnessNPerMetre;
                // A more-extended side is pushed down; the more-compressed side is pushed up.
                body.AddForceAtPosition(-transform.up * antiRollForce, leftPosition, ForceMode.Force);
                body.AddForceAtPosition(transform.up * antiRollForce, rightPosition, ForceMode.Force);
            }
        }

        private bool IsFrontBrakeCircuitWheel(WheelCollider targetWheel)
        {
            if (axleGroups != null)
            {
                foreach (TruckAxlePhysicsGroup axle in axleGroups)
                {
                    if (axle == null || axle.wheelColliders == null) continue;
                    for (int i = 0; i < axle.wheelColliders.Length; i++)
                    {
                        if (axle.wheelColliders[i] != targetWheel) continue;
                        if (axle.hasExplicitBrakeCircuit) return axle.usesFrontBrakeCircuit;
                        break;
                    }
                }
            }
            // Legacy fallback until each production axle is explicitly assigned in its prefab.
            return transform.InverseTransformPoint(targetWheel.transform.position).z >= 0f;
        }

        private void ApplyBrakes()
        {
            if (allWheels == null) return;
            foreach (WheelCollider wheel in allWheels)
            {
                if (wheel == null) continue;
                bool frontCircuit = IsFrontBrakeCircuitWheel(wheel);
                float serviceTorque;
                if (airBrakeSystem != null)
                {
                    // Pneumatic chamber pressure and the configured disc/drum foundation geometry determine wheel torque.
                    serviceTorque = airBrakeSystem.GetWheelBrakeTorqueNm(frontCircuit);
                }
                else if (hydraulicBrakeSystem != null)
                {
                    serviceTorque = hydraulicBrakeSystem.GetWheelBrakeTorqueNm(frontCircuit);
                }
                else
                {
                    serviceTorque = brake * serviceBrakeTorque;
                }

                serviceTorque *= workshopBrakeMultiplier;
                if (absController != null && brake > 0.001f)
                {
                    float longitudinalSpeed = Vector3.Dot(body.linearVelocity, transform.forward);
                    serviceTorque = absController.ModulateBrakeTorque(
                        wheel, serviceTorque, longitudinalSpeed, Time.fixedDeltaTime);
                }
                wheel.brakeTorque = serviceTorque;
                bool rearWheel = !frontCircuit;
                bool springBrakeApplied = airBrakeSystem != null && airBrakeSystem.SpringParkingBrakeApplied;
                if (rearWheel && handbrake)
                    wheel.brakeTorque = Mathf.Max(wheel.brakeTorque, handbrakeTorque);
                bool springBrakeWheel = rearWheel || (airBrakeSystem != null && airBrakeSystem.SpringBrakeAppliesToFrontAxle);
                if (springBrakeWheel && springBrakeApplied)
                    wheel.brakeTorque = Mathf.Max(wheel.brakeTorque, airBrakeSystem.SpringBrakeTorqueNmPerWheel);
            }
        }

        private void ApplySteering()
        {
            if (articulatedSteering != null)
                articulatedSteering.SetSteeringInput(steering);

            float targetSteerAngle = steering * steeringAngle;
            currentSteerAngle = Mathf.MoveTowards(
                currentSteerAngle,
                targetSteerAngle,
                Mathf.Max(1f, steeringResponseDegreesPerSecond) * Time.fixedDeltaTime);

            if (steerableWheels == null) return;
            foreach (WheelCollider wheel in steerableWheels)
            {
                if (wheel == null) continue;
                wheel.steerAngle = currentSteerAngle;
            }
        }

        private void ApplyRoadLoads()
        {
            Vector3 velocity = body.linearVelocity;
            if (velocity.sqrMagnitude < 0.01f) return;

            float surfaceResistance = rollingResistanceCoefficient;
            if (activeSurfaces != null)
            {
                float resistanceTotal = 0f;
                int resistanceCount = 0;
                for (int i = 0; i < activeSurfaces.Length; i++)
                {
                    if (activeSurfaces[i] == null || activeSurfaces[i].Profile == null) continue;
                    resistanceTotal += SurfaceGripPhysics.GetRollingResistance(activeSurfaces[i].Profile);
                    resistanceCount++;
                }
                if (resistanceCount > 0) surfaceResistance = resistanceTotal / resistanceCount;
            }
            float rollingForce = body.mass * Physics.gravity.magnitude *
                                 Mathf.Max(0f, surfaceResistance) * workshopRollingResistanceMultiplier;
            Vector3 drag = -velocity.normalized * rollingForce;
            const float airDensity = 1.225f;
            float speed = velocity.magnitude;
            float aeroMagnitude = 0.5f * airDensity * profile.aerodynamicDragCoefficient *
                                  profile.frontalAreaSquareMetres * speed * speed;
            drag -= velocity.normalized * aeroMagnitude;
            body.AddForce(drag, ForceMode.Force);
        }
    }
}