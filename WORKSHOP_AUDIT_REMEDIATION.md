# Workshop Static Audit — Remediation Status

Branch: chatgpt-edits

This note records code changes made from the supplied static audit. It does not claim that Unity compilation, Edit Mode tests, Play Mode tests, or Android builds have run.

## Implemented in code

- **E1 — Compile signature:** TruckWorkshopMetricRowUI.Bind now matches the one-argument call from the comparison panel.
- **E2 — Build dependencies:** workshop previews, installs, removals, replacements, and saved-build loading validate the resulting set as a whole. Slot uniqueness, required/incompatible IDs, turbo capability, required subsystems, and compatibility are checked independent of saved-list order.
- **E3 — Persistence safety:** saved JSON parsing is guarded; supported save versions are checked; invalid saved builds are rejected without overwriting the prefab fallback. The prefab build is retained while loading a saved set.
- **E4 — Tyre grip accumulation:** both surface-change and workshop-refresh paths start from cached factory friction curves before applying surface grip and the workshop multiplier.
- **E5 — Auxiliary tank:** capacity changes preserve absolute litres and clamp only if the new capacity is smaller. The auxiliary tank requires an enabled fuel system with a defined factory capacity, so an unknown/zero-capacity truck cannot install it.
- **E6 — Centre of gravity:** the lightweight chassis prototype now increases the positive COM-height value, which lowers the Rigidbody COM because the controller applies it as negative local Y. The stability figure remains a geometry-only indicator, not a loaded rollover prediction.
- **E7/E8 — Charge air:** charge-air torque availability is capped at 1.0. Charge-air heat and cooling calibration were increased to make the intercooler upgrade produce a measurable temperature/availability difference; a regression test was added.
- **E9 — Clutch heat:** clutch heat is based on estimated transmitted torque multiplied by slip angular speed. The automatic launch path supplies a partial thermal engagement at low speed so launch slip is represented.
- **E10 — Differential lookup:** the per-wheel Array.Exists closure was replaced with an indexed loop.
- **E11 — Rolling resistance:** resistance now scales with Rigidbody mass, the workshop tyre multiplier, and the average rolling-resistance coefficient of contacted surface profiles.
- **E12 — Brakes:** the workshop lining multiplier is applied before ABS modulation. Brake overhaul no longer adds a second arbitrary torque multiplier; actual wear repair remains unimplemented until brake wear exists.
- **E13 — Part semantics:** final-drive upgrades are named as final-drive changes rather than gearbox gear-spacing changes. The redundant exhaust-brake upgrade is hidden for the Shacman F3000, whose fleet spec already lists one.
- **E14 — Anti-roll:** suspension displacement is used in metres with the configured N/m stiffness, and the restoring force direction has been reversed based on the WheelCollider extension geometry. This still requires a Unity roll test.
- **R1 — Workshop zone:** trigger presence is registered on Enter/Exit rather than depending on repeated Stay callbacks. Installation/removal still checks that the truck is stopped at action time. Instantiated workshop visuals have their colliders disabled and child rigidbodies made kinematic to avoid false occupants and physics side effects.
- **R4 — Rigidbody writes:** fuel-driven mass and COM are only written when the target changes beyond a small threshold.
- **R5 — Brake circuit mapping:** axle groups now expose explicit front-circuit assignment fields. Production prefabs must set them; the controller retains its old Z-position fallback until they are configured.

## Still requires project integration or Unity verification

- **E15 — Unique truck identity:** no spawn/purchase caller currently invokes ConfigureTruckInstanceId. The system now logs when an empty ID is supplied, but the spawn/purchase pipeline must assign a stable, unique ID per truck instance. Clutch wear, thermal state, and fuel quantity are not yet part of workshop persistence.
- **R2 — Suspension damping:** the UI now explicitly labels the value as a damping-ratio (ζ) multiplier. The physical damper coefficient also varies with spring rate; runtime response still needs measurement.
- **R3 — Static suspension deflection:** record loaded and unloaded WheelCollider compression for each spring setup in Play Mode.
- **R5 — Axle setup:** explicitly mark front/rear brake circuits on every production axle group; the fallback remains for unconfigured prefabs.
- **R6 — Track width:** wheel colliders move, but chassis geometry, wheel meshes, mudguards, and other colliders need coordinated prefab-level fitment.
- **R7 — Power units:** fleet rated-power data still needs an explicit hp/PS unit convention and verified source values.
- **R8 — UI allocations:** part-list refresh still builds full previews for each catalogue item; a lightweight availability query should replace that when UI profiling is performed.
- **Unity validation:** compile the project, run all Edit Mode tests, inspect the anti-roll direction with a controlled body-roll test, and profile Android GC/physics after prefab wiring.

## Important production constraints

- Starter catalogue fitments and values remain prototypes, not manufacturer-certified parts.
- Production truck prefabs still need workshop/condition components, unique spawn IDs, axle circuit assignments, and visual mounts.
- No Unity or Android build result is claimed by this remediation note.