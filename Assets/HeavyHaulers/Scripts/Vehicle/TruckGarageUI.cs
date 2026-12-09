using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Builds the garage list for owned trucks and explicitly priced fleet offers.
    /// The assigned button prefab must contain a legacy Unity UI Text child.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckGarageUI : MonoBehaviour
    {
        [SerializeField] private CompanySaveSystem companySave;
        [SerializeField] private TruckGarageSpawnService spawnService;
        [SerializeField] private TruckGarageOfferCatalog offerCatalog;
        [SerializeField] private TruckPrefabCatalog prefabCatalog;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Transform contentRoot;
        [SerializeField] private Button truckButtonPrefab;
        [SerializeField] private Text companyFundsText;
        [SerializeField] private Text statusText;

        private void OnEnable()
        {
            Refresh();
        }

        public void Refresh()
        {
            if (contentRoot == null || truckButtonPrefab == null)
                return;

            ClearRows();
            if (companySave == null || !companySave.IsInitialized)
            {
                SetText(companyFundsText, "Company funds: unavailable");
                SetText(statusText, "Load or create a company career before using the garage.");
                return;
            }

            SetText(companyFundsText, "Company funds: " + companySave.CompanyFunds.ToString("N0"));

            foreach (OwnedTruckSaveData owned in companySave.OwnedTrucks)
            {
                if (owned == null)
                    continue;

                bool active = string.Equals(
                    owned.ownershipId, companySave.ActiveTruckOwnershipId,
                    System.StringComparison.OrdinalIgnoreCase);
                string displayName = GetTruckDisplayName(owned.truckId);
                bool prefabAvailable = prefabCatalog != null &&
                    prefabCatalog.TryGetPrefab(owned.truckId, out _);

                Button row = Instantiate(truckButtonPrefab, contentRoot);
                row.interactable = !active && prefabAvailable && spawnService != null && spawnPoint != null;
                Text label = row.GetComponentInChildren<Text>();
                if (label != null)
                    label.text = displayName + " | OWNED | " +
                                 (active ? "ACTIVE" : prefabAvailable ? "Select truck" : "Prefab unavailable");

                string ownershipId = owned.ownershipId;
                row.onClick.AddListener(() => SelectOwnedTruck(ownershipId));
            }

            List<string> offerErrors = null;
            bool offerCatalogValid = offerCatalog != null && offerCatalog.Validate(out offerErrors);
            if (offerCatalogValid && offerCatalog.Offers != null)
            {
                foreach (TruckGarageOffer offer in offerCatalog.Offers)
                {
                    if (offer == null || IsTruckOwned(offer.truckId))
                        continue;

                    bool prefabAvailable = prefabCatalog != null &&
                        prefabCatalog.TryGetPrefab(offer.truckId, out _);
                    bool canPurchase = offer.availableForPurchase && offer.purchasePrice >= 0L && prefabAvailable &&
                        offer.purchasePrice <= companySave.CompanyFunds &&
                        spawnService != null && spawnPoint != null;

                    Button row = Instantiate(truckButtonPrefab, contentRoot);
                    row.interactable = canPurchase;
                    Text label = row.GetComponentInChildren<Text>();
                    if (label != null)
                    {
                        string price = offer.availableForPurchase
                            ? offer.purchasePrice.ToString("N0")
                            : "Price not configured";
                        string availability;
                        if (!prefabAvailable)
                            availability = "Prefab unavailable";
                        else if (!offer.availableForPurchase)
                            availability = "Price not configured";
                        else if (offer.purchasePrice > companySave.CompanyFunds)
                            availability = "Insufficient funds";
                        else if (spawnService == null || spawnPoint == null)
                            availability = "Garage spawn not configured";
                        else
                            availability = "Purchase";

                        label.text = GetTruckDisplayName(offer.truckId) + " | " +
                                     price + " | " + availability;
                    }

                    string truckId = offer.truckId;
                    long purchasePrice = offer.purchasePrice;
                    row.onClick.AddListener(() => PurchaseTruck(truckId, purchasePrice));
                }
            }

            if (offerCatalog == null)
                SetText(statusText, "No garage offer catalog is assigned. Owned trucks remain available.");
            else if (!offerCatalogValid)
                SetText(statusText, "Garage offer catalog is invalid: " + string.Join("; ", offerErrors));
        }

        public void SelectOwnedTruck(string ownershipId)
        {
            if (companySave == null || spawnService == null || spawnPoint == null)
            {
                SetText(statusText, "Garage save, spawn service and spawn point must be assigned.");
                return;
            }

            if (!companySave.TryGetOwnedTruck(ownershipId, out OwnedTruckSaveData owned))
            {
                SetText(statusText, "The selected truck is no longer in the owned fleet.");
                Refresh();
                return;
            }

            if (spawnService.TrySpawnOwnedTruck(
                ownershipId, spawnPoint, out _, out string error))
            {
                SetText(statusText, "Selected: " + GetTruckDisplayName(owned.truckId));
            }
            else
            {
                SetText(statusText, error);
            }

            Refresh();
        }

        public void PurchaseTruck(string truckId, long purchasePrice)
        {
            if (companySave == null || !companySave.IsInitialized ||
                spawnService == null || spawnPoint == null || prefabCatalog == null)
            {
                SetText(statusText, "Garage services, career save, prefab catalog and spawn point are required.");
                return;
            }

            if (!prefabCatalog.TryGetPrefab(truckId, out _))
            {
                SetText(statusText, "A production prefab is not registered for this truck.");
                return;
            }

            if (offerCatalog == null || !offerCatalog.Validate(out _) ||
                !offerCatalog.TryGetOffer(truckId, out TruckGarageOffer offer) ||
                !offer.availableForPurchase || offer.purchasePrice < 0L || offer.purchasePrice != purchasePrice)
            {
                SetText(statusText, "This truck has no matching active purchase offer.");
                return;
            }

            if (!companySave.TryPurchaseTruck(truckId, purchasePrice, out string ownershipId, out string purchaseError))
            {
                SetText(statusText, purchaseError);
                return;
            }

            if (spawnService.TrySpawnOwnedTruck(
                ownershipId, spawnPoint, out _, out string spawnError))
            {
                SetText(statusText, "Purchased and selected: " + GetTruckDisplayName(truckId));
            }
            else
            {
                SetText(statusText,
                    "Truck purchased and added to the owned fleet, but it could not be spawned: " + spawnError);
            }

            Refresh();
        }

        private bool IsTruckOwned(string truckId)
        {
            foreach (OwnedTruckSaveData owned in companySave.OwnedTrucks)
            {
                if (owned != null && string.Equals(
                    owned.truckId, truckId, System.StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static string GetTruckDisplayName(string truckId)
        {
            return TruckFleetSpecifications.TryGet(truckId, out TruckFleetSpecification specification)
                ? specification.DisplayName
                : truckId;
        }

        private void ClearRows()
        {
            for (int i = contentRoot.childCount - 1; i >= 0; i--)
                Destroy(contentRoot.GetChild(i).gameObject);
        }

        private static void SetText(Text target, string value)
        {
            if (target != null)
                target.text = value ?? string.Empty;
        }
    }
}