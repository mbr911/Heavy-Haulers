# Vehicle Asset Production Specification

Status: Production baseline draft  
Target: Unity 6.6, Android

## Current visual asset progress (user-confirmed)

- Orthographic/multi-view reference sheets are complete for the original five trucks.
- The Ural NEXT 55571-5121-74 was added as the sixth approved truck after the original visual reference batch; its approved visual sheet and 3D model are not yet recorded in this repository.
- The DAF 1600 F218 3D model is complete.
- Toyota DA116, Shacman F3000, Renault Kerax 380.34, Hino 700 ZS 4041 and Ural NEXT 55571-5121-74 3D models remain to be completed.
- The completed DAF model and reference sheets have not yet appeared as imported model assets in this repository tree; treat this as confirmed production progress, not as a claim that Unity prefabs are already integrated.  
Applies to: The six approved trucks; Ural visual production is pending its own approved reference sheet.  
Authority: User-approved Gemini vehicle images and project-approved specifications

## 1. Reference authority and change control

The approved Gemini image for each truck is the primary visual authority for that truck. Do not replace it with generic web images, a visually similar truck, or an assumed manufacturer variant.

The generated multi-view sheets are preferred for modelling when available. Until a sheet exists, use the approved primary image and mark hidden geometry as provisional. Do not invent unseen mechanical details and do not block the first modelling pass on details that can be safely kept simple.

A visual change to an approved truck is not required merely because a generic reference differs. Record proposed changes for a later review; do not silently alter an approved design.

## 2. Approved launch fleet

| ID | Vehicle | Axle / drive configuration | Dump body | Visual constraints |
|---|---|---|---|---|
| daf-1600-f218 | DAF 1600 F218, first-generation F218 cab | Two axles, per user correction | 6 m³ | Use the approved Gemini image as the visual authority. Preserve the approved cab, front, colours and body appearance. |
| toyota-da116-1976 | Toyota DA116, 1976, long bonnet | Not fixed in this document; follow the approved image | 6 m³ | Preserve the long-bonnet DA116 identity and the approved Gemini design. |
| shacman-f3000 | Shacman F3000 | 6×4 | 16 m³ reference configuration; capacity may be a later body option | White cab. No Sudanese flag or Sudanese plate. |
| renault-kerax-380-34 | Renault Kerax 380.34 | 6×4 | 16 m³ | Preserve the approved Kerax cab. Dump body design is shared visually with Hino. |
| hino-700-zs-4041 | Hino 700 ZS 4041 | 6×4 | 18 m³ | Preserve the approved Hino 700 cab. Dump body design is shared visually with Renault. |
| ural-next-55571-5121-74 | Ural NEXT 55571-5121-74 | 6×6 | Factory rear-tip body options: 8 m³ bucket, 8.5 m³ box, 10 m³ bucket, 11.5 m³ box | Visual reference sheet is pending. Do not invent cab/body appearance; use the approved Ural reference once supplied/approved. |

The approved fleet order and identities are fixed for the launch scope. Do not substitute another model or silently change an axle configuration.

## 3. Source-of-truth data versus provisional data

Keep these categories separate in modelling notes and Unity data:

- **Approved:** explicitly confirmed fleet identity, drive/axle configuration, body capacity, and visible design in the approved Gemini image.
- **Sourced technical data:** engine, gearbox, axle, brake and other mechanical specifications already recorded in the project's approved technical notes.
- **Provisional:** dimensions inferred from images, unseen chassis details, exact suspension geometry, hydraulic cylinder placement, hidden tanks, exhaust routing, battery boxes, rear lamp construction, and other unverified geometry.

Do not turn a provisional estimate into a real-world specification. Where a physical dimension is not confirmed, use a temporary modelling estimate clearly labelled provisional and replace it when reliable measurements or references become available.

## 4. Unity asset folder and prefab convention

Use a consistent structure for each truck:

```text
Assets/HeavyHaulers/Vehicles/
  Shared/
    Materials/
    Textures/
    Meshes/
    Prefabs/
  DAF1600F218/
    Models/
    Materials/
    Textures/
    Prefabs/
    References/
  ToyotaDA116/
    Models/
    Materials/
    Textures/
    Prefabs/
    References/
  ShacmanF3000/
    Models/
    Materials/
    Textures/
    Prefabs/
    References/
  RenaultKerax38034/
    Models/
    Materials/
    Textures/
    Prefabs/
    References/
  Hino700ZS4041/
    Models/
    Materials/
    Textures/
    Prefabs/
    References/
```

Do not create empty folders just to satisfy this document. Add folders with the first real asset. Keep source reference images in the relevant References folder only after the user supplies the approved files to the repository.

Recommended prefab hierarchy:

