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
        public string requiredAdapterPartId;
        [TextArea] public string fabricationDescription;
        [TextArea] public string evidenceSummary;

        [Header("Tyre fitment (when applicable)")]
        public bool isTyreFitment;
        public string tyreSize;
        public string requiredTyreSize;
        public string wheelRimSizeId;
        public string requiredWheelRimSizeId;
        public int tyreLoadIndex;
        public int minimumTyreLoadIndex;
        public float tyreMaximumSpeedKph;
        public float minimumTyreSpeedKph;
        public float tyreStaticLoadedRadiusMetres;
        public float tyreOverallDiameterMetres;
        public float maximumTyreOverallDiameterMetres;
        public float tyreSectionWidthMetres;
        public float maximumTyreSectionWidthMetres;
        public float tyreNominalPressureKpa;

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

            if (record.isTyreFitment)
                return ValidateTyreFitment(record, out reason);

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
                    string.IsNullOrWhiteSpace(record.requiredAdapterPartId) ||
                    string.IsNullOrWhiteSpace(record.fabricationDescription))
                {
                    reason = "A defined workshop adapter part and fabrication procedure are required.";
                    return false;
                }

                reason = "Compatible after the specified adapter/fabrication work.";
                return true;
            }

            reason = "Unsupported fitment classification.";
            return false;
        }

        private static bool ValidateTyreFitment(TruckPartFitmentRecord record, out string reason)
        {
            if (record.fitmentType != TruckPartFitmentType.DirectBoltOn)
            {
                reason = "Tyre fitment must be classified as a verified direct fit.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(record.tyreSize) ||
                string.IsNullOrWhiteSpace(record.requiredTyreSize) ||
                !string.Equals(record.tyreSize, record.requiredTyreSize, StringComparison.OrdinalIgnoreCase))
            {
                reason = "Tyre size does not match the truck's verified tyre size.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(record.wheelRimSizeId) ||
                string.IsNullOrWhiteSpace(record.requiredWheelRimSizeId) ||
                !string.Equals(record.wheelRimSizeId, record.requiredWheelRimSizeId, StringComparison.OrdinalIgnoreCase))
            {
                reason = "Tyre bead/rim interface does not match the truck's verified wheel.";
                return false;
            }

            if (record.tyreLoadIndex < record.minimumTyreLoadIndex ||
                record.minimumTyreLoadIndex <= 0 ||
                record.tyreMaximumSpeedKph < record.minimumTyreSpeedKph ||
                record.minimumTyreSpeedKph <= 0f)
            {
                reason = "Tyre load or speed rating is below the truck's verified minimum.";
                return false;
            }

            if (!IsFinite(record.tyreNominalPressureKpa) ||
                record.tyreNominalPressureKpa <= 0f ||
                !IsFinite(record.tyreOverallDiameterMetres) ||
                !IsFinite(record.maximumTyreOverallDiameterMetres) ||
                !IsFinite(record.tyreSectionWidthMetres) ||
                !IsFinite(record.maximumTyreSectionWidthMetres) ||
                record.tyreOverallDiameterMetres <= 0f ||
                record.maximumTyreOverallDiameterMetres <= 0f ||
                record.tyreSectionWidthMetres <= 0f ||
                record.maximumTyreSectionWidthMetres <= 0f ||
                record.tyreOverallDiameterMetres > record.maximumTyreOverallDiameterMetres ||
                record.tyreSectionWidthMetres > record.maximumTyreSectionWidthMetres)
            {
                reason = "Tyre overall diameter, section width and nominal pressure must fit the verified tyre envelope.";
                return false;
            }

            if (!IsFinite(record.tyreStaticLoadedRadiusMetres) ||
                record.tyreStaticLoadedRadiusMetres < 0f)
            {
                reason = "Static loaded radius must be a valid measured value when supplied.";
                return false;
            }

            reason = "Verified tyre size, wheel interface, load index and speed rating match.";
            if (!string.IsNullOrWhiteSpace(record.evidenceSummary))
                reason += " " + record.evidenceSummary;
            return true;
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