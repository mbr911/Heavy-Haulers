using System.Collections.Generic;
using HeavyHaulers.World;
using UnityEngine;
using HeavyHaulers.Audio;

namespace HeavyHaulers.Vehicle
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class ContractDeliveryZone : MonoBehaviour
    {
        [SerializeField] private CompanyContractBoard contractBoard;
        [SerializeField] private string deliverySiteId;
        [SerializeField] private WorldWorkSiteIdentity workSiteIdentity;
        [Header("Delivery audio")]
        [SerializeField] private AudioSource deliveryAudioSource;
        [SerializeField] private AudioClip deliveryCompleteClip;
        private readonly HashSet<TruckVehicleController> completedTrucks = new HashSet<TruckVehicleController>();

        public WorldWorkSiteIdentity WorkSiteIdentity => workSiteIdentity != null ? workSiteIdentity : GetComponentInParent<WorldWorkSiteIdentity>();
        public string DeliverySiteId => WorkSiteIdentity != null ? WorkSiteIdentity.SiteId : deliverySiteId;
        public CompanyContractBoard ContractBoard => contractBoard != null ? contractBoard :
            (GetComponentInParent<CompanyContractBoard>() != null ? GetComponentInParent<CompanyContractBoard>() : CompanyCareerRuntimeServices.ContractBoard);

        public void ConfigureContractBoard(CompanyContractBoard board)
        {
            contractBoard = board;
        }

        private readonly Dictionary<TruckVehicleController, int> trucksInZone =
            new Dictionary<TruckVehicleController, int>();

        private void OnEnable()
        {
            CompanyCareerRuntimeServices.ServicesChanged -= HandleCareerServicesChanged;
            CompanyCareerRuntimeServices.ServicesChanged += HandleCareerServicesChanged;
            if (contractBoard == null)
                contractBoard = CompanyCareerRuntimeServices.ContractBoard;
        }

        private void HandleCareerServicesChanged()
        {
            CompanyContractBoard currentBoard = CompanyCareerRuntimeServices.ContractBoard;
            if (contractBoard != currentBoard)
                contractBoard = currentBoard;
        }

        private void Awake()
        {
            if (contractBoard == null)
                contractBoard = GetComponentInParent<CompanyContractBoard>();
            if (workSiteIdentity == null)
                workSiteIdentity = GetComponentInParent<WorldWorkSiteIdentity>();
            if (workSiteIdentity != null)
                deliverySiteId = workSiteIdentity.SiteId;

            if (deliveryAudioSource == null)
                deliveryAudioSource = GetComponent<AudioSource>();
            if (deliveryAudioSource == null)
                deliveryAudioSource = gameObject.AddComponent<AudioSource>();
            deliveryAudioSource.playOnAwake = false;
            deliveryAudioSource.spatialBlend = 0.85f;
            deliveryAudioSource.rolloffMode = AudioRolloffMode.Logarithmic;
            deliveryAudioSource.minDistance = 5f;
            deliveryAudioSource.maxDistance = 55f;

            Collider zoneCollider = GetComponent<Collider>();
            if (zoneCollider != null)
                zoneCollider.isTrigger = true;
        }

        private void Reset()
        {
            if (contractBoard == null)
                contractBoard = GetComponentInParent<CompanyContractBoard>();
            if (workSiteIdentity == null)
                workSiteIdentity = GetComponentInParent<WorldWorkSiteIdentity>();
            if (workSiteIdentity != null)
                deliverySiteId = workSiteIdentity.SiteId;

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
                completedTrucks.Remove(truck);
            }
            else
            {
                trucksInZone[truck] = count - 1;
            }
        }

        private void OnDisable()
        {
            CompanyCareerRuntimeServices.ServicesChanged -= HandleCareerServicesChanged;
            if (contractBoard != null)
            {
                foreach (TruckVehicleController truck in trucksInZone.Keys)
                    contractBoard.UnregisterTruckAtDeliverySite(truck);
            }
            trucksInZone.Clear();
            completedTrucks.Clear();
        }

        private void RegisterAndTryComplete(TruckVehicleController truck)
        {
            WorldWorkSiteIdentity identity = WorkSiteIdentity;
            string siteId = identity != null ? identity.SiteId : null;
            if (contractBoard == null || identity == null ||
                !identity.AcceptsContractDeliveries || string.IsNullOrWhiteSpace(siteId))
                return;

            if (!contractBoard.RegisterTruckAtDeliverySite(truck, siteId, out _))
                return;

            if (truck.SpeedKph <= 0.5f && !completedTrucks.Contains(truck) &&
                contractBoard.TryCompleteDelivery(truck, siteId, out _))
            {
                completedTrucks.Add(truck);
                if (deliveryCompleteClip != null && deliveryAudioSource != null)
                    deliveryAudioSource.PlayOneShot(deliveryCompleteClip,
                        0.9f * AudioCategoryPreferences.GetVolume(AudioCategory.Effects));
            }
        }

        private static TruckVehicleController GetTruck(Collider other)
        {
            return other == null ? null : other.GetComponentInParent<TruckVehicleController>();
        }
    }
}