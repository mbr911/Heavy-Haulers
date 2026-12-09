using System;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    public enum TruckAxleRole
    {
        Steering,
        Driven,
        SteeringAndDriven,
        FreeRolling,
        Lift
    }

    /// <summary>
    /// Explicit WheelCollider membership and suspension tuning for one physical axle.
    /// Use one WheelCollider per wheel end; dual tyres are represented by one wheel-end collider.
    /// </summary>
    [Serializable]
    public sealed class TruckAxlePhysicsGroup
    {
        [Tooltip("Stable axle identifier, for example front, rear-front, or rear-rear.")]
        public string axleId = "axle";
        public TruckAxleRole role = TruckAxleRole.FreeRolling;
        [Tooltip("When enabled, assigns this axle to the front pneumatic/hydraulic brake circuit.")]
        public bool hasExplicitBrakeCircuit;
        public bool usesFrontBrakeCircuit;
        public WheelCollider[] wheelColliders = Array.Empty<WheelCollider>();

        [Min(0.02f)]
        [Tooltip("Target static suspension deflection for this axle, in metres.")]
        public float targetStaticDeflectionMetres = 0.12f;

        [Min(0.1f)]
        [Tooltip("Per-axle spring rate multiplier applied after Unity calculates sprung mass.")]
        public float springRateMultiplier = 1f;

        [Range(0.1f, 2f)]
        [Tooltip("Suspension damping ratio for this axle.")]
        public float dampingRatio = 0.7f;

        public bool IsDriven =>
            role == TruckAxleRole.Driven || role == TruckAxleRole.SteeringAndDriven;

        public bool IsSteerable =>
            role == TruckAxleRole.Steering || role == TruckAxleRole.SteeringAndDriven;

        public float TotalSprungMassKg
        {
            get
            {
                float total = 0f;
                if (wheelColliders == null)
                    return total;

                foreach (WheelCollider wheel in wheelColliders)
                {
                    if (wheel != null)
                        total += Mathf.Max(0f, wheel.sprungMass);
                }

                return total;
            }
        }
    }
}
