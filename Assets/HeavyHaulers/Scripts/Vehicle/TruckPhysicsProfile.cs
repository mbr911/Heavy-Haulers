using System;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [Serializable]
    public struct EngineTorquePoint
    {
        [Min(0f)] public float rpm;
        [Min(0f)] public float torqueNm;
    }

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
        [Min(500f)] public float idleRpm = 650f;
        [Min(600f)] public float peakTorqueRpm = 1400f;
        [Min(700f)] public float redlineRpm = 2600f;
        [Min(1)] public int forwardGears = 5;
        [Min(0.1f)] public float finalDriveRatio = 5.7f;
        [Min(0.1f)] public float reverseGearRatio = 4.0f;
        [Tooltip("Use sourced ratios for production trucks. Empty uses a clearly provisional prototype spread.")]
        public float[] forwardGearRatios = Array.Empty<float>();
        [Tooltip("Optional measured engine torque curve, ordered by ascending RPM. Leave empty until verified data is available.")]
        public EngineTorquePoint[] engineTorqueCurve = Array.Empty<EngineTorquePoint>();

        [Header("Vehicle")]
        [Min(100f)] public float kerbMassKg = 3500f;
        [Min(0f)] public float maxPayloadMassKg = 6000f;
        [Min(0f)] public float bodyCapacityCubicMetres = 6f;
        [Range(0.1f, 1.5f)] public float bodyFillFactor = 1f;
        [Min(0.1f)] public float wheelRadiusMetres = 0.45f;
        [Min(0.1f)] public float wheelbaseMetres = 3.2f;
        [Min(0.1f)] public float trackWidthMetres = 1.8f;
        [Min(0f)] public float centerOfMassHeightMetres = 0.3f;
        [Min(0f)] public float aerodynamicDragCoefficient = 0.8f;
        [Min(0.1f)] public float frontalAreaSquareMetres = 5.5f;

        [Header("Axles")]
        [Min(1)] public int drivenAxles = 1;
        [Min(1)] public int totalAxles = 2;

        public TruckPhysicsProfile Clone()
        {
            TruckPhysicsProfile copy = (TruckPhysicsProfile)MemberwiseClone();
            copy.forwardGearRatios = forwardGearRatios == null ? Array.Empty<float>() : (float[])forwardGearRatios.Clone();
            copy.engineTorqueCurve = engineTorqueCurve == null ? Array.Empty<EngineTorquePoint>() : (EngineTorquePoint[])engineTorqueCurve.Clone();
            return copy;
        }

        public float GrossMassKg => kerbMassKg + maxPayloadMassKg;

        public bool IsValid(out string reason)
        {
            if (string.IsNullOrWhiteSpace(truckId))
            {
                reason = "Truck ID is required.";
                return false;
            }
            if (!IsFinite(ratedPowerHp) || !IsFinite(peakTorqueNm) ||
                ratedPowerHp <= 0f || peakTorqueNm <= 0f)
            {
                reason = "Engine power and torque must be finite and positive.";
                return false;
            }
            if (!IsFinite(kerbMassKg) || !IsFinite(maxPayloadMassKg) ||
                !IsFinite(bodyCapacityCubicMetres) || !IsFinite(bodyFillFactor) ||
                kerbMassKg <= 0f || maxPayloadMassKg < 0f ||
                bodyCapacityCubicMetres < 0f || bodyFillFactor <= 0f)
            {
                reason = "Vehicle and payload masses/capacities must be finite and valid.";
                return false;
            }
            if (forwardGears < 1 || !IsFinite(finalDriveRatio) ||
                !IsFinite(reverseGearRatio) || !IsFinite(wheelRadiusMetres) ||
                finalDriveRatio <= 0f || reverseGearRatio <= 0f || wheelRadiusMetres <= 0f)
            {
                reason = "Gear count, final drive, reverse ratio and wheel radius must be finite and positive.";
                return false;
            }
            if (!IsFinite(engineDisplacementLitres) || !IsFinite(idleRpm) ||
                !IsFinite(peakTorqueRpm) || !IsFinite(redlineRpm) ||
                !IsFinite(wheelbaseMetres) || !IsFinite(trackWidthMetres) ||
                !IsFinite(centerOfMassHeightMetres) || !IsFinite(aerodynamicDragCoefficient) ||
                !IsFinite(frontalAreaSquareMetres) ||
                engineDisplacementLitres <= 0f || idleRpm <= 0f ||
                peakTorqueRpm < idleRpm || redlineRpm <= peakTorqueRpm ||
                wheelbaseMetres <= 0f || trackWidthMetres <= 0f ||
                centerOfMassHeightMetres < 0f || aerodynamicDragCoefficient < 0f ||
                frontalAreaSquareMetres <= 0f)
            {
                reason = "Engine, chassis geometry, centre-of-mass and aerodynamic profile values must be finite and within valid ranges.";
                return false;
            }
            if (totalAxles < 1 || drivenAxles < 1 || drivenAxles > totalAxles)
            {
                reason = "Driven axle count cannot exceed total axle count.";
                return false;
            }
            if (forwardGearRatios != null && forwardGearRatios.Length > 0)
            {
                if (forwardGearRatios.Length != forwardGears)
                {
                    reason = "Forward gear ratio count must match forwardGears.";
                    return false;
                }
                for (int i = 0; i < forwardGearRatios.Length; i++)
                {
                    if (!IsFinite(forwardGearRatios[i]) || forwardGearRatios[i] <= 0f ||
                        (i > 0 && forwardGearRatios[i] >= forwardGearRatios[i - 1]))
                    {
                        reason = "Forward gear ratios must be positive and strictly descending.";
                        return false;
                    }
                }
            }

            if (engineTorqueCurve != null && engineTorqueCurve.Length > 0)
            {
                float previousRpm = -1f;
                for (int i = 0; i < engineTorqueCurve.Length; i++)
                {
                    EngineTorquePoint point = engineTorqueCurve[i];
                    if (!IsFinite(point.rpm) || !IsFinite(point.torqueNm) ||
                        point.rpm < idleRpm || point.rpm > redlineRpm ||
                        point.torqueNm < 0f || point.rpm <= previousRpm)
                    {
                        reason = "Engine torque curve points must have finite, ascending RPM values within idle/redline and non-negative torque.";
                        return false;
                    }
                    previousRpm = point.rpm;
                }
            }

            reason = string.Empty;
            return true;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        public float EvaluateEngineTorqueNm(float rpm)
        {
            if (engineTorqueCurve != null && engineTorqueCurve.Length > 0)
            {
                if (rpm <= engineTorqueCurve[0].rpm)
                    return engineTorqueCurve[0].torqueNm;

                for (int i = 1; i < engineTorqueCurve.Length; i++)
                {
                    EngineTorquePoint upper = engineTorqueCurve[i];
                    EngineTorquePoint lower = engineTorqueCurve[i - 1];
                    if (rpm <= upper.rpm)
                    {
                        float t = Mathf.InverseLerp(lower.rpm, upper.rpm, rpm);
                        return Mathf.Lerp(lower.torqueNm, upper.torqueNm, t);
                    }
                }

                return engineTorqueCurve[engineTorqueCurve.Length - 1].torqueNm;
            }

            // Provisional generic curve; replace with a measured engine curve for production.
            float peakRpm = Mathf.Clamp(peakTorqueRpm, idleRpm, redlineRpm);
            float normalized = rpm <= peakRpm
                ? Mathf.InverseLerp(idleRpm, peakRpm, rpm)
                : 1f - 0.35f * Mathf.InverseLerp(peakRpm, redlineRpm, rpm);
            return peakTorqueNm * Mathf.Clamp01(normalized);
        }

        public bool TryConfigureForwardGears(int gearCount, float[] sourcedRatios, out string reason)
        {
            reason = string.Empty;
            if (gearCount < 1 || gearCount > 16)
            {
                reason = "Forward gear count must be between 1 and 16.";
                return false;
            }

            float[] ratios = sourcedRatios == null ? Array.Empty<float>() : (float[])sourcedRatios.Clone();
            if (ratios.Length != 0)
            {
                if (ratios.Length != gearCount)
                {
                    reason = "Sourced forward ratio count must match the selected gearbox.";
                    return false;
                }
                for (int i = 0; i < ratios.Length; i++)
                {
                    if (!IsFinite(ratios[i]) || ratios[i] <= 0f ||
                        (i > 0 && ratios[i] >= ratios[i - 1]))
                    {
                        reason = "Sourced gearbox ratios must be positive and strictly descending.";
                        return false;
                    }
                }
            }

            forwardGears = gearCount;
            forwardGearRatios = ratios;
            return true;
        }

        public float GetForwardGearRatio(int gear)
        {
            if (gear < 1 || gear > forwardGears)
                return 0f;
            if (forwardGearRatios != null && forwardGearRatios.Length == forwardGears)
                return forwardGearRatios[gear - 1];

            // Provisional prototype ratios only; replace with sourced gearbox data per truck.
            return Mathf.Lerp(4.5f, 0.85f, (gear - 1f) / Mathf.Max(1f, forwardGears - 1f));
        }
    }
}