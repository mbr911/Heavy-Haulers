# Heavy Haulers — Development Roadmap

> **Parallel execution:** Development is organized into concurrent streams for driving physics, fleet/3D assets, open world, roads/navigation, construction sites/materials, company/economy, UI/controls, audio/visuals, integration/persistence and Android quality. See [Parallel Development Master Plan](PARALLEL_DEVELOPMENT_MASTER_PLAN.md) for current status, dependencies and milestone gates. A source implementation is not counted as integrated or validated until it has run in Unity and, where relevant, on Android.

## Milestone 0 — Project foundation
- Unity 6.6 project structure and source control hygiene.
- Vehicle data model, payload mass model, drivetrain prototype, and terrain grip profiles.
- Validate scripts in the installed editor before expanding the simulation.

## Milestone 1 — Playable vehicle prototype
- One test truck with Rigidbody and WheelColliders.
- Acceleration, engine braking, service braking, gear selection, steering, and camera follow.
- Debug telemetry for RPM, speed, gear, payload mass, and center of mass.

## Milestone 2 — Materials and dump body
- Sand, gravel/crushed aggregate, concrete, and mud mortar material definitions.
- Lightweight visual payload representation with physically meaningful total mass and shifting center of gravity.
- Hydraulic lift and material discharge behavior.

## Milestone 3 — World and routes
- [x] Runtime chunk catalog, world-to-chunk coordinates, and distance-based loading/unloading around the active truck.
- [x] Per-frame chunk operation budget and load/unload hysteresis for mobile performance.
- [x] Terrain collider surface profiles connected to wheel grip and soft-ground resistance.
- [x] Add a deterministic Unity Editor generator for a 5×5 terrain prototype, chunk prefabs, provisional SurfaceGrip profiles and catalog.
- [x] Implement a data-driven region catalog with explicit chunk membership, connection validation and runtime region-change events.
- [x] Add an Editor generator for one integrated prototype region, a connected three-section mixed-surface road route, prototype road damage geometry and a terrain-streaming preview scene.
- [ ] Run the terrain and integrated region generators in Unity; inspect terrain seams, road joins, mesh colliders, surface assignment and chunk streaming, then connect a validated truck to a production bootstrap scene.
- [ ] Decide geographic coverage, selected cities/regions and compressed travel scale before authoring production geography.
- [ ] Build connected Khartoum, Omdurman, Bahri, and Atbara-inspired geography with compressed travel distances.
- [x] Add authorable road sections with curved/elevated geometry, crossfall, potholes, ruts, bumps, broken edges and per-section surface profiles.
- [x] Add a data-driven road network catalog with ordered road sections, route metadata, junction connections and geometry/reference validation.
- [x] Add authorable multi-approach junction surface meshes with collision, surface profile assignment and catalog reference validation.
- [x] Add a graph route planner that finds the fewest-connection path and respects one-way/bidirectional connections.
- [x] Add runtime truck-to-road proximity tracking, off-road movement trend hints, and automatic graph replanning when the truck rejoins a known route.
- [x] Add curved Catmull-Rom road-centerline sampling for navigation route visualization, persistent last-known graph route rendering and a short off-road destination-bearing cue.
- [x] Add a reusable borderless minimap HUD with a truck-following top-down camera, softly faded map edges, route overlay, off-road bearing cue and destination marker.
- [x] Add a Unity Editor setup wizard and Inspector diagnostics for creating the minimap under a gameplay Canvas and assigning navigation references.
- [ ] Wire the minimap HUD into the production gameplay Canvas/scene and validate camera framing, map readability and performance on target Android devices.
- [x] Add deterministic procedural unmapped side tracks between authored world anchors; generated meshes have physical collision but are deliberately excluded from the road graph and minimap route.
- [ ] Author side-track anchors at real road shoulders, informal paths and worksite entrances; validate terrain clearance and collision in Unity.
- [x] Add a bounded A* off-road terrain planner that samples loaded colliders, slope, step height, clearance and SurfaceGrip penalties.
- [x] Prevent diagonal corner-cutting through blocked terrain cells and use a grid-spacing-aware octile A* heuristic.
- [x] Recalculate off-road suggestions on meaningful truck/destination movement, with a slower dynamic-terrain refresh and bounded retry cadence; expose the path separately to the minimap.
- [ ] Validate route quality around steep slopes, soft ground, cliffs and dynamic obstacles in Unity; tune truck capability limits from verified vehicle data.
- [x] Add robust per-segment minimap clipping for road and off-road paths; keep disconnected road sections as separate line segments to prevent false joins.
- [x] Add conservative off-road waypoint smoothing that rechecks terrain walkability and height-step limits.
- [x] Optimize off-road A* open-set operations with a decrease-key binary min-heap and remove temporary allocations from smoothing checks.
- [x] Cache overlapping off-road smoothing physics samples, bound extra shortcut-validation queries, and expose query counters for Android profiling.
- [x] Bound A* terrain collider sampling independently of expanded-node count and report SearchLimitReached when the physics-query budget is exhausted.
- [ ] Validate smoothed route readability and terrain clearance in Unity, including narrow passages and minimap edges.
- [ ] Profile main-thread A* search hitches on target Android devices; move to an incremental planner only if measured frame-time requires it.
- [ ] Add route cost inputs based on authored distance, surface condition, slope, obstacles and truck capability after those systems provide validated data.
- [ ] Author production road networks with mixed asphalt, dirt, gravel, erosion and broken/missing stretches; retain unrestricted off-road travel.
- [ ] Populate procedural unmapped side-track anchors, including branches that reconnect to the same road, connect two mapped roads, or lead to work areas without navigation registration.
- [ ] Validate junction-to-road mouth alignment and author final non-convex/complex junction layouts in Unity.
- [x] Add a canonical work-site identity linking supplier/delivery components to stable region IDs; require supplier/quarry identity before stockpile initialization.
- [x] Validate contracts against actual destination identities, physical delivery zones, supplier material categories, and road endpoints in the shared region catalog.
- [x] Add a work-site road-access link that checks the entrance against sampled physical route geometry.
- [ ] Author fixed supplier and construction sites using the shared identity and road-access points, then validate streamed placement and access in Unity.

