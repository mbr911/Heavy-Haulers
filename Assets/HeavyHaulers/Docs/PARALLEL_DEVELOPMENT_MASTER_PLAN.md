# Heavy Haulers — Parallel Development Master Plan

Branch: `chatgpt-edits`  
Engine target: Unity 6.6 / Unity 6000.6.0f1  
Platform: Android  
Planning rule: all streams advance in parallel where their interfaces are stable. A stream is not considered complete merely because its scripts exist; integration, generated assets, tests and device validation are tracked separately.

## Owner change-control rule

Before acting on a new request, compare it with this plan and the work already committed. If the request would recreate or reorder completed work, invalidate an existing interface/asset, or change the fastest path to the first complete playable loop, pause and explain the exact impact and the lower-rework alternative before making that change. Compatible requests proceed immediately; do not stop for approval when they do not create a roadmap conflict.

## 1. How development will run

We will no longer finish one entire subsystem before starting the next. Work is divided into parallel streams with shared integration checkpoints.

Each stream uses four evidence states:
- **Foundation in source** — scripts/data structures exist.
- **Editor/content preparation** — authoring tools, import rules, generators and assets are ready or authored.
- **Integrated** — connected in a real Unity scene/prefab and the complete flow works together.
- **Validated** — relevant Editor/Play Mode tests and Android checks have actually run.

A source checkbox must never be interpreted as proof of a playable feature. No runtime/build/test claim is made until Unity or the target device has actually executed it.

## 2. Parallel development streams

### Stream A — Driving simulation and vehicle physics
**Purpose:** the player's primary experience: driving a dump truck.

Current foundation:
- Vehicle/drivetrain, wheel/axle and suspension foundations.
- Engine/brake/fuel/air-brake/ABS-related systems.
- Payload mass and centre-of-mass integration.
- Dump-body control, hydraulic/discharge foundation.
- Vehicle condition and engine/clutch wear foundation.
- Touch steering, pedals, transmission and telemetry sources.

Remaining work:
- Compile and run the physics test scene in Unity; correct measured issues.
- Integrate one real truck prefab with Rigidbody, wheel colliders, wheel/axle setup, pivots, lights, collision and camera.
- Verify torque/gear ratios, braking, suspension, tyre grip, loaded/empty handling and dump-body interlocks.
- Extend wear/fault/service coverage only where the vehicle systems are ready.
- Validate touch and gyro behaviour on Android.

Parallel dependency: a validated first truck prefab from Stream B and representative terrain/road surfaces from Streams C/D.

### Stream B — Fleet, 3D vehicles and workshop customization
**Purpose:** six distinct production trucks and real, truck-specific components.

Approved launch identities:
- DAF 1600 F218 — 6 m³.
- Toyota 1976 long-bonnet — 6 m³.
- Shacman F3000 — 16 m³ baseline.
- Renault/Kerax — 16 m³.
- Hino ZS 4041 — 18 m³.
- Ural NEXT 5557.

Current foundation:
- Fleet specification and workshop fitment foundations.
- Ownership-aware garage/catalog/spawn source foundations.
- Truck-part fidelity/provenance metadata and validation.
- Part asset ScriptableObject and Editor authoring/validation tooling.
- FBX/OBJ/prefab model analyzer.
- First-open workspace folders for all six identities.
- The supplied Meshy FBX is DAF, not Shacman; it is high-density and must remain an untouched original.

Remaining work:
- Import and audit the DAF source model in Unity, then make a separate working copy.
- Establish a repeatable cleanup, hierarchy/pivot, material, collider, LOD and prefab pipeline.
- Build and validate the first production-intent truck prefab, then repeat for the remaining five.
- Create actual truck-specific 3D part assets, mount interfaces and visible adapters/hoses/brackets where required.
- Populate fitment and inventory mappings only from verified measurements/references.
- Build the 3D workshop inspection and installed-part visual update flow.
- Validate mobile memory, draw calls, triangles and close-up readability.

