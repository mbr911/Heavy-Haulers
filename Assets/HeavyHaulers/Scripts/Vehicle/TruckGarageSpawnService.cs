using System;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [DisallowMultipleComponent]
    public sealed class TruckGarageSpawnService : MonoBehaviour
    {
        [SerializeField] private CompanySaveSystem companySave;
        [SerializeField] private TruckPrefabCatalog prefabCatalog;
        [SerializeField] private Transform spawnedTruckParent;
        [SerializeField] private GameObject activeTruckInstance;

        public GameObject ActiveTruckInstance => activeTruckInstance;
        public TruckVehicleController ActiveVehicle => activeTruckInstance == null
            ? null : activeTruckInstance.GetComponent<TruckVehicleController>();

        public event Action<TruckVehicleController> ActiveTruckChanged;

        public void DiscardActiveTruckForNewCareer()
        {
            if (activeTruckInstance != null)
                DestroySpawnedObject(activeTruckInstance);
            activeTruckInstance = null;
            ActiveTruckChanged?.Invoke(null);
        }

        public void ConfigureCareerSaveSystem(CompanySaveSystem saveSystem)
        {
            companySave = saveSystem;
        }

        public bool SaveCareerStateNow(out string error)
        {
            error = string.Empty;
            if (activeTruckInstance != null)
            {
                TruckWorkshopSystem workshop = activeTruckInstance.GetComponent<TruckWorkshopSystem>();
                if (workshop == null)
                {
                    error = "The active truck has no persistence component.";
                    return false;
                }
                if (!workshop.SaveVehicleStateNow(out error))
                    return false;
            }

            if (companySave == null || !companySave.IsInitialized)
            {
                error = "The career save is not initialized.";
                return false;
            }

            return companySave.Save(out error);
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused || companySave == null || !companySave.IsInitialized)
                return;
            if (!SaveCareerStateNow(out string error) && !string.IsNullOrEmpty(error))
                Debug.LogError("[Garage] Could not persist the active truck while pausing: " + error, this);
        }

        private void OnApplicationQuit()
        {
            if (companySave == null || !companySave.IsInitialized)
                return;
            if (!SaveCareerStateNow(out string error) && !string.IsNullOrEmpty(error))
                Debug.LogError("[Garage] Could not persist the active truck on quit: " + error, this);
        }

        public bool TrySpawnActiveTruck(Transform spawnPoint, out GameObject spawnedTruck, out string error)
        {
            spawnedTruck = null;
            error = string.Empty;
            if (companySave == null || !companySave.IsInitialized)
            {
                error = "Company career save must be loaded before spawning an owned truck.";
                return false;
            }

            if (!companySave.TryGetOwnedTruck(companySave.ActiveTruckOwnershipId, out OwnedTruckSaveData record))
            {
                error = "The career has no valid active owned truck.";
                return false;
            }

            if (!TrySpawnRecord(record, spawnPoint, out spawnedTruck, out error))
                return false;

            if (!TrySaveActiveTruckBeforeReplacement(spawnedTruck, out error))
            {
                if (spawnedTruck != activeTruckInstance)
                    DestroySpawnedObject(spawnedTruck);
                spawnedTruck = null;
                return false;
            }

            ReplaceActiveTruck(spawnedTruck);
            return true;
        }

        public bool TrySpawnOwnedTruck(
            string ownershipId, Transform spawnPoint, out GameObject spawnedTruck, out string error)
        {
            spawnedTruck = null;
            error = string.Empty;
            if (companySave == null || !companySave.IsInitialized)
            {
                error = "Company career save must be loaded before spawning an owned truck.";
                return false;
            }

            if (!companySave.TryGetOwnedTruck(ownershipId, out OwnedTruckSaveData record))
            {
                error = "The requested truck is not owned by this company.";
                return false;
            }

            if (activeTruckInstance != null)
            {
                TruckInstanceIdentity currentIdentity = activeTruckInstance.GetComponent<TruckInstanceIdentity>();
                if (currentIdentity != null && string.Equals(
                    currentIdentity.PersistentId, record.ownershipId,
                    System.StringComparison.OrdinalIgnoreCase))
                {
                    if (!companySave.TrySetActiveTruck(record.ownershipId, out error))
                        return false;

                    spawnedTruck = activeTruckInstance;
                    return true;
                }
            }

            if (!TrySpawnRecord(record, spawnPoint, out spawnedTruck, out error))
                return false;

            if (!TrySaveActiveTruckBeforeReplacement(spawnedTruck, out error))
            {
                DestroySpawnedObject(spawnedTruck);
                spawnedTruck = null;
                return false;
            }

            if (!companySave.TrySetActiveTruck(record.ownershipId, out error))
            {
                DestroySpawnedObject(spawnedTruck);
                spawnedTruck = null;
                return false;
            }

            ReplaceActiveTruck(spawnedTruck);
            return true;
        }

        private bool TrySpawnRecord(
            OwnedTruckSaveData record,
            Transform spawnPoint,
            out GameObject spawnedTruck,
            out string error)
        {
            spawnedTruck = null;
            error = string.Empty;

            if (record == null || spawnPoint == null)
            {
                error = "An owned-truck record and a valid spawn point are required.";
                return false;
            }

            if (prefabCatalog == null || !prefabCatalog.TryGetPrefab(record.truckId, out GameObject prefab))
            {
                error = "No production prefab is registered for truck: " + record.truckId;
                return false;
            }

            if (activeTruckInstance != null)
            {
                TruckInstanceIdentity currentIdentity = activeTruckInstance.GetComponent<TruckInstanceIdentity>();
                if (currentIdentity != null &&
                    string.Equals(currentIdentity.PersistentId, record.ownershipId,
                        System.StringComparison.OrdinalIgnoreCase))
                {
                    spawnedTruck = activeTruckInstance;
                    return true;
                }
            }

            GameObject instance = Instantiate(
                prefab, spawnPoint.position, spawnPoint.rotation, spawnedTruckParent);
            TruckWorkshopSystem workshop = instance.GetComponent<TruckWorkshopSystem>();
            if (workshop == null)
            {
                error = "Spawned truck prefab is missing TruckWorkshopSystem for persistent vehicle state.";
                DestroySpawnedObject(instance);
                return false;
            }

            TruckInstanceIdentity identity = instance.GetComponent<TruckInstanceIdentity>();
            if (identity == null || !identity.InitializePersistentId(record.ownershipId))
            {
                error = "Spawned prefab could not accept its stable ownership ID.";
                DestroySpawnedObject(instance);
                return false;
            }

            // Activate first so Awake initializes the vehicle components before career data is applied.
            if (!instance.activeSelf)
                instance.SetActive(true);

            // The stable owned identity is already assigned, and Start has not run yet.
            workshop.ConfigureCareerSaveSystem(companySave);

            spawnedTruck = instance;
            return true;
        }

        private bool TrySaveActiveTruckBeforeReplacement(GameObject nextTruck, out string error)
        {
            error = string.Empty;
            if (activeTruckInstance == null || activeTruckInstance == nextTruck)
                return true;

            TruckWorkshopSystem workshop = activeTruckInstance.GetComponent<TruckWorkshopSystem>();
            if (workshop == null)
            {
                error = "The current truck has no persistence component; it cannot be safely replaced.";
                return false;
            }

            if (!workshop.SaveVehicleStateNow(out error))
            {
                error = "The current truck could not be saved before switching: " + error;
                return false;
            }

            return true;
        }

        private void ReplaceActiveTruck(GameObject nextTruck)
        {
            if (activeTruckInstance != null && activeTruckInstance != nextTruck)
                DestroySpawnedObject(activeTruckInstance);

            activeTruckInstance = nextTruck;
            ActiveTruckChanged?.Invoke(ActiveVehicle);
        }

        private static void DestroySpawnedObject(GameObject target)
        {
            if (target == null)
                return;

            if (Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }
    }
}
