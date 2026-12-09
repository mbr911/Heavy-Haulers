using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [Serializable]
    public sealed class TruckPrefabEntry
    {
        public string truckId;
        public GameObject prefab;
    }

    [CreateAssetMenu(menuName = "Heavy Haulers/Vehicles/Truck Prefab Catalog", fileName = "TruckPrefabCatalog")]
    public sealed class TruckPrefabCatalog : ScriptableObject
    {
        [SerializeField] private TruckPrefabEntry[] entries = Array.Empty<TruckPrefabEntry>();

        public IReadOnlyList<TruckPrefabEntry> Entries => entries;

        public bool TryGetPrefab(string truckId, out GameObject prefab)
        {
            prefab = null;
            if (!TruckFleetSpecifications.IsApprovedLaunchTruck(truckId) || entries == null)
                return false;

            for (int i = 0; i < entries.Length; i++)
            {
                TruckPrefabEntry entry = entries[i];
                if (entry != null && string.Equals(entry.truckId, truckId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    prefab = entry.prefab;
                    return prefab != null;
                }
            }

            return false;
        }

        public bool Validate(bool requireCompleteFleet, out List<string> errors)
        {
            errors = new List<string>();
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (entries == null)
                entries = Array.Empty<TruckPrefabEntry>();

            for (int i = 0; i < entries.Length; i++)
            {
                TruckPrefabEntry entry = entries[i];
                if (entry == null)
                {
                    errors.Add("Prefab catalog entry " + i + " is null.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(entry.truckId))
                {
                    errors.Add("Prefab catalog entry " + i + " has an empty truck ID.");
                    continue;
                }

                if (!ids.Add(entry.truckId))
                    errors.Add("Duplicate truck prefab entry: " + entry.truckId);

                if (!TruckFleetSpecifications.TryGet(entry.truckId, out _))
                {
                    if (TruckFleetSpecifications.TryGetResearchSpecification(entry.truckId, out _))
                        errors.Add("Prefab entry references a research-only truck, not an approved launch truck: " + entry.truckId);
                    else
                        errors.Add("Prefab entry references an unknown fleet truck: " + entry.truckId);
                }

                if (entry.prefab == null)
                {
                    errors.Add("Prefab is missing for truck: " + entry.truckId);
                    continue;
                }

                if (entry.prefab.GetComponent<TruckInstanceIdentity>() == null)
                    errors.Add("Prefab root is missing TruckInstanceIdentity: " + entry.truckId);
                if (entry.prefab.GetComponent<TruckVehicleController>() == null)
                    errors.Add("Prefab root is missing TruckVehicleController: " + entry.truckId);
                if (entry.prefab.GetComponent<TruckWorkshopSystem>() == null)
                    errors.Add("Prefab root is missing TruckWorkshopSystem for career persistence: " + entry.truckId);
            }

            if (requireCompleteFleet)
            {
                foreach (TruckFleetSpecification specification in TruckFleetSpecifications.All)
                {
                    if (!ids.Contains(specification.TruckId))
                        errors.Add("Prefab catalog is missing approved fleet truck: " + specification.TruckId);
                }
            }

            return errors.Count == 0;
        }
    }
}
