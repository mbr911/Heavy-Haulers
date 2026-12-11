using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Rotates the decorative steering wheel to match the touch steering slider.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckSteeringWheelVisual : MonoBehaviour
    {
        [SerializeField] private Slider steeringInput;
        [SerializeField] private RectTransform wheelVisual;
        [SerializeField, Min(1f)] private float maximumRotationDegrees = 220f;

        public void Configure(Slider input, RectTransform visual)
        {
            steeringInput = input;
            wheelVisual = visual;
            RefreshRotation();
        }

        private void Update() => RefreshRotation();

        private void RefreshRotation()
        {
            if (steeringInput == null || wheelVisual == null)
                return;

            float angle = -Mathf.Clamp(steeringInput.value, -1f, 1f) * maximumRotationDegrees;
            wheelVisual.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
