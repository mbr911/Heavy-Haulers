# Powertrain Wear and Maintenance

## Implemented source foundation

- `TruckPowertrainConditionSystem` now tracks engine wear in addition to clutch wear and engine/charge-air/clutch temperatures.
- Engine wear can be configured per truck prefab using a high-load wear rate, load threshold and temperature threshold. The default wear rate is zero until a truck-specific calibration is approved.
- Engine wear reduces available engine torque progressively, down to a maximum 35% wear-related reduction at full wear. Thermal torque limiting remains separate and multiplies with wear availability.
- Existing clutch slip/temperature logic continues to accumulate clutch wear.
- `TruckWorkshopSystem` serializes version-6 vehicle state (engine wear, fuel, temperatures, clutch wear and payload/material identity) into the owned-truck record in career schema v5 when the garage injects the company save. Versions 0–5 of the legacy per-truck PlayerPrefs format remain accepted and can be migrated on first load.
- `TruckMaintenanceStation` provides a trigger-bound service bay. It requires the truck stopped inside the bay, explicit configured engine/clutch service prices and a stable workshop save identity.
- Service costs are calculated from current wear and configured full-wear repair prices. Funds are deducted, wear is repaired and vehicle state is saved. If vehicle-state saving fails, the station restores the previous condition and attempts to refund the payment.

## Unity setup

1. Add `TruckPowertrainConditionSystem` to a production truck prefab.
2. Configure engine wear rate and thresholds only after selecting an appropriate per-engine calibration. The default rate of zero means no engine wear accumulation.
3. Ensure the truck has `TruckWorkshopSystem` and `TruckInstanceIdentity`, with a persistent ownership ID assigned before activation.
4. Add a Collider and `TruckMaintenanceStation` to a service-bay GameObject. Assign the initialized `CompanySaveSystem` and non-zero integer repair costs.
5. Connect maintenance UI to `TryServicePowertrain(truck, repairEngine, repairClutch, out cost, out error)`.

## Known limitations

- Engine wear is a configurable prototype stress model, not an OEM service-life prediction.
- Clutch wear uses the existing prototype slip/thermal model; its wear rate still requires per-clutch calibration.
- Tyre tread wear, tyre punctures, brake-lining wear, air-system leaks from component aging, gearbox/differential wear, oil/filters, coolant loss, scheduled service intervals and fault diagnosis are not implemented.
- Maintenance currently repairs engine/clutch wear only. It does not instantaneously cool hot components or repair other subsystems.
- Production garage-spawned trucks use career schema v5 for vehicle state. Fuel and maintenance stations can commit funds and vehicle state atomically when the same initialized company save is injected. Preview/test trucks still use the PlayerPrefs fallback.
- No repair prices are provided by default; production prices and service durations remain game-economy decisions.
- Unity tests and Play Mode service validation have not been run.

## Tests

`TruckPowertrainConditionSystemTests` covers engine wear torque impact, independent engine/clutch repair and configured high-load thermal wear accumulation.
