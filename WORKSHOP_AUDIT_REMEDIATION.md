# Workshop Static Audit — Remediation Status

Branch: chatgpt-edits

This note records code changes made from the supplied static audit. It does not claim that Unity compilation, Edit Mode tests, Play Mode tests, or Android builds have run.

## Implemented in code

- **E1 — Compile signature:** TruckWorkshopMetricRowUI.Bind now matches the one-argument call from the comparison panel.
- **E2 — Build dependencies:** workshop previews, installs, removals, replacements, and saved-build loading validate the resulting set as a whole. Slot uniqueness, required/incompatible IDs, turbo capability, required subsystems, and compatibility are checked independent of saved-list order.
- **E3 — Persistence safety:** saved JSON parsing is guarded; supported save versions are checked; invalid saved builds are rejected without overwriting the prefab fallback. The prefab build is retained while loading a saved set.
- **E4 — Tyre grip accumulation:** both surface-change and workshop-refresh paths start from cached factory friction curves before applying surface grip and the workshop multiplier.
- **E5 — Auxiliary tank:** capacity changes preserve absolute litres and clamp only if the new capacity is smaller. The auxiliary tank requires an enabled fuel system with a defined factory capacity, so an unknown/zero-capacity truck cannot install it.
- **E6 — Centre of gravity:** clarified that the serialized value is a downward local-Y offset from the chassis reference. The preview now reports that offset consistently with runtime and no longer presents a misleading ground-referenced stability index; actual rollover margin remains deferred until each prefab's chassis-origin height and geometry are measured.
- **E7/E8 — Charge air:** charge-air torque availability is capped at 1.0. Charge-air heat and cooling calibration were increased to make the intercooler upgrade produce a measurable temperature/availability difference; a regression test was added.
- **E9 — Clutch heat:** clutch heat now uses estimated transmitted torque multiplied by the actual engine-to-gearbox-input shaft speed difference. Wear derives from normalized shaft-speed slip; neutral and shift interruption do not heat the clutch, and a fully disengaged clutch transmits no torque. A regression test compares slipping, speed-matched and disengaged cases.
- **E10 — Differential lookup:** the per-wheel Array.Exists closure was replaced with an indexed loop.
- **E11 — Rolling resistance:** resistance now scales with Rigidbody mass, the workshop tyre multiplier, and the average rolling-resistance coefficient of contacted surface profiles.
- **E12 — Brakes:** the workshop lining multiplier is applied before ABS modulation. Brake overhaul no longer adds a second arbitrary torque multiplier; actual wear repair remains unimplemented until brake wear exists.
- **E13 — Part semantics:** final-drive upgrades are named as final-drive changes rather than gearbox gear-spacing changes. The redundant exhaust-brake upgrade is hidden for the Shacman F3000, whose fleet spec already lists one.
- **E14 — Anti-roll:** suspension displacement is used in metres with the configured N/m stiffness; the conventional restoring-force direction pushes the more-compressed side of the chassis upward and the more-extended side downward. The sign still requires confirmation in a controlled Unity body-roll test.
- **R1 — Workshop zone:** trigger presence is registered on Enter/Exit rather than depending on repeated Stay callbacks. Installation/removal still checks that the truck is stopped at action time. Instantiated workshop visuals have their colliders disabled and child rigidbodies made kinematic to avoid false occupants and physics side effects.
- **R4 — Rigidbody writes:** fuel-driven mass and COM are only written when the target changes beyond a small threshold.
- **R5 — Brake circuit mapping:** axle groups now expose explicit front-circuit assignment fields. Production prefabs must set them; the controller retains its old Z-position fallback until they are configured.

## Still requires project integration or Unity verification

- **E15 — Unique truck identity and state persistence:** added `TruckInstanceIdentity`, stable-ID injection through `InitializePersistentId`, an ownership-ID generator for the future garage purchase flow, and a session-only fallback that is explicitly not treated as durable. Version 3 workshop saves now include fuel quantity, engine temperature, charge-air temperature, clutch temperature and clutch wear. The repository still has no purchase/garage ownership registry or truck spawn manager, so that future system must persist each ID and inject it before the truck's first frame.
- **R2 — Suspension damping:** the preview now reports the effective damping-ratio (ζ) multiplier after both damper and spring-rate changes, matching the runtime coefficient calculation. Runtime response still needs measurement.
- **R3 — Static suspension deflection:** record loaded and unloaded WheelCollider compression for each spring setup in Play Mode.
- **R5 — Axle setup:** explicit front/rear circuit fields are now required by the production validator whenever a pneumatic brake system is present. Assign them on every production axle group; the runtime Z-position fallback remains only for prototype/unconfigured prefabs.
- **R6 — Track width:** wheel colliders move, but chassis geometry, wheel meshes, mudguards, and other colliders need coordinated prefab-level fitment.
- **R7 — Power units:** fleet rated-power data still needs an explicit hp/PS unit convention and verified source values.
- **R8 — UI allocations:** part-list refresh now requests lightweight availability previews without constructing the full before/after metric arrays. Profile the remaining allocations on Android after the garage UI is wired.
- **Part compatibility:** the starter catalogue now declares explicit compatibility lists. Turbo/intercooler and driven-axle/brake-specific parts are restricted to the matching launch configurations; remaining general gameplay parts stay marked provisional until physical dimensions and manufacturer fitments are confirmed.
- **Unity validation:** compile the project, run all Edit Mode tests, inspect the anti-roll direction with a controlled body-roll test, and profile Android GC/physics after prefab wiring.

## Important production constraints

- Starter catalogue fitments and values remain prototypes, not manufacturer-certified parts.
- Production truck prefabs still need workshop/condition/identity components, stable IDs injected by the future ownership/spawn pipeline, axle circuit assignments, and visual mounts.
- No Unity or Android build result is claimed by this remediation note.

- **Per-truck HUD controls:** added separate registries for confirmed driveline hardware and confirmed cab-selectable controls. Hino 700 ZS-4041 has documented inter-axle differential-lock hardware, but its exact cab control method is not yet confirmed; no selectable diff-lock or AWD/4WD switch is approved for display on any launch truck. The HUD must gate controls on the selectable-control registry, not hardware fitment.