```text
Truck_<TruckId>
  PhysicsRoot                 (Rigidbody and vehicle controller)
  Chassis
    Frame
    Axles
    FuelAndUtilityComponents
  Cab
    CabBody
    Glass
    Mirrors
    Lights
    Interior
  DumpBody
    BodyShell
    Tailgate
    HydraulicRig
  Wheels
    WheelColliders
    WheelVisuals
  VisualOnly
```

Names may be adapted to the imported model, but keep physics objects and visual meshes separable. The cab, chassis, wheels and dump body must not be fused into one unmanageable mesh.

## 5. Scale, orientation and pivots

- Use Unity's standard scale: 1 Unity unit = 1 metre.
- Use Unity Y-up and Z-forward consistently.
- Apply model scale and rotations before final prefab setup.
- Place the vehicle root at a documented ground-level reference point near the chassis centreline. Keep the chosen origin consistent across all six trucks.
- Set wheel collider positions from measured wheel centres, not from visual guesses alone.
- Keep the dump-body pivot at the actual hinge axis. The body mesh and tailgate must remain separate moving parts where the design requires it.
- Do not invent exact overall dimensions or wheelbase values. Populate them only from approved technical data or reliable measurements.

## 6. Mesh and material construction

Separate major parts to support animation, damage, optimisation and later replacement:

- Cab shell, doors, glazing, mirrors and lights.
- Chassis rails, cross-members, axles and suspension visuals.
- Each wheel and tyre assembly.
- Dump-body shell, floor, side panels, reinforcing ribs and tailgate.
- Hydraulic cylinder and visible linkage as separate parts when their geometry is confirmed.

Use shared materials for genuinely shared material types (rubber, glass, painted metal, unpainted metal, lamps), but do not force different truck designs to share meshes.

Use physically plausible roughness and metallic values. Avoid excessive chrome, decorative labels, invented badges and unnecessary small geometry. Preserve the approved colours and markings from each Gemini reference.

## 7. LOD and Android performance starting targets

These are initial authoring targets, not verified device limits. Profile and adjust on the target Android device.

| Level | Starting screen-relative transition | Content |
|---|---:|---|
| LOD0 | 100% to 55% | Full silhouette, cab details, wheels, lamps, mirrors and body details visible at gameplay distance. |
| LOD1 | 55% to 20% | Reduce hidden chassis detail, small fasteners and interior detail; preserve silhouette and wheel shape. |
| LOD2 | 20% to 5% | Simplified cab, chassis, wheels and dump body; preserve recognisable silhouette. |
| Cull | Below 5% | Disable renderer when visually safe; no billboard is required for the initial fleet implementation. |

- Keep collision geometry independent of render meshes.
- Prefer simple primitive or low-poly colliders for chassis and body.
- Use WheelColliders only for the physics wheels; do not add duplicate physics colliders to visual tyre meshes.
- Avoid one GameObject per bolt or tiny repeated detail.
- Use texture atlases only where they genuinely reduce material count without harming authoring.
- Start with 1K–2K textures for major truck materials and smaller maps for minor assets; validate memory, loading and visual quality on device before locking sizes.
- Use mesh compression and sensible texture compression settings supported by the project's active render pipeline and Android target.

## 8. Wheel and axle physics mapping

Visual wheel meshes and WheelColliders must be mapped explicitly. Never infer the drive axle set from the number of visible tyre meshes.

- DAF: configure a two-axle vehicle, matching the approved reference.
- Toyota: follow the axle count and wheel arrangement in its approved image; do not assume a configuration not yet confirmed.
- Shacman, Renault and Hino: configure three axles with 6×4 drive layout; front axle steers, both rear axles are driven.
- Ural NEXT 55571-5121-74: configure three axles with 6×6 drive layout; all three axles are driven, with the front axle steering.
- A dual-tyre wheel end is a visual pair on one axle end, not an additional axle.
- Service braking, parking braking, steering and motor torque assignments must be configured by axle/wheel role, not by array position assumptions.
- The current generated physics test scene is a four-wheel placeholder only. It is not a production truck prefab and must not be reused as the axle layout for the fleet.

## 9. Dump body and payload integration

- Body capacity is a volume limit; payload mass is volume multiplied by the material's bulk density.
- Keep body capacity and maximum payload mass as separate constraints.
- Keep the payload centre of mass configurable per body/truck; do not assume the load centre is at the geometric centre.
- The Renault and Hino use the same approved dump-body visual design, with their respective capacities and vehicle fitment.
- Shacman's initial approved reference body is 16 m³.
- Dump-body animation must rotate around its hinge pivot. The hydraulic rig is visual/kinematic until a validated mechanism is implemented.
- During unloading, reduce aggregate payload mass and update the payload centre of mass over time. Do not simulate individual sand grains or stones as Rigidbody objects.

## 10. Required delivery for each truck

