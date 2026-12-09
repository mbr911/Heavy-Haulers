using System;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Stable identity for one owned truck. The garage/purchase save must assign the
    /// persistent ID before the truck is activated; generated runtime IDs are session-only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckInstanceIdentity : MonoBehaviour
    {
        [SerializeField] private string persistentId;
        [SerializeField, HideInInspector] private bool runtimeOnlyIdentity;

        public string PersistentId => persistentId;
        public bool IsRuntimeOnlyIdentity => runtimeOnlyIdentity;

        public static string CreateNewOwnershipId()
        {
            return Guid.NewGuid().ToString("N");
        }

        private void Awake()
        {
            EnsureRuntimeIdentity();
        }

        public bool InitializePersistentId(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                Debug.LogError($"[TruckIdentity] {name}: a non-empty ownership record ID is required.", this);
                return false;
            }

            persistentId = id.Trim();
            runtimeOnlyIdentity = false;
            TruckWorkshopSystem workshop = GetComponent<TruckWorkshopSystem>();
            // Inactive prefab instances are configured before activation; their workshop reads this ID in Start.
            if (workshop != null && gameObject.activeInHierarchy)
                workshop.ConfigureTruckInstanceId(persistentId);
            return true;
        }

        public string EnsureRuntimeIdentity()
        {
            if (string.IsNullOrWhiteSpace(persistentId))
            {
                persistentId = CreateNewOwnershipId();
                runtimeOnlyIdentity = true;
            }

            return persistentId;
        }
    }
}
