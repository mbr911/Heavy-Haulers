using UnityEngine;
using HeavyHaulers.World;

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
        [SerializeField] private NavigationMinimapHUD navigationMinimapHUD;
        [SerializeField] private ContextAwareVehicleHUD contextualHUD;
        [SerializeField] private TruckTouchDrivingInput touchDrivingInput;
        [SerializeField] private TruckSteeringWheelTouchInput steeringWheelTouchInput;
        [SerializeField] private TruckPedalInput pedalInput;
        [SerializeField] private TruckFuelStationUI fuelStationUI;
        [SerializeField] private TruckMaintenanceStationUI maintenanceStationUI;
        [SerializeField] private MaterialLoadingStationUI materialLoadingStationUI;
        [SerializeField] private MaterialRestockStationUI materialRestockStationUI;

        private TruckVehicleController boundVehicle;
        private bool hasBoundVehicle;

        public TruckVehicleController ActiveVehicle => boundVehicle;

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

            if (hasBoundVehicle)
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
            if (hasBoundVehicle && boundVehicle == vehicle)
                return;

            boundVehicle = vehicle;
            hasBoundVehicle = true;
            if (telemetryHUD != null)
                telemetryHUD.Configure(vehicle);
            if (navigationMinimapHUD != null)
                navigationMinimapHUD.ConfigureTruck(vehicle == null ? null : vehicle.transform);
            if (contextualHUD != null)
                contextualHUD.Configure(vehicle);
            if (touchDrivingInput != null)
                touchDrivingInput.Configure(vehicle);
            if (steeringWheelTouchInput != null)
                steeringWheelTouchInput.Configure(vehicle,
                    steeringWheelTouchInput.GetComponent<RectTransform>(),
                    steeringWheelTouchInput.transform.Find("WheelVisual") as RectTransform);
            if (pedalInput != null)
                pedalInput.Configure(vehicle);
            if (fuelStationUI != null)
                fuelStationUI.ConfigureTruck(vehicle);
            if (maintenanceStationUI != null)
                maintenanceStationUI.ConfigureTruck(vehicle);
            if (materialLoadingStationUI != null)
                materialLoadingStationUI.ConfigureTruck(vehicle);
            if (materialRestockStationUI != null)
                materialRestockStationUI.ConfigureTruck(vehicle);
        }
    }
}