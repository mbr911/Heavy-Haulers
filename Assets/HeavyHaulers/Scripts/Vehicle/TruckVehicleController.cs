using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class TruckVehicleController : MonoBehaviour
    {
        [SerializeField] private TruckPhysicsProfile profile = new TruckPhysicsProfile();
        [SerializeField] private WheelCollider[] drivenWheels = new WheelCollider[0];
        [SerializeField, Min(0f)] private float throttle;
        [SerializeField, Range(0f, 1f)] private float brake;
        [SerializeField] private float engineRpm = 700f;
        [SerializeField] private int currentGear = 1;
        [SerializeField] private float drivetrainEfficiency = 0.82f;

        private Rigidbody body;

        public float EngineRpm => engineRpm;
        public int CurrentGear => currentGear;
        public float SpeedKph => body == null ? 0f : body.linearVelocity.magnitude * 3.6f;
        public TruckPhysicsProfile Profile => profile;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.mass = Mathf.Max(100f, profile.kerbMassKg);
            body.centerOfMass = new Vector3(0f, -profile.centerOfMassHeightMetres, 0f);
        }

        private void FixedUpdate()
        {
            if (profile == null || !profile.IsValid(out _))
                return;

            UpdateEngineModel();
            ApplyDriveTorque();
        }

        public void SetControls(float throttleInput, float brakeInput)
        {
            throttle = Mathf.Clamp01(throttleInput);
            brake = Mathf.Clamp01(brakeInput);
        }

        public void SetGear(int gear)
        {
            currentGear = Mathf.Clamp(gear, -1, profile.forwardGears);
        }

        public void SetPayload(PayloadMassModel payload)
        {
            if (payload == null || body == null)
                return;

            body.mass = profile.kerbMassKg + payload.MassKg;
            float combinedHeight = payload.CalculateCombinedCenterHeight(
                profile.kerbMassKg, profile.centerOfMassHeightMetres);
            body.centerOfMass = new Vector3(0f, -combinedHeight, 0f);
        }

        private void UpdateEngineModel()
        {
            float speedFactor = Mathf.Clamp01(SpeedKph / 90f);
            float loadFactor = Mathf.Clamp01(throttle * (0.65f + speedFactor * 0.35f));
            float targetRpm = Mathf.Lerp(700f, 2400f, loadFactor);
            engineRpm = Mathf.Lerp(engineRpm, targetRpm, Time.fixedDeltaTime * 2.5f);
        }

        private void ApplyDriveTorque()
        {
            if (drivenWheels == null || drivenWheels.Length == 0)
                return;

            float gearRatio = currentGear <= 0 ? 3.5f : Mathf.Lerp(4.5f, 0.85f,
                (currentGear - 1f) / Mathf.Max(1f, profile.forwardGears - 1f));
            float engineTorque = profile.peakTorqueNm * throttle;
            float wheelTorque = engineTorque * gearRatio * profile.finalDriveRatio *
                                drivetrainEfficiency / drivenWheels.Length;

            foreach (WheelCollider wheel in drivenWheels)
            {
                if (wheel == null)
                    continue;

                wheel.motorTorque = currentGear == 0 ? 0f :
                    (currentGear < 0 ? -wheelTorque : wheelTorque);
                wheel.brakeTorque = brake * 4500f;
            }
        }
    }
}
