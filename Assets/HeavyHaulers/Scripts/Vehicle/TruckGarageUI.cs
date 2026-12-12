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
        [SerializeField] private MarketPriceFeedClient marketPriceFeed;
        [SerializeField] private TruckPrefabCatalog prefabCatalog;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Transform contentRoot;
        [SerializeField] private Button truckButtonPrefab;
        [SerializeField] private Text companyFundsText;
        [SerializeField] private Text statusText;

        private void Awake()
        {
            if (marketPriceFeed == null)
                marketPriceFeed = MarketPriceFeedClient.Instance;
        }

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

            PlayerTextLocalization.Set(companyFundsText, "Company funds: {0} SDG", companySave.CompanyFunds.ToString("N0"));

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
                    PlayerTextLocalization.Set(label, "garage.owned.row", displayName,
                        active ? "ACTIVE" : prefabAvailable ? "Select truck" : "Prefab unavailable");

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
                    bool hasPrice = TryResolveOfferPrice(offer, out long effectivePrice);
                    bool canPurchase = offer.availableForPurchase && hasPrice && effectivePrice >= 0L && prefabAvailable &&
                        effectivePrice <= companySave.CompanyFunds &&
                        spawnService != null && spawnPoint != null;

                    Button row = Instantiate(truckButtonPrefab, contentRoot);
                    row.interactable = canPurchase;
                    Text label = row.GetComponentInChildren<Text>();
                    if (label != null)
                    {
                        string price = offer.availableForPurchase && hasPrice
                            ? effectivePrice.ToString("N0") + " SDG"
                            : "Price unavailable";
                        string availability;
                        if (!prefabAvailable)
                            availability = "Prefab unavailable";
                        else if (!offer.availableForPurchase || !hasPrice)
                            availability = "Price unavailable";
                        else if (effectivePrice > companySave.CompanyFunds)
                            availability = "Insufficient funds";
                        else if (spawnService == null || spawnPoint == null)
                            availability = "Garage spawn not configured";
                        else
                            availability = "Purchase";

                        PlayerTextLocalization.Set(label, "garage.offer.row",
                            GetTruckDisplayName(offer.truckId), price, availability);
                    }

                    string truckId = offer.truckId;
                    long purchasePrice = hasPrice ? effectivePrice : -1L;
                    row.onClick.AddListener(() => PurchaseTruck(truckId, purchasePrice));
                }
            }

            if (offerCatalog == null)
                SetText(statusText, "No garage offer catalog is assigned. Owned trucks remain available.");
            else if (!offerCatalogValid)
                PlayerTextLocalization.Set(statusText, "Garage offer catalog is invalid: {0}", string.Join("; ", offerErrors));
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
                PlayerTextLocalization.Set(statusText, "Selected: {0}", GetTruckDisplayName(owned.truckId));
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
                !offer.availableForPurchase || purchasePrice < 0L ||
                !TryResolveOfferPrice(offer, out long currentPrice) || currentPrice != purchasePrice)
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
                PlayerTextLocalization.Set(statusText, "Purchased and selected: {0}", GetTruckDisplayName(truckId));
            }
            else
            {
                PlayerTextLocalization.Set(statusText,
                    "Truck purchased and added to the owned fleet, but it could not be spawned: {0}", spawnError);
            }

            Refresh();
        }

        private bool TryResolveOfferPrice(TruckGarageOffer offer, out long price)
        {
            price = 0L;
            if (offer == null)
                return false;

            if (!string.IsNullOrWhiteSpace(offer.marketProductId))
                return marketPriceFeed != null &&
                    marketPriceFeed.TryGetProductPrice(offer.marketProductId, out price);

            if (offer.purchasePrice < 0L)
                return false;

            price = offer.purchasePrice;
            return true;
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
            if (string.Equals(truckId, "daf-1600-f218", System.StringComparison.OrdinalIgnoreCase))
                return "DAF 1600 F218 - MVP prototype";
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
                PlayerTextLocalization.Set(target, value);
        }
    }
}