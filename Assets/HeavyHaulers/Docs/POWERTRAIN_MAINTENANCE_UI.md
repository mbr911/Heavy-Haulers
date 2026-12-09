# Powertrain Maintenance UI

## Source foundation

`TruckMaintenanceStationUI` provides a service panel for the existing `TruckMaintenanceStation.TryServicePowertrain` transaction.

- Shows engine and clutch wear percentages from `TruckPowertrainConditionSystem`.
- Allows the player to select engine repair, clutch repair, or both.
- Disables a repair option when that component has no recorded wear or its configured price is unavailable.
- Estimates the combined cost from the configured per-full-wear integer-unit rates and rounds the charge up.
- Calls the maintenance station's authoritative checks for career save, service-zone presence, zero-speed condition, available wear, pricing, company funds and vehicle-state persistence.
- Reports the actual cost or the returned failure reason.
- `Configure(station, truck)` supports updating the panel when the active truck changes.

## Unity setup

1. Add `TruckMaintenanceStationUI` to the maintenance-bay Canvas panel.
2. Assign the maintenance station, active truck, engine/clutch Toggles, service Button and optional wear/cost/feedback Text fields.
3. Configure the station's engine and clutch full-wear prices explicitly; zero means the service is unavailable.
4. Ensure the station has a trigger collider and an initialized company career save.
5. Call `Configure` when the active truck changes.

## Limits

Only engine and clutch wear service currently exist in the underlying powertrain condition model. This panel does not add tyre, brake, gearbox, hydraulic or electrical repairs. The production Canvas, service-bay assets and Play Mode validation remain pending.