## Milestone 3.5 — Touch driving controls
- [x] Add configurable steering slider binding and gear up/down, reverse, neutral and transmission-mode touch actions.
- [x] Keep pedal input independently configurable through the existing throttle, service-brake and clutch bindings.
- [x] Rebind telemetry, contextual controls, steering and pedals to the active garage truck; clear held inputs safely when switching vehicles.
- [x] Add reusable per-control HUD layout customization APIs, clamped sizing, versioned local persistence, and a Unity UI editor controller for selection, sizing, opacity, nudging, save and reset.
- [ ] Wire the HUD layout editor controller to the production Canvas controls and validate layout ranges and touch behaviour on Android devices.

## Milestone 4 — Contracts and company economy
- [x] Add a versioned company career save, owned-truck registry, company funds, active-truck selection and purchase/sale transaction foundation.
- [x] Add an ownership-aware prefab catalog and spawn service that injects persistent IDs before the first runtime frame.
- [ ] Populate the catalog with six production prefabs and connect spawned truck state to per-truck workshop persistence.
- [x] Add a garage UI controller and validated offer catalog for owned-truck selection/purchase/spawn; no default price or currency values are invented.
- [ ] Wire the garage controller into the production Canvas, approve starting funds/currency presentation/prices, and populate the catalog after production prefabs exist.
- [ ] Wire the contract board controller into the production Canvas and validate its touch layout.
- [x] Add configurable destination-bound delivery contracts, single-active-contract acceptance/cancellation, physical dump-body discharge tracking, persisted partial-delivery progress (career schema v5) and atomic reward/completion-history payment.
- [x] Add a runtime contract-board UI controller for available/completed contract rows, accept/cancel actions and persisted delivery progress; production Canvas wiring remains pending.
- [x] Add shared work-site identity and cross-system source validation for contract destinations, physical delivery zones, supplier materials and region references.
- [x] Add career runtime service registration so supplier stations and delivery triggers spawned by world streaming bind to the active career save and contract board.
- [ ] Add Unity validation of schema-v1 migration, contract restoration, streamed delivery trigger behaviour and payment rollback.
- [x] Add persistent material stockpiles (career schema v3) and trigger-bound loading stations with truck mass/volume checks and partial loading.
- [x] Add a material loading station UI for stock display, remaining payload/body capacity and safe partial-load requests.
- [x] Add atomic material restock purchases: configured integer-unit pricing, rounded-up total cost, funds/inventory saved together, and stopped-truck supplier-zone validation.
- [x] Add a supplier restock UI for stock/funds display, volume selection, cost preview and affordability gating; production Canvas wiring and approved supplier prices remain pending.
- [ ] Configure production supplier prices and sourcing rules; add physical loader equipment and visual loading/unloading interactions.
- [x] Persist partial physical deliveries and atomically commit each truck's reduced cargo state with contract progress; atomically commit final truck state, reward and completion history.
- [x] Retain delivery sessions and pending progress after a failed flush on trigger exit/disable; detach further discharge events and retry before removing the session.
- [ ] Add destination stockpile capacity/replenishment rules and supplier sourcing integration.
- [x] Add trigger-bound fuel purchasing with explicit integer-unit pricing, tank-capacity checks and company-fund deduction.
- [x] Add a fuel-station UI controller for requested volume, tank status, configured price and refuel feedback.
- [ ] Wire fuel station UI into the production Canvas and validate fuel mass/purchase transactions in Play Mode.
- [x] Add configurable engine wear, clutch wear persistence and a priced powertrain maintenance station for engine/clutch service.
- [x] Add a maintenance UI controller for engine/clutch wear selection, cost estimate and service confirmation.
- [ ] Add tyre/brake/gearbox wear, component faults, service intervals and validated subsystem repair.
- [x] Add a persistent runtime bootstrap that rebinds the company business service to scene career-save and market services.
- [x] Connect the business ledger to committed career cash transactions (truck purchase/sale, workshop, material restock, contract rewards and cash adjustments).
- [x] Record stock opening balances, purchases and issues as quantity-aware ledger entries.
- [x] Add recent-quote and exchange-rate freshness checks to procurement advice; carry outstanding wages for employees after dismissal.
- [x] Add a company management dashboard script for funds, staff, payroll liabilities, inventory cover, reorder alerts and recent transactions.
- [x] Add company-dashboard controller actions and summary display for supplier order placement, pending/partial/received orders, partial delivery receipt and pre-delivery cancellation.
- [ ] Place and wire the dashboard and supplier-order controls in a production Canvas; author real employee wages, stock records, supplier records and market quote IDs.
- [x] Add a separate versioned company business save for employees, roles, wages, wage arrears, stock records, supplier lead time/reliability and a bounded accounting ledger.
- [x] Add business-day payroll charged against company funds, with unpaid wage liabilities and rollback if business records cannot be saved.
- [x] Add accountant/procurement staff experience progression and quote-aware stock/reorder advice based on stock cover, supplier lead time/reliability and recent market movement.
- [x] Add verified-market-quote inventory purchases with company-fund deduction and rollback; stock receipt and purchase ledger are persisted.
- [x] Add schema-2 supplier purchase orders with schema-1 migration, quote-locked payment at order placement, expected delivery days, partial receipts with unique references, and full cancellation refunds before first receipt.
- [x] Connect a persistent gameplay-time calendar to `TryAdvanceBusinessDay` so payroll advances without dashboard interaction.
- [ ] Persist partial-day calendar progress across app restarts, align it with day/night time, author actual staff/salary/stock records and build the accounting/inventory UI.
- [ ] Add employee drivers, wages and offline job simulation while preserving the player's own active truck-driving role at every company size.
- [x] Allow workshop parts to declare optional company-stock requirements; validate availability and issue configured spare-part quantities to the company inventory ledger on installation.
- [ ] Author verified spare-part-to-inventory mappings and quantities for each launch truck; connect supplier orders/receipts and durable cross-save transaction recovery.
- [x] Add workshop-part visual fidelity metadata, traceable source-reference requirements, optional mandatory 3D prefab enforcement, and Editor regression tests for production visual requirements.

