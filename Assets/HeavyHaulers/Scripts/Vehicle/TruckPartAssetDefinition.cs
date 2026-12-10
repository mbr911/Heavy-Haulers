using System;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [CreateAssetMenu(menuName = "Heavy Haulers/Workshop/Part Asset Definition", fileName = "PartAsset_")]
    public sealed class TruckPartAssetDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string partId;
        public string displayName;
        public TruckPartCategory category;
        [TextArea] public string description;

        [Header("Truck-specific applicability")]
        public string truckId;
        public string slotId;
        public string mountingInterfaceId;
        public string visualMountPath;
        public string[] requiredPartIds = Array.Empty<string>();
        public string[] incompatiblePartIds = Array.Empty<string>();
        public TruckPartFitmentRecord[] fitmentRecords = Array.Empty<TruckPartFitmentRecord>();

        [Header("Visual asset and evidence")]
        public GameObject visualPrefab;
        public TruckPartVisualFidelity visualFidelity = TruckPartVisualFidelity.GameplayPrototype;
        [TextArea] public string sourceReference;
        [TextArea] public string evidenceSummary;
        public Vector3 measuredEnvelopeMetres;

        [Header("Android authoring targets (guidance, not hard platform limits)")]
        [Min(0)] public int lod0TriangleTarget = 12000;
        [Min(0)] public int lod1TriangleTarget = 5000;
        [Min(0)] public int lod2TriangleTarget = 1500;
        [Min(1)] public int materialSlotTarget = 2;
        public bool requiresLodGroup = true;

        public bool ValidateForProduction(out string error)
        {
            if (string.IsNullOrWhiteSpace(partId) || string.IsNullOrWhiteSpace(displayName) ||
                string.IsNullOrWhiteSpace(truckId) || string.IsNullOrWhiteSpace(slotId))
            {
                error = "Part ID, display name, truck ID and slot ID are required.";
                return false;
            }

            if (visualFidelity != TruckPartVisualFidelity.GameplayPrototype)
            {
                if (visualPrefab == null)
                {
                    error = "Reference-based and manufacturer-verified parts require a real visual prefab.";
                    return false;
                }
                if (string.IsNullOrWhiteSpace(sourceReference))
                {
                    error = "Reference-based and manufacturer-verified parts require a traceable source reference.";
                    return false;
                }
                if (!HasPositiveDimensions(measuredEnvelopeMetres))
                {
                    error = "Production parts require measured envelope dimensions in metres.";
                    return false;
                }
            }

            if (fitmentRecords == null || fitmentRecords.Length == 0)
            {
                error = "A truck-specific engineering fitment record is required.";
                return false;
            }

            bool matchedTruck = false;
            for (int i = 0; i < fitmentRecords.Length; i++)
            {
                TruckPartFitmentRecord record = fitmentRecords[i];
                if (record == null || !string.Equals(record.truckId, truckId, StringComparison.OrdinalIgnoreCase))
                    continue;
                matchedTruck = true;
                if (!TruckPartFitmentCompatibility.IsCompatible(record, out error))
                    return false;
            }

            if (!matchedTruck)
            {
                error = "No fitment record matches the definition's truck ID.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        private static bool HasPositiveDimensions(Vector3 value) =>
            IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z) &&
            value.x > 0f && value.y > 0f && value.z > 0f;

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
