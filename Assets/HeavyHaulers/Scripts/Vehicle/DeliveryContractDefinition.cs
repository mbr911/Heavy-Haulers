using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [CreateAssetMenu(menuName = "Heavy Haulers/Contracts/Delivery Contract", fileName = "DeliveryContract")]
    public sealed class DeliveryContractDefinition : ScriptableObject
    {
        [SerializeField] private string contractId;
        [SerializeField] private string displayName;
        [SerializeField] private string deliverySiteId;
        [SerializeField, TextArea(2, 5)] private string description;
        [SerializeField] private PayloadMaterialType requiredMaterial;
        [SerializeField, Min(0.01f)] private float requiredVolumeCubicMetres = 1f;
        [SerializeField, Min(0)] private long rewardFunds;

        public string ContractId => contractId;
        public string DisplayName => displayName;
        public string DeliverySiteId => deliverySiteId;
        public string Description => description;
        public PayloadMaterialType RequiredMaterial => requiredMaterial;
        public float RequiredVolumeCubicMetres => requiredVolumeCubicMetres;
        public long RewardFunds => rewardFunds;

        public bool Validate(out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(contractId) || contractId != contractId.Trim())
                error = "Contract ID is required and cannot contain surrounding whitespace.";
            else if (string.IsNullOrWhiteSpace(displayName))
                error = "Contract display name is required.";
            else if (string.IsNullOrWhiteSpace(deliverySiteId) || deliverySiteId != deliverySiteId.Trim())
                error = "A delivery site ID is required and cannot contain surrounding whitespace.";
            else if (!PayloadMassModel.IsFinite(requiredVolumeCubicMetres) || requiredVolumeCubicMetres <= 0f)
                error = "Required delivery volume must be finite and greater than zero.";
            else if (rewardFunds < 0L)
                error = "Contract reward cannot be negative.";
            return string.IsNullOrEmpty(error);
        }
    }
}