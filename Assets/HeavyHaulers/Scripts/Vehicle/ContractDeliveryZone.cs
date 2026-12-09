using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class ContractDeliveryZone : MonoBehaviour
    {
        [SerializeField] private CompanyContractBoard contractBoard;
        [SerializeField] private string deliverySiteId;

        private void Reset()
        {
            Collider zoneCollider = GetComponent<Collider>();
            if (zoneCollider != null)
                zoneCollider.isTrigger = true;
        }

        private void OnTriggerStay(Collider other)
        {
            TryProcessTruck(other);
        }

        private void OnTriggerEnter(Collider other)
        {
            TryProcessTruck(other);
        }

        private void TryProcessTruck(Collider other)
        {
            if (contractBoard == null || other == null || !contractBoard.HasActiveContract)
                return;

            TruckVehicleController truck = other.GetComponentInParent<TruckVehicleController>();
            if (truck == null)
                return;

            // Retry while the truck remains inside the zone so stopping after entry still completes delivery.
            if (truck.SpeedKph <= 0.5f)
                contractBoard.TryCompleteDelivery(truck, deliverySiteId, out _);
        }
    }
}