# Heavy Haulers

A Sudan-inspired heavy dump-truck simulation for Android, built with Unity 6.6.

## Project continuity / recovery

If a ChatGPT conversation is interrupted or a new assistant/session must continue this project, read [`PROJECT_CONTINUITY_HANDOFF.md`](Assets/HeavyHaulers/Docs/PROJECT_CONTINUITY_HANDOFF.md) first. It records the approved scope, verified repository state, operating constraints, next actions, and update rules. Treat the current Git branch and its files as the source of truth; do not rely on chat summaries alone.

## Current milestone

The repository contains an early Unity foundation and a generated vehicle physics test-scene workflow. This remains a prototype, not a validated heavy-truck simulator.

## Open the project

1. Clone the repository and switch to `chatgpt-edits`.
2. Open the repository root in Unity Hub with Unity 6.6.
3. Allow Unity to import assets, generate any missing `.meta` files, and resolve packages.
4. Confirm **Active Input Handling** is set to **Input System Package (New)** or **Both** in Project Settings → Player → Other Settings.
5. In Unity, select **Heavy Haulers → Create Vehicle Physics Test Scene**.
6. Press Play.

Unity-generated `.meta` files and editor settings should be committed after the first import. Do not hand-edit Unity's generated ProjectSettings assets.

### Prototype controls

- **W / Up Arrow:** throttle
- **A / D or Left / Right:** steering
- **Space / Down Arrow:** service brake
- **S:** handbrake
- **E / Q:** upshift / downshift
- **R:** request reverse (accepted only near standstill)
- **F:** first gear
- **N:** neutral

The generated test vehicle is a four-wheel-drive placeholder. Its suspension is sized from current Rigidbody mass and recalculated when a payload is applied. The controller supports optional starting payload assignment in the Inspector.

## Visual asset production status

- User-confirmed: orthographic/multi-view reference sheets are complete for the original five trucks.
- The Ural NEXT 55571-5121-74 was subsequently added as the sixth truck in the small-capacity tipper family; its visual reference/model production is still pending in this repository.
- User-confirmed: the DAF 1600 F218 3D model is complete.
- Remaining 3D models: Toyota DA116, Shacman F3000, Renault Kerax 380.34, Hino 700 ZS 4041 and Ural NEXT 55571-5121-74.
- The current Git tree does not yet contain imported vehicle model files or production truck prefabs; completion status above records the external modelling workflow, not Unity integration.

## Current implementation boundaries