A truck asset is ready for integration only when it has:

1. Approved primary reference image and, when available, approved multi-view sheet.
2. Modelled cab, chassis, wheels and dump body with consistent scale.
3. Separate wheel visual meshes and correctly mapped WheelColliders.
4. Correct axle count, steering axle and driven axle assignments.
5. Working dump-body pivot and a documented provisional/confirmed hydraulic setup.
6. Simplified collision geometry.
7. LOD0, LOD1 and LOD2 with tested transitions.
8. Materials and texture import settings suitable for Android.
9. A prefab with a truck-specific physics configuration.
10. A basic Play Mode validation record: steering, drive, braking, suspension, payload limits, payload centre of mass and tipping animation.

## 11. Current implementation gap and next engineering work

The current prototype has a serializable `TruckPhysicsProfile` and a `TruckVehicleController`, but the generated test-scene builder creates a four-wheel placeholder. It does not create any of the six production truck prefabs.

Before producing production prefabs:

1. Introduce a stable truck-specific configuration asset workflow without breaking the existing prototype scene or tests.
2. Replace assumptions tied to wheel-array ordering with explicit axle/wheel roles.
3. Support the actual wheel and driven-axle layouts required by each truck.
4. Add per-truck payload/body limits and configurable body centre of mass.
5. Build and validate one production prefab at a time, beginning with the truck whose approved model files are available.

No Unity compile, Edit Mode test, Play Mode test, Android build or device profiling is implied by this document or by committing it.

## 13. Per-axle physics setup and load distribution

Each production truck should populate the `axleGroups` array on `TruckVehicleController`
using `TruckAxlePhysicsGroup` entries. Each entry represents one physical axle and contains:

- A stable axle ID (for example `front`, `rear-front`, `rear-rear`).
- Its role: `Steering`, `Driven`, `SteeringAndDriven`, `FreeRolling`, or `Lift`.
- The WheelColliders physically mounted on that axle.
- Its target static suspension deflection, spring-rate multiplier, and damping ratio.

Use one WheelCollider per wheel end. A dual-tyre pair remains one wheel end and must not be represented
as two side-by-side physics colliders.

### Approved layout mapping

| Truck | Axle groups | Roles |
|---|---:|---|
| DAF 1600 F218 | 2 | Front steering role may be assigned from the physical model; driven role remains provisional until confirmed. |
| Toyota DA116 | Follow approved image | Do not assume axle count or drive layout. |
| Shacman F3000 | 3 | Front steering; both rear axles driven. |
| Renault Kerax 380.34 | 3 | Front steering; both rear axles driven. |
| Hino 700 ZS 4041 | 3 | Front steering; both rear axles driven. |

The controller asks Unity to calculate WheelCollider sprung masses from the actual Rigidbody mass,
centre of mass, wheel positions and suspension geometry using `ResetSprungMasses()`. It does not
invent equal axle-load percentages. Per-axle spring and damping settings are then applied using each
wheel's calculated sprung mass. Diagnostic output reports each axle's sprung mass and percentage of
the total, and public read methods expose the same live values for future dashboard/telemetry use.

When axle groups are configured, validation checks that:
- Every WheelCollider belongs to exactly one axle group.
- The driven and steerable wheel arrays match the roles declared by those groups.
- Group count and driven-axle count match known fleet specifications.
- The declared wheel roles and wheel counts agree with the truck's approved layout.

For legacy prototype scenes with no axle groups, the previous all-wheel suspension setup remains as
a compatibility fallback. Production prefabs must configure explicit axle groups before validation.

Axle deflection, spring-rate multiplier and damping ratio are tuning inputs, not manufacturer data.
Start from measured or validated suspension behaviour and tune each axle on a representative loaded
and empty vehicle. Do not copy one truck's tuning values to another without testing.

## 12. Truck-specific technical specification catalog

The source-backed launch-fleet reference data is maintained in
`Assets/HeavyHaulers/Scripts/Vehicle/TruckFleetSpecifications.cs`.

- Each approved truck has its own stable ID and independent specification record.
- Confirmed and sourced values are stored separately from runtime physics tuning.
- Unknown values remain unset (`null`); do not fill them with guessed values.
- Wheel layout validation uses one WheelCollider per wheel end. Dual tyres remain a visual pair on one wheel end, not two physics colliders.
- The DAF record expects four wheel ends from its confirmed two-axle layout; its driven wheel count remains unset.
- Shacman, Renault and Hino each expect six wheel ends, four driven wheel ends and two steerable front wheel ends for their 6×4 layout.
- The DAF engine variant remains undecided (DF615 naturally aspirated or DTD615 turbo).
- Toyota DA116 power and axle layout remain unconfirmed; do not copy DA115C power data onto it.
- Shacman peak torque remains unset pending source confirmation.
- Renault's 9152 kg figure is a chassis reference, not the completed dump truck kerb mass.
- The Hino record is specifically E13C-YR for the 4041 variant.