Parallel dependency: Stream A consumes validated prefabs; Stream F consumes truck/part IDs and prices; Stream G consumes garage/workshop views.

### Stream C — Open world, terrain and geographic regions
**Purpose:** an open, driveable Sudan-inspired construction region, not a road-only level.

Current foundation:
- Chunk coordinates/catalog/streamer and bounded per-frame load/unload.
- Region catalog and region-change events.
- Terrain surface profiles connected to vehicle grip/soft-ground resistance.
- Deterministic 5×5 terrain prototype generator (25 chunks, 256 m prototype chunks, 129×129 height sampling, fixed seed).
- Integrated prototype-region authoring generator that creates a one-region catalog, a connected three-section mixed-surface road route and a terrain-streaming preview scene; generated content is isolated and manually invoked.
- First Unity open setup now creates the prototype world only if its catalog is absent.

Actual status:
- The generator and first-open automation are source code. Generated TerrainData/prefabs/catalog have not yet been produced by opening Unity. The preview-scene generation call is now wired into the manual region action.
- The 5×5 prototype is generic dryland terrain, not a surveyed city map.
- Final geographic boundary, city coverage and compressed travel scale remain unapproved.
- There is no production world bootstrap scene, authored settlement, bridge or populated industrial/construction district yet.

Remaining work:
- First Unity open: compile, allow setup to run, inspect generated 25 chunks and surface profiles.
- Validate seams, collider origins, surface assignment and streaming at chunk boundaries.
- Run the integrated prototype-region generator in Unity, then inspect region membership, road joins, terrain clearance, colliders, mixed-surface assignment and chunk streaming in the preview scene.
- Decide first-release geography/scale with the owner before production layout.
- Build one coherent first-release construction city/region with meaningful industrial sites, outskirts and open terrain.
- Add authored elevation, mixed terrain patches, vegetation, settlements, bridges and worksite entrances.
- Connect the streamer to the active truck in a world bootstrap scene.
- Profile memory and frame time on target Android hardware.

Parallel dependency: Streams D/E author roads and sites against agreed world coordinates/region IDs. Do not wait for final truck art to create terrain blockouts.

### Stream D — Roads, navigation and off-road travel
**Purpose:** roads are easier routes, not invisible movement boundaries; shortcuts remain possible.

Current foundation:
- Curved road sections with elevation, crossfall, potholes, ruts, bumps and broken edges.
- Surface profiles per road section.
- Road network catalog, junction authoring and route graph planner.
- Road proximity/rejoin tracking, off-road movement hints and destination bearing.
- Bounded terrain-aware A* off-road planner, smoothing and query budgets.
- Route visualization and borderless minimap HUD source/setup tooling.

Remaining work:
- Run the integrated prototype-region generator in Unity and validate its connected three-section route in the terrain-streaming preview scene; extend it to junctions only after the road/terrain fit is confirmed.
- Validate road mouths, collision seams and graph connectivity in Unity.
- Integrate actual terrain-aware off-road suggestions and route visualization in the world scene.
- Wire minimap into production Canvas; verify no forced return-to-road or annoying off-route alarm.
- Validate slopes, sand, mud, cliffs, obstacles, narrow passages and reconnect behaviour.
- Add meaningful route costs only when distance, surface, slope and vehicle-capability data are available.
- Profile A* and minimap on Android.

Parallel dependency: Stream C supplies terrain; Stream E supplies worksite endpoints and destinations.

### Stream E — Construction sites, materials and physical work
**Purpose:** make the world useful: quarries, crushers, stockpiles, suppliers, demolition and active construction/delivery sites.

Current foundation:
- Payload material definitions and mass/volume/centre-of-mass handling.
- Work-site-to-road access links with sampled physical route-geometry validation.
- Material stockpiles and trigger-bound loading stations.
- Partial loading with truck capacity checks.
- Delivery zones and physical dump-body discharge tracking.
- Supplier restock transaction/UI source foundations.

