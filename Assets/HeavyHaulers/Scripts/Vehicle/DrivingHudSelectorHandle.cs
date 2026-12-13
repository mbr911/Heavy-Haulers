using UnityEngine;
using UnityEngine.EventSystems;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Holds the selector gate open while the driver drags the gear knob to a defined position.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DrivingHudSelectorHandle : MonoBehaviour,
        IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private DrivingHudGearGate gearGate;

        public void Configure(DrivingHudGearGate target)
        {
            gearGate = target;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (gearGate != null)
                gearGate.BeginShift();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (gearGate != null)
                gearGate.DragShift(eventData.position, eventData.pressEventCamera);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (gearGate != null)
                gearGate.EndShift(eventData.position, eventData.pressEventCamera);
        }
    }
}