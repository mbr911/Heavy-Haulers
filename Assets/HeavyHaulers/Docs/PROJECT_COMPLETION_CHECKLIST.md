# Heavy Haulers — Project Completion Checklist

This document separates source-code foundations from a playable, content-complete and release-ready game. A checkbox is complete only when the stated evidence exists; a script or Editor utility alone is not proof of an integrated feature.

## 1. Current source foundations

The branch already contains code foundations for:

- Vehicle physics profiles, drivetrain controls, wheel/suspension setup, payload mass and centre-of-mass calculations.
- Service braking, optional pneumatic/hydraulic brake models, ABS foundation, fuel system and dump-body lift/discharge.
- Truck-specific specification records and workshop part compatibility/preview/save foundations.
- Terrain grip and soft-ground resistance.
- Chunk catalog, chunk coordinate conversion, truck-following chunk streamer, region catalog/change events and a terrain prototype generator.
- Curved road sections, surface damage, road network catalog, junction mesh authoring and graph route planning.
- Road tracking, off-road A* suggestions, terrain-aware smoothing, route visualization and minimap HUD/setup tooling.
- Editor validators and Edit Mode test source.

These are source-level foundations. They are not evidence of a finished production vehicle, scene, map or Android build.

## 2. Blocking integration work

### Unity project and playable scene
- [ ] Open the project in the exact Unity 6.6 editor and resolve package/import issues.
- [ ] Generate and commit Unity-managed .meta files after import.
- [ ] Run the existing Edit Mode test suite and fix every compile/test failure.
- [ ] Generate the vehicle physics test scene and verify it in Play Mode.
- [ ] Create the production gameplay scene, bootstrap sequence, spawn points and persistent gameplay Canvas.
- [ ] Wire the player truck, camera, input, HUD, world streamer, road catalog, navigation tracker and minimap in the production scene.
- [ ] Add scene/build settings and confirm clean Android scene startup.

### Production truck assets and prefabs
- [ ] Import the approved 3D models and reference textures/materials.
- [ ] Build one production prefab per approved fleet truck; assign model hierarchy, pivots, wheel meshes, WheelColliders, axle groups, Rigidbody, lights, mirrors, windows and collision geometry.
- [ ] Configure each exact truck's verified physics profile, engine curve, gearbox ratios, axle ratios, tyres, suspension, brakes, tank, body capacity and hydraulic setup. Unknown factory data must remain unavailable rather than guessed.
- [ ] Attach and configure fuel, condition, identity, workshop, dump-body and brake components where applicable.
- [ ] Run the production prefab validator and resolve all errors.
- [ ] Validate empty and loaded behaviour for every truck in Play Mode.

### World and navigation
- [x] Implement the runtime region catalog, explicit chunk membership, connection validation and chunk-streamer region-change events.
- [ ] Create and populate the region catalog asset in Unity with the approved geographic regions and chunk coordinates.
- [ ] Run the 5×5 terrain generator in Unity; inspect seams, materials, colliders and chunk prefab origins.
- [ ] Create the world bootstrap scene and connect the chunk streamer to the production truck.
- [ ] Decide the final geographic coverage, selected locations and compressed travel scale.
- [ ] Author production terrain, mixed road surfaces, damaged sections, junctions, loading areas and connected road networks.
- [ ] Wire the production minimap and verify its framing/readability on device.
- [ ] Validate off-road suggestions on slopes, sand, mud, cliffs, narrow passages and moving obstacles; tune limits from verified vehicle capability.
- [ ] Profile A* main-thread search cost and minimap rendering on target Android hardware.

## 3. Gameplay systems not yet complete

### Mobile graphics options
- [x] Add Low/Medium/High/Ultra mobile graphics presets with explicit frame-rate, shadow, LOD, anti-aliasing, texture mip limit, anisotropic filtering, soft-particle and reflection-probe controls.
- [x] Add validated manual overrides and persistent settings storage at source level.
- [ ] Generate/regenerate the Settings screen prefab and connect it to the production options Canvas; source generator now exposes all four presets and 30/45/60/90/120 FPS choices.
- [ ] Validate actual GPU cost and visual quality on the target Android phone and a weaker supported device; tune preset budgets from profiling rather than assumptions.