`TruckVehicleController` checks a matching fleet record during initialization and warns when
its configured axle count, driven axle count, or body capacity conflicts with known fleet data.
These checks are validation only: they do not silently overwrite the inspector's runtime
physics profile. Engine torque curves, kerb mass, payload mass limits, wheelbase, wheel radius,
and gear ratios still require truck-specific calibration before production use.


## 14. Powertrain profile validation and calibration

At initialization, `TruckVehicleController` compares configured engine displacement, rated power, peak torque and forward-gear count against any corresponding sourced values in `TruckFleetSpecifications`. A mismatch is reported as a warning; the controller does not overwrite the prefab's configured values.

Unknown catalog values remain unchecked. In particular:
- DAF 1600 F218 engine variant is not selected, so rated power and peak torque are not validated against a single variant.
- Toyota DA116 rated power and peak torque remain unconfirmed.
- Shacman F3000 peak torque remains unset pending source confirmation.
- Renault Kerax 380.34 and Hino 700 ZS 4041 use the sourced engine output values recorded in the catalog.

When a truck profile has no explicit forward gear-ratio array, the existing prototype ratio spread remains active and a warning is emitted. This is a temporary development fallback, not the truck's real gearbox ratios. The catalog's gearbox name and forward-gear count do not establish individual gear ratios.

Before production calibration, add verified gear ratios and torque-curve data for the exact engine/gearbox variant. Do not infer missing ratios from the gearbox model name alone. Confirm engine braking, clutch engagement, shift interruption, reverse ratio and driveline efficiency in Play Mode with the actual truck mass, tyre radius and axle layout.

These initialization warnings are configuration checks only. They do not prove that the configured powertrain has been physically validated, and no Unity tests or builds are implied.


## 15. Pneumatic brakes and dump-body hydraulic control

### Pneumatic brake foundation
`TruckAirBrakeSystem` provides a configurable reservoir-pressure simulation with compressor charging, system leakage, service-brake air consumption, low-pressure warning, and spring-parking-brake application below a configured pressure threshold. `TruckVehicleController` uses reservoir availability to scale service-brake torque and applies the parking brake to rear wheel colliders when commanded or when the reservoir falls below the spring-brake threshold.

The default pressure and flow values are gameplay tuning placeholders, not manufacturer data. Configure them per truck only after verifying the exact brake system. This is a simplified reservoir model; it does not yet simulate individual tanks, valves, circuits, ABS/EBS, brake temperature, or per-axle pneumatic delays.

### Dump-body hydraulic foundation
`TruckDumpBodyController` rotates an assigned dump-body pivot around a configurable local axis, supports raise/lower commands, and progressively reduces payload volume above the configured discharge angle. Each discharge step calls `TruckVehicleController.SetPayload`, so mass, combined centre of mass and WheelCollider sprung masses are refreshed through the existing payload path.

The component requires a real dump-body pivot and per-prefab calibration of the axis, pivot, angles, movement rates, discharge rate and residual-load centre. A configurable low-speed interlock blocks raising while the truck is moving and commands lowering if the truck exceeds the allowed operating speed. The aggregate discharge model does not simulate individual particles, material heaps, bridging, gate geometry, or hydraulic pressure/force limits. It must not be treated as a finished physical hydraulic simulation until validated with the actual body mesh and materials.

Both components are code foundations only until attached and configured on the six production truck prefabs and tested in Play Mode.


## 16. Fuel tank and consumption foundation

`TruckFuelSystem` provides a configurable tank, current fuel level, refuelling, and aggregate consumption based on estimated engine output power plus idle consumption. When a configured tank is empty, the truck controller suppresses positive engine torque while retaining engine braking and vehicle braking.

Tank capacity and starting fuel are per-prefab configuration. The fleet catalog contains some sourced tank capacities, but this component does not silently assign them. Specific fuel consumption, fuel density and idle burn are calibration inputs and must be replaced with verified engine data or deliberately approved gameplay tuning. A zero-capacity tank disables fuel depletion for prototypes.

The system does not yet include fuel return flow, tank reserve/pickup geometry, fuel gauge animation, refuelling stations, engine start/stall sequences, or temperature/altitude corrections. Those require gameplay and prefab integration.


## 17. Engine torque curves and transmission controls

`TruckPhysicsProfile` supports an optional measured `EngineTorquePoint` curve. Points are interpolated by RPM and validated for finite, ascending RPM values inside the configured idle/redline range. When no measured curve is supplied, the controller retains the documented generic prototype torque approximation; it is not an engine manufacturer's torque curve.

