using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Opens the truck's parts workshop only while it is inside this trigger and fully stopped.
    /// Place this on a trigger collider in the garage scene.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class TruckWorkshopZone : MonoBehaviour
    {
        [SerializeField] private GameObject workshopScreen;

        private readonly Dictionary<TruckWorkshopSystem, int> occupants =
            new Dictionary<TruckWorkshopSystem, int>();

        private void Awake()
        {
            Collider zoneCollider = GetComponent<Collider>();
            if (zoneCollider != null && !zoneCollider.isTrigger)
                Debug.LogWarning($"[WorkshopZone] {name}: the garage collider must have Is Trigger enabled.", this);
        }

        private void OnTriggerEnter(Collider other)
        {
            TruckWorkshopSystem workshop = other.GetComponentInParent<TruckWorkshopSystem>();
            if (workshop == null) return;
            occupants.TryGetValue(workshop, out int count);
            occupants[workshop] = count + 1;
            workshop.BeginWorkshopSession(true);
            if (workshopScreen != null)
                workshopScreen.SetActive(true);
        }

        private void OnTriggerExit(Collider other)
        {
            TruckWorkshopSystem workshop = other.GetComponentInParent<TruckWorkshopSystem>();
            if (workshop == null || !occupants.TryGetValue(workshop, out int count)) return;
            count--;
            if (count <= 0)
            {
                occupants.Remove(workshop);
                workshop.EndWorkshopSession();
                if (occupants.Count == 0 && workshopScreen != null)
                    workshopScreen.SetActive(false);
            }
            else
            {
                occupants[workshop] = count;
            }
        }

        private void OnDisable()
        {
            foreach (TruckWorkshopSystem workshop in occupants.Keys)
                if (workshop != null) workshop.EndWorkshopSession();
            occupants.Clear();
            if (workshopScreen != null)
                workshopScreen.SetActive(false);
        }
    }
}