Remaining work:
- Author site categories and a coherent first-release site network.
- Create site prefabs/anchors with explicit road-access points; validate route geometry before connecting them to region and contract catalogs.
- Implement visible loading equipment/interaction and discharge presentation.
- Add stockpile capacities, replenishment and source/destination material compatibility.
- Populate material densities, prices and quantities only from approved/verified data.
- Validate loaded/unloaded truck states and delivery trigger behaviour in Unity.

Parallel dependency: Streams C/D provide locations and access; Stream F supplies contracts and economy.

### Stream F — Contracts, market, company, employees and automation
**Purpose:** company systems support the player's driving career; they never replace the player as the main driver.

Current foundation:
- Career/company saves, truck ownership, garage transaction source systems.
- Contract board, acceptance/cancellation and persistent physical delivery progress.
- Material inventory, fuel purchases and maintenance transaction foundations.
- Accounting ledger, employees/roles/wages, payroll liabilities and supplier purchase orders.
- Market FX/price source adapter and quote freshness checks.
- Company dashboard controller and staff progression foundations.

Remaining work:
- Connect the game calendar to business-day payroll.
- Implement always-on policy-bounded baseline accounting/payroll/procurement operations.
- Add delegation settings, cash reserves, spending limits, approved suppliers, permissions and exception notices.
- Keep routine operations working when the player never opens the dashboard.
- Add employee driver/offline job simulation later, preserving the player's own driving role.
- Complete transaction recovery across separate save files.
- Author real supplier/product IDs, prices, wages and stock records only from approved data.
- Wire company/contract/garage/fuel/loading/workshop controllers into production Canvas and scenes.

Parallel dependency: Streams B/E provide truck, part and site identifiers; Stream G integrates presentation.

### Stream G — UI, controls and player experience
**Purpose:** one coherent mobile interface that keeps the driver focused.

Current foundation:
- Touch steering, direction/pedal/gear input bindings.
- Contextual dump-body and parking-brake HUD source.
- Driver telemetry source.
- HUD layout customization/editor source.
- Garage, contracts, loading, fuel, maintenance and company dashboard controllers.
- Minimap HUD and setup wizard.

Remaining work:
- Build the actual production Canvas and screen prefabs.
- Wire controllers to real scene objects and active truck.
- Establish screen navigation and consistent interaction states.
- Complete clear-mode/contextual visibility, responsive layouts and touch sizing.
- Add settings UI for graphics and input; integrate gyro.
- Validate Arabic/English text layout and phone aspect ratios.
- Verify no UI flow forces unnecessary office visits or interrupts driving.

Parallel dependency: can begin with placeholder art and stable interfaces while Streams A–F continue.

### Stream H — Audio, animation, effects and visual identity
**Purpose:** make the simulation feel alive and communicate vehicle/site state.

Current status:
- No evidence in current roadmap of a complete production audio/animation/VFX pass.

Remaining work:
- Define sound event interfaces for engine/load/gear/brakes/air/hydraulics/terrain/environment/UI.
- Author or source licensed vehicle/site/environment sounds.
- Add dump-body hydraulic and loading/unloading animation, wheel/steering animation, lights and dust/mud effects.
- Add environment ambience and construction-site activity.
- Add damage/wear visuals after their underlying state is implemented.
- Optimize effects and audio voice limits for Android.

Parallel dependency: event interfaces can be authored early; final tuning follows real prefabs and scenes.

### Stream I — Persistence, integration and technical quality
**Purpose:** prevent subsystems from becoming isolated scripts and protect player progress.

Current foundation:
- Versioned career/company saves and backup recovery.
- Atomic transactions in several career/company workflows.
- Editor validation/test source in multiple systems.
- First-open setup and readiness report.

