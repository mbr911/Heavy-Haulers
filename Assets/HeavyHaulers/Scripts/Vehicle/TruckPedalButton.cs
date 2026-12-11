using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HeavyHaulers.Vehicle
{
    public sealed class TruckPedalButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private readonly HashSet<int> activePointers = new HashSet<int>();
        private TruckPedalInput owner;
        private TruckPedalBinding binding;

        internal void Configure(TruckPedalInput input, TruckPedalBinding pedalBinding)
        {
            owner = input;
            binding = pedalBinding;
            activePointers.Clear();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (owner == null)
                return;

            activePointers.Add(eventData.pointerId);
            owner.SetButtonValue(binding, activePointers.Count > 0);
        }

        public void OnPointerUp(PointerEventData eventData) => ReleasePointer(eventData.pointerId);
        public void OnPointerExit(PointerEventData eventData) => ReleasePointer(eventData.pointerId);

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                Release();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                Release();
        }

        private void OnDisable() => Release();

        private void ReleasePointer(int pointerId)
        {
            if (!activePointers.Remove(pointerId))
                return;

            if (owner != null)
                owner.SetButtonValue(binding, activePointers.Count > 0);
        }

        internal void Release()
        {
            activePointers.Clear();
            if (owner != null)
                owner.SetButtonValue(binding, false);
        }
    }
}
