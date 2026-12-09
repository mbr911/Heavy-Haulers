using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Keeps the gameplay HUD bound to the truck currently managed by the garage spawn service.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckGameplayHUDBinder : MonoBehaviour
    {
        [SerializeField] private TruckGarageSpawnService garageSpawnService;
        [SerializeField] private TruckTelemetryHUD telemetryHUD;
        [SerializeField] private ContextAwareVehicleHUD contextualHUD;
        [SerializeField] private TruckTouchDrivingInput touchDrivingInput;
        [SerializeField] private TruckPedalInput pedalInput;

        private TruckVehicleController boundVehicle;

        private void OnEnable()
        {
            if (garageSpawnService == null)
                return;

            garageSpawnService.ActiveTruckChanged += HandleActiveTruckChanged;
            RefreshBinding();
        }

        private void Update()
        {
            if (garageSpawnService == null)
                return;

            TruckVehicleController current = garageSpawnService.ActiveVehicle;
            if (current != boundVehicle)
                BindVehicle(current);
        }

        private void OnDisable()
        {
            if (garageSpawnService != null)
                garageSpawnService.ActiveTruckChanged -= HandleActiveTruckChanged;

            BindVehicle(null);
        }

        public void RefreshBinding()
        {
            BindVehicle(garageSpawnService == null ? null : garageSpawnService.ActiveVehicle);
        }

        private void HandleActiveTruckChanged(TruckVehicleController vehicle)
        {
            BindVehicle(vehicle);
        }

        private void BindVehicle(TruckVehicleController vehicle)
        {
            if (boundVehicle == vehicle)
                return;

            boundVehicle = vehicle;
            if (telemetryHUD != null)
                telemetryHUD.Configure(vehicle);
            if (contextualHUD != null)
                contextualHUD.Configure(vehicle);
            if (touchDrivingInput != null)
                touchDrivingInput.Configure(vehicle);
            if (pedalInput != null)
                pedalInput.Configure(vehicle);
        }
    }
}