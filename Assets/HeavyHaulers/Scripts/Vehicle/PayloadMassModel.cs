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

        public Vector3 LocalCenterOfMass => new Vector3(0f, verticalCenterMetres, longitudinalCenterMetres);

        public Vector3 CalculateCombinedCenterOfMass(float truckMassKg, Vector3 truckCenterOfMass)
        {
            float totalMass = truckMassKg + MassKg;
            if (totalMass <= Mathf.Epsilon)
                return truckCenterOfMass;

            return ((truckCenterOfMass * truckMassKg) + (LocalCenterOfMass * MassKg)) / totalMass;
        }

        public bool FitsCapacity(float maximumPayloadKg) => MassKg <= maximumPayloadKg;
    }
}
