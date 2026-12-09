# Driver Telemetry HUD

## Source foundation

`TruckTelemetryHUD` reads live values from the assigned `TruckVehicleController` and optional root-level fuel/condition components. It displays:

- Road speed in km/h.
- Engine RPM.
- Current gear as R / N / forward gear, plus AUTO or MANUAL transmission mode.
- Fuel volume and an optional fill bar when a fuel system is fitted.
- Payload mass and volume.
- Engine and clutch temperatures when powertrain condition monitoring is fitted.
- Air pressure when a pressure value is available.
- Engine-overheat, low-air-pressure and out-of-fuel warnings.

The HUD refreshes on an unscaled interval and does not modify vehicle physics, input or warning thresholds. `Configure(TruckVehicleController)` supports assigning the currently spawned truck after garage switching.

## Unity setup

1. Add `TruckTelemetryHUD` to the gameplay HUD controller or a dedicated telemetry panel.
2. Assign the active truck directly or use `TruckGameplayHUDBinder` to call `Configure` whenever the garage spawn service replaces the active truck.
3. Assign the desired legacy UI Text fields and optional Filled Image for fuel level.
4. Use separate Text objects for each telemetry item so the Canvas can position and scale them independently.
5. Keep the telemetry panel within the safe area and test text scaling at the supported Android resolutions.

## Limits

- This component only displays telemetry values already exposed by the vehicle systems. It does not invent missing factory gauges, pressure thresholds, redlines or warning calibrations.
- Fuel and powertrain temperature fields display an explicit not-fitted/not-monitored state when their runtime component is absent.
- The production Canvas, visual styling, units presentation/localization and target-device readability still require Unity integration and device testing.
