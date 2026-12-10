using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [Serializable]
    public sealed class TruckGarageOffer
    {
        public string truckId;
        public bool availableForPurchase;
        public long purchasePrice;
        public string marketProductId;
    }

    [CreateAssetMenu(menuName = "Heavy Haulers/Garage/Truck Offer Catalog", fileName = "TruckGarageOfferCatalog")]
    public sealed class TruckGarageOfferCatalog : ScriptableObject
    {
        [SerializeField] private TruckGarageOffer[] offers = Array.Empty<TruckGarageOffer>();

        public IReadOnlyList<TruckGarageOffer> Offers => offers;

        public bool TryGetOffer(string truckId, out TruckGarageOffer offer)
        {
            offer = null;
            if (!TruckFleetSpecifications.IsApprovedLaunchTruck(truckId) || offers == null)
                return false;

            for (int i = 0; i < offers.Length; i++)
            {
                TruckGarageOffer candidate = offers[i];
                if (candidate != null && string.Equals(
                    candidate.truckId, truckId, StringComparison.OrdinalIgnoreCase))
                {
                    offer = candidate;
                    return true;
                }
            }

            return false;
        }

        public bool Validate(out List<string> errors)
        {
            errors = new List<string>();
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (offers == null)
                return true;

            for (int i = 0; i < offers.Length; i++)
            {
                TruckGarageOffer offer = offers[i];
                if (offer == null || string.IsNullOrWhiteSpace(offer.truckId))
                {
                    errors.Add("Garage offer " + i + " has no truck ID.");
                    continue;
                }

                if (!ids.Add(offer.truckId))
                    errors.Add("Duplicate garage offer: " + offer.truckId);
                if (!TruckFleetSpecifications.TryGet(offer.truckId, out _))
                {
                    if (TruckFleetSpecifications.TryGetResearchSpecification(offer.truckId, out _))
                        errors.Add("Garage offer references a research-only truck, not an approved launch truck: " + offer.truckId);
                    else
                        errors.Add("Garage offer references an unknown fleet truck: " + offer.truckId);
                }
                if (offer.purchasePrice < 0L)
                    errors.Add("Garage purchase price cannot be negative: " + offer.truckId);
                if (offer.availableForPurchase && offer.purchasePrice == 0L &&
                    string.IsNullOrWhiteSpace(offer.marketProductId))
                    errors.Add("A purchasable truck needs a positive SDG price or a market product quote ID: " + offer.truckId);
            }

            return errors.Count == 0;
        }
    }
}