using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [System.Serializable]
    public sealed class PayloadMassModel
    {
        [Min(0f)] public float volumeCubicMetres;
        [Min(0f)] public float densityKgPerCubicMetre;
        [Tooltip("Signed local Z offset from the truck Rigidbody origin. Positive is forward.")]
        public float longitudinalCenterMetres;
        [Tooltip("Signed local Y offset from the truck Rigidbody origin. Positive is above origin.")]
        public float verticalCenterMetres = 0.5f;
        public PayloadMaterialType materialType;
        public bool hasMaterialType;

        public float MassKg
        {
            get
            {
                if (!IsFinite(volumeCubicMetres) || !IsFinite(densityKgPerCubicMetre) ||
                    volumeCubicMetres <= 0f || densityKgPerCubicMetre <= 0f)
                    return 0f;

                return volumeCubicMetres * densityKgPerCubicMetre;
            }
        }

        public float MassTonnes => MassKg / 1000f;
        public Vector3 LocalCenterOfMass => new Vector3(0f, verticalCenterMetres, longitudinalCenterMetres);

        public static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        public bool HasValidPhysicalValues =>
            IsFinite(volumeCubicMetres) && volumeCubicMetres >= 0f &&
            IsFinite(densityKgPerCubicMetre) && densityKgPerCubicMetre >= 0f &&
            IsFinite(verticalCenterMetres) && IsFinite(longitudinalCenterMetres) &&
            (volumeCubicMetres <= Mathf.Epsilon || densityKgPerCubicMetre > 0f) &&
            (volumeCubicMetres <= Mathf.Epsilon || IsFinite(volumeCubicMetres * densityKgPerCubicMetre));

        public Vector3 CalculateCombinedCenterOfMass(float truckMassKg, Vector3 truckCenterOfMass)
        {
            if (!HasValidPhysicalValues || !IsFinite(truckMassKg) || truckMassKg < 0f)
                return truckCenterOfMass;

            float safeTruckMass = truckMassKg;
            float payloadMass = MassKg;
            float totalMass = safeTruckMass + payloadMass;
            if (totalMass <= Mathf.Epsilon || !IsFinite(totalMass))
                return truckCenterOfMass;

            return ((truckCenterOfMass * safeTruckMass) + (LocalCenterOfMass * payloadMass)) / totalMass;
        }

        public bool FitsCapacity(float maximumPayloadKg) =>
            HasValidPhysicalValues && IsFinite(maximumPayloadKg) &&
            maximumPayloadKg >= 0f && MassKg <= maximumPayloadKg;

        public bool FitsBodyVolume(float bodyCapacityCubicMetres, float fillFactor = 1f) =>
            HasValidPhysicalValues && IsFinite(bodyCapacityCubicMetres) &&
            IsFinite(fillFactor) && bodyCapacityCubicMetres >= 0f && fillFactor > 0f &&
            volumeCubicMetres <= bodyCapacityCubicMetres * fillFactor;
    }
}