using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Wheel-end anti-lock pressure modulation foundation. Requires per-vehicle
    /// sensor/ECU calibration before it can represent a specific ABS/EBS installation.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckAbsController : MonoBehaviour
    {
        private sealed class WheelState
        {
            public float pressureFactor = 1f;
            public bool active;
        }

        [SerializeField] private bool systemEnabled = true;
        [SerializeField, Min(0f)] private float minimumControlSpeedMps = 3f;
        [SerializeField, Range(0.05f, 0.6f)] private float activationSlip = 0.22f;
        [SerializeField, Range(0.01f, 0.5f)] private float releaseSlip = 0.12f;
        [SerializeField, Min(0.1f)] private float pressureDumpRatePerSecond = 8f;
        [SerializeField, Min(0.1f)] private float pressureBuildRatePerSecond = 2.5f;
        [SerializeField, Range(0f, 1f)] private float minimumModulationFactor = 0.08f;

        private readonly Dictionary<WheelCollider, WheelState> wheelStates =
            new Dictionary<WheelCollider, WheelState>();

        private void Awake()
        {
            minimumControlSpeedMps = IsFinite(minimumControlSpeedMps) ? Mathf.Max(0f, minimumControlSpeedMps) : 3f;
            activationSlip = Mathf.Clamp(IsFinite(activationSlip) ? activationSlip : 0.22f, 0.05f, 0.6f);
            releaseSlip = Mathf.Clamp(IsFinite(releaseSlip) ? releaseSlip : 0.12f, 0.01f, activationSlip);
            pressureDumpRatePerSecond = IsFinite(pressureDumpRatePerSecond) ? Mathf.Max(0.1f, pressureDumpRatePerSecond) : 8f;
            pressureBuildRatePerSecond = IsFinite(pressureBuildRatePerSecond) ? Mathf.Max(0.1f, pressureBuildRatePerSecond) : 2.5f;
            minimumModulationFactor = Mathf.Clamp01(IsFinite(minimumModulationFactor) ? minimumModulationFactor : 0.08f);
        }

        public bool SystemEnabled { get => systemEnabled; set => systemEnabled = value; }
        public bool IsModulating(WheelCollider wheel) =>
            wheel != null && wheelStates.TryGetValue(wheel, out WheelState state) && state.active;

        public float ModulateBrakeTorque(
            WheelCollider wheel,
            float requestedTorque,
            float vehicleLongitudinalSpeedMps,
            float deltaTime)
        {
            if (!IsFinite(requestedTorque))
            {
                ResetWheel(wheel, deltaTime);
                return 0f;
            }

            if (!systemEnabled || wheel == null || requestedTorque <= 0f ||
                !IsFinite(vehicleLongitudinalSpeedMps) ||
                Mathf.Abs(vehicleLongitudinalSpeedMps) < minimumControlSpeedMps ||
                !IsFinite(deltaTime) || deltaTime <= 0f)
            {
                ResetWheel(wheel, deltaTime);
                return Mathf.Max(0f, requestedTorque);
            }

            if (!wheelStates.TryGetValue(wheel, out WheelState state))
            {
                state = new WheelState();
                wheelStates.Add(wheel, state);
            }

            float wheelSpeedMps = wheel.rpm * (2f * Mathf.PI / 60f) * Mathf.Max(0.01f, wheel.radius);
            float referenceSpeed = Mathf.Abs(vehicleLongitudinalSpeedMps);
            float slipRatio = Mathf.Clamp01((referenceSpeed - Mathf.Abs(wheelSpeedMps)) /
                Mathf.Max(referenceSpeed, 0.5f));

            if (slipRatio >= activationSlip)
            {
                state.active = true;
                state.pressureFactor = Mathf.MoveTowards(state.pressureFactor,
                    minimumModulationFactor, pressureDumpRatePerSecond * deltaTime);
            }
            else if (slipRatio <= releaseSlip)
            {
                state.pressureFactor = Mathf.MoveTowards(state.pressureFactor, 1f,
                    pressureBuildRatePerSecond * deltaTime);
                if (state.pressureFactor >= 0.999f)
                    state.active = false;
            }

            return requestedTorque * state.pressureFactor;
        }

        public void ResetAll()
        {
            foreach (WheelState state in wheelStates.Values)
            {
                state.pressureFactor = 1f;
                state.active = false;
            }
        }

        private void ResetWheel(WheelCollider wheel, float deltaTime)
        {
            if (wheel == null || !wheelStates.TryGetValue(wheel, out WheelState state)) return;
            float dt = IsFinite(deltaTime) ? Mathf.Max(0f, deltaTime) : 0f;
            state.pressureFactor = Mathf.MoveTowards(state.pressureFactor, 1f,
                pressureBuildRatePerSecond * dt);
            if (state.pressureFactor >= 0.999f) state.active = false;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}