Remaining work:
- Compile the full project in Unity 6.6 and fix integration errors.
- Execute Edit Mode tests, then targeted Play Mode tests.
- Audit save migration and cross-save transaction consistency.
- Create production bootstrap/scene ownership and deterministic initialization order.
- Add automated validation for missing references, prefabs, IDs, scene bindings and content.
- Produce one repeatable project validation report and keep evidence of executed tests.

Parallel dependency: continuous integration across every stream; this is not a final-only phase.

### Stream J — Android performance, build and release
**Purpose:** deliver a stable Android game on the target and weaker supported devices.

Current foundation:
- Mobile graphics settings source with Low/Medium/High/Ultra presets and manual override storage.
- Chunk streaming budgets and bounded navigation query work.
- Some mobile-conscious asset/LOD authoring requirements.

Remaining work:
- Wire graphics settings to the options UI.
- Define asset budgets and LOD rules using actual imported models.
- Profile CPU/GPU, memory, draw calls, physics, GC, thermal and battery cost.
- Validate on the target Redmi Note 13 Pro+ and at least one weaker device.
- Build/install development APK, test lifecycle/save/load/resume and long sessions.
- Prepare signing, versioning and release assets after gameplay gates pass.

Parallel dependency: performance budgets and profiling hooks start early; final optimization follows real content.

## 3. World progress — honest snapshot

The world is **past the blank-page stage in code, but not yet a playable or authored map**.

| World layer | Current state |
|---|---|
| Chunk coordinate/catalog/streaming code | Foundation implemented |
| Region metadata/events | Foundation implemented; integrated prototype-region and preview-scene generator added; generated catalog/scene await Unity execution |
| Terrain prototype generator | Implemented in Editor source |
| Automatic first-open terrain generation | Implemented in source; awaits first Unity execution |
| Generated 5×5 terrain assets | Not yet confirmed/generated in Unity |
| Terrain seam/collider/surface validation | Not run |
| Road geometry and road graph tools | Source foundation implemented |
| Prototype mixed-surface road route | Generator source implemented; generated road prefab/catalog await Unity execution and validation |
| Off-road pathfinding | Source foundation implemented; Unity validation pending |
| Production minimap | Controller/tool exists; scene/Canvas wiring pending |
| City, districts, landmarks and settlements | Not authored |
| Quarries, suppliers, construction sites and loading yards | Shared work-site identity and cross-system link validation implemented; production placement/assets missing |
| Terrain-streaming preview scene | Generator source implemented; preview scene awaits Unity execution; fixed focus marker only, no truck/career bootstrap |
| World bootstrap scene with active truck | Not created/wired |
| Android world performance | Not tested |

The first Unity open is expected to create the 5×5 terrain prototype and its catalog automatically if absent. That prototype is a technical test bed, not the first-release city.

## 4. Parallel work cadence

We will keep at least these work lanes moving in each mobile-capable development batch:
1. **Vehicle/fleet lane:** physics, truck assets, workshop and prefab pipeline.
2. **World lane:** terrain, region layout, roads, navigation and worksite placement.
3. **Gameplay/economy lane:** materials, loading, contracts, company automation and persistence.
4. **Experience/quality lane:** UI, audio/visual interfaces, integration checks and Android budgets.

A batch should deliver useful work to more than one lane whenever safe. Shared interfaces and data contracts are preferred over waiting for final art.

## 5. Integration gates

### Gate 1 — First Unity session
- Project compiles in Unity 6.6.
- First-open folders/report are created.
- 5×5 prototype terrain/catalog is generated if absent.
- Existing Editor tests execute and failures are recorded.
- DAF source model is imported and audited without altering the original.

### Gate 2 — First drivable test area
- One truck prefab passes structural validation.
- World bootstrap scene streams terrain around the truck.
- A small road network and open off-road terrain are connected.
- Driving, payload, camera, touch input and minimap work together in Play Mode.