- Payload mass is volume × bulk density; both payload mass and body volume capacity are checked.
- Payload center of mass is combined through one tested mass-weighted calculation.
- The optional dual-circuit pneumatic model includes compressor/governor cycling, supply/primary/secondary reservoirs, leakage, metered pedal pressure, relay response, fail-safe rear spring brakes, and pressure-derived drum-brake torque. The optional hydraulic model is separate and supports independently failing front/rear circuits. An optional wheel-slip ABS foundation modulates brake demand.
- The truck HUD can bind throttle, service brake and clutch independently to vertical sliders or momentary touch buttons, with per-pedal sensitivity and progressive response. Manual clutch bite is progressive and clutch input is disabled in automatic mode.
- Brake architecture notes are source-backed but variant-specific: Shacman F3000, Renault Kerax 380.34 and Hino 700 ZS-4041 have documented pneumatic systems; DAF F1600 has three documented brake options and its exact F218 chassis option is unresolved; Toyota DA116 parts catalogues show air-brake variants but the project's exact chassis code is unresolved.
- Engine torque can use an optional measured RPM/torque curve; the generic fallback remains provisional until exact engine data is supplied.
- The transmission supports automatic shift thresholds and manual clutch input. Gear ratios and clutch/shift calibration remain per-truck setup tasks.
- Payload changes update Rigidbody mass, weighted centre of mass, WheelCollider sprung masses and per-axle suspension tuning.
- Brake simulation remains an engineering foundation, not a 100% reproduction: exact component-level chamber geometry, valve/ECU part numbers, pressure-flow calibration, manufacturer-specific ABS/EBS logic, ASR, hill-start and brake blending, brake thermal/fade behaviour and matching workshop-manual data remain required.
- The optional fuel component models sourced tank capacities where known, configurable fuel consumption, refuelling and empty-tank engine cutoff.
- A versioned company career save stores integer-unit funds, owned-truck records and active-truck selection, with temporary-file writes and backup recovery. An ownership-aware prefab catalog and spawn service inject the saved truck ID before the first runtime frame. The garage scene, production prefabs, catalog asset, currency display and vehicle prices remain outstanding. See [company save and ownership](Assets/HeavyHaulers/Docs/COMPANY_SAVE_AND_OWNERSHIP.md) and [truck prefab pipeline](Assets/HeavyHaulers/Docs/TRUCK_PREFAB_PIPELINE.md).
- `CompanyCareerBootstrap` now preflights scene dependencies before loading/creating a career, connects material-stockpile, contract-board and garage services, and spawns the active truck; successful initialization is idempotent. It still needs to be attached and configured in the first gameplay scene in Unity; no production scene or prefab has been generated yet.
- Career saves now ask the contract board to commit pending physical-delivery progress before any other save transaction, preventing a vehicle payload update from being persisted without its matching delivery progress. Rejected vehicle state blocks all vehicle-state transactions until it is resolved. Touch pedals and steering are released on app pause/focus loss; suspension diagnostics are off by default and payload suspension refresh is rate-limited.
- Delivery contracts now require physical dump-body discharge at the assigned destination, support partial deliveries and persist delivery progress (introduced in career schema v4). Career schema v5 stores owned-truck vehicle state and commits delivery progress, final reward/completion, fuel purchases, maintenance payments and material loading with the associated truck state in one career-save transaction. See [company contracts](Assets/HeavyHaulers/Docs/COMPANY_CONTRACTS.md). The read-only [Claude review checkpoint](Assets/HeavyHaulers/Docs/CLAUDE_REVIEW_CHECKPOINT.md) is prepared for the first PC/Unity audit.
- Material inventory stockpiles were introduced in career save schema v3. Trigger-bound loading stations enforce material identity, truck payload mass and body-volume limits while allowing partial loads; garage-spawned trucks commit stockpile withdrawal and payload state atomically in career schema v5. Physical loader animation and material purchasing are still outstanding; see [material inventory and loading](Assets/HeavyHaulers/Docs/MATERIAL_INVENTORY_AND_LOADING.md).
- Fuel purchasing now has a trigger-bound station with explicit integer-unit pricing, tank-capacity checks and atomic company-funds/vehicle-state saving for garage-spawned trucks. Station UI remains outstanding; see [fuel purchasing stations](Assets/HeavyHaulers/Docs/FUEL_PURCHASING_STATIONS.md).
- Powertrain condition now tracks configurable engine wear and clutch wear, persists through owned-truck career state, and provides a priced maintenance bay whose payment and repair state commit atomically for garage-spawned trucks. Tyre, brake and gearbox wear are still outstanding; see [powertrain wear and maintenance](Assets/HeavyHaulers/Docs/POWERTRAIN_WEAR_AND_MAINTENANCE.md).
- The dump-body component drives a configurable pivot and progressively unloads aggregate payload above its discharge angle.
- Steering, engine braking, aerodynamic drag, air-brake calibration, fuel consumption and dump-body motion remain prototype systems requiring Play Mode calibration.
- SurfaceGrip profiles can be assigned to terrain colliders; each grounded wheel reads its current surface every physics step, and forward/sideways WheelCollider stiffness responds to that surface. Soft-ground sinkFactor increases bogging/rolling resistance and reduces available grip as wheel slip rises, while firm ground avoids the soft-ground slip penalty. Physical terrain deformation, visible tyre sink, and dedicated self-recovery/winch behaviour are not yet modelled. Road sections can now be authored with elevation changes, crossfall, potholes, ruts, broken edges and mixed per-section surface profiles; connected production roads still need to be authored in Unity. See [road surface authoring](Assets/HeavyHaulers/Docs/ROAD_SURFACE_AUTHORING.md) and [road network catalog and junction authoring](Assets/HeavyHaulers/Docs/ROAD_NETWORK_CATALOG.md).
- The open-world runtime currently has a data-driven chunk catalog and truck-following streamer. A Unity Editor command generates a deterministic 5×5 terrain prototype, chunk prefabs, five provisional surface profiles and a catalog; run **Heavy Haulers → World → Generate Prototype Terrain (5x5)** after opening Unity. The generator and runtime region catalog sources are committed, but generated terrain assets and a bootstrap scene are not yet present in this branch. The approved first world is the connected Atbara–Ad-Damar–Abu Saffar region; the final playable polygon will be derived from the GIS source package. See [world regions and geographic scale](Assets/HeavyHaulers/Docs/WORLD_REGIONS_AND_SCALE.md), [procedural prototype terrain](Assets/HeavyHaulers/Docs/PROCEDURAL_PROTOTYPE_TERRAIN.md), [open-world chunk streaming](Assets/HeavyHaulers/Docs/OPEN_WORLD_CHUNK_STREAMING.md), and [world content integration](Assets/HeavyHaulers/Docs/WORLD_CONTENT_INTEGRATION.md).