### Vehicle interaction and HUD
- [x] Implement a reusable contextual HUD source foundation for dump-body raise/lower and parking-brake controls, including shared safety gates and availability feedback.
- [ ] Wire the contextual HUD into the production gameplay Canvas and validate touch interaction/layout in Unity.
- [ ] Add selectable differential-lock, transfer-case and recovery-equipment controls only after each truck's hardware, selectable cab control and runtime physics implementation are confirmed; dump-body and parking-brake gates are implemented at source level.
- [x] Keep relevant dump-body controls visible while the truck is moving, disable operation until stationary, and show the stop-before-operating reason; Unity touch/layout validation remains pending.
- [x] Add touch-first steering and transmission input bindings alongside the existing independent throttle, brake and clutch pedal bindings.
- [x] Add active-truck HUD rebinding for telemetry, contextual controls, steering and pedals; reset held steering/pedal values when switching trucks.
- [x] Add runtime HUD position/size/opacity customization, versioned persistence, an in-game editor UI controller and authored-layout reset; production Canvas wiring and Android validation remain pending. Focused Edit Mode test source added; execution is pending Unity.
- [x] Add a reusable driver telemetry HUD source controller for speed, RPM, gear, fuel, payload, temperatures, air pressure and warnings.
- [ ] Wire telemetry and final HUD layout into the production gameplay Canvas and validate Android readability.

### Garage, ownership and persistence
- [x] Add a versioned company career save, owned-truck registry, funds balance, active-truck selection, purchase/sale transactions and backup recovery at source level.
- [x] Add a validated six-truck launch prefab catalog and ownership-aware runtime spawn service that injects stable IDs before the first runtime frame.
- [ ] Import/build the six production prefabs and populate the catalog asset.
- [x] Add source-level garage offer catalog validation and owned-truck garage UI for selecting, purchasing and spawning trucks; production Canvas, approved prices and prefab assets remain pending.
- [ ] Wire the contract board UI into the production Canvas with authored button prefabs and validate touch layout.
- [ ] Connect workshop build, fuel and condition persistence to the company ownership lifecycle and test multi-truck save/restore.
- [ ] Build production workshop scenes, part mounting points and visual part prefabs.
- [ ] Replace prototype gameplay catalogue values with verified, measured and priced production parts; obtain quotes where prices require them.
- [ ] Connect selected tyres and other upgrades to rendered meshes and their actual physics/pressure behaviour.

### Company identity
- [x] Add a validated, versioned local company branding profile for editable company name, local logo key and primary/secondary colors, with backup recovery and focused Edit Mode test source.
- [ ] Add the company identity screen, local logo artwork library and live brand application to trucks, premises and company documents.

### Contracts and company economy
- [x] Add configurable destination-bound delivery contracts, one-active-contract lifecycle, material-aware delivery checks and trigger delivery zones.
- [x] Add a reusable contract-board UI source controller for listing, accepting, cancelling and displaying persisted physical-delivery progress; production Canvas/prefab wiring remains pending.
- [x] Persist contract acceptance, physical discharge progress and completion in career save schema v5; migrate schema v1–4 and commit reward plus completion history in one save transaction.
- [ ] Run Unity tests for schema-v1–3 migration, physical dump-body discharge events, destination triggers and payment rollback.
- [x] Add persistent material stockpiles in career schema v3 and trigger-bound loading stations with payload mass/volume validation and partial loading.
- [x] Add a material loading station UI for stock visibility, safe load-volume limits and partial loading; production Canvas wiring remains pending.
- [x] Add atomic material stockpile purchasing with configured integer-unit pricing, funds deduction and inventory update in one career-save transaction; expose supplier-zone purchase only while a truck is stopped.
- [x] Add a material supplier restock UI with stock/funds display, configurable volume selection, rounded-up cost preview and affordability/supplier-zone gates; production Canvas wiring remains pending.
- [ ] Add physical loader equipment, visual loading/unloading and production supplier/sourcing rules.
- [x] Require contract delivery trucks to use the same career save as the contract board; atomically persist discharged cargo with partial delivery progress and final cargo with reward/completion history.
- [x] Retain deferred delivery sessions after a failed progress flush, stop accepting further discharge events, and remove the session only after a successful retry; focused Edit Mode test source added, execution is pending Unity.
- [ ] Add destination stockpile capacity/replenishment rules and supplier sourcing integration.
- [ ] Implement contract reputation, expiry, penalties and customer scheduling only after the game economy and time model are approved.
- [x] Add a trigger-bound fuel station with explicit configured pricing, tank-capacity validation and company-fund deduction.
- [x] Add a fuel-station UI controller for tank status, requested litres, price and refuel confirmation using the existing atomic station transaction; production Canvas wiring remains pending.
- [x] Add configurable engine wear, engine torque degradation, clutch wear persistence and a priced engine/clutch maintenance bay.
- [x] Add a powertrain maintenance UI controller for selecting and pricing engine/clutch wear repair; production Canvas wiring remains pending.
- [ ] Add tyre/brake/gearbox wear, component faults, scheduled service intervals and full subsystem repair.
- [x] Implement employee hiring, active/inactive employment state and daily wage accrual/payment from the gameplay business calendar at source level; Unity validation and persisted calendar/offline progression remain pending.
- [ ] Implement additional operating costs and employees/AI drivers with save-safe offline job simulation.

