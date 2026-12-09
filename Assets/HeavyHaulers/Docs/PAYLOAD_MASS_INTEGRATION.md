# Payload Mass and Axle Load Integration

Status: Runtime integration baseline; Unity validation pending  
Target: Unity 6.6, Android  
Scope: Aggregate dump-body payload mass and its effect on truck Rigidbody and WheelCollider suspension

## 1. Payload representation

A payload is represented by aggregate volume and bulk density:

`payload mass (kg) = volume (m³) × bulk density (kg/m³)`

Body volume capacity and maximum payload mass are independent limits. A load must satisfy both. A non-empty volume must have positive density. Negative, NaN, or infinite physical values are rejected rather than silently converted into a valid load.

The model stores configurable longitudinal and vertical payload-centre offsets in truck-local coordinates. Positive longitudinal offset is forward; positive vertical offset is above the Rigidbody origin.

## 2. Applying and removing a load

`TruckVehicleController.SetPayload` is the single runtime entry point for changing the aggregate load.

On acceptance it:
1. Stores the active non-empty payload, or clears it for an empty bed.
2. Sets Rigidbody mass to the configured kerb mass baseline (minimum 100 kg, matching initialisation) plus payload mass.
3. Calculates the combined local centre of mass using a mass-weighted average of the truck kerb mass and payload mass.
4. Recalculates WheelCollider sprung masses after suspension initialisation, then reapplies each wheel's spring and damper using its newly calculated sprung mass and the owning axle's tuning values.
5. Emits a suspension diagnostic snapshot after the next physics step.

Passing `null` or a zero-volume payload clears the bed and restores the truck's configured kerb-mass centre of mass. Repeated calls with progressively smaller volume and/or density support aggregate unloading. The game should update the payload centre offset as the remaining material shifts during tipping; a fixed offset is only a simplified load model.

## 3. Axle load distribution

The controller delegates sprung-mass calculation to Unity's WheelCollider system using the current Rigidbody mass, centre of mass, wheel positions and suspension geometry. It does not assign equal axle shares or use guessed manufacturer axle-load percentages.

Each configured axle group exposes:
- Total sprung mass in kilograms.
- Its share of the total sprung mass.

These values are suitable for diagnostics and future telemetry. They are not a substitute for validating tyre loads, axle ratings, suspension travel, or real-world weight distribution.

## 4. Runtime validation rules

A payload is rejected if:
- Volume, density or centre offsets are negative where not physically meaningful, NaN, or infinite.
- A non-empty volume has zero density.
- Aggregate payload mass exceeds the truck profile's maximum payload mass.
- Aggregate volume exceeds body capacity multiplied by the configured fill factor.

A rejected payload leaves the previously applied Rigidbody mass, centre of mass and active payload unchanged.

## 5. Required Unity validation before production

Run the following in a representative truck prefab after its real WheelColliders and axle groups are configured:

1. Empty bed: verify Rigidbody mass and centre of mass match the truck profile.
2. Add a known volume/density pair: verify the mass delta equals volume × density.
3. Shift the payload centre forward and upward: verify the combined centre of mass moves in the expected direction.
4. Remove the load in several increments: verify mass and centre of mass return smoothly toward the empty state.
5. Test a load beyond the mass limit and another beyond the volume limit: both must be rejected without changing the previously applied load.
6. Compare per-axle sprung-mass diagnostics empty and loaded, on level ground, then under representative uneven-ground contact.
7. Repeat with all five production truck prefabs and their actual axle layouts.

Do not enter guessed axle-load percentages or claim manufacturer suspension settings. Spring rate, damping, target deflection, payload centre offsets and truck kerb mass require per-prefab calibration.

No Unity compile, Edit Mode test, Play Mode test, Android build or device profiling is implied by this code/documentation change.