### Gate 3 — First complete work loop
- One supplier/quarry and one construction destination exist in the world.
- A material can be loaded, transported and physically discharged.
- Contract progress, stock, funds and save state reconcile.
- Basic company operations run without mandatory dashboard interaction.

### Gate 4 — First-release content closure
- Six truck identities and approved core sites/content are populated to the agreed first-release scope.
- Production UI, audio, effects and save recovery are integrated.
- No critical Editor/Play Mode failures remain.

### Gate 5 — Android release candidate
- Development APK installs and survives lifecycle/save/load tests.
- Target and weaker-device profiling is complete.
- Performance, thermal, memory and graphics settings are validated.
- Release signing/versioning and store materials are ready.

## 6. Decisions that remain with the owner

Do not silently decide:
- Exact first-city geography, footprint and compressed travel scale.
- Exact first-release construction site roster and economic values.
- Contract discovery interface: in-game list, physical office or both.
- Any factory specification, compatibility, dimension, price or supplier source not supported by evidence.
- Any expansion that changes the core identity: the player remains the primary truck driver.

## 7. Immediate execution priority

Work in parallel, but respect hard dependencies:
1. Keep preparing Unity first-open tooling and fix source-level integration risks.
2. Build the first terrain/road/site blockout path in parallel with the first DAF asset pipeline.
3. Connect one truck to a small streamed world before producing six fully detailed trucks.
4. Connect one complete material delivery loop while company automation and UI integration progress.
5. Expand content and polish only after the first complete playable loop is proven.

This ordering is not a waterfall: streams continue in parallel, with the first drivable loop acting as the shared integration target.


## Latest implementation batch — 2026-12-10

- Added canonical `WorldWorkSiteIdentity` records linking physical supplier/delivery stations to stable region IDs; delivery contracts now validate against real destination identities, physical delivery triggers and supplier material availability.
- Added a cross-system Editor audit for chunk/region/road catalogs, work-site identity, supplier stockpile/material IDs, contract-board assignments and destination trigger links; it is included in the first-open readiness report. Dedicated authoring folders isolate site prefabs and catalogs from vehicle/terrain assets, keeping the audit bounded as content grows.
- Career startup now discovers scene-level supplier stations, delivery zones, the central save, contract board and garage service, rejects duplicate authoritative save/board services, and wires all delivery zones to the shared board. A persistent runtime service registry also configures stations/zones created later by world streaming; the career bootstrap clears stale scene references before any streamed site can bind to the next career.
- Supplier loading now requires the truck and stockpile to commit through the same central career save in one transaction; legacy split-save fallback was removed to prevent divergent cargo/inventory state.
- Added runtime Editor-test coverage for missing site IDs, missing regions, missing destination triggers, missing supplier material links and invalid road-region references.
- Added persistent `CompanyBusinessCalendar` runtime bootstrap integration. It advances the existing payroll transaction from scaled gameplay time without requiring the dashboard; the 3,600-second business day is provisional, with no offline simulation or cross-process partial-day persistence yet.
- Added Editor tests for elapsed-time accumulation and multi-day catch-up calculations.
- Added `PrototypeRegionAuthoringGenerator`: it authors one 25-chunk region and a continuous three-section road route with asphalt/compacted-dirt/asphalt surfaces, plus prototype pothole, washboard and raised-bump geometry. It writes only under `GeneratedWorld/PrototypeRegion` and the canonical `World/Regions` and `World/Roads` catalog folders; it is a manual Unity menu action, not a first-open side effect. It also creates a generated preview scene with the existing `WorldChunkStreamer`, region catalog, fixed future-truck focus marker and road prefab; it refuses to replace a scene at that path unless the generator marker is present.