## 4. Physical and content validation
- [ ] Validate engine torque, gear ratios, shift behaviour, clutch, braking, suspension, tyre grip and fuel consumption per truck.
- [ ] Validate dump-body pivot, lift speed, interlocks, unloading and residual payload for each body/material.
- [ ] Add missing physical subsystems only where the approved design requires them; do not add unsupported hardware as a selectable option.
- [ ] Complete production road/terrain art, loading-site assets, workshop assets, sound, effects, UI art and localization.
- [ ] Validate all six approved fleet identities and their model-specific configurations against the fleet closure/specification records.

## 5. Android release gate
- [ ] Build and install a development APK from the production branch.
- [ ] Test touch input, orientation, lifecycle, save/load, audio, UI scaling and thermal behaviour on the target Android device.
- [ ] Profile CPU/GPU frame time, physics, memory, garbage collection, draw calls, shader variants and chunk streaming.
- [ ] Implement and validate Low/Medium/High/Ultra quality presets and adaptive settings.
- [ ] Test long sessions, low storage, interruptions, app resume, save corruption recovery and device overheating.
- [ ] Produce a release build, versioning/signing configuration, store assets and final release notes.

## 6. Verification status at the time of this checklist
- Repository branch: chatgpt-edits.
- The repository has no production gameplay scene; Assets/HeavyHaulers/Scenes contains only a README.
- Company career/ownership persistence now saves on Android pause, focus loss, low-memory notification and quit (with a short successful-save debounce); ownership-aware prefab spawning exists as source code, but no production prefabs/catalog asset or garage scene is present. Delivery contracts have destination-bound physical unloading and persisted progress in career schema v5, including deferred session retention when a progress flush fails; material stockpiles persist in schema v3; workshop state v6 persists fuel, powertrain wear and payload identity. Unity tests have not been run.
- Atomic material restock purchasing now updates company funds and stockpile inventory in one save transaction; supplier pricing remains explicit configuration and has no invented default. Contract delivery rejects PlayerPrefs-only preview trucks and requires shared career-save transactions for cargo discharge/progress and completion.
- A reusable HUD layout customization/persistence controller and editor UI controller now exist at source level; production Canvas event wiring and Android validation are still pending.
- Company management UI source now includes editable company name, logo key and primary/secondary brand colors with validated backup-backed persistence, plus employee activate/deactivate controls; the actual identity screen, visual brand application and production Canvas wiring remain pending.
- A garage offer catalog, owned-truck garage UI, contract-board UI, driver telemetry HUD and material supplier restock UI source controllers now exist; their production Canvas/prefab wiring remains pending.
- The repository has no imported production truck model files or production truck prefabs.
- The DAF 1600 F218 now has a verified mobile geometry kit outside the Unity Assets tree: 24 separate parts in each of three LODs (92,071 / 55,349 / 24,796 triangles), 72 OBJ parts, GLB previews, a per-part geometry report and visual part-review sheets. The Unity Editor setup wizard is in the repository and requires a measured overall length; the model is not yet imported or built as a production prefab, and physical scale remains unverified.
- The terrain generator and minimap setup wizard are source code; neither has been run in Unity here.
- Mobile graphics presets and manual-setting APIs exist; the generated settings-screen source now exposes Low/Medium/High/Ultra plus 30/45/60/90/120 FPS choices. The generated prefab must be regenerated in Unity, then actual frame pacing, GPU cost, visual quality and Android compatibility must be profiled on devices.
- Unity compilation, Edit Mode tests, Play Mode, Android build and target-device profiling have not been run in this environment.

## Definition of project completion

The project is complete only after the production scenes and six approved launch-truck prefabs are integrated, the approved gameplay systems and world content are present, all Unity tests and Play Mode acceptance checks pass, and an Android release build has been profiled and tested on the target device. Source-code milestones alone do not satisfy this gate.