`TruckVehicleController` now supports:
- Automatic mode with configurable upshift/downshift RPM fractions.
- Manual mode with clutch pedal input.
- Manual gear changes are rejected until the clutch is sufficiently disengaged.
- Clutch input reduces transmitted wheel torque and allows engine RPM to decouple from road speed.
- Existing shift interruption, reverse-speed interlock, rev limiter, and configured gear ratios remain active.

Automatic shift thresholds and clutch engagement are gameplay controls, not sourced gearbox calibration. Exact ratios, clutch engagement curves, shift times, engine inertia, gear-dependent torque limits and driveline losses still require measured data and Play Mode tuning. The current model is not a full synchronizer or torque-converter simulation.


Fleet-sourced tank capacities are applied automatically when a `TruckFuelSystem` component is present and its tank capacity is left unset: DAF 1600 F218 120 L, Shacman F3000 400 L, and Hino 700 ZS 4041 330 L. The component's configurable initial-fill fraction determines the starting quantity. Toyota DA116 and Renault Kerax remain unassigned because the current reference catalog does not establish their tank capacities. An explicitly configured prefab capacity is retained and compared against the sourced value with a warning rather than overwritten.


## 18. Editor test coverage and integration gate

The existing Editor test suite at `Assets/HeavyHaulers/Tests/Editor/PayloadMassModelTests.cs` now also covers:
- Measured torque-curve interpolation and rejection of unordered curves.
- Rejection of non-finite gear ratios and payload mass overflow.
- Signed payload centre offsets.
- Air reservoir pressure loss, low-pressure warning and spring-parking-brake activation.
- Sourced fuel-tank capacity, fuel consumption, empty-tank engine cutoff and refuelling.

These are authored tests, not reported passing tests. They still need to be run in the Unity 6.6 Editor test runner. Runtime integration also remains gated on configuring the actual WheelColliders, axle groups, dump-body pivot, fuel tank calibration and air-brake values on each production prefab. Play Mode testing must cover empty/loaded handling, gear shifts, braking at full and low air pressure, dump unloading on level and sloped ground, and fuel depletion/refuelling.


## 19. Production prefab validation command

After the truck prefabs are created, use **Heavy Haulers → Validate Production Truck Prefabs** in the Unity Editor. The validator scans prefabs under `Assets/HeavyHaulers` and checks each `TruckVehicleController` for a valid physics profile, fleet axle and wheel counts, unique wheel assignments, axle-role membership, Rigidbody, explicit axle groups, dump-body pivot, fuel component/tank setup, and sourced fuel/brake component requirements where the fleet catalog provides those facts.

The command is a static prefab-configuration check. It does not instantiate a driving scene, simulate suspension, prove braking performance, or replace Play Mode and device testing. If no production truck prefabs exist yet, it reports that no controllers were found.


## 20. Brake architecture and driver pedal input

### Source-backed brake architecture

- **Shacman F3000 WP10.380E22 6x4 dump configuration:** the available F3000 technical product specification identifies dual-circuit compressed-air service brakes, spring-operated parking/emergency brakes, and an engine exhaust brake. Treat component layout, chamber sizes, pressure settings, ABS fitment and valve part numbers as variant-specific until the exact build sheet/manual is available.
- **Hino 700 ZS-4041:** the ZS-4041 leaflet identifies full-air dual-circuit S-cam drum service brakes, 440 mm drums (front lining 127 mm, rear lining 203 mm), rear spring brakes, ABS, an air dryer and brake blending. The same leaflet lists E13C-TL, while the project engine reference is E13C-YR; use it for the chassis brake architecture only and do not replace the approved engine reference. Exact chamber sizes, slack-adjuster geometry, ECU and pressure settings still require a matching workshop manual.
- **Renault Kerax 380.34:** the current project reference set does not yet contain a matching brake-system technical document for the exact 380.34 build. Do not silently assume ABS/EBS, chamber sizes, brake layout or even a specific valve package from a different Kerax year/market. Keep the system unconfigured until a matching Renault technical specification is supplied or sourced.
- **DAF 1600 F218:** the May 1971 DAF F1600 DF/DTD manual lists three factory brake configurations: vacuum-assisted single-circuit hydraulic; air-assisted dual-circuit hydraulic; or dual-circuit air-operated mechanical with rear spring-brake cylinders. The exact brake option for the approved F218 chassis has not been identified, so leave the prefab unconfigured until its build sheet/chassis code is matched. The manual gives 6.5–7.35 kg/cm² maximum and 5 kg/cm² minimum for the air-pressure options; these values must not be assigned to the F218 prefab until its option is confirmed.
- **Toyota DA116 (1976):** the Toyota parts-catalogue index lists an AIR BRAKE SYSTEM for DA115/116 variants using 5FD/5FO gearboxes. This establishes that air-brake DA116 variants existed, but the project's exact 1976 chassis/transmission code and installed system are not yet matched. Do not assume all DA116 builds use the same brake arrangement.

