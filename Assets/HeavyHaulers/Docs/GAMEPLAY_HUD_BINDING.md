# Active Truck Gameplay HUD Binding

## Source foundation

`TruckGarageSpawnService` now exposes the active `TruckVehicleController` and raises `ActiveTruckChanged` after replacing the active truck.

`TruckGameplayHUDBinder` subscribes to that event and keeps the following HUD components bound to the active owned truck:

- `TruckTelemetryHUD`
- `ContextAwareVehicleHUD`
- `TruckTouchDrivingInput`
- `TruckPedalInput`
- Optional `TruckFuelStationUI`, `TruckMaintenanceStationUI` and `MaterialLoadingStationUI` panels, preserving their assigned station references while rebinding the active truck

The binder also checks the current active vehicle while enabled so it handles a truck that was already spawned before the HUD binder initialized.

When switching trucks, the touch steering input is reset, and pedal raw/smoothed values are cleared. The outgoing vehicle receives zero throttle, service brake and clutch commands before the input component is rebound. This prevents a held touch control from being carried into the next truck.

## Unity setup

1. Keep the gameplay HUD components on the persistent gameplay Canvas (or another persistent HUD object), not on the truck prefab.
2. Add `TruckGameplayHUDBinder` to the same persistent HUD controller.
3. Assign the active `TruckGarageSpawnService` and the HUD/input components listed above.
4. Ensure the garage spawn service is configured with the company save, prefab catalog and spawn parent.
5. If the HUD is disabled/re-enabled, the binder refreshes from the spawn service's current active instance.

## Scope and limits

The binder does not create the Canvas, assign visual controls, configure pedal bindings or spawn trucks by itself. The production scene must still assign all UI references and instantiate a valid production prefab. Fuel-station and garage menu panels remain bound by their own interaction/bootstrap flow.

No Unity Play Mode or Android truck-switch test has been run in this environment.


The optional `MaterialRestockStationUI` reference can also be assigned to `TruckGameplayHUDBinder`. The binder then updates its active truck reference whenever the garage spawns or switches the player's truck.