## Milestone 4.25 — Delegated company operations and real workshop assets
- [ ] Keep the player as the permanently active primary truck driver; all management systems remain optional support layers.
- [ ] Add always-on baseline automation for routine accounting/payroll and policy-safe company operations; specialist staff improve capacity/skill rather than being mandatory for basic administration. Add configurable delegation policies for procurement, stock replenishment, maintenance and employee jobs, including cash reserves, spending limits, approved suppliers and action permissions.
- [ ] Run routine staff tasks automatically against the game calendar when the player is away from the dashboard; pause only actions that exceed policy or lack verified data and report them unobtrusively.
- [ ] Allow the player to inspect, override, pause or manually perform any delegated task without requiring daily office visits or mandatory management chores.
- [ ] Create a truck-specific 3D asset catalogue for every production workshop part, with source references, dimensions, mount points, material definitions, fidelity status and verified compatibility records.
- [ ] Replace prototype/abstract workshop representations with actual recognizable component meshes; show required adapters, hoses, brackets, connectors and mounting hardware.
- [ ] Build workshop inspection presentation with rotate/zoom, dimensions, before/after truck assembly view and installed-part visual updates.
- [ ] Author optimized mobile LODs for each approved component without changing its identity or silhouette; validate close-up and installed views on target Android hardware.
- [ ] Do not label a component manufacturer-verified or dimensionally exact without suitable source drawings/specifications and checked mounting interfaces.