### Implemented simulation foundations

- `TruckAirBrakeSystem` models compressor speed/load influence, governor cut-in/cut-out, an air-dryer purge event, supply/primary/secondary reservoirs, check-valve-style circuit isolation, circuit leakage, foot-pedal metering, relay response/release lag, low-pressure warning, fail-safe spring-brake latch/release, and pressure-derived S-cam drum torque from chamber area, slack-adjuster/cam gain, lining friction and drum radius. These geometric defaults remain provisional until measured from the installed components.
- `TruckHydraulicBrakeSystem` is a separate hydraulic service-brake foundation with master-line pressure response, booster assist, independently configurable front/rear circuits, fluid integrity loss and leakage.
- `TruckVehicleController` selects the configured brake component, applies front/rear service pressure to corresponding wheel ends, and can pass service torque through the optional `TruckAbsController`. Rear spring brakes use a separate spring-brake torque setting on rear wheel ends.
- `TruckAbsController` provides per-wheel slip estimation and pressure dump/reapply modulation as an ABS foundation. The prefab validator requires this foundation for the sourced Hino and Renault ABS/EBS brake variants. It is not a manufacturer-specific ABS/EBS ECU implementation; sensor topology, modulation frequencies, thresholds and diagnostics must be matched to the installed system.
- `TruckPedalInput` supports independent slider or momentary-button modes for throttle, service brake and clutch. Sliders are vertical; each binding exposes sensitivity, rise/release rates, and slider layout sizing/position methods. Manual clutch engagement has a configurable progressive bite region; clutch input is disabled in automatic mode.

### Production accuracy gates — not yet complete

These are simulation foundations, not a claim of 100% reproduction of a real vehicle. Production fidelity still requires matching service manuals and component part numbers, measured chamber/diaphragm areas, pushrod and slack-adjuster geometry, S-cam/foundation brake dimensions, lining friction curves, drum/disc thermal behaviour, ABS/EBS controller logic and wheel-speed sensors where fitted, exact reservoir volumes, compressor maps, governor settings, pressure-switch thresholds, and measured pedal/valve response. The current generic serialized defaults are tuning placeholders, not factory settings. The current model does not yet reproduce complete EBS/ECU logic, wheel-speed sensor faults, ASR, hill-start control, trailer brake blending, brake wear compensation, air-dryer moisture saturation, compressor thermal protection, or measured pressure-flow characteristics.

The hydraulic component is also a foundation, not a complete vehicle-specific hydraulic circuit: master-cylinder bore/stroke, booster characteristics, proportioning/combination valves, caliper or wheel-cylinder dimensions, fluid compressibility, temperature, pad friction and fade still require verified data. Do not add it to a truck prefab unless its exact brake architecture is confirmed.

The pedal script binds existing Unity UI controls; it does not generate a finished HUD, save layout settings, or prove touch behaviour on a device. Connect the slider/button references in the truck HUD prefab, then implement persistent user layout/sensitivity settings and test on target Android devices.


### Brake-source references reviewed

1. SHACMAN F3000 6×4 dump-truck specification — identifies dual-circuit compressed-air running brakes, spring-controlled parking brake and exhaust brake: https://www.shacman-truck.com/dump-truck/shacman-f3000-6x4-380hp-heavy-duty-dump-truck-for-mining-construction.html
2. Hino 700 ZS-4041 product leaflet — identifies full-air dual-circuit S-cam drum brakes, rear spring brakes, ABS and air dryer: https://hino.com.sa/wp-content/uploads/2020/12/ZS-leaflet.pdf
3. Bendix Air Brake Handbook — charging system, compressor/governor, air dryer, reservoirs, dual service circuits, control valves, actuators and foundation brakes: https://www.anythingtruck.com/instructions/060-AirBrakeHandbook.pdf
4. Renault Kerax 380.34 6×4 technical specification sheet — EBS-controlled dual pneumatic circuits, drum brakes, spring cylinders, APM and compressor data: https://de.scribd.com/document/400536345/Kerax-380-34-6x4-Hd-Le
5. Renault Kerax Euro 5 brochure — describes EBS 5, ABS, emergency braking assistance, engine-brake management, hill-start aid and ASR; this is architectural context and not proof that every 380.34 market variant has the same EBS package: https://mvcommercial.s3.amazonaws.com/uploads/model/brochure/120/renault-kerax-euro5-uk.pdf
6. DAF F1600 DF/DTD May 1971 driver/maintenance manual — factory brake-system alternatives and pressure limits: https://www.oudedaftechniek.nl/wp-content/uploads/2021/05/Daf-F-1600-DF-DTD-Instructieboekje.pdf
7. Toyota DA116L-Q parts-catalogue index — identifies air-brake assemblies for some DA115/116 5FD/5FO variants: https://partsouq.com/en/catalog/genuine/diagram?c=TOYOTA00&number=4409555020
8. Ontario Official Air Brake Handbook — supply subsystem, primary/secondary tanks, service chambers and spring brake diagrams: https://www.ontario.ca/document/print/book/82162

These sources establish architecture and component relationships; they do not supply all exact calibration data for the specific game vehicles. Use the vehicle-specific workshop manual and installed component numbers for final values.


## 20. Truck workshop customization and part-based progression

The intended player workflow is a physical truck workshop, not global gameplay sliders. Handling, braking, traction, speed potential and load capacity must change because a compatible component is installed or removed from that truck.

### Runtime implementation

- `TruckWorkshopSystem` owns the available part catalogue, installed part IDs, compatibility checks, slot replacement, prerequisite/conflict checks, workshop-session gating, and before/after previews.
- `TruckWorkshopPreview` returns a structured list of metrics with before value, after value, delta, unit, whether higher is generally desirable, and an explanation of the trade-off. This is the data contract for the future workshop comparison panel/graph.
- `TruckWorkshopModifiers` aggregates component effects. Multiplicative effects (power, torque, grip, brake torque, gearing, spring/damper rates) multiply; mass, centre-of-mass, payload/body and tank changes add.
- `TruckVehicleController.ApplyWorkshopModifiers` applies the build against a cloned factory profile. It updates engine output, final drive, vehicle mass and centre of mass, tyre friction, suspension spring/damper response, service-brake torque, engine braking and rolling resistance. Reapplying a build starts from the factory profile to avoid cumulative drift.
- `TruckFuelSystem.ApplyWorkshopCapacityDelta` changes tank capacity while preserving the absolute quantity of fuel (clamping only if the new tank is smaller) and without repeatedly accumulating the same installed-part delta.
- Parts can only be installed or removed after the garage/workshop scene calls `BeginWorkshopSession(true)` and the truck is stopped. Preview is read-only and can be requested before confirmation.

### Initial part groups

The starter catalogue includes prototype entries for engine rebuild/turbo, charge-air cooling/radiator, gearbox ratios, clutch, differential, suspension springs/dampers/anti-roll, brake linings/foundation brakes, tyres, chassis, auxiliary fuel tank and dump body.

Turbocharger, radiator, intercooler and clutch upgrades require `TruckPowertrainConditionSystem` on the truck prefab. A turbocharger part activates the turbo thermal path for that truck; an intercooler additionally requires either a factory turbo engine or an installed turbocharger upgrade. Limited-slip differential and anti-roll bar foundations are now connected to wheel/axle physics. The active starter upgrades are still gameplay prototypes, not exact manufacturer-approved parts or confirmed fitments.

### Design and accuracy rules

- No global sliders for stability, brake strength, acceleration or top speed. The player changes the physical build of each truck.
- Every part has a stable ID, slot, category, description, fitment note, compatibility list, prerequisites/conflicts, cost field, and optional visual prefab/mount path. Inspector-authored part definitions override matching starter IDs while missing starter entries are filled automatically.
- Replacing a part in the same slot previews removal of the old part and installation of the new one as a single comparison.
- The preview must show both gains and losses: power-to-mass, torque, mass, COM drop below the chassis reference, grip, spring/effective-damping multipliers, brake torque, gearing, rolling resistance, payload capacity, body volume and fuel capacity. Do not show a ground-referenced static stability index until each production prefab's chassis-origin height and geometry are measured.
- Indicators are not promises of measured lap times, stopping distances or rollover thresholds. Real results depend on tyre/road interaction, brake temperature, axle ratings, load distribution, speed and calibration.
- A capacity increase in the UI must never imply a legal or structural payload increase unless the chassis, axle, tyre and regulatory ratings support it. The prototype dump-body part changes geometric body volume only; payload mass capacity remains unchanged.
- Catalogue values are balancing placeholders. Before production, replace each with exact component part numbers, verified fitment, manufacturer ratings and measured physical data for the specific truck variant.

### Remaining workshop integration gates

The runtime data/API, local per-truck build and condition persistence, metric comparison panel presenter, directional gain/loss bars, thermal/clutch condition model, limited-slip torque-bias foundation and anti-roll force foundation exist. The garage UI scripts are ready for scene hookup: `TruckWorkshopPartListUI` populates selectable part buttons, `TruckWorkshopComparisonPanel` shows before/after metric rows, and `TruckWorkshopZone` opens the workshop only while a truck is stopped inside a trigger. The actual garage scene/prefab is not wired yet: assign the list button prefab (with a legacy UI Text child), comparison panel, metric row prefab (with its bar Image set to Filled), vertical layout, labels and buttons, and configure the trigger collider as Is Trigger. Attach `TruckInstanceIdentity` to every production truck prefab. The ownership/garage record must create and retain one stable unique ID per purchased truck, then call `InitializePersistentId(ownedRecord.instanceId)` immediately after spawning and before the next frame. Runtime-generated fallback IDs are session-only and are deliberately not treated as durable ownership IDs.

Recommended ownership/spawn contract (the garage/ownership manager is not present in the current repository yet):

```csharp
// Create this once when the player purchases/receives a truck and persist it in the owned-vehicle record.
ownedRecord.instanceId = TruckInstanceIdentity.CreateNewOwnershipId();

// When spawning that owned truck, inject the saved ID immediately after Instantiate.
GameObject truck = Instantiate(truckPrefab);
TruckInstanceIdentity identity = truck.GetComponent<TruckInstanceIdentity>();
if (identity == null || !identity.InitializePersistentId(ownedRecord.instanceId))
{
    Destroy(truck);
    throw new System.InvalidOperationException("Truck prefab is missing a valid persistent identity.");
}
```

Do not generate a new ownership ID each time the same saved truck is spawned. Economy charging/refunds, production 3D part prefab authoring and exact VIN/chassis fitment, save-system migration, and vehicle-specific calibration remain incomplete. Do not describe the prototype catalogue as manufacturer-approved or the scene UI as integrated until those steps are completed and tested.


### Workshop physics expansion

- Limited-slip differential parts now bias wheel torque toward the slower wheel on each configured driven axle when wheel-speed divergence indicates wheelspin. This is a simplified torque-bias foundation; exact differential type, preload, ramp angles, locking ratio and inter-axle differential behaviour still require matching axle data.
- Anti-roll bar parts now apply paired vertical forces across the left/right wheel ends of each configured axle. The added roll stiffness reduces body roll while increasing lateral load transfer; axle-specific bar rates and link geometry still require source data.
- Wheel spacer parts physically widen the WheelCollider track by moving wheel-end transforms from their factory positions. This affects track width and the static stability indicator, but the actual spacer fitment, scrub radius, wheel-bearing leverage and body clearance must be verified per truck.
- `TruckPowertrainConditionSystem` models engine coolant heat balance, charge-air temperature, thermal torque derating, clutch temperature and clutch wear/capacity loss. Radiator upgrades modify cooling capacity; intercoolers require a turbocharged engine configuration; heavy-duty clutches raise torque capacity. The thermal capacities, heat fractions, cooling curves and wear rates are provisional calibration values, not factory measurements.
- Fuel mass is now tracked relative to the kerb-mass reference fuel level and changes Rigidbody mass as fuel is consumed or an auxiliary tank is installed. The preview separately shows full-tank fuel mass.
- Installed part IDs, fuel quantity, engine temperature, charge-air temperature, clutch temperature and clutch wear persist locally using versioned PlayerPrefs data after `TruckInstanceIdentity.InitializePersistentId(ownedRecord.instanceId)` assigns a stable unique ID. No model-ID fallback is used, so two trucks of the same model cannot accidentally share a build. Runtime-generated IDs are session-only; the garage/purchase record must persist the ownership ID across sessions.
- The comparison panel uses a reusable metric-row prefab with before/after values and a directional gain/loss bar. The garage scene must assign the row prefab, labels, buttons, and call `BeginWorkshopSession(true)` only after the truck is actually inside the workshop. `TruckFleetPrefabValidator` also checks for the identity component and explicit pneumatic axle-circuit assignments.



## Per-truck selectable driveline controls

HUD switches must be driven by the exact truck's source-backed capability data, never by a fleet-wide default. TruckFleetSpecification keeps confirmed installed driveline hardware separate from confirmed driver-selectable controls. The HUD must use HasConfirmedSelectableControl, never infer a switch from HasConfirmedDrivelineFeature.

- Hino 700 ZS-4041: the approved reference identifies tandem rear-axle hardware with an **inter-axle differential lock**. The exact cab switch/control method is not yet confirmed, so the HUD must not show a button until a matching operator manual or cab reference verifies it.
- DAF 1600 F218, Toyota DA116 (1976), Shacman F3000 and Renault Kerax 380.34: the current project references do not confirm a selectable differential-lock control.
- No launch truck currently has source-confirmed selectable AWD/4WD. A 6x4 drive layout describes driven axles; it does not prove a driver-selectable AWD mode.

The hardware registry is metadata only. No selectable diff-lock or AWD/4WD control is currently confirmed for display on any launch truck, and no runtime lock actuation is implemented. Do not display an unverified switch, and do not make an unavailable switch appear merely because another truck has the underlying hardware. Add a feature only after the exact chassis/axle specification or matching operator manual confirms it.
