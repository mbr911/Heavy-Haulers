using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    public enum PayloadMaterialType
    {
        Sand,
        Concrete,
        CrushedAggregate,
        MudMortar
    }

    [CreateAssetMenu(menuName = "Heavy Haulers/Payload Material", fileName = "PayloadMaterial")]
    public sealed class PayloadMaterialDefinition : ScriptableObject
    {
        [SerializeField] private PayloadMaterialType materialType;
        [SerializeField, Min(1f)] private float bulkDensityKgPerCubicMetre = 1600f;
        [SerializeField, Min(0f)] private float visualScale = 1f;

        public PayloadMaterialType MaterialType => materialType;
        public float BulkDensityKgPerCubicMetre => bulkDensityKgPerCubicMetre;
        public float VisualScale => visualScale;

        public PayloadMassModel CreatePayload(float volumeCubicMetres)
        {
            return new PayloadMassModel
            {
                volumeCubicMetres = Mathf.Max(0f, volumeCubicMetres),
                densityKgPerCubicMetre = bulkDensityKgPerCubicMetre,
                materialType = materialType,
                hasMaterialType = true
            };
        }
    }
}