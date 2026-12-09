using System.Collections;
using UnityEngine;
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
        [SerializeField] private PayloadMassModel startingPayload;
        [SerializeField, Range(0f, 1f)] private float throttle;
        [SerializeField, Range(0f, 1f)] private float brake;
        [SerializeField, Range(-1f, 1f)] private float steering;
        [SerializeField] private float engineRpm = 700f;
        [SerializeField] private int currentGear = 1;
        [SerializeField, Range(0.1f, 1f)] private float drivetrainEfficiency = 0.82f;
        [SerializeField, Min(0f)] private float serviceBrakeTorque = 9000f;
        [SerializeField, Min(0f)] private float handbrakeTorque = 12000f;
        [SerializeField, Min(0f)] private float engineBrakingTorqueNm = 90f;
        [SerializeField, Min(0f)] private float steeringAngle = 28f;
        [SerializeField, Min(0f)] private float shiftDuration = 0.35f;
        [SerializeField, Min(0f)] private float reverseEngageSpeedKph = 1.5f;
        [SerializeField, Min(0f)] private float rollingResistanceForce = 120f;
        [SerializeField] private bool handbrake;
        [SerializeField] private bool logSuspensionDiagnostics = true;
        [SerializeField, Range(0f, 1f)] private float suspensionTargetPosition = 0.5f;
        [SerializeField, Min(0f)] private float revLimiterCutRpm = 75f;
        [SerializeField, Min(0f)] private float revLimiterResumeRpm = 175f;
        private Rigidbody body;
        private float shiftTimer;
        private bool revLimiterActive;
        private bool suspensionPhysicsReady;
        private PayloadMassModel currentPayload;
        private SurfaceGripSurface[] activeSurfaces;
        private WheelFrictionCurve[] defaultForwardFriction;
        private WheelFrictionCurve[] defaultSidewaysFriction;

        public float EngineRpm => engineRpm;
        public int CurrentGear => currentGear;
        public float SpeedKph => body == null ? 0f : body.linearVelocity.magnitude * 3.6f;
        public TruckPhysicsProfile Profile => profile;
        public float PayloadMassKg => currentPayload == null ? 0f : currentPayload.MassKg;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            if (profile == null)
                return;

            ValidateFleetSpecification();
            body.mass = Mathf.Max(100f, profile.kerbMassKg);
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

        private void FixedUpdate()
        {
            if (profile == null || !profile.IsValid(out _))
                return;

            if (shiftTimer > 0f)
                shiftTimer = Mathf.Max(0f, shiftTimer - Time.fixedDeltaTime);

            UpdateEngineModel();
            ApplySteering();
            ApplyBrakes();
            ApplyDriveTorque();
            ApplyRoadLoads();
            ApplySurfaceGrip();

        }

        public void SetControls(float throttleInput, float brakeInput)
        {
            throttle = Mathf.Clamp01(throttleInput);
            brake = Mathf.Clamp01(brakeInput);
        }

        public void SetSteering(float steeringInput) => steering = Mathf.Clamp(steeringInput, -1f, 1f);
        public void SetHandbrake(bool enabled) => handbrake = enabled;

        public bool TrySetGear(int gear)
        {
            if (profile == null || gear < -1 || gear > profile.forwardGears)
                return false;
            if ((gear == -1 || currentGear == -1 && gear > 0) && SpeedKph > reverseEngageSpeedKph)
                return false;
            // Re-selecting the active gear must not restart the shift timer.
            if (gear == currentGear)
                return true;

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

            if (payload == null || payload.MassKg <= 0f)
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
            currentPayload = payload == null || payload.MassKg <= 0f ? null : payload;
            float payloadMass = currentPayload == null ? 0f : currentPayload.MassKg;
            body.mass = profile.kerbMassKg + payloadMass;
            body.centerOfMass = payload == null
                ? new Vector3(0f, -profile.centerOfMassHeightMetres, 0f)
                : payload.CalculateCombinedCenterOfMass(
                    profile.kerbMassKg,
                    new Vector3(0f, -profile.centerOfMassHeightMetres, 0f));
            if (suspensionPhysicsReady)
            {
                ConfigureSuspensionForCurrentMass();
                StartCoroutine(LogSuspensionAfterPhysicsStep("After payload change physics step"));
            }
            return true;
        }

        private void CacheWheelFrictionDefaults()
        {
            int count = allWheels == null ? 0 : allWheels.Length;
            activeSurfaces = new SurfaceGripSurface[count];
            defaultForwardFriction = new WheelFrictionCurve[count];
            defaultSidewaysFriction = new WheelFrictionCurve[count];
            for (int i = 0; i < count; i++)
            {
                if (allWheels[i] == null) continue;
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

                SurfaceGripSurface surface = null;
                if (wheel.GetGroundHit(out WheelHit hit))
                    surface = hit.collider.GetComponent<SurfaceGripSurface>();
                if (activeSurfaces[i] == surface) continue;

                activeSurfaces[i] = surface;
                SurfaceGrip profile = surface == null ? null : surface.Profile;
                WheelFrictionCurve forward = profile == null ? defaultForwardFriction[i] : wheel.forwardFriction;
                WheelFrictionCurve sideways = profile == null ? defaultSidewaysFriction[i] : wheel.sidewaysFriction;
                if (profile != null)
                {
                    forward.stiffness = profile.forwardGrip;
                    sideways.stiffness = profile.sidewaysGrip;
                }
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

            const float targetStaticDeflectionMetres = 0.12f;
            foreach (WheelCollider wheel in allWheels)
            {
                if (wheel == null) continue;
                float sprungMass = wheel.sprungMass;
                JointSpring spring = wheel.suspensionSpring;
                spring.spring = sprungMass * Physics.gravity.magnitude / targetStaticDeflectionMetres;
                spring.damper = 2f * Mathf.Sqrt(spring.spring * sprungMass) * 0.7f;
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
                : Mathf.Clamp01(1f - SpeedKph / 8f);
            float targetRpm = Mathf.Lerp(Mathf.Clamp(coupledRpm, idle, redline), freeRevTarget, clutchSlip);
            engineRpm = Mathf.MoveTowards(engineRpm, targetRpm, 900f * Time.fixedDeltaTime);
            engineRpm = Mathf.Clamp(engineRpm, idle, redline);
        }

        private float EvaluateEngineTorque()
        {
            float peakRpm = Mathf.Clamp(profile.peakTorqueRpm, profile.idleRpm, profile.redlineRpm);
            float normalized = engineRpm <= peakRpm
                ? Mathf.InverseLerp(profile.idleRpm, peakRpm, engineRpm)
                : 1f - 0.35f * Mathf.InverseLerp(peakRpm, profile.redlineRpm, engineRpm);
            float torque = profile.peakTorqueNm * Mathf.Clamp01(normalized);
            float angularVelocity = Mathf.Max(1f, engineRpm * 2f * Mathf.PI / 60f);
            float powerLimitTorque = profile.ratedPowerHp * 745.7f / angularVelocity;
            return Mathf.Min(torque, powerLimitTorque) * throttle;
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
                : Mathf.Min(engineBrakingTorqueNm, engineRpm * 0.08f);
            float wheelTorque = engineTorque * Mathf.Abs(ratio) * profile.finalDriveRatio *
                                drivetrainEfficiency / drivenWheels.Length;
            bool shifting = shiftTimer > 0f;
            foreach (WheelCollider wheel in drivenWheels)
            {
                if (wheel == null) continue;
                if (shifting || currentGear == 0) wheel.motorTorque = 0f;
                else if (throttle > 0.001f) wheel.motorTorque = Mathf.Sign(ratio) * wheelTorque;
                else
                {
                    // Avoid Mathf.Sign(0) applying a constant reverse torque at rest.
                    wheel.motorTorque = Mathf.Abs(wheel.rpm) > 1f
                        ? -Mathf.Sign(wheel.rpm) * wheelTorque
                        : 0f;
                }
            }
        }

        private void ApplyBrakes()
        {
            if (allWheels == null) return;
            foreach (WheelCollider wheel in allWheels)
            {
                if (wheel == null) continue;
                wheel.brakeTorque = brake * serviceBrakeTorque;
                if (handbrake && wheel.transform.localPosition.z < 0f)
                    wheel.brakeTorque = Mathf.Max(wheel.brakeTorque, handbrakeTorque);
            }
        }

        private void ApplySteering()
        {
            if (steerableWheels == null) return;
            foreach (WheelCollider wheel in steerableWheels)
            {
                if (wheel == null) continue;
                wheel.steerAngle = steering * steeringAngle;
            }
        }

        private void ApplyRoadLoads()
        {
            Vector3 velocity = body.linearVelocity;
            if (velocity.sqrMagnitude < 0.01f) return;

            Vector3 drag = -velocity.normalized * rollingResistanceForce;
            const float airDensity = 1.225f;
            float speed = velocity.magnitude;
            float aeroMagnitude = 0.5f * airDensity * profile.aerodynamicDragCoefficient *
                                  profile.frontalAreaSquareMetres * speed * speed;
            drag -= velocity.normalized * aeroMagnitude;
            body.AddForce(drag, ForceMode.Force);
        }
    }
}