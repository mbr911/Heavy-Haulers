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
        private Rigidbody body;
        private float shiftTimer;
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
            body.mass = Mathf.Max(100f, profile.kerbMassKg);
            body.centerOfMass = new Vector3(0f, -profile.centerOfMassHeightMetres, 0f);
            engineRpm = profile.idleRpm;
            CacheWheelFrictionDefaults();
            ConfigureSuspensionForCurrentMass();
            if (startingPayload != null)
                SetPayload(startingPayload);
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

        public bool SetPayload(PayloadMassModel payload)
        {
            if (body == null || profile == null)
                return false;

            if (payload != null &&
                (!payload.FitsCapacity(profile.maxPayloadMassKg) ||
                 !payload.FitsBodyVolume(profile.bodyCapacityCubicMetres, profile.bodyFillFactor)))
                return false;

            currentPayload = payload;
            float payloadMass = payload == null ? 0f : payload.MassKg;
            body.mass = profile.kerbMassKg + payloadMass;
            body.centerOfMass = payload == null
                ? new Vector3(0f, -profile.centerOfMassHeightMetres, 0f)
                : payload.CalculateCombinedCenterOfMass(
                    profile.kerbMassKg,
                    new Vector3(0f, -profile.centerOfMassHeightMetres, 0f));
            ConfigureSuspensionForCurrentMass();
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

        private void ConfigureSuspensionForCurrentMass()
        {
            if (allWheels == null || allWheels.Length == 0 || body == null)
                return;

            const float targetStaticDeflectionMetres = 0.12f;
            int validWheelCount = 0;
            foreach (WheelCollider wheel in allWheels)
                if (wheel != null) validWheelCount++;

            float fallbackSprungMass = body.mass / Mathf.Max(1, validWheelCount);
            foreach (WheelCollider wheel in allWheels)
            {
                if (wheel == null) continue;

                // Leave sprungMass under Unity's automatic calculation so COM changes
                // redistribute axle loads instead of forcing an equal split.
                float sprungMass = wheel.sprungMass;
                if (sprungMass <= 0f)
                    sprungMass = fallbackSprungMass;

                JointSpring spring = wheel.suspensionSpring;
                spring.spring = sprungMass * Physics.gravity.magnitude / targetStaticDeflectionMetres;
                spring.damper = 2f * Mathf.Sqrt(spring.spring * sprungMass) * 0.7f;
                spring.targetPosition = 0.5f;
                wheel.suspensionSpring = spring;
            }
        }

        private void UpdateEngineModel()
        {
            float idle = profile.idleRpm;
            float redline = Mathf.Max(profile.redlineRpm, idle + 1f);
            float drivenWheelRpm = GetAverageDrivenWheelRpm();
            float ratio = GetCurrentGearRatio();
            float coupledRpm = Mathf.Abs(drivenWheelRpm * ratio * profile.finalDriveRatio);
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
            // Cut engine torque at the configured redline to prevent over-revving in a gear.
            if (engineRpm >= profile.redlineRpm - 25f)
                return 0f;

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
            float engineTorque = throttle > 0.001f ? EvaluateEngineTorque() : Mathf.Min(engineBrakingTorqueNm, engineRpm * 0.08f);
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