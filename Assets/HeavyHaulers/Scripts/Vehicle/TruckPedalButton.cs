using UnityEngine;
using UnityEngine.EventSystems;

namespace HeavyHaulers.Vehicle
{
    public sealed class TruckPedalButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private TruckPedalInput owner;
        private TruckPedalBinding binding;
        internal void Configure(TruckPedalInput input, TruckPedalBinding pedalBinding)
        {
            owner = input;
            binding = pedalBinding;
        }
        public void OnPointerDown(PointerEventData eventData) => owner?.SetButtonValue(binding, true);
        public void OnPointerUp(PointerEventData eventData) => owner?.SetButtonValue(binding, false);
        public void OnPointerExit(PointerEventData eventData) => owner?.SetButtonValue(binding, false);
        private void OnDisable() => owner?.SetButtonValue(binding, false);
    }
}
