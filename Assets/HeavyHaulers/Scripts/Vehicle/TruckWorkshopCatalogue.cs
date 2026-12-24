using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    public enum TruckWorkshopCatalogueShelf
    {
        Engine,
        Gearbox,
        Axle,
        Suspension,
        Brakes,
        Fuel,
        Body
    }

    public enum TruckWorkshopCatalogueSourceStatus
    {
        OFFICIAL,
        LISTING
    }

    [Serializable]
    public sealed class TruckWorkshopCatalogueEntry
    {
        public string id;
        public TruckWorkshopCatalogueShelf shelf;
        public string tier;
        [TextArea]
        public string displayNamePlayerTextKey;
        [TextArea]
        public string value;
        public TruckWorkshopCatalogueSourceStatus sourceStatus;
    }

    [CreateAssetMenu(menuName = "Heavy Haulers/Workshop/Catalogue", fileName = "TruckWorkshopCatalogue")]
    public sealed class TruckWorkshopCatalogue : ScriptableObject
    {
        [SerializeField] private TruckWorkshopCatalogueEntry[] entries = Array.Empty<TruckWorkshopCatalogueEntry>();

        public IReadOnlyList<TruckWorkshopCatalogueEntry> Entries => entries;

        public bool Validate(out string error)
        {
            if (entries == null)
            {
                error = "Truck workshop catalogue entries are missing.";
                return false;
            }

            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < entries.Length; i++)
            {
                TruckWorkshopCatalogueEntry entry = entries[i];
                if (entry == null)
                {
                    error = "Truck workshop catalogue contains a null entry.";
                    return false;
                }
                if (string.IsNullOrWhiteSpace(entry.id) ||
                    string.IsNullOrWhiteSpace(entry.displayNamePlayerTextKey))
                {
                    error = "Truck workshop catalogue entry requires id and display name.";
                    return false;
                }
                if (!ids.Add(entry.id))
                {
                    error = "Duplicate truck workshop catalogue id: " + entry.id;
                    return false;
                }
            }

            error = string.Empty;
            return true;
        }
    }
}
