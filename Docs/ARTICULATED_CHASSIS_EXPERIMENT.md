# Articulated chassis experiment (opt-in)

## Status

This is an isolated experimental safety gate. It does not replace or modify
`TruckVehicleController` and it is disabled by default. Production trucks continue
to use the existing single-`Rigidbody` path unless a prefab is deliberately configured
for this experiment.

## Required prefab layout

1. Create separate front and rear chassis section objects, each with its own
   `Rigidbody` and the correct colliders for that section.
2. Parent each section's `WheelCollider` objects under the section that physically
   carries that axle. A wheel must resolve `attachedRigidbody` to its assigned section.
3. Add a `ConfigurableJoint` to the front section and set its `connectedBody` to
   the rear section. Configure linear/angular motion, limits, projection, and
   spring/damper values from the actual chassis design; do not copy generic values
   across trucks.
4. Add `TruckArticulatedChassisExperiment` to the vehicle root and assign both
   section bodies, the joint, and their wheel arrays.
5. Keep **Experiment Enabled** off for normal builds. Use the component context
   menu to validate references before a controlled Unity test.

## Rollback

Call `SetExperimentEnabled(false)` or clear **Experiment Enabled**. The component
disables only its experimental joint. The production controller and its original
single-body setup remain in the project unchanged.

## Important integration boundary

This first commit supplies the isolated articulation gate and structural validation;
it does not automatically split an existing truck prefab, redistribute the production
controller's mass/payload calculations, or retarget drivetrain/brake logic across
multiple bodies. Those operations must be performed and calibrated on one dedicated
test prefab in Unity before enabling the experiment. Do not enable it on fleet prefabs.

Unity Play Mode validation is still required for joint stability, suspension response,
braking/drive torque routing, payload center of mass, and Android performance.
