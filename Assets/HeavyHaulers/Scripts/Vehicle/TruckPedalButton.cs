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
        public void OnPointerDown(PointerEventData eventData)
        {
            if (owner == null)
                return;
            owner.SetButtonValue(binding, true);
        }

        public void OnPointerUp(PointerEventData eventData) => Release();
        public void OnPointerExit(PointerEventData eventData) => Release();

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

        internal void Release()
        {
            if (owner == null)
                return;
            owner.SetButtonValue(binding, false);
        }
    }
}