## Milestone 4.5 — Context-aware vehicle controls
- [x] Add a reusable contextual HUD controller for dump-body raise/lower and parking-brake controls.
- [x] Share dump-body safety validation between HUD availability and the runtime command.
- [x] Add driver telemetry HUD source for speed, RPM, gear, fuel, payload, temperatures, air pressure and safety warnings.
- [ ] Wire contextual controls, layout editor and telemetry into the production Canvas and validate touch behaviour in Unity.
- [ ] Add further driveline/equipment controls only when both selectable hardware and runtime physics actions are confirmed.

## Milestone 5 — Android optimization and release readiness
- Scalable Low / Medium / High / Ultra quality presets and adaptive option.
- Profile on target Android devices; tune thermal load, memory, draw calls, physics cost, and frame pacing.
- No fixed-FPS guarantee until device testing is complete.

## Non-negotiable design rules
- Keep the world feeling continuous; stream content internally without city transition screens.
- Preserve the six approved launch trucks and their model-specific compatible powertrains, including Ural NEXT 55571-5121-74 as a launch vehicle.
- The player remains the active dump-truck driver at every company size. Hired staff and fleet growth support additional company operations; they never replace or force the player out of personally driving and completing jobs.
- Do not simulate every grain or stone as an independent rigidbody.
- Keep all economy, truck, and payload values data-driven and testable.

## 3D asset production tooling — 2026-12-10

- Added `TruckPartAssetDefinition` ScriptableObject as a truck-specific authoring record for workshop part prefabs, provenance, measured envelope, mounting interface, dependencies, fitment evidence and Android LOD/material targets.
- Added Unity Editor commands to create/validate part definitions and to analyze selected FBX/OBJ/prefab assets into a Markdown report (mesh/triangle/material/texture/bounds/LOD inventory).
- Added editor tests for missing production visuals, missing source provenance and unverified fitment.
- Added the mobile-first production workflow guide at `3D_ASSET_PRODUCTION_PIPELINE.md`.
- This is tooling and data-structure progress only. It does not create truck or part geometry, convert the supplied DAF FBX, generate LODs, or prove Android performance. Unity compilation and Editor tests remain unexecuted in this environment.


## First Unity open preparation — 2026-12-10

- [x] Add an idempotent Unity first-open setup that creates the asset intake, six truck workspace, workshop definition and generated-output folder structure without modifying source assets.
- [x] Generate a first-open readiness report with editor version, imported model inventory and first-session integration gates.
- [x] Generate the deterministic 5×5 prototype terrain automatically on first open only when its world catalog is missing; keep manual regeneration confirmation-gated.
- [x] Add explicit menu actions to rerun preparation, refresh readiness diagnostics and invoke the existing 5x5 prototype terrain generator.
- [ ] Open the project in Unity 6000.6.0f1, verify compilation and automatic setup, then run the Editor test suite.
- [ ] Import the reconstructed 24-part DAF LOD0 pack, build the first DAF vehicle prefab and mobile test-drive scene, then validate them in Unity. The original FBX, material reconstruction and LOD1/LOD2 remain art follow-up.
- [ ] Run the prototype terrain generator and validate seams, surfaces, colliders and chunk streaming in the Editor.

