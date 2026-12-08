using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [System.Serializable]
    public sealed class PayloadMassModel
    {
        [Min(0f)] public float volumeCubicMetres;
        [Min(0f)] public float densityKgPerCubicMetre;
        [Min(0f)] public float longitudinalCenterMetres;
        [Min(0f)] public float verticalCenterMetres = 0.5f;

        public float MassKg => volumeCubicMetres * densityKgPerCubicMetre;
        public float MassTonnes => MassKg / 1000f;

        public float CalculateCombinedCenterHeight(float truckMassKg, float truckCenterHeightMetres)
        {
            float totalMass = truckMassKg + MassKg;
            if (totalMass <= Mathf.Epsilon)
                return truckCenterHeightMetres;

            return ((truckMassKg * truckCenterHeightMetres) + (MassKg * verticalCenterMetres)) / totalMass;
        }

        public bool FitsCapacity(float maximumPayloadKg) => MassKg <= maximumPayloadKg;
    }
}
