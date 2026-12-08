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

        public float MassKg => Mathf.Max(0f, volumeCubicMetres) * Mathf.Max(0f, densityKgPerCubicMetre);
        public float MassTonnes => MassKg / 1000f;
        public Vector3 LocalCenterOfMass => new Vector3(0f, verticalCenterMetres, longitudinalCenterMetres);

        public Vector3 CalculateCombinedCenterOfMass(float truckMassKg, Vector3 truckCenterOfMass)
        {
            float safeTruckMass = Mathf.Max(0f, truckMassKg);
            float totalMass = safeTruckMass + MassKg;
            if (totalMass <= Mathf.Epsilon)
                return truckCenterOfMass;

            return ((truckCenterOfMass * safeTruckMass) + (LocalCenterOfMass * MassKg)) / totalMass;
        }

        public bool FitsCapacity(float maximumPayloadKg) =>
            maximumPayloadKg >= 0f && MassKg <= maximumPayloadKg;

        public bool FitsBodyVolume(float bodyCapacityCubicMetres, float fillFactor = 1f) =>
            bodyCapacityCubicMetres >= 0f && fillFactor > 0f &&
            volumeCubicMetres <= bodyCapacityCubicMetres * fillFactor;
    }
}