The first-open workflow deliberately does not fetch unverified third-party models or mutate imported meshes. Automatic external retrieval will be enabled only after a trusted source/licence/checksum manifest exists. The editor setup code is committed but has not yet been executed in Unity.

## Latest source preparation batch — 2026-12-10

- Added canonical `WorldWorkSiteIdentity` linking supplier stations and delivery zones to region IDs; contract destinations must resolve to an explicitly delivery-capable site.
- Added cross-system validation that checks road endpoints against region catalogs, contract destination IDs against placed site identities, destination trigger presence, and contract materials against linked supplier stations.
- Added an Editor audit of prefab/scene work sites, supplier stockpile IDs, contract-board definitions and first-open readiness reporting.
- Career bootstrap now discovers scene services and all material stations, enforces one central career save/contract board, and wires delivery triggers to the shared board. A persistent registry configures stations and zones spawned by later world streaming, and clears stale service references before a new scene can bind.
- Loading now rejects trucks attached to a different career save; stockpile reduction and truck payload persistence use the same atomic career transaction.
- Added explicit validation for world chunk catalogs and Editor test coverage for empty catalogs, missing prefabs and duplicate chunk entries.
- Region catalog validation now rejects empty catalogs, and road catalog validation requires start/end region identifiers on every route.
- Expanded first-open readiness reporting to inspect generated terrain prefab components and the presence/validity of region and road catalogs.
- Aligned the DAF model assembly wizard's default folders with the shared asset pipeline and expanded the six-truck workspace layout, including per-truck LOD part-export folders.
- Added a persistent gameplay-driven company calendar that advances daily payroll without dashboard interaction (provisional 3,600-second business day; no offline progression or partial-day persistence yet).
- These changes are source-level preparation only. The repository's latest successful Action packages a review ZIP; Unity compilation, Editor tests, generated assets, Play Mode and Android validation have not yet run.


## Work-site authoring utility — 2026-12-10

- Added a Unity Editor window to create canonical work-site prefab shells with shared site/region identity, road-route access point, and the appropriate supplier/quarry loading trigger and/or delivery trigger.
- The utility creates reusable authoring shells only. Material definitions, verified densities/prices, contract records, site visuals/colliders and final entrance placement remain explicit authoring tasks; no economic or geographic values are invented.
- Added Editor tests for supplier and delivery shell composition and invalid input rejection. Unity execution and compilation remain pending.


## DAF first playable truck batch — 2026-12-10

- Recovered the 92,071-triangle DAF mobile OBJ and reconstructed its original 24-part separation from the matching optimization-report face counts.
- Prepared the LOD0 OBJ pack with source-axis metadata and a manifest. The model analysis identifies front wheel ends, rear dual-wheel visual groups, cab shell, chassis/frame and dump-body shell candidates.
- Replaced the geometry-only DAF prefab wizard with a production-truck authoring flow: four wheel ends, steering/front and driven/rear axle groups, WheelCollider and visual sync, Rigidbody/chassis collision, dump-body hinge, fuel/powertrain/workshop/identity systems, and one-truck prefab catalog.
- Added a DAF mobile test-drive scene generator with chase camera, touch steering/pedals/transmission/dump controls, telemetry and keyboard input; the scene is added to Build Settings and generated without replacing the currently open scene.
- DAF engine/brake/build variants are not fully identified. The wizard labels the DF615 baseline and the scale, mass, payload, fuel and brake tuning as prototype assumptions; it does not claim a factory-correct F218 build.
- Evidence boundary: the 24-part pack and authoring source are prepared, but Unity has not imported the pack or executed the builder. No generated prefab, scene, Play Mode result or APK is claimed until the first Unity run.