using System;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [Serializable]
    public sealed class TruckPhysicsProfile
    {
        [Header("Identity")]
        public string truckId;
        public string displayName;

        [Header("Powertrain")]
        [Min(1f)] public float engineDisplacementLitres = 6.0f;
        [Min(0f)] public float ratedPowerHp = 100f;
        [Min(0f)] public float peakTorqueNm = 400f;
        [Min(1)] public int forwardGears = 5;
        [Min(0.1f)] public float finalDriveRatio = 5.7f;

        [Header("Vehicle")]
        [Min(100f)] public float kerbMassKg = 3500f;
        [Min(0f)] public float maxPayloadMassKg = 6000f;
        [Min(0.1f)] public float wheelRadiusMetres = 0.45f;
        [Min(0.1f)] public float wheelbaseMetres = 3.2f;
        [Min(0.1f)] public float trackWidthMetres = 1.8f;
        [Min(0f)] public float centerOfMassHeightMetres = 0.3f;

        [Header("Axles")]
        [Min(1)] public int drivenAxles = 1;
        [Min(1)] public int totalAxles = 2;

        public float GrossMassKg => kerbMassKg + maxPayloadMassKg;

        public bool IsValid(out string reason)
        {
            if (string.IsNullOrWhiteSpace(truckId))
            {
                reason = "Truck ID is required.";
                return false;
            }

            if (ratedPowerHp <= 0f || peakTorqueNm <= 0f)
            {
                reason = "Engine power and torque must be positive.";
                return false;
            }

            if (drivenAxles > totalAxles)
            {
                reason = "Driven axle count cannot exceed total axle count.";
                return false;
            }

            reason = string.Empty;
            return true;
        }
    }
}
