# Heavy Haulers — Project Continuity & Recovery Handoff

**Last updated:** 2026-12-13  
**Repository:** https://github.com/mbr911/Heavy-Haulers  
**Working branch:** `chatgpt-edits`  
**Checkpoint commit when this document was created:** `876852ac95b979ea49b8168fe595227af070f6f2`  
**Purpose:** Resume work safely after a lost, reset, or new ChatGPT conversation without asking the owner to repeat decisions or re-auditing completed work.

> This document is a continuity index, not proof that the game is playable. The Git tree is the source of truth for committed work. Generated Unity assets, successful compilation, device behavior, and release readiness must never be inferred from editor scripts or documentation alone.

## 1. Start here when a conversation is new

1. Open this file first, then read:
   - [MVP launch scope](MVP_LAUNCH_SCOPE.md)
   - [First playable APK integration](FIRST_PLAYABLE_APK_INTEGRATION.md)
   - [Audio asset plan](AUDIO_ASSET_PLAN.md)
   - [Audio asset manifest](AUDIO_ASSET_MANIFEST.md)
2. Inspect the latest `chatgpt-edits` branch head and recent commits. Do not assume the checkpoint SHA above is still the latest.
3. Inspect only the files needed for the next implementation task. Do not repeat broad audits or re-check already settled decisions without a concrete reason.
4. Continue implementation in the existing branch. Commit coherent batches and update this handoff in the same batch or immediately after it.
5. In the first reply to the owner, state the actual current checkpoint and continue. Do not ask them to restate project context already recorded here.

## 2. Owner's working rules — must preserve

- Respond in Sudanese Arabic, directly and practically. Code comments must be in English.
- Work autonomously: show a short plan, then execute. Do not ask for permission to continue routine work.
- Ask only for a critical decision, a choice between materially different approaches, or an error that remains unresolved after two attempts.
- Prioritize a small, coherent first playable release. Do not expand scope or replace implementation with repeated audits and reports.
- Do not run Unity, builds, tests, validators, or device checks unless the owner explicitly authorizes them. Static source inspection and GitHub source edits are allowed.
- Do not claim that a scene, prefab, ScriptableObject, imported model, APK, or working gameplay exists unless its presence and state have actually been verified. Editor generator code is not the generated output.
- Do not ask the owner to upload assets as the default workaround. Find, create, or optimize suitable assets independently where possible.
- Warn before implementing a feature that would materially delay the MVP.
- Keep existing approved decisions. Do not silently change project identity, package IDs, scope, vehicle selection, or gameplay rules.
- The owner strongly dislikes redundant audits. Inspect what is needed to implement the next step, then make the change.

## 3. Product vision and approved MVP

**Heavy Haulers** is a Sudan-inspired Android dump-truck simulation built with Unity 6.6. The first release is intentionally narrow but should present a connected, complete player journey.

### MVP must include

1. Main menu, new/continue career, company hub, garage, contract board, workshop entry, settings, and clear back/pause navigation.
2. One drivable dump truck with steering, throttle, service/parking brake, transmission, suspension, wheel visuals, camera, and touch controls.
3. A compact Atbara launch area with a loading point, connected enough driving space, and a delivery destination.
4. The complete first job: accept a construction-material contract, load a valid amount, drive, physically discharge at the assigned site, receive payment, and see completion.
5. Persistent career funds, owned/active truck, contract status and delivery progress across pause/quit/relaunch.
6. A complete driving HUD with speed/RPM/gear/fuel/payload, touch controls, camera, dump-body controls, minimap/navigation, pause and settings.
7. **Audio is MVP, not optional polish:** audible truck engine/road/brake/hydraulic/loading/discharge feedback plus a living daytime world soundscape.
8. Readable touch UX, connected visible actions, and clear loading/empty/error states.

### Explicitly deferred

More cities and truck models; advanced employee/accounting simulation; rescue/winch/recovery; broad customization; cosmetic variety; night/weather cycles; deep ambient simulation. Do not pull these into MVP unless the owner explicitly changes scope.

## 4. Approved gameplay decisions

- Launch area: Atbara. One launch city/area for the first release.
- Starter truck: DAF 1600 F218 prototype only.
- DAF starter profile is provisional gameplay calibration: 4x2 rear drive, 6 m³ body, 5,000 kg payload, 7,500 kg kerb mass, 130 hp / 400 Nm provisional torque curve, 120 L provisional tank. Do not call these exact factory specifications; exact F218 engine/chassis variant remains unresolved.
- Construction materials only: sand, gravel/aggregate, concrete, backfill, mortar and asphalt-related materials. Payload mass/density/centre-of-mass matter; no particle-by-particle simulation requirement.
- First authored contract currently uses 3 m³ sand and a reward of 8,500; the generator's payload is 4,800 kg against the provisional 5,000 kg capacity.
- World should feel Sudanese and construction-oriented: quarries, stockpiles, workshops, active sites, rough roads and shortcuts. Roads should include elevation, crossfall, potholes, ruts and mixed surfaces rather than flat ribbons.
- Navigation should not nag when the driver leaves a route. Keep destination and truck visible; support off-road shortcuts and reconnecting to known roads when available.
- Driving inspiration: SnowRunner terrain/vehicle feel and Truckers of Europe 3 mobile controls/UI.
- Controls: virtual steering wheel, throttle/brake and relevant transmission controls; optional gyro is not a blocker for MVP. Cab/external camera; speed in km/h.
- Daytime only initially. Save on pause/focus loss/quit and preserve career progress.
- Dump-body raised safety rule: only first gear and reverse allowed. Contextual controls should appear only when relevant. AWD/diff-lock controls must reflect the actual truck configuration.

## 5. Repository implementation status at checkpoint

### Authored source committed — not automatically generated or verified

- Unity editor authoring code exists for generating the Atbara MVP scene and its UI set:
  - `Assets/HeavyHaulers/Editor/AtbaraVisualSliceGenerator.cs`
  - `Assets/HeavyHaulers/Editor/AtbaraMvpRuntimeAuthoring.cs`
  - Menu entry: **Heavy Haulers → Release → Generate Atbara MVP Scene**
- The generator is intended to create `Assets/HeavyHaulers/Scenes/Atbara_MVP.unity`, the starter DAF prefab/catalog, material/contract/station assets, and generated UI. These outputs do **not** exist merely because the generator source is committed. Unity has not been run in this work session.
- Career/save, contract acceptance/delivery, stockpile/material loading, garage spawning, workshop, driving HUD, pause flow, camera and navigation source systems are present in the repository. See the MVP scope and first APK integration documents for the detailed handoff.
- The current Atbara route authoring is a destination-anchor/off-road planner, not a fully connected production Atbara road graph.
- World and truck meshes remain blockout/procedural or external modelling inputs until imported and verified in Unity.
- The DAF Meshy FBX previously inspected by the owner is a DAF model, **not** a Shacman F3000. Reported source model size was about 92.8 MB with about 3.15 million triangles; it is not currently a production-ready mobile asset and should not be misidentified.

