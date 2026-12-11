using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Provides a persistent toggle for the truck parking brake on the mobile HUD.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckHandbrakeTouchInput : MonoBehaviour
    {
        [SerializeField] private TruckVehicleController vehicle;
        [SerializeField] private Button handbrakeButton;
        [SerializeField] private Text statusText;

        private void Awake()
        {
            if (vehicle == null)
                vehicle = GetComponentInParent<TruckVehicleController>();

            if (handbrakeButton != null)
                handbrakeButton.onClick.AddListener(ToggleHandbrake);

            RefreshStatus();
        }

        private void OnDestroy()
        {
            if (handbrakeButton != null)
                handbrakeButton.onClick.RemoveListener(ToggleHandbrake);
        }

        private void Update() => RefreshStatus();

        private void ToggleHandbrake()
        {
            if (vehicle == null)
                return;

            vehicle.SetHandbrake(!vehicle.IsHandbrakeApplied);
            RefreshStatus();
        }

        private void RefreshStatus()
        {
            if (statusText != null)
                statusText.text = vehicle != null && vehicle.IsHandbrakeApplied
                    ? "PARK BRAKE: ON"
                    : "PARK BRAKE";
        }
    }
}
