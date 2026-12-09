using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class ContractDeliveryZone : MonoBehaviour
    {
        [SerializeField] private CompanyContractBoard contractBoard;
        [SerializeField] private string deliverySiteId;

        private readonly Dictionary<TruckVehicleController, int> trucksInZone =
            new Dictionary<TruckVehicleController, int>();

        private void Awake()
        {
            Collider zoneCollider = GetComponent<Collider>();
            if (zoneCollider != null)
                zoneCollider.isTrigger = true;
        }

        private void Reset()
        {
            Collider zoneCollider = GetComponent<Collider>();
            if (zoneCollider != null)
                zoneCollider.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            TruckVehicleController truck = GetTruck(other);
            if (truck == null)
                return;

            trucksInZone.TryGetValue(truck, out int count);
            trucksInZone[truck] = count + 1;
            RegisterAndTryComplete(truck);
        }

        private void OnTriggerStay(Collider other)
        {
            TruckVehicleController truck = GetTruck(other);
            if (truck != null)
                RegisterAndTryComplete(truck);
        }

        private void OnTriggerExit(Collider other)
        {
            TruckVehicleController truck = GetTruck(other);
            if (truck == null || !trucksInZone.TryGetValue(truck, out int count))
                return;

            if (count <= 1)
            {
                trucksInZone.Remove(truck);
                if (contractBoard != null)
                    contractBoard.UnregisterTruckAtDeliverySite(truck);
            }
            else
            {
                trucksInZone[truck] = count - 1;
            }
        }

        private void OnDisable()
        {
            if (contractBoard != null)
            {
                foreach (TruckVehicleController truck in trucksInZone.Keys)
                    contractBoard.UnregisterTruckAtDeliverySite(truck);
            }
            trucksInZone.Clear();
        }

        private void RegisterAndTryComplete(TruckVehicleController truck)
        {
            if (contractBoard == null || string.IsNullOrWhiteSpace(deliverySiteId))
                return;

            if (!contractBoard.RegisterTruckAtDeliverySite(truck, deliverySiteId, out _))
                return;

            if (truck.SpeedKph <= 0.5f)
                contractBoard.TryCompleteDelivery(truck, deliverySiteId, out _);
        }

        private static TruckVehicleController GetTruck(Collider other)
        {
            return other == null ? null : other.GetComponentInParent<TruckVehicleController>();
        }
    }
}