## Project structure

- `Assets/HeavyHaulers/Scripts/Vehicle`: vehicle data, payload mass, company save/contracts, material stockpiles/loading, prototype drivetrain, wheel visuals, keyboard input.
- `Assets/HeavyHaulers/Scripts/World`: WGS84/UTM 36N geographic projection, source-backed bilingual map features, map definitions/catalog and runtime map selection, validated chunk/region/road catalogs, configurable chunk streaming, terrain grip, deformable road sections and junction authoring. Editor validation checks map launch configuration and cross-layer references.
- `Assets/HeavyHaulers/Scripts/Camera`: prototype chase camera.
- `Assets/HeavyHaulers/Editor`: editor utilities, including cross-layer world content validation, one-click Atbara world-asset scaffolding, and test-scene generation, the **Heavy Haulers → Validate Production Truck Prefabs** command, and the Road Network Catalog Inspector validator and Road Junction mesh authoring tool.
- `Assets/HeavyHaulers/Tests/Editor`: Edit Mode unit tests.
- `Assets/HeavyHaulers/Docs`: approved fleet baseline, technical baseline, roadmap, [vehicle asset production specification](Assets/HeavyHaulers/Docs/VEHICLE_ASSET_PRODUCTION_SPEC.md), [truck file closure record](Assets/HeavyHaulers/Docs/TRUCK_FILE_CLOSURE.md), and [payload mass integration notes](Assets/HeavyHaulers/Docs/PAYLOAD_MASS_INTEGRATION.md). Geographic conversion and Atbara source-data rules are recorded in [geographic coordinate and feature data](Assets/HeavyHaulers/Docs/GEOGRAPHIC_COORDINATE_AND_FEATURE_DATA.md).

The consolidated first-playable APK assembly order, Atbara base-map packaging requirements, and single-session Unity handoff are documented in [first playable APK integration](Assets/HeavyHaulers/Docs/FIRST_PLAYABLE_APK_INTEGRATION.md). This is a preparation checklist only; it does not mean a production scene, Atbara runtime assets, or an Android APK already exists.

## Verification status

Source changes are committed, but Unity compilation, Edit Mode tests, Play Mode, Android builds, and target-device profiling have not been run in this environment. No physical accuracy claim is made for the prototype drivetrain or suspension.


Truck customization is part-based through `TruckWorkshopSystem`: compatible components are installed/removed in a stopped workshop session, and a structured before/after preview reports gains and trade-offs. Generic starter-catalogue upgrades remain visible as prototypes but are blocked from installation until measured fitment and component evidence are added. Only production parts with a verified per-truck fitment record can be installed. Cooling, clutch, limited-slip differential and anti-roll physics foundations are connected, but their calibration and exact physical fitments remain provisional. There are no global handling/brake-strength sliders.

Workshop physics also includes limited-slip torque bias, axle-paired anti-roll forces, wheel spacer track-width changes, engine/charge-air/clutch thermal condition, and fuel-mass effects. Per-truck builds and vehicle state (fuel, engine/charge-air/clutch temperatures, engine/clutch wear, payload volume, density, centre of mass and material identity) persist in the owned-truck record in company career schema v5 when the garage injects the initialized `CompanySaveSystem` and stable ownership ID. Legacy workshop PlayerPrefs saves are migrated where available; PlayerPrefs remains a fallback for isolated preview/test trucks.

The garage scene hookup uses `TruckWorkshopZone`, `TruckWorkshopPartListUI`, and `TruckWorkshopComparisonPanel`; the comparison row prefab must use a Filled UI Image. The scene and actual 3D part prefabs still need to be assigned in Unity.


## Vehicle-specific HUD controls

Selectable drivetrain controls are not shared across the fleet. The source-backed registry confirms inter-axle differential-lock hardware on the Hino 700 ZS-4041, but does not yet confirm the cab control method. No selectable diff-lock or AWD/4WD switch is currently approved for display on any launch truck. Unknown features stay unavailable rather than being guessed from a 6x4 label; runtime actuation and HUD hookup remain future integration work.


## Claude review handoff

The current branch `chatgpt-edits` maintains a ready-to-upload review archive at `ReviewPackages/Heavy-Haulers-Claude-Review.zip`. The archive contains the read-only review checkpoint and a complete committed source snapshot; see `ReviewPackages/REVIEW_PACKAGE_INFO.txt` and the adjacent SHA-256 sidecar for the included source commit and integrity hash.

The ZIP itself includes `REVIEW_PACKAGE_INFO.txt` at its root so Claude can confirm the exact source commit without needing a separate file.