- **External truck candidate models — current mobile checkpoint (2026-12-12):** both owner-selected models are now identified at their publisher sources and are generic designs, not real manufacturer trucks. Tevy is a six-wheel articulated dump truck by tevy.dev (CC0 1.0), with publisher LOD counts 47,410 / 29,460 / 6,286 and separate front-frame, bed, steering-ram and hoist-ram nodes. Blender's LOD0 manifest records 47,386 polygons; an early static parser's 24,494 figure was an undercount and is superseded. Vinish is a generic 8x4 tipper by vinish.dev (CC BY 4.0), 159,490 triangles, 67 materials and 26 textures; its first two axles steer, rear tandem drive is expected, and the bed/tailgate are separate nodes. Its source page describes a front ram but the GLB has no separate ram mesh, so the installer adds a geometry-estimated procedural visual. Required Vinish attribution is in [THIRD_PARTY_ASSET_CREDITS.md](THIRD_PARTY_ASSET_CREDITS.md) and the main menu generator. Successful v5 conversion/release: [run 49020089737](https://github.com/mbr911/heavy-haulers-model-review/actions/runs/49020089737), [release v5](https://github.com/mbr911/heavy-haulers-model-review/releases/tag/truck-model-candidates-2026-12-12-v5). Tevy uses official publisher LOD1/LOD2; Vinish uses generated 50%/20% LODs. All six FBXs plus report, hierarchy manifest, SHA-256 file and stable Unity .meta files are now checked into this branch under `Assets/HeavyHaulers/Vehicles/ExternalCandidates`; final asset/metadata commit [5449240426e6d3045a9f8ec3f3109dbaedaa7717](https://github.com/mbr911/Heavy-Haulers/commit/5449240426e6d3045a9f8ec3f3109dbaedaa7717), successful sync run [49020932395](https://github.com/mbr911/Heavy-Haulers/actions/runs/49020932395). The Unity Editor installer verifies local checksums, imports all six LODs, reuses LOD0 materials, creates LODGroups, disabled WheelCollider anchors, role-mapped axles, Tevy articulated steering/hydraulic visuals, Vinish tailgate/procedural front ram, and dump-body controllers with negative-X lift direction for normalized +Z. A side-by-side inspection scene and structural validator are included. No Unity import, generated prefab, runtime, APK or device verification is claimed. DAF 1600 F218 remains the only launch truck; both candidates remain future/secondary fleet models. Since neither source is a real make, no factory powertrain, brake, payload or fuel values exist to retrieve. Next decision gate: whether to give these generic designs clearly labelled fictional class profiles or select real-world equivalents before assigning drivetrain specifications. See [TRUCK_CANDIDATE_IMPORT_AND_RIGGING.md](TRUCK_CANDIDATE_IMPORT_AND_RIGGING.md) and [UPLOADED_TRUCK_MODEL_REVIEW_2026-12-12.md](../../../Docs/UPLOADED_TRUCK_MODEL_REVIEW_2026-12-12.md).
- GIS source data was prepared on the owner's PC under `Temp/AtbaraGIS`, but those local outputs are not assumed to be present in this Git branch. GIS publisher/converter scripts are committed; do not claim GIS-derived Unity terrain has been imported.

### Audio — committed source assets and wiring, scene still pending

- Runtime audio code includes `TruckAudioController.cs`, `WorldAudioAmbience.cs`, category preferences, and import settings.
- The Atbara authoring code assigns truck engine/start, brakes, horn, road-surface loops, material discharge and world ambience clips. Loading and delivery events have audio hooks.
- Recorded audio assets have been added under `Assets/HeavyHaulers/Audio/Runtime/`; inspect `AUDIO_ASSET_MANIFEST.md` for exact filenames and provenance status. The Atbara MVP authoring now uses African street traffic, people ambience and market activity clips instead of the earlier Delhi/Hindi placeholders. These are regional placeholders, not verified Sudanese/Atbara field recordings; source-page, recordist and exact licence metadata still need to be recorded before distribution.
- Audio source files and editor authoring assignments are committed, but the Unity scene has not been generated and import/playback has not been tested. Do not say audio is heard or fully validated.
- Known remaining audio gaps from the audio plan include a matched gearbox/clutch cue, a verified full hydraulic recording, suspension/underbody impact coverage, more complete gravel/concrete/mortar discharge, shutdown behavior, and final UI/pause/mute acceptance checks. Prioritize only gaps that materially affect the first playable experience.

## 6. First Unity/PC session — do not run without owner authorization

The owner currently cannot use the PC and has explicitly prohibited Unity execution, builds, tests, validators and device checks until permission is given.

When the owner says the PC is available **and authorizes the Unity work**, use the pinned version in `ProjectSettings/ProjectVersion.txt` (Unity 6000.6.0f1). The intended first generation entry point is:

**Heavy Haulers → Release → Generate Atbara MVP Scene**

Do not run separate screen generators; the release generator is intended to create/connect the full UI set. If compilation errors appear, stop and preserve the first complete error list; do not generate a partial scene. After successful generation, inspect the expected scene and generated outputs, then proceed to the explicitly authorized first Android build and one focused end-to-end MVP check. Do not treat generated files alone as proof of playability.

## 7. Immediate work queue while PC is unavailable

Work that can safely proceed through GitHub/mobile workflow:
1. Keep the MVP authoring path internally consistent through targeted source inspection and small fixes.
2. Close essential audio asset gaps with rights-cleared recordings and update the provenance manifest. Do not use unsuitable placeholder recordings as if they were Sudanese-local.
3. Improve the first-run/player-facing flow only where a concrete missing connection is found.
4. Keep the first Unity session short and deterministic; prepare source and handoff, not a pile of optional systems.
5. Update this document with exact commits, changed files, new blockers and the next single action after every meaningful batch.

Do not spend cycles repeatedly re-auditing the whole repository. Do not start advanced deferred features while MVP gaps remain.

## 8. Source-of-truth documents

- [MVP launch scope](MVP_LAUNCH_SCOPE.md) — release boundary and first PC handoff.
- [First playable APK integration](FIRST_PLAYABLE_APK_INTEGRATION.md) — assembly sequence/checklist.
- [Audio asset plan](AUDIO_ASSET_PLAN.md) — audio behavior and acceptance checklist.
- [Audio asset manifest](AUDIO_ASSET_MANIFEST.md) — clip provenance and mapping.
- [Company contracts](COMPANY_CONTRACTS.md) — contract and delivery persistence.
- [Material inventory and loading](MATERIAL_INVENTORY_AND_LOADING.md) — material stockpile/loading flow.
- [World content integration](WORLD_CONTENT_INTEGRATION.md) and GIS/world docs — Atbara source-data and world pipeline.
- [Claude review checkpoint](CLAUDE_REVIEW_CHECKPOINT.md) — deferred focused external review checkpoint.

If a linked path is missing on the current branch, report that precisely and do not invent its contents.

## 9. Required update format for future work

After each meaningful implementation batch, append/update the following facts in this file:
- Date and exact commit SHA/link.
- Files changed and what was actually implemented.
- Whether changes are source-only, generated by Unity, or verified in Play Mode/device.
- Any new limitations or unresolved blockers.
- The next concrete task, keeping MVP priority.

Never record a task as complete merely because a plan, hook, placeholder, or generator exists. Distinguish:
- **Implemented in committed source**
- **Generated by Unity Editor**
- **Verified in Play Mode**
- **Verified on Android device**

## 10. Recovery prompt for a fresh conversation

Paste this into a new conversation if needed:

> We are continuing Heavy Haulers in repository mbr911/Heavy-Haulers, branch chatgpt-edits. Read Assets/HeavyHaulers/Docs/PROJECT_CONTINUITY_HANDOFF.md first and treat it as the primary continuity record. Preserve the owner's Sudanese Arabic and autonomous-work preferences. Do not ask for context already documented. Do not run Unity, builds, tests, validators, or device checks without explicit authorization. Continue the highest-priority unfinished MVP task, make real source/assets changes rather than repeated audits, commit coherent batches, and update the handoff with exact commit evidence. Be honest about source-only versus Unity-generated versus tested work.


## 11. Full product memory — decisions beyond the first-release checklist

This section consolidates decisions from the project conversations that may not be obvious from the current code. It is the durable project memory for a new assistant. Repository source and the more specific linked design documents remain authoritative where they contain newer or more detailed technical records.

### 11.1 Product identity and player role

- The final project name is **Heavy Haulers**. “Shacman Sudan” was an earlier working name, not a separate game.
- The setting and work identity should feel recognizably Sudanese, with Atbara as the first release area.
- The game is specifically about dump trucks and construction-material logistics, not generic freight trucking.
- The player remains a hands-on driver at every company size. Company growth adds support staff, vehicles and background operations; it must not turn the game into an office simulator or remove the player's own driving jobs.
- Long-term world identity: most meaningful places should have a purpose connected to construction, quarrying, demolition, roadworks, material supply, servicing or delivery. Avoid a large city made mainly of finished decorative buildings.

### 11.2 First-release scope versus long-term fleet

The first playable release remains deliberately limited to **one truck: DAF 1600 F218**. The wider fleet below is approved long-term design context, not permission to delay the MVP by implementing every truck now.

The fleet discussed and approved for the broader project:
- **DAF 1600 F218:** small 6 m³ starter class. The exact F218 engine/chassis/brake build remains unresolved; use provisional gameplay calibration only until the exact build is identified.
- **Toyota DA116 (1976, long bonnet):** small 6 m³ class. The owner considers Toyota a higher-quality and more expensive option than the DAF. Exact dump-truck suffix/build remains unresolved.
- **Shacman F3000 6x4:** medium/heavy class, 16 m³ reference body. Stronger than Renault in the intended game balance. An 18 m³ body may be possible as a customization but should perform worse; it must not be treated as equal to Hino ZS 4041 capacity/performance.
- **Renault Kerax 380.34 6x4:** medium/heavy class, 16 m³ reference body, using the same general body class/style as the Hino reference. Exact installed component build is not yet factory-authenticated.
- **Hino 700 ZS 4041 6x4:** heavy class, 18 m³ reference body. The owner approved the visual reference as a full match; this is a visual-reference approval, not proof that a production Unity model is integrated.
- **Ural NEXT 55571-5121-74 6x6:** later candidate in the small-capacity family. Discussed specification includes YaMZ-53613-10 6.65 L, 310 hp, approximately 1,226 Nm, 6x6, three differential-lock functions, 9-speed ZF 9S1310TO or 5-speed KP-1105 alternatives, two-speed transfer case, 300 L fuel tank, 425/85R21 tyres and pneumatic ABS. The exact hydraulic/body build remains configuration-dependent.

Do not silently promote these future trucks into the MVP. Preserve truck-specific specifications and fitment evidence; do not copy one truck's controls or parts to another.

### 11.3 Vehicle engineering and realism rules

- Vehicle response should emerge from engine torque/RPM, gearing, clutch, brakes, steering, axle configuration, suspension, tyre/ground interaction, speed, payload mass and centre of gravity.
- Payload mass is volume multiplied by bulk density. Payload volume, mass limits, distribution and centre-of-mass changes matter to handling and suspension.
- Do not use arcade-wide sliders for stability, braking strength, grip or similar traits. Workshop changes must represent actual compatible physical components, with a before/after comparison that explains gains and trade-offs.
- A part can be aftermarket or fabricated rather than factory-supplied, but it must physically fit by dimensions, mounting interfaces, clearances, strength and operating requirements. A note saying “adapter required” is not enough: a fabricated fitment needs a concrete adapter part record and validated interface.
- Production workshop parts should be recognizable 3D physical components with documented provenance and fidelity state (prototype, reference-based or manufacturer-verified). The installed mesh and the mechanical part record must describe the same item.
- Do not expose unverified parts as compatible. The existing workshop fitment matrix intentionally blocks generic prototype upgrades until evidence exists.
- Distinguish pneumatic air brakes from hydraulic and air-assisted hydraulic systems. A truck's pedal UI does not establish its brake architecture.
- Do not assume selectable AWD or diff-lock controls from axle count alone. Only show controls when the exact truck configuration and hardware support them. The current source-backed registry identifies Hino 700 ZS-4041 inter-axle lock hardware, but its cab control method is not confirmed; no generic fleet-wide lock switch is approved.
- When the dump body is raised, only first gear and reverse are permitted by the owner's chosen gameplay safety rule.
- The game should model rollover as a physical outcome. Long-term recovery must not be a magic reset: use suitable winches, another capable truck, heavy recovery equipment or a specialized crane according to mass, angle, terrain, access and damage. Recovery remains deferred from MVP.
- Visible wear and localized damage should eventually reflect the truck's life. New vehicles begin clean; work, age and incidents affect paint, panels, lights, tyres and mechanical condition. Keep maintenance and incident history.

### 11.4 Company, career and economic direction

- The company layer should record income and expenses, fuel, materials, repairs, parts, owned vehicles and work history.
- Each owned truck should have a durable record: acquisition/condition, mileage or operating hours, service dates, work performed, replaced parts, faults, accidents, recovery, repair costs and current condition/value.
- Accounting and staff systems are long-term expansion, not MVP blockers. The player should not be forced to perform repetitive office chores.
- The approved future direction is **automatic by default, bounded by owner policies**. Background staff/systems can handle routine accounting, procurement, stores, maintenance scheduling and employee driving only within configured spending limits, cash reserves, approved suppliers, stock thresholds, truck/job eligibility and maintenance priorities.
- The player can inspect, override, pause, reassign or personally perform delegated work. Staff must not invent prices, unavailable parts or authority, exceed budgets, or make irreversible high-impact choices without approval.
- The player always retains a personally driven truck and the ability to accept and complete driving jobs.
- A hybrid employee-driver representation was selected for future design: nearby relevant trucks may be represented as actual world vehicles, while distant trips may use a background simulation. Switching representations must preserve position, cargo, fuel, condition and trip progress.
- Currency naming, real contract prices, salary scales, taxes, financing and detailed economic balancing are not approved merely because a test contract currently contains a reward value. Treat current numeric values as authored test data unless explicitly confirmed by the owner.
- First-release contract access is settled: use the in-game CompanyContractBoardUI list only; do not add a physical company office to the MVP. Natural discovery of work sites can be developed later without changing that first-release access decision.

### 11.5 World, geography and navigation

- First playable world area: Atbara. Later discussions also approved the broader connected Atbara–Ad-Damar–Abu Saffar region as the geographic direction for world-scale planning; the final playable polygon is to come from the GIS source package. This does not expand the initial playable MVP beyond its approved compact Atbara slice.
- Later cities/regions should be concurrently accessible, not sequential locked levels. Earlier locations should remain available and continue receiving work.
- The world should permit off-road travel where physically feasible. Roads are faster/easier, but shortcuts can create wear, delay, bogging or getting stuck.
- Roads must have real variation: potholes, ruts, broken edges, elevation, dips, crossfall, slopes and transitions between asphalt, compacted dirt, loose sand, gravel and mud.
- Navigation should preserve the original route and destination direction when the driver leaves the road, avoid irritating off-route alarms, allow useful shortcuts and reconnect to the road network when the truck reaches a known road.
- Current code's destination-anchor/off-road planner is not a complete connected production road graph. Do not describe it as such.
- GIS source data was prepared on the owner's computer under `Temp/AtbaraGIS/processed`; those local files are not guaranteed to be committed. GIS scripts in Git do not prove the actual GIS-derived terrain/map has been imported.
- Future construction lifecycle can include demolition, rubble hauling/recycling, grading, fill, building and road expansion driven by authored project stages. A fully dynamic city is not required for MVP.

### 11.6 Touch controls, camera and interface

- Android is the target. Driving inspirations: Truckers of Europe 3 controls/UI and SnowRunner vehicle/terrain feel.
- Planned control options: virtual steering wheel, left/right buttons, gyro steering, automatic/manual transmission and clutch where appropriate. Gyro is not a blocker for MVP.
- Include internal cab and external camera, speed in km/h, useful RPM/gear/fuel/payload telemetry and a compact borderless/fading minimap.
- Keep the driving view readable. Contextual controls appear only when relevant and physically available. Avoid dead buttons and clutter.
- The owner's “clear mode” idea is to reduce HUD clutter and show controls only when useful.
- Daytime only for the first release. Night and weather systems are deferred.
- UI language plan in the project design notes: Arabic and English with in-game switching; English fallback for missing Arabic text. Initial language, digit style and overall UI direction are owner decisions and must be checked in the dedicated owner-decision record before implementation. Do not infer them.
- The driving screen stays LTR and must not be mirrored. Arabic/English player-facing strings must use the localization system; language switching belongs in Settings.

### 11.7 3D asset and mobile performance memory

- The supplied Meshy file `export_Meshy_AI_2026-12-09_384d44.fbx` is the **DAF**, not the Shacman. The earlier inspection reported approximately 92.8 MB, 3,153,696 triangles, 9,461,088 vertices, 24 materials, no textures and no animations, with an approximate 190.3 × 85.84 × 88.16 mm bounding box as read by that inspection pipeline. It is not mobile-ready in its supplied state.
- The owner wants a phone-compatible asset workflow and has asked about alternatives to Blender. Do not assume the PC is available or ask for another upload without checking current context.
- The model should be optimized for Android using sensible mesh/material reduction, texture atlasing and LODs while preserving recognizable truck identity. The phone reference target previously discussed is Redmi Note 13 Pro+ 5G (16 GB RAM / 512 GB storage); weaker Android devices still need consideration.
- Do not claim a truck FBX has been converted, optimized, rigged, imported or turned into a working prefab unless those exact outputs exist and have been verified.
- User-confirmed visual reference sheets were discussed for the original fleet; the DAF Meshy model is a separate supplied 3D asset. Visual reference approval does not mean model integration is complete.

### 11.8 Audio memory and acceptance boundary

Audio is a required part of the MVP experience. The player should hear meaningful engine idle/load/start, road surface, brake/handbrake, hydraulic lift, loading, material discharge and daytime Atbara/world ambience. Audio should respond to gameplay state, not just play as unrelated background loops.

Committed assets currently include engine, brake, horn, road, material discharge, hydraulic/mechanical, UI and world ambience recordings under `Assets/HeavyHaulers/Audio/Runtime/`. Check the manifest for exact file mapping, source and licence notes. Some world clips were placeholders or non-local ambience and must not be represented as authentic Atbara/Sudan recordings. Gaps noted at the checkpoint include gearbox/clutch cues, shutdown, more material-specific discharge and verified hydraulic/underbody coverage.

No Unity import/playback or scene-generation validation has been completed in this environment. A committed audio file or AudioSource assignment is not proof that it is audible in the game.

### 11.9 Other project history and identity safeguards

- Earlier project naming included “Shacman Sudan”; the final project name is Heavy Haulers.
- The DAF Meshy FBX must never be labelled Shacman.
- The owner removed earlier ideas requiring a Sudanese plate or cabin flag on the Shacman reference; do not reintroduce them.
- Shacman and Renault belong to the same broad 16 m³ class, but Shacman is intended to be stronger. Do not collapse all truck classes into one generic handling profile.
- The owner wants implementation rather than endless repeated audits. Re-open a settled area only when a concrete defect, new evidence or required integration step justifies it.

## 12. Repository document map — read the relevant source, not every file every time

The repository contains focused design/engineering records. Use these as the detailed appendices to this handoff:

### Release, product and execution
- `GAME_VISION.md`, `MVP_LAUNCH_SCOPE.md`, `EXECUTION_ROADMAP.md`, `PROJECT_ROADMAP.md`, `PROJECT_COMPLETION_CHECKLIST.md`, `FIRST_PLAYABLE_APK_INTEGRATION.md`, `FIRST_UNITY_OPEN_WORKFLOW.md`, `FIRST_ANDROID_APK_CHECKLIST.md`.

### Trucks, specifications and workshop
- `LAUNCH_FLEET.md`, `FACTORY_SPECIFICATION_AUDIT.md`, `TECHNICAL_BASELINE.md`, `VEHICLE_ASSET_PRODUCTION_SPEC.md`, `TRUCK_FILE_CLOSURE.md`, `TRUCK_PREFAB_PIPELINE.md`, `DAF_1600_F218_PLAYABLE_PREFAB.md`, `DAF1600F218_VISUAL_MATERIALS.md`, `DAF_VISUAL_FINISHING.md`, `DAF_VISUAL_FINISH_PIPELINE.md`, `3D_ASSET_PRODUCTION_PIPELINE.md`, `WORKSHOP_FITMENT_RULES.md`, `WORKSHOP_FLEET_FITMENT_MATRIX.md`, `PAYLOAD_MASS_INTEGRATION.md`, `DUMP_TRUCK_MODEL_SEARCH_2026-12-12.md`, `FREE_DUMP_TRUCK_MODELS_CATALOG_2026-12-12.md` — current free external dump-truck catalogue, licence notes, technical screening and ranking.

### Driving, HUD and camera
- `TOUCH_DRIVING_CONTROLS.md`, `MOBILE_DRIVING_HUD_LAYOUT.md`, `CONTEXT_AWARE_VEHICLE_HUD.md`, `GAMEPLAY_HUD_BINDING.md`, `DRIVER_TELEMETRY_HUD.md`, `EXTERNAL_CAMERA_CONTROLS.md`, `UI_WIREFRAMES.md`.

### Company, contracts, materials and maintenance
- `COMPANY_CONTRACTS.md`, `COMPANY_SAVE_AND_OWNERSHIP.md`, `COMPANY_ACCOUNTING_AND_INVENTORY.md`, `COMPANY_BRANDING_PROFILE.md`, `MATERIAL_INVENTORY_AND_LOADING.md`, `MATERIAL_LOADING_UI.md`, `FUEL_PURCHASING_STATIONS.md`, `FUEL_STATION_UI.md`, `POWERTRAIN_WEAR_AND_MAINTENANCE.md`, `POWERTRAIN_MAINTENANCE_UI.md`, `DYNAMIC_MARKET_PRICING.md`, `MARKET_PRICE_SOURCE_RESEARCH.md`.

### World, GIS, terrain, sites and navigation
- `GEOGRAPHIC_COORDINATE_AND_FEATURE_DATA.md`, `ATBARA_GIS_INTERRUPTION_CHECKPOINT.md`, `WORLD_REGIONS_AND_SCALE.md`, `WORLD_CONTENT_INTEGRATION.md`, `WORLD_GAMEPLAY_IDENTITY_AND_LINKS.md`, `WORK_SITE_PREFAB_AUTHORING.md`, `ROAD_SURFACE_AUTHORING.md`, `ROAD_NETWORK_CATALOG.md`, `OFF_ROAD_NAVIGATION.md`, `PROCEDURAL_PROTOTYPE_TERRAIN.md`, `OPEN_WORLD_CHUNK_STREAMING.md`.

### Audio and external review
- `AUDIO_ASSET_PLAN.md`, `AUDIO_ASSET_MANIFEST.md`, `CLAUDE_REVIEW_CHECKPOINT.md`, `CLAUDE_REVIEW_PACKAGE_README.md`, `DAF1600F218_CLAUDE_REVIEW.md`.

Only rely on a listed document after confirming that it exists on the current branch. A document title is not proof that its proposed feature is implemented.

## 13. Current checkpoint and update ledger

- **Branch:** `chatgpt-edits`.
- **Latest confirmed source checkpoint before this update:** `76ff8f630a99a1dd32b054a95265032e1d169071` — installer now creates geometry-derived rig scaffolds, and the import guide records the manifest measurements. The permanent FBX release package is live.
- **State represented by that commit:** committed source, assets and documentation only. No Unity scene generation, compilation, test execution, Play Mode, Android APK build or target-device verification is claimed.
- **Next priority while PC remains unavailable:** harden the candidate importer/rig authoring, add an editor-side candidate rig validator and prepare the next safe source-only integration steps. The installer now creates prefabs with disabled WheelColliders and axle/dump-body references, but those are scaffolds—not calibrated production physics. Next work must focus on mapping the hydraulic parts, confirming pivot axes, and preparing the candidate profiles without inventing factory data. Keep DAF 1600 F218 as the sole launch truck; Tevy and Vinish stay outside the approved fleet until exact identity and factory specs are established.
- **First PC checkpoint:** only after the owner confirms the PC is available and explicitly authorizes Unity execution. Use Unity 6000.6.0f1 and the single release scene generator described above.

### Durable update ledger
Append newest work first. Every entry must include the commit URL and distinguish source changes from generated/tested results.

- 2026-12-12 — Completed the model-specific mobile rig source scaffolds: Tevy articulated front-frame steering, hydraulic barrel/rod alignment across all LODs, front wheel-collider parenting to the articulation pivot; Vinish top-hinged tailgate controller and procedural front ram visual; both dump-body controllers configured to lift around negative X after +Z normalization. Added descriptor-to-TruckVehicleController axle mapping so Vinish's first two axles steer and rear tandem drive when a physics controller/profile is later approved. Added structural validator output for articulation, hydraulic, tailgate and axle-role state, and main-menu CC BY attribution. Key commits: [b46aa9b442b32850dd085be3cc7df5bbc14c1c9f](https://github.com/mbr911/Heavy-Haulers/commit/b46aa9b442b32850dd085be3cc7df5bbc14c1c9f), [f9786b34b0b87343f8a8909912e5998274d8d10e](https://github.com/mbr911/Heavy-Haulers/commit/f9786b34b0b87343f8a8909912e5998274d8d10e), [507b1e4e2f2233a1711622a121eafaec229adea0](https://github.com/mbr911/Heavy-Haulers/commit/507b1e4e2f2233a1711622a121eafaec229adea0), [b9955e1d88891fe019aac80ec3d250753ab23f36](https://github.com/mbr911/Heavy-Haulers/commit/b9955e1d88891fe019aac80ec3d250753ab23f36). Source and editor authoring only; no Unity compilation, prefab generation, physics or device tests were run.
- 2026-12-12 — Added deterministic Unity metadata for all synced candidate model folders, six FBX ModelImporter assets and shared JSON/text assets. The sync workflow now preserves existing metadata and creates stable GUIDs only when missing. Successful sync run [49020932395](https://github.com/mbr911/Heavy-Haulers/actions/runs/49020932395), final asset/metadata commit [5449240426e6d3045a9f8ec3f3109dbaedaa7717](https://github.com/mbr911/Heavy-Haulers/commit/5449240426e6d3045a9f8ec3f3109dbaedaa7717). This is repository packaging only; Unity import and metadata acceptance remain untested until the owner opens the project.

- 2026-12-12 — Completed mobile-first candidate asset integration source and v5 model package. The permanent package contains six FBXs: Tevy LOD0 913,164 bytes, official LOD1 607,836 bytes / 29,436 triangles, official LOD2 233,404 bytes / 6,286 triangles; Vinish LOD0 4,994,268 bytes, generated LOD1 2,831,068 bytes / 79,636 triangles and LOD2 1,501,948 bytes / 31,849 triangles. SHA-256 verified for all six FBXs, report and manifest. Conversion run [49020089737](https://github.com/mbr911/heavy-haulers-model-review/actions/runs/49020089737); release [v5](https://github.com/mbr911/heavy-haulers-model-review/releases/tag/truck-model-candidates-2026-12-12-v5). Main repo asset sync run [49020396766](https://github.com/mbr911/Heavy-Haulers/actions/runs/49020396766), commit [53027265fa9fa715ec4abc14751721baeb53353d](https://github.com/mbr911/Heavy-Haulers/commit/53027265fa9fa715ec4abc14751721baeb53353d). Added local-package checksum installer, three-level LOD prefab authoring, articulation and hydraulic visual controllers, Vinish procedural ram and tailgate control, axle role mapping into TruckVehicleController, inspection-scene generator, rig validator and in-game CC BY attribution. Source/code only; Unity import, prefab generation, physics calibration and device testing remain unverified.- 2026-12-12 — Published permanent FBX release and completed geometry-driven candidate rig authoring source. Release workflow commit [c02d9958788bfc1659ad29ba204e28e76426d9b0](https://github.com/mbr911/heavy-haulers-model-review/commit/c02d9958788bfc1659ad29ba204e28e76426d9b0), successful run [49017180212](https://github.com/mbr911/heavy-haulers-model-review/actions/runs/49017180212), release [truck-model-candidates-2026-12-12-v1](https://github.com/mbr911/heavy-haulers-model-review/releases/tag/truck-model-candidates-2026-12-12-v1). Main repo commits: rig descriptor [35dffecab5d071c3d1c94aa7a977d03de8e0f69a](https://github.com/mbr911/Heavy-Haulers/commit/35dffecab5d071c3d1c94aa7a977d03de8e0f69a), installer rig authoring [bf8981eb444ed063ab2082525b88fad3724fe85d](https://github.com/mbr911/Heavy-Haulers/commit/bf8981eb444ed063ab2082525b88fad3724fe85d), installer status update [a38ecc459ff627adf432a7b78f548a7aad5a7160](https://github.com/mbr911/Heavy-Haulers/commit/a38ecc459ff627adf432a7b78f548a7aad5a7160), source geometry guide [76ff8f630a99a1dd32b054a95265032e1d169071](https://github.com/mbr911/Heavy-Haulers/commit/76ff8f630a99a1dd32b054a95265032e1d169071). Static inspection only: no Unity import, prefab generation, runtime, APK or device test is claimed.

- 2026-12-12 — Created the original continuity handoff and linked it from the root README. Commit: [bccc47c9c10a47a10a1a438d3dc5f8341663e824](https://github.com/mbr911/Heavy-Haulers/commit/bccc47c9c10a47a10a1a438d3dc5f8341663e824). Documentation-only continuity work; no Unity or device verification.
- 2026-12-12 — Expanded this handoff into the consolidated project memory: product identity, MVP boundary, long-term fleet, engineering rules, company/world/UI/audio/asset decisions, document map and recovery instructions. Commit: [2466e0f30ce7e601326d750368b33975c8d444f4](https://github.com/mbr911/Heavy-Haulers/commit/2466e0f30ce7e601326d750368b33975c8d444f4). Documentation only; no Unity or device verification.
- 2026-12-12 — Searched exact and generic commercial 3D dump-truck sources for all six approved fleet candidates; recorded technical comparisons, licensing gates and the decision not to replace the approved DAF 1600 F218 MVP truck with a mismatched model. Report: [DUMP_TRUCK_MODEL_SEARCH_2026-12-12.md](DUMP_TRUCK_MODEL_SEARCH_2026-12-12.md). Report commit: [54a53419d8555aa72bb0719cf38bdf1855fff66f](https://github.com/mbr911/Heavy-Haulers/commit/54a53419d8555aa72bb0719cf38bdf1855fff66f). Source documentation only: no asset purchased/downloaded/imported and no Unity/device verification. This handoff update is committed separately.
- 2026-12-12 — Expanded the asset search to free downloadable dump/tipper models and recorded 15 candidates, exact visible mesh statistics, file formats, licence conditions, mobile risks and a technical ranking. Catalogue: [FREE_DUMP_TRUCK_MODELS_CATALOG_2026-12-12.md](FREE_DUMP_TRUCK_MODELS_CATALOG_2026-12-12.md). Catalogue commit: [d31d2dadfacd1be1f87cddfa30c0c30c1c01309b](https://github.com/mbr911/Heavy-Haulers/commit/d31d2dadfacd1be1f87cddfa30c0c30c1c01309b). Research/documentation only: no files downloaded/imported and no Unity/device verification. This handoff update is committed separately.

- 2026-12-12 — Replaced the Atbara MVP author's Delhi traffic and Hindi crowd ambience references with the three newer African street/people/market clips, and added a dedicated low-volume market emitter. Recorded the provenance gap explicitly: source page, recordist and exact licence metadata are not present in the asset commit, and the clips are not verified as Sudanese/Atbara recordings. Authoring commit: [03be0dba107bce4cd0aa105e0ee59100e286ae4a](https://github.com/mbr911/Heavy-Haulers/commit/03be0dba107bce4cd0aa105e0ee59100e286ae4a). Manifest commit: [c2395fb6288920de4fe0fbf010fc8d7f23b9090b](https://github.com/mbr911/Heavy-Haulers/commit/c2395fb6288920de4fe0fbf010fc8d7f23b9090b). Source-only changes; Unity scene generation, import and playback remain unverified.

- 2026-12-12 — Updated the MVP audio plan to match the six authored ambience layers and accurately describe the new African traffic/people/market recordings as regional placeholders with provenance/licensing verification still required. Audio-plan commit: [e2e0de7bc2be01ffd1ed4070b25c1c718c620d36](https://github.com/mbr911/Heavy-Haulers/commit/e2e0de7bc2be01ffd1ed4070b25c1c718c620d36). Documentation-only; Unity generation/import/playback remain unverified.

- 2026-12-12 — Completed the first static technical review of the two owner-selected GLB candidates in the separate repository [`mbr911/heavy-haulers-model-review`](https://github.com/mbr911/heavy-haulers-model-review), preserving the agreed batch limit of exactly two models and under 10 MB combined (2,753,508 bytes + 6,625,848 bytes = 9,379,356 bytes / about 8.94 MiB). Review: [`UPLOADED_TRUCK_MODEL_REVIEW_2026-12-12.md`](../../../Docs/UPLOADED_TRUCK_MODEL_REVIEW_2026-12-12.md). Tevy candidate: the initial static parser reported 24,494 triangles (superseded by publisher count 47,410 and Blender manifest 47,386 polygons), named hydraulic/frame parts, articulated off-road configuration; retain only as an off-road/support candidate, not the DAF starter replacement. Vinish candidate: conventional road 8x4, 159,490 triangles, 67 materials/128 primitives; suitable candidate after material/draw-call optimization and rigging. Both GLBs are valid and neither has baked animation. Review commit: [46134e134edc6e9ad61da99927ad913bb153dc6d](https://github.com/mbr911/Heavy-Haulers/commit/46134e134edc6e9ad61da99927ad913bb153dc6d). At the time of this historical entry conversion was still in progress; it was subsequently completed in the v5 pipeline recorded above. No Unity import, prefab or device test is claimed.

- 2026-12-12 — Converted both candidate GLBs to FBX successfully, produced a clean FBX-only artifact, and added a Blender-generated per-object hierarchy/transform manifest. Workflow commits: [75a75e5123f6c693b82d48bab7c0d96734bdb7a3](https://github.com/mbr911/heavy-haulers-model-review/commit/75a75e5123f6c693b82d48bab7c0d96734bdb7a3), [cfc64d9a1b25f5d7411eef6f485cd7feb13d33c6](https://github.com/mbr911/heavy-haulers-model-review/commit/cfc64d9a1b25f5d7411eef6f485cd7feb13d33c6), manifest script [ec14e71fce9f6cc3aba93bfde86ccc9cdcc121ff](https://github.com/mbr911/heavy-haulers-model-review/commit/ec14e71fce9f6cc3aba93bfde86ccc9cdcc121ff), release workflow [c02d9958788bfc1659ad29ba204e28e76426d9b0](https://github.com/mbr911/heavy-haulers-model-review/commit/c02d9958788bfc1659ad29ba204e28e76426d9b0). The permanent-release run [49017180212](https://github.com/mbr911/heavy-haulers-model-review/actions/runs/49017180212) was in progress at the checkpoint. Main-repo installer/marker and guide: [f0d000dbcb5ae334af56b30211e0bd1db1b12dec](https://github.com/mbr911/Heavy-Haulers/commit/f0d000dbcb5ae334af56b30211e0bd1db1b12dec), [adb43e1f07678622fc92aa0e86c1b67e0523ed9a](https://github.com/mbr911/Heavy-Haulers/commit/adb43e1f07678622fc92aa0e86c1b67e0523ed9a), [d8b299f731857cb3708b0f80dd5bc456b327614a](https://github.com/mbr911/Heavy-Haulers/commit/d8b299f731857cb3708b0f80dd5bc456b327614a), metadata [8e10ad396d2f34322d58e55fea30de8b8d41c0b7](https://github.com/mbr911/Heavy-Haulers/commit/8e10ad396d2f34322d58e55fea30de8b8d41c0b7), [dc55328236a5e499c5404ebb2f7dc3e20a1ea75d](https://github.com/mbr911/Heavy-Haulers/commit/dc55328236a5e499c5404ebb2f7dc3e20a1ea75d), guide [10e1305f7c04ae0c8dc3959344d3469656eef655](https://github.com/mbr911/Heavy-Haulers/commit/10e1305f7c04ae0c8dc3959344d3469656eef655). Source/tooling only: Unity import, generated prefab and runtime/device validation remain pending.

## 14. Recovery prompt for a fresh conversation

Paste this into a new conversation if needed:

> Continue Heavy Haulers in repository mbr911/Heavy-Haulers, branch chatgpt-edits. Read Assets/HeavyHaulers/Docs/PROJECT_CONTINUITY_HANDOFF.md from the latest branch head first; it is the consolidated project memory and points to the detailed source-of-truth documents. Preserve the owner's Sudanese Arabic and autonomous-work preferences. Do not ask for decisions already recorded. Do not run Unity, builds, tests, validators or device checks without explicit authorization. Do not claim generated or tested results without evidence. Continue the highest-priority unfinished MVP task, avoid repeated audits, make real source/assets changes, commit coherent batches and update the handoff with exact commit evidence. Keep the MVP limited to the DAF 1600 F218 and compact Atbara first-playable loop unless the owner explicitly changes scope.

## 2026-12-12 — Candidate dump-body motion freeze

- The user clarified that the previously observed incorrect dump-body motion (front hinge remaining fixed while the rear drops into the chassis) belonged to the **DAF**, not to Tevy or Vinish.
- Tevy and Vinish have **not yet been tested in Unity**. Do not transfer the DAF issue to either candidate and do not change their dump-body pivots, lift axes, hinge positions, or animation setup before the user's first Unity test.
- An untested Vinish rear-axle hinge adjustment was briefly committed, then reverted. The candidate installer is restored to its pre-adjustment content in commit `7fb9c1e388e358af359641e69f65fff61ebdb01b`.
- Keep the DAF issue isolated. After the user tests each candidate, only adjust the specific model whose observed motion is wrong.

## 2026-12-12 — Candidate wheel visuals synchronized across LODs

- Confirmed the clean conversion workflow run `49016136099` completed successfully. Artifact `truck-model-fbx-preparation` (`16634751814`) is 4,983,174 bytes and contains only `dump-truck-v1-lod0.fbx`, `tipper-truck.fbx` and `conversion-report.json`; no preprocessed scratch files are included.
- Confirmed the permanent v5 release contains all six FBX LODs, `model-manifest.json`, `conversion-report.json` and `SHA256SUMS.txt`. The six FBX files are already checked into `Assets/HeavyHaulers/Vehicles/ExternalCandidates/{Tevy,Vinish}/Models`; both model folders also contain Unity metadata. Total FBX size is 11,081,688 bytes (~10.57 MiB).
- Added multi-LOD wheel binding support to `WheelVisualSync`. Each physical wheel collider now drives the matching wheel root in LOD0, LOD1 and LOD2. The installer creates one binding per wheel end and sets a zero visual rotation offset, matching the source geometry where wheel thickness is on local X. Existing legacy collider/mesh arrays remain supported.
- The candidate installer now fails its saved-prefab checks if any wheel collider is not bound to three non-null LOD wheel transforms. The candidate rig validator also checks unique collider mapping and all three visual roots for every wheel end.
- Updated `TRUCK_CANDIDATE_IMPORT_AND_RIGGING.md` with the new wheel-sync behavior and the Unity-side confirmation step. Added stable folder metadata for `ExternalCandidates`.
- Source commits: WheelVisualSync [`0a55e7f745cb65af5d87192a601affa49305c7d7`](https://github.com/mbr911/Heavy-Haulers/commit/0a55e7f745cb65af5d87192a601affa49305c7d7); installer [`27c88ea845eef48ba9b8c90cb3c6a5bc1fc42693`](https://github.com/mbr911/Heavy-Haulers/commit/27c88ea845eef48ba9b8c90cb3c6a5bc1fc42693); validator [`dcd3d70170e084a3830da1a240873b0eff92edbf`](https://github.com/mbr911/Heavy-Haulers/commit/dcd3d70170e084a3830da1a240873b0eff92edbf); import guide [`6c8d3feeb06a7b4e2a580473576b65040c86b385`](https://github.com/mbr911/Heavy-Haulers/commit/6c8d3feeb06a7b4e2a580473576b65040c86b385); folder metadata [`d6eb93aabbba66155d244f2c1195e709c6af9ef5`](https://github.com/mbr911/Heavy-Haulers/commit/d6eb93aabbba66155d244f2c1195e709c6af9ef5).
- The repository-validation workflow still fails on pre-existing missing Unity `.meta` files across unrelated Audio, Docs and Editor assets; the latest log lists many baseline paths. The candidate model files and the modified `WheelVisualSync.cs` already have metadata. Do not treat this as a candidate-specific compile or runtime failure; the workflow only validates project metadata/GUIDs and does not compile Unity C#.
- No Unity import, prefab generation, physics, steering, dump-body movement, runtime or device test has been run. Keep Tevy/Vinish dump-body pivot and lift setup frozen until the owner performs the first Unity test. Keep the DAF dump-body issue separate.

- Follow-up installer hardening: cache each LOD's wheel transforms before reparenting Tevy's LOD1/LOD2 articulated front-frame hierarchy and Vinish's tailgate hierarchy. This avoids looking for Tevy front-wheel LOD transforms under their original LOD roots after those roots have been moved. Commit: [`8b2273538a14e5e6197dc2a6b8f49090aeb5c31e`](https://github.com/mbr911/Heavy-Haulers/commit/8b2273538a14e5e6197dc2a6b8f49090aeb5c31e). Updated candidate integration guide: [`b58f0f8a3890685d182a6ebf0efa319a9cc17b1c`](https://github.com/mbr911/Heavy-Haulers/commit/b58f0f8a3890685d182a6ebf0efa319a9cc17b1c).

- Added `Tools/validate_truck_candidate_assets.py` and the independent `Truck Candidate Asset Validation` workflow. Run [`49027119824`](https://github.com/mbr911/Heavy-Haulers/actions/runs/49027119824) passed: all six FBX files exist, all SHA-256 entries match, conversion report sizes/LOD provenance match, Tevy/Vinish source nodes are present, and multi-LOD wheel binding source wiring is present. Reported package size: 11,081,688 bytes (10.57 MiB). This is a source/package validation only; it does not run Unity or test prefab/runtime behavior. Script commit: [`0b9d2cb446c4e8ceda97c3696a0c663a87c330fb`](https://github.com/mbr911/Heavy-Haulers/commit/0b9d2cb446c4e8ceda97c3696a0c663a87c330fb); workflow commit: [`e181f0beec74e95f29394f3057ebb5ffb3a3a0e7`](https://github.com/mbr911/Heavy-Haulers/commit/e181f0beec74e95f29394f3057ebb5ffb3a3a0e7); guide update: [`6ced5f0502c4224e3954ec1d4585c5604b1f3570`](https://github.com/mbr911/Heavy-Haulers/commit/6ced5f0502c4224e3954ec1d4585c5604b1f3570).

- Blender 5.2.5 LTS import validation passed for all six FBX LOD files in candidate workflow run [`49027218317`](https://github.com/mbr911/Heavy-Haulers/actions/runs/49027218317). Every LOD retained the required named wheel roots and moving-part nodes: Tevy 43 objects / 25 meshes / 6 wheel roots per LOD; Vinish 12 objects / 12 meshes / 8 wheel roots per LOD. Verified FBX triangle counts: Tevy 47,386 / 29,436 / 6,286; Vinish 159,274 / 79,636 / 31,849 (LOD0/1/2). The Vinish LOD0 Body retained Hydraulic and Steel materials, and Tailgate remained parented to Bed. This is Blender file/hierarchy validation only; it does not establish Unity axis conversion, prefab import, pivots, movement, physics or device behavior.
- Added `Tools/validate_truck_candidate_fbx.py` and extended `.github/workflows/truck-candidate-assets.yml` to install Blender 5.2.5 and re-import every FBX LOD. FBX validator script commit: [`b9c0ab5eed951fccf0452e4710df2a5f3df14b2d`](https://github.com/mbr911/Heavy-Haulers/commit/b9c0ab5eed951fccf0452e4710df2a5f3df14b2d); workflow commit: [`cdd8b3407c1d0b632d58df1b72470a71aaf5f930`](https://github.com/mbr911/Heavy-Haulers/commit/cdd8b3407c1d0b632d58df1b72470a71aaf5f930); corrected guide counts: [`10448f8a608183253e40795c33ba40cd23659c42`](https://github.com/mbr911/Heavy-Haulers/commit/10448f8a608183253e40795c33ba40cd23659c42).
- Hardened the Unity-side candidate rig validator so it verifies each wheel visual's renderers actually belong to the corresponding LODGroup renderer set, and safely handles missing renderer arrays. Commit: [`980ec7acc4d5ed7c88b559006d21288c994d7506`](https://github.com/mbr911/Heavy-Haulers/commit/980ec7acc4d5ed7c88b559006d21288c994d7506); null-guard follow-up: [`e1df50c5623378c4b87e297af181f363ddc3769c`](https://github.com/mbr911/Heavy-Haulers/commit/e1df50c5623378c4b87e297af181f363ddc3769c).

## 2026-12-12 — Candidate model package v6 (embedded Tevy LOD textures)

- The Blender FBX audit exposed that Tevy's official LOD1/LOD2 materials referenced PNG files in conversion scratch folders; those textures were not in the original v5 package. The v6 converter now embeds official Tevy LOD1/LOD2 textures into their FBX files using the same embedded-texture export mode as LOD0. The v6 conversion report records `textures_embedded: true`.
- Published permanent release [`truck-model-candidates-2026-12-12-v6`](https://github.com/mbr911/heavy-haulers-model-review/releases/tag/truck-model-candidates-2026-12-12-v6). Model-review workflow run [`49028172650`](https://github.com/mbr911/heavy-haulers-model-review/actions/runs/49028172650) succeeded. The new Tevy LOD1/LOD2 FBX sizes are 626,588 and 237,340 bytes; their embedded images were confirmed packed on Blender re-import. Vinish LODs are unchanged. Total six-FBX package size is 11,104,376 bytes (10.59 MiB).
- Updated the Unity candidate installer and sync workflow to v6. Sync workflow run [`49028503221`](https://github.com/mbr911/Heavy-Haulers/actions/runs/49028503221) succeeded and committed the v6 assets to `chatgpt-edits` in commit [`6d9b1bb6fa667dfa282fbe41b8d1b393b4d20fd5`](https://github.com/mbr911/Heavy-Haulers/commit/6d9b1bb6fa667dfa282fbe41b8d1b393b4d20fd5). The six FBX files, conversion report, hierarchy manifest and SHA-256 file are now the v6 versions in the project.
- Candidate-only workflow run [`49028627693`](https://github.com/mbr911/Heavy-Haulers/actions/runs/49028627693) passed after the sync. It verified all hashes, all six FBX LOD hierarchies, wheel roots, Tevy articulated frame/hoist/steering parent relationships, Vinish bed/tailgate hierarchy, Vinish Hydraulic/Steel material references, and that Tevy LOD1/LOD2 images are embedded rather than external scratch-folder references.
- Tevy LOD1 and LOD2 use LOD-specific body materials (`dump-truck_body1` / `dump-truck_body2`) with their own embedded textures. The Unity installer now imports materials for every LOD, maps shared material names to LOD0 assets where they match, and retains valid LOD-specific materials where names differ. Vinish LOD1/LOD2 material names match LOD0 and are remapped to shared base materials.
- Main project commits: installer v6 URL [`aa42bada61f6a3448835f198891a237e9355a7b9`](https://github.com/mbr911/Heavy-Haulers/commit/aa42bada61f6a3448835f198891a237e9355a7b9); v6 sync workflow [`44e14590b42c06a3d9ce22381ee347d1c090e452`](https://github.com/mbr911/Heavy-Haulers/commit/44e14590b42c06a3d9ce22381ee347d1c090e452); FBX texture validation [`1b93e8c11031d78fd369664387c961970989cb5e`](https://github.com/mbr911/Heavy-Haulers/commit/1b93e8c11031d78fd369664387c961970989cb5e); report embedded-texture validation [`78a95372793d9b1b6a2696053633c596d16eb2ad`](https://github.com/mbr911/Heavy-Haulers/commit/78a95372793d9b1b6a2696053633c596d16eb2ad); final v6 FBX validator run trigger [`efb5eda397d68314ea5bab8c709bd37343e0ec3c`](https://github.com/mbr911/Heavy-Haulers/commit/efb5eda397d68314ea5bab8c709bd37343e0ec3c); integration guide v6 [`7aef25ceb38715dda2817bc28142d1533ae08c74`](https://github.com/mbr911/Heavy-Haulers/commit/7aef25ceb38715dda2817bc28142d1533ae08c74).
- The candidate prefabs remain visual/rig scaffolds, not drivable trucks. No Unity import, Unity prefab generation, axis calibration, physics, steering test, dump-body movement test, or Android device test has been run. Keep Tevy/Vinish dump-body pivot/lift setup frozen until the owner's first Unity test; the DAF issue remains separate.
## 2026-12-12 — Expanded mobile-first candidate preparation and Unity import readiness

- Restored missing Unity metadata for 58 existing project assets/folders: Audio root and runtime category folders, existing runtime audio clips, missing editor generator scripts, missing vehicle runtime binder, and project documentation. GUIDs were regenerated as unique 32-character hexadecimal identifiers; folders use folder metadata, scripts use MonoImporter metadata, Markdown uses TextScriptImporter metadata, and audio clips use AudioImporter settings. No audio source files or sound content were changed.
- Extended Tools/validate_unity_metadata.py to check folder metadata and the AudioImporter block for audio assets, while preserving compatibility with the project's existing minimal GUID-only metadata for scripts and text files.
- Expanded TruckCandidateRigValidator.cs: it now checks LOD renderer references are non-null, owned by the prefab, unique across LOD levels and have valid material slots; it also checks candidate root scale and WheelCollider suspension-distance ranges. Its report now includes each wheel collider's radius, suspension distance, world-space centre and enabled state.
- Extended Tools/validate_truck_candidate_assets.py to require candidate rig component metadata and the expanded validator checks. Updated candidate workflow path filters so changes to any Tevy/Vinish rig controller scripts rerun candidate package validation.
- Added an owner-run Unity calibration sequence to TRUCK_CANDIDATE_IMPORT_AND_RIGGING.md, including import, structural validation, inspection scene, manual LOD review, model-specific rig checks, and safeguards against enabling uncalibrated WheelColliders or adding unapproved drivetrain/factory values.
- Candidate-only validation run [49029740799](https://github.com/mbr911/Heavy-Haulers/actions/runs/49029740799) passed its package/hash/source-wiring step and Blender FBX import/hierarchy inspection. It validates the six v6 FBX files and source rig wiring only; it does not run Unity.
- Source commits: expanded rig validator [e53790b5ced5ad0c1bae57e3da8838180d62d36c](https://github.com/mbr911/Heavy-Haulers/commit/e53790b5ced5ad0c1bae57e3da8838180d62d36c); candidate source checks [8f6f4c18d9d2502903074280184ef3234a55f6b1](https://github.com/mbr911/Heavy-Haulers/commit/8f6f4c18d9d2502903074280184ef3234a55f6b1); candidate workflow filters [d895c35f6a54fd3d767b9d2f4184c57b5d9f3a8b](https://github.com/mbr911/Heavy-Haulers/commit/d895c35f6a54fd3d767b9d2f4184c57b5d9f3a8b); metadata validator [39e3c92f912772b0bca2d3b17284a7375667fe61](https://github.com/mbr911/Heavy-Haulers/commit/39e3c92f912772b0bca2d3b17284a7375667fe61); calibration guide [409d961b34a835c2a96907786ba134f19691ef5b](https://github.com/mbr911/Heavy-Haulers/commit/409d961b34a835c2a96907786ba134f19691ef5b).
- The repo-wide Unity metadata/assembly workflow remains failing after the metadata repair: latest run [`49030712592`](https://github.com/mbr911/Heavy-Haulers/actions/runs/49030712592) failed. The 58 previously missing metadata files now exist and the newly generated GUIDs are valid 32-character hexadecimal strings. The workflow now installs PyYAML before validation. The GitHub job-log endpoint did not return the failure details, so do not claim repo-wide metadata validation passed; revisit this diagnostic when workflow logs are available.
- Tevy/Vinish dump-body pivots and lift axes were not changed. DAF dump-body issue remains separate. No Unity import, prefab generation, in-editor visual inspection, runtime physics, drive, or Android test has been performed.


## 2026-12-13 — Gear shift pattern research checkpoint

- Added [GEAR_SHIFT_PATTERN_RESEARCH_AND_COMPATIBILITY.md](GEAR_SHIFT_PATTERN_RESEARCH_AND_COMPATIBILITY.md), commit [efe352126b83dc2c4e8731d6778d272d87459a9f](https://github.com/mbr911/Heavy-Haulers/commit/efe352126b83dc2c4e8731d6778d272d87459a9f).
- Recorded source-backed pattern findings and unresolved gates for the six approved launch trucks. Confirmed from the current fleet inventory that no automatic/AMT gearbox is presently specified for these six trucks; do not add generic R/N/D or +/- controls based on unrelated Shacman AMT examples.
- DAF: the 1971 F1600 manual describes neutral between 2nd and 3rd, reverse gated left against a spring lock, double-declutching, and a separate optional two-speed rear-axle L/H switch. Exact F218 AK/S5 variant remains unresolved.
- Ural: the operator manual documents the ZF9S1310 gate (C/R, 2/1, 4/3, 6/5, 8/7); its 5-speed diagram is labelled YaMZ-0905/1105 and must not be assumed to match the project's KP-1105 without proof.
- Shacman: the selected FAST 12JSD200T-B is manual; secondary documentation indicates L/H range selection, but exact reverse positions and gate coordinates still require the FAST manual.
- Hino: ZF16S training material describes a four-position main gate, two ranges and splitter switch; exact Hino build and gearbox suffix remain to be confirmed. Renault's ZF16S1830 remains a research candidate, not a confirmed installed gearbox.
- Source-only documentation/research. No gameplay code, UI, Unity, build, tests or device checks were changed/run. Other screen-8 instructions remain frozen until the owner supplies the new UI file and instructions.


## 2026-12-13 — Driving mode clarification (Pattern mode / Easy mode)

- Owner clarified that the in-game MANUAL/AUTO toggle is a player convenience mode, not a change to the truck's physical gearbox type.
- MANUAL / Pattern mode: player operates the actual installed gearbox selector pattern and its real controls, regardless of the physical gearbox category. Do not invent an H-pattern for an automatic/AMT; represent its real selector/control method. Clutch requirements follow the installed transmission.
- AUTO / Easy mode: player uses a simplified forward-neutral-reverse (D/N/R concept) selector. The game automatically operates the installed gearbox's actual gears and ratios internally; it does not replace the gearbox or its ratios.
- Easy mode adds an Economy / High Performance drive-profile selector, visible only in Easy mode. Economy favors efficient shifts without lugging; High Performance holds useful RPM longer and downshifts more readily for response. Both remain within engine, gearbox and safety limits.
- Automatic shift decisions must be truck-specific and consider engine RPM/operating range, load, speed demand and grade; do not impose one arbitrary RPM threshold or claim provisional values are factory shift points.
- Mode switching must preserve physical gearbox configuration and pass all gear changes through the same transmission safety validation. Truck/gearbox rebinding refreshes both pattern data and Easy-mode shift strategy.
- Updated [GEAR_SHIFT_PATTERN_RESEARCH_AND_COMPATIBILITY.md](GEAR_SHIFT_PATTERN_RESEARCH_AND_COMPATIBILITY.md), commit [63dd8dbda6a602693c0bdc5f324682767f48e719](https://github.com/mbr911/Heavy-Haulers/commit/63dd8dbda6a602693c0bdc5f324682767f48e719).
- Documentation/design clarification only. No runtime code, HUD layout, Unity build, tests or device validation changed. Other screen-8 instructions remain frozen pending the owner's next UI file and instructions.


## 2026-12-13 — Gearbox Low/High range-control UI note

- Added an owner requirement to the gear-pattern design document distinguishing two real Low/High mechanisms: (1) a range transition routed through the neutral gate, which may require different Low/High neutral-corridor widths/paths for the exact gearbox; and (2) a separate Low/High knob switch, which must appear in the HUD when the lever reaches the valid neutral corridor and remain usable only while the gearbox interlocks permit the change.
- Responsibility split: gearbox data/transmission logic defines the control method, neutral validity, range state and interlocks; driving-HUD code handles showing/positioning/interacting with the knob switch and range indicator.
- Do not generalize either mechanism to all ZF boxes. Confirm the exact gearbox/control variant first. Keep the DAF optional two-speed rear-axle switch distinct from gearbox range selection.
- Documentation only. No gameplay/UI code was changed and no Unity build/test was run.
- Design note commit: [7e7f30fa6957459e6a794e38c71bd523d27e8435](https://github.com/mbr911/Heavy-Haulers/commit/7e7f30fa6957459e6a794e38c71bd523d27e8435).


## 2026-12-13 — Approved gear-mode behavior and next UI description

- Consolidated the owner's decisions in `GEAR_SHIFT_PATTERN_RESEARCH_AND_COMPATIBILITY.md`: MANUAL is real-pattern/selector interaction; AUTO is assisted Forward/Neutral/Reverse operation of the unchanged installed gearbox; Economy and High Performance are Easy-mode-only shift strategies.
- Added a functional UI change description. MANUAL reveals and uses the exact gearbox selector, including verified neutral-gated or knob-mounted range controls; AUTO shows the simplified D/N/R concept and its two drive profiles. Generic +/- controls are not added unless the installed transmission has a verified manual override.
- The Low/High knob-switch interaction is a reusable shared UI behavior for every verified gearbox that physically uses a knob-mounted switch. Each gearbox still supplies its own geometry, labels and interlocks. DAF optional two-speed rear-axle switching remains a separate axle-ratio control.
- The mode toggle does not alter gearbox hardware, ratios or transmission type, and does not force a gear change. Both assisted and direct requests must use the same transmission validation/safety path.
- **UI implementation boundary:** this batch records the functional change description only. The next full UI design file/instructions are still required before deciding exact layout, visual styling, sizing, animation or changing any other HUD elements. Do not modify speed/RPM arcs, fuel/air, pedals, steering, minimap, prompts or general screen composition as part of this gear-mode task.
- **Code boundary:** no driving controller, gearbox data model, runtime UI, Unity scene or prefab was changed in this documentation batch. Runtime implementation still requires verified per-gearbox data and the next authorized UI pass; no Unity build or gameplay test was run.


## 2026-12-13 — Driving mode labels corrected

- Owner specified the exact player-facing mode names: **REALISTIC** and **EASY**. Replace the former MANUAL/AUTO mode labels in the driving UI and related UI descriptions with REALISTIC/EASY.
- REALISTIC retains direct interaction with the actual installed gearbox selector/pattern and its real controls; it does not mean the physical gearbox must be manual.
- EASY retains the simplified Forward/Neutral/Reverse selector and internal assisted operation of the same installed gearbox; it does not mean the physical gearbox becomes automatic. Economy / High Performance remains visible only in EASY.
- This is a naming correction only. It does not change gearbox behavior, ratios, safety rules, the agreed UI scope, or the requirement to wait for the next full UI design reference before altering other HUD elements.

## 2026-12-13 — REALISTIC / EASY runtime foundation

- Added TruckDrivingMode and EasyDriveProfile as separate player-control concepts; neither changes the installed gearbox identity or ratios.
- TruckVehicleController stores EASY/REALISTIC independently from the legacy serialized automaticTransmission field (migration preserved with FormerlySerializedAs). Clutch requirements follow the installed gearbox hardware in both modes; EASY assists clutch operation only where a clutch is physically fitted.
- EASY shift decisions account for the active engine's idle/peak-torque/redline values, throttle demand, payload fraction and uphill demand. Economy and High Performance use different game-assist shift bands; these are not factory shift points.
- TruckTouchDrivingInput displays REALISTIC/EASY, disables the old generic up/down buttons in EASY, and exposes SelectForward() for the future Forward/Neutral/Reverse EASY selector.
- Added bilingual localization keys for REALISTIC, EASY, Economy and High Performance.
- Runtime source foundation only: no scene/UI layout changes, no real gate or range/splitter implementation, and no per-gearbox pattern data added because exact configurations remain partly unverified. No Unity compile/build/runtime/device test was possible in this pass.
- Code files: TruckDrivingMode.cs, TruckDrivingMode.cs.meta, TruckVehicleController.cs, TruckTouchDrivingInput.cs, PlayerText.csv, GEAR_SHIFT_PATTERN_RESEARCH_AND_COMPATIBILITY.md.
- Workshop hardware integration: added TruckGearboxClutchRequirement (Unspecified / RequiresClutch / NoClutch). Configured gearbox installation now passes the explicit hardware value into ConfigureInstalledGearboxClutch and rejects unspecified requirements. Current DAF/Ural gearbox options are RequiresClutch; current factory restore also sets clutch-required for the six manual launch trucks. REALISTIC only gates shifts on a clutch pedal when the installed hardware requires one; EASY assists only where a clutch is physically fitted.
- EASY selector safety: Neutral no longer auto-engages first gear merely because throttle is pressed. Forward selection is explicit through SelectForward(); Neutral and Reverse remain distinct commands and continue through TrySetGear validation.
- Added data-driven TruckGearboxShiftPatternDefinition schema for exact gearbox topology, evidence/source, selector positions/tracks, neutral corridors, range method, range/splitter states, reverse lock and manual override. Workshop gearbox changes rebind the definition; mismatched gearbox IDs are rejected. Runtime exposes a verified-pattern availability flag and refuses to treat provisional/unverified patterns as usable REALISTIC gates. No launch gearbox pattern was assigned because exact build evidence remains incomplete; renderer/drag resolver/knob-switch HUD wait for verified data and the next UI reference.
- Generic +/- shift buttons now require a verified active selector definition with supportsManualOverride=true and are disabled in EASY. No current launch gearbox is assigned such an override, so the legacy buttons remain disabled until exact hardware evidence supports them.


## 2026-12-13 — Vinish 8x4 MAN TGS reference preparation

- Owner authorized the largest practical preparation batch for the generic Vinish tipper, using MAN TGS as the primary reference while preserving the source mesh and its four axle groups/eight wheel ends.
- Added `Data/MAN_TGS_8x4_MediumHeight_2022_Reference.json` as a research-only structured data record, separate from the approved `TruckFleetSpecifications` and `TruckPrefabCatalog`. Added stable Unity .meta.
- Added `Docs/MAN_TGS_8X4_REFERENCE_AND_PREPARATION.md` with variant-level source data, drivetrain, brakes, suspension, tyres, axle ratings, weights, dimensions, PTO status, geometry compatibility gate and next Unity inspection sequence. Added stable Unity .meta.
- The reference is the MAN Truck & Bus UK TGS 8x4 Medium Height Tipper sheet TGS 8X4TIP/10 (May 2022): TGS 35.400 / 35.430 / 35.470 / 32.510; D1556LF17 and D2676 family engine variants; 12-speed TipMatic with published ratios; optional 16-speed manual (ratios/pattern unavailable); 3.70 final drive in the reference performance table; single-reduction rear drive axles with cross-axle/inter-axle locks; EBS/ABS disc service brakes; rear spring parking brakes; three-leaf parabolic spring suspension; 295/80R22.5 tyres; 300 L diesel tank; 35 L AdBlue; NH/4c PTO.
- The sheet also documents optional rear hub reduction (+410 kg) and 15,000 kg front axle rating. These remain distinct alternatives; no unsupported ratio or control details are inferred.
- Critical fitment boundary: the MAN values are not Vinish factory specifications. The source asset bounds (8.084 × 3.12 × 3.212 m), wheel radii and axle-role hints are source-model geometry only. MAN's 3,205 mm wheelbase / 1,759 mm front spread / 1,400 mm rear bogie spread have not been shown to match Vinish. No mesh geometry may be edited to force a match.
- No MAN values were added to launch fleet physics, no candidate was registered in the approved catalog, and no WheelCollider was enabled. Existing Vinish visual/rig scaffold remains the next Unity import/inspection task; mass distribution, payload, centre of mass, tyre calibration and hydraulic pump/cylinder specs remain unknown.
- Validation performed in this mobile pass: source branch and existing candidate/document files inspected; reference JSON parsed successfully; file metadata and GitHub commits verified. Unity import/compile, prefab generation, visual inspection, runtime physics, APK and device tests were not run.
- Primary references: [MAN TGS 8x4 Medium Height Tipper TGS 8X4TIP/10 (May 2022)](https://www.man-bodybuilder.co.uk/specs/pdf/2022/TGS/8x4-Medium-Height-Tipper.pdf), [MAN official TGS specifications](https://www.man.eu/uk/en/truck/all-models/the-man-tgs/specifications/tgs-specifications.html), [MAN Body Builder Management](https://www.man.eu/bodybuilder/en/bodybuilder/truck.html), [MAN Tipper brochure](https://www.man.eu/content/dam/man/countries/doc/bw-master/truck/broschueren/industry/man-lkw-branchen-bau-tr.pdf).


### Vinish reference expansion — additional factory options

- Added the separate MAN TGS 8x4 Normal Height Tipper (TGS 8X4RIGTIP/10, May 2022) as a second reference build, not merged into the Medium Height build. It offers 3,205 / 3,505 mm wheelbase alternatives, 34,000 kg design GVW, 21,000 kg rear bogie design rating, and separate kerb-mass/cab-height figures. Unity geometry comparison must decide which reference is closer; neither is presumed to match.
- Added nine factory optional-equipment entries for the Medium Height build, including D2676 engine, 16-speed manual, hub-reduction rear axles, TN cab, air conditioning, 15 t front axle, alloy wheels, roof beacons and rear cab window guard. Added NN/TN/TM cab metadata.
- Added the Normal Height optional-equipment list separately, including TN/TM cab weight deltas. Options are not assumed interchangeable across build sheets.
- Added MAN Truck & Bus UK PTO configurator requirements. It offers single-output PTOs for tipper applications and twin-output for tip-and-blow; selection depends on model, engine power, gearbox type/model, PTO torque/ratio/rotation, operating time and location. The sheet's NH/4c PTO code alone does not provide hydraulic pump flow/pressure or cylinder data.
- Updated the candidate rigging handoff to point to the selected MAN reference documents. No engine/gearbox/brake/weight values were copied into the approved fleet or runtime physics.
- Additional sources: [MAN TGS 8x4 Normal Height Tipper (May 2022)](https://www.man-bodybuilder.co.uk/specs/pdf/2022/TGS/8x4-Normal-Height-Tipper.pdf), [MAN PTO configurator](https://www.man-bodybuilder.co.uk/pto/), [MAN Tipper brochure](https://www.man.eu/content/dam/man/countries/doc/bw-master/truck/broschueren/industry/man-lkw-branchen-bau-tr.pdf).


### Candidate prefab reference metadata wiring

- Added `FactoryReferenceId` to `TruckCandidateModelMarker`.
- Updated `TruckCandidateModelInstaller` to assign `vinish-man-tgs-8x4-medium-height-tipper-uk-2022` to Vinish only, and to explain in its install help/status notes that this is a research donor, not the mesh's identity. The installer still leaves all WheelColliders disabled and keeps candidates out of the launch fleet.
- Updated `TruckCandidateRigValidator` to require the Vinish reference link and prevent Tevy from inheriting it.
- This is candidate metadata only. No powertrain, mass, payload, suspension or brake values were assigned to runtime, and no prefab generation or Unity validation was run.


### Vinish pre-Unity completion batch (2026-12-13)

- Improved `TruckFollowCamera` so CAB view resolves the active truck's separate `Steering_Wheel` transform when present and positions the camera relative to that model anchor. This gives Vinish a model-relative cab-view starting point instead of relying solely on a generic root offset. The eye offset is provisional and must be checked for clipping, sightline and driver-eye height in Unity.
- Updated `TRUCK_CANDIDATE_IMPORT_AND_RIGGING.md` with the cab-camera behavior and the one remaining camera calibration check.
- Extended `TruckCandidateRigValidator` to fail the Vinish scaffold check if its source `Steering_Wheel` transform is missing, and to report that the eye offset still requires visual calibration. Updated the candidate import handoff so the validation checklist includes this anchor.
- No mesh geometry, axle count, MAN reference values, drivetrain, mass, payload, brake or hydraulic circuit values were fabricated or changed. Vinish remains eight wheel ends across four axle groups; its WheelColliders remain disabled until Unity scale, centre, suspension and mass calibration.
- Unity has not been run. The remaining Unity gate is now a focused import/inspection/calibration pass: verify FBX materials and scale, cab camera sightline, wheel/collider alignment, dump hinge/front ram/tailgate motion, then approve an explicitly selected powertrain/vehicle profile before enabling physics. Do not interpret the new camera anchor as proof of a completed or tested interior camera.
- Commit: [6c7a4a43c86dfe1650583e3a476876e85dd927f8](https://github.com/mbr911/Heavy-Haulers/commit/6c7a4a43c86dfe1650583e3a476876e85dd927f8) (camera source); [8270bd267ee5e332156a137f5aea0fa852222f34](https://github.com/mbr911/Heavy-Haulers/commit/8270bd267ee5e332156a137f5aea0fa852222f34) (candidate handoff documentation).


## 2026-12-13 — MAN TGS 8×4 identity correction

- The owner explicitly identified the 8×4 model as MAN TGS 8×4; do not refer to it as Vinish or as an unidentified generic truck.
- The Unity installer now imports the three source FBX LOD files under `ExternalCandidates/MAN_TGS_8x4/Models` and writes the visual prefab to `ExternalCandidates/MAN_TGS_8x4/Prefabs/MAN_TGS_8x4.prefab`. The original release filenames remain unchanged; only the Unity project paths and in-game identity are updated.
- The structural validator now targets the MAN prefab and its selected 2022 Medium Height factory reference.
- Factory reference data/document were renamed to `Data/MAN_TGS_8x4_MediumHeight_2022_Reference.json` and `Docs/MAN_TGS_8X4_REFERENCE_AND_PREPARATION.md`.
- Source-only changes committed in this batch: installer identity/path update, validator update, reference-data/document rename, and import-guide/handoff updates. No Unity import, prefab generation, C# compilation, Play Mode, physics, camera, dump-cycle, Android build or device test has been run here. The installer still creates disabled WheelColliders; this batch does not yet make the MAN drivable.
- Next required implementation: create the MAN runtime prefab configuration (powertrain, TipMatic ratios, axle drive/steer roles, pneumatic EBS-compatible brake behavior, fuel, camera and dump controls), then make it available through the actual garage/vehicle selection path. Do not claim driving readiness until Unity-generated prefab and runtime checks confirm it.