Source-level improvements completed:
- `WorldChunkCatalog.Validate` now checks chunk size, empty catalogs, null entries, duplicate coordinates and missing prefab references.
- `WorldRegionCatalog.Validate` now rejects empty region catalogs; `RoadNetworkCatalog.Validate` requires explicit start/end region IDs for every route.
- Editor tests cover valid catalogs, empty catalogs, invalid/missing chunk entries and missing route region endpoints.
- First Unity open and the manual first-session preparation action generate the 5×5 terrain prototype only when its catalog is absent.
- The generated-world readiness report now audits catalog entries, Terrain/TerrainCollider/SurfaceGripSurface components, region/road catalog validation, road-region endpoints, canonical work-site links, physical delivery triggers, supplier material coverage, contract-board assignments and the physics test-scene asset.
- The DAF authoring flow now consumes a reconstructed 24-part LOD0 OBJ pack, creates a physics-configured DAF prefab and one-truck catalog, and can generate a mobile test-drive scene. LOD1/LOD2 remain optional art follow-up.
- First-open workspace preparation now includes per-truck materials, textures, prefabs, workshop-parts and LOD0/LOD1/LOD2 part-export folders for all six launch identities.

Evidence boundary:
- These are committed source, test and documentation changes.
- The latest GitHub Actions success is the repository's Claude review ZIP packaging workflow; it is not a Unity compile or test run.
- The prototype-region and preview-scene generator is committed source only. Unity has not executed it; no generated road prefab, mesh, region catalog, preview scene or playable world is claimed.
- Unity compilation, Editor tests, terrain asset generation, Play Mode integration and Android profiling remain pending until Unity is opened on the project.
- No authored city, connected road network, production worksite placement or playable world bootstrap is claimed. The identity/link framework is implemented, but it still needs authored site prefabs/scenes and Unity validation.


## Latest mobile-capable work-site authoring batch — 2026-12-10

- Added `Heavy Haulers > World > Create Work-Site Prefab`, an Editor utility that creates reusable work-site prefab shells under `Assets/HeavyHaulers/World/WorkSites`.
- The generated shell carries the canonical site identity, region ID, named road-route access point, and a provisional access envelope. Supplier/quarry shells receive a trigger and `MaterialLoadingStation` with a deterministic site-derived stockpile ID; delivery-enabled shells receive a trigger and `ContractDeliveryZone`.
- Added Editor test source for supplier shell composition, delivery shell composition and invalid authoring input. The tests have not been executed in Unity.
- Added `WORK_SITE_PREFAB_AUTHORING.md` with the completion requirements. The tool deliberately leaves material definitions, verified densities/prices, contract definitions, art, collision layout and final site placement to explicit authoring; it does not fabricate a playable site.
- This is an authoring accelerator that prepares the next world-content step without changing the project architecture or choosing the deferred city geography/economy decisions.
- Evidence boundary: source and documentation are committed; no prefab was generated because Unity has not been opened in this environment. Unity compilation, Editor tests, Play Mode and Android validation remain pending.


## First playable vehicle — DAF 1600 F218 — 2026-12-10

- The existing DAF mobile OBJ was restored as 24 separate OBJ part files using the exact per-part triangle counts in its optimization report; the reconstructed pack totals 92,071 triangles.
- The mesh-derived part mapping is used to assemble actual wheel visuals and wheel-end colliders, group the rear dual tyres per wheel end, and place the dump-body shell on a rear pivot. No generic substitute truck is used.
- The Editor builder creates the DAF prefab, a single-entry truck prefab catalog and an optional DAF test-drive scene with touch controls, telemetry, chase camera, keyboard input and dump-body raise/lower controls.
- The DAF test baseline uses a DF615 naturally aspirated engine reference and explicit prototype tuning for unresolved chassis/build values. The exact brake architecture remains unselected, so the builder does not attach an unverified air or hydraulic brake system. The generic starter workshop parts catalogue is disabled for this truck.
- This remains source/asset preparation until the user imports the 24 OBJ files and runs the builder in Unity. No prefab, generated scene, Unity compile, Play Mode test or Android APK is claimed before that checkpoint.