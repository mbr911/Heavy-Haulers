using System;
using HeavyHaulers.Vehicle;
using UnityEngine;

namespace HeavyHaulers.World
{
    /// <summary>
    /// Exposes persistent delivered-material totals for a physical construction work site.
    /// Construction visuals can subscribe to ProgressChanged without owning delivery accounting.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorkSiteConstructionProgress : MonoBehaviour
    {
        [SerializeField] private WorldWorkSiteIdentity siteIdentity;
        [SerializeField] private CompanySaveSystem companySave;

        public event Action<PayloadMaterialType, float, int> ProgressChanged;

        public string SiteId => siteIdentity == null ? string.Empty : siteIdentity.SiteId;
        public bool IsReady => siteIdentity != null && siteIdentity.Validate(out _) &&
            siteIdentity.AcceptsContractDeliveries && companySave != null && companySave.IsInitialized;

        public float TotalDeliveredVolumeCubicMetres
        {
            get
            {
                if (!IsReady) return 0f;
                float total = 0f;
                for (int i = 0; i < companySave.WorkSiteMaterialDeliveries.Count; i++)
                {
                    WorkSiteMaterialDeliverySaveData delivery = companySave.WorkSiteMaterialDeliveries[i];
                    if (delivery != null && string.Equals(delivery.siteId, SiteId, StringComparison.OrdinalIgnoreCase))
                        total += delivery.deliveredVolumeCubicMetres;
                }
                return total;
            }
        }

        public int CompletedDeliveryCount
        {
            get
            {
                if (!IsReady) return 0;
                int total = 0;
                for (int i = 0; i < companySave.WorkSiteMaterialDeliveries.Count; i++)
                {
                    WorkSiteMaterialDeliverySaveData delivery = companySave.WorkSiteMaterialDeliveries[i];
                    if (delivery != null && string.Equals(delivery.siteId, SiteId, StringComparison.OrdinalIgnoreCase))
                        total += delivery.completedDeliveryCount;
                }
                return total;
            }
        }

        private void Awake()
        {
            if (siteIdentity == null)
                siteIdentity = GetComponentInParent<WorldWorkSiteIdentity>();
        }

        private void OnEnable()
        {
            CompanyCareerRuntimeServices.ServicesChanged -= HandleCareerServicesChanged;
            CompanyCareerRuntimeServices.ServicesChanged += HandleCareerServicesChanged;
            if (companySave == null)
                companySave = CompanyCareerRuntimeServices.CareerSave;
            SubscribeToSave();
        }

        private void OnDisable()
        {
            CompanyCareerRuntimeServices.ServicesChanged -= HandleCareerServicesChanged;
            UnsubscribeFromSave();
        }

        public void ConfigureCareerSaveSystem(CompanySaveSystem saveSystem)
        {
            if (companySave == saveSystem)
            {
                NotifyCurrentProgress();
                return;
            }

            UnsubscribeFromSave();
            companySave = saveSystem;
            SubscribeToSave();
            NotifyCurrentProgress();
        }

        private void HandleCareerServicesChanged()
        {
            ConfigureCareerSaveSystem(CompanyCareerRuntimeServices.CareerSave);
        }

        private void SubscribeToSave()
        {
            if (companySave != null)
            {
                companySave.WorkSiteMaterialDeliveryCommitted -= HandleMaterialDeliveryCommitted;
                companySave.WorkSiteMaterialDeliveryCommitted += HandleMaterialDeliveryCommitted;
            }
        }

        private void UnsubscribeFromSave()
        {
            if (companySave != null)
                companySave.WorkSiteMaterialDeliveryCommitted -= HandleMaterialDeliveryCommitted;
        }

        private void HandleMaterialDeliveryCommitted(
            string deliveredSiteId, PayloadMaterialType materialType, float totalVolume, int deliveryCount)
        {
            if (siteIdentity == null || !siteIdentity.AcceptsContractDeliveries ||
                !string.Equals(SiteId, deliveredSiteId, StringComparison.OrdinalIgnoreCase))
                return;

            ProgressChanged?.Invoke(materialType, totalVolume, deliveryCount);
        }

        private void NotifyCurrentProgress()
        {
            if (!IsReady) return;
            for (int i = 0; i < companySave.WorkSiteMaterialDeliveries.Count; i++)
            {
                WorkSiteMaterialDeliverySaveData delivery = companySave.WorkSiteMaterialDeliveries[i];
                if (delivery != null && string.Equals(delivery.siteId, SiteId, StringComparison.OrdinalIgnoreCase))
                    ProgressChanged?.Invoke(delivery.materialType,
                        delivery.deliveredVolumeCubicMetres, delivery.completedDeliveryCount);
            }
        }

        public bool TryGetDeliveredVolume(PayloadMaterialType materialType, out float volumeCubicMetres)
        {
            volumeCubicMetres = 0f;
            if (!IsReady || !Enum.IsDefined(typeof(PayloadMaterialType), materialType))
                return false;

            if (!companySave.TryGetWorkSiteMaterialDelivery(SiteId, materialType,
                out WorkSiteMaterialDeliverySaveData delivery))
                return true;

            volumeCubicMetres = delivery.deliveredVolumeCubicMetres;
            return true;
        }
    }
}
