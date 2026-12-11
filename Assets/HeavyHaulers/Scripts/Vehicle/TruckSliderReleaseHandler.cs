using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HeavyHaulers.Vehicle
{
    /// <summary>Tracks touch ownership and reports when a slider is physically released.</summary>
    public sealed class TruckSliderReleaseHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private readonly HashSet<int> activePointers = new HashSet<int>();
        private Action onReleased;

        public bool IsPointerHeld => activePointers.Count > 0;

        public void Configure(Action releasedCallback)
        {
            onReleased = releasedCallback;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            activePointers.Add(eventData.pointerId);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!activePointers.Remove(eventData.pointerId) || activePointers.Count > 0)
                return;

            onReleased?.Invoke();
        }

        public void ResetPointers()
        {
            bool wasHeld = activePointers.Count > 0;
            activePointers.Clear();
            if (wasHeld)
                onReleased?.Invoke();
        }

        private void OnDisable()
        {
            ResetPointers();
        }
    }
}
