using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class ContractDeliveryZone : MonoBehaviour
    {
        [SerializeField] private CompanyContractBoard contractBoard;

        private void Reset()
        {
            Collider zoneCollider = GetComponent<Collider>();
            if (zoneCollider != null)
                zoneCollider.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (contractBoard == null || other == null)
                return;

            TruckVehicleController truck = other.GetComponentInParent<TruckVehicleController>();
            if (truck == null)
                return;

            if (!contractBoard.TryCompleteDelivery(truck, out string error) &&
                contractBoard.HasActiveContract)
                Debug.Log("[ContractDelivery] " + error, this);
        }
    }
}