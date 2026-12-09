using System;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    public enum TruckPartFitmentType
    {
        Unverified,
        DirectBoltOn,
        RequiresFabrication,
        Incompatible
    }

    [Serializable]
    public sealed class TruckPartFitmentRecord
    {
        public string truckId;
        public TruckPartFitmentType fitmentType;
        public string partMountingInterfaceId;
        public string truckMountingInterfaceId;
        public string fabricationAdapterId;
        [TextArea] public string fabricationDescription;

        [Header("Measured part envelope (metres)")]
        public Vector3 partEnvelopeMetres;

        [Header("Verified available installation envelope (metres)")]
        public Vector3 availableEnvelopeMetres;
    }

    public static class TruckPartFitmentCompatibility
    {
        private const float DimensionToleranceMetres = 0.005f;

        public static bool IsCompatible(TruckPartFitmentRecord record, out string reason)
        {
            reason = string.Empty;
            if (record == null || string.IsNullOrWhiteSpace(record.truckId))
            {
                reason = "The engineering fitment record is incomplete.";
                return false;
            }

            if (record.fitmentType == TruckPartFitmentType.Incompatible)
            {
                reason = "This part is physically incompatible with the selected truck.";
                return false;
            }

            if (record.fitmentType == TruckPartFitmentType.Unverified)
            {
                reason = "Fitment is unverified. Measured dimensions and mounting-interface evidence are required.";
                return false;
            }

            if (!HasPositiveDimensions(record.partEnvelopeMetres) ||
                !HasPositiveDimensions(record.availableEnvelopeMetres))
            {
                reason = "Measured part and installation-envelope dimensions are required.";
                return false;
            }

            if (!Fits(record.partEnvelopeMetres, record.availableEnvelopeMetres))
            {
                reason = "The part exceeds the verified installation envelope.";
                return false;
            }

            if (record.fitmentType == TruckPartFitmentType.DirectBoltOn)
            {
                if (string.IsNullOrWhiteSpace(record.partMountingInterfaceId) ||
                    string.IsNullOrWhiteSpace(record.truckMountingInterfaceId) ||
                    !string.Equals(record.partMountingInterfaceId, record.truckMountingInterfaceId, StringComparison.OrdinalIgnoreCase))
                {
                    reason = "Direct-fit mounting interfaces do not match.";
                    return false;
                }

                reason = "Verified direct-fit installation.";
                return true;
            }

            if (record.fitmentType == TruckPartFitmentType.RequiresFabrication)
            {
                if (string.IsNullOrWhiteSpace(record.fabricationAdapterId) ||
                    string.IsNullOrWhiteSpace(record.fabricationDescription))
                {
                    reason = "A defined adapter and fabrication procedure are required.";
                    return false;
                }

                reason = "Compatible after the specified adapter/fabrication work.";
                return true;
            }

            reason = "Unsupported fitment classification.";
            return false;
        }

        private static bool HasPositiveDimensions(Vector3 value) =>
            IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z) &&
            value.x > 0f && value.y > 0f && value.z > 0f;

        private static bool Fits(Vector3 part, Vector3 available)
        {
            float[] p = { part.x, part.y, part.z };
            float[] a = { available.x, available.y, available.z };
            Array.Sort(p);
            Array.Sort(a);
            return p[0] <= a[0] + DimensionToleranceMetres &&
                   p[1] <= a[1] + DimensionToleranceMetres &&
                   p[2] <= a[2] + DimensionToleranceMetres;
        }

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}