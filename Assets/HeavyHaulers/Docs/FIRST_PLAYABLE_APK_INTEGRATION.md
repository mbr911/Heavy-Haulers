# First Playable APK — Single Unity Integration Session

## Purpose

Prepare one consolidated Unity 6.6 computer session that turns the committed source foundations and the Atbara GIS handoff into the first complete, locally installable Android APK.

This is a private sideloaded game. The launch APK must contain the Atbara launch map and its required runtime assets. Do not make Google Play, Play Asset Delivery, remote Addressables hosting, or cloud accounts prerequisites for the first APK.

## Work that can proceed while GIS downloads

The following work is independent of the large FABDEM download:

1. Keep the source-level company career, contracts, inventory/loading, fuel, maintenance, workshop and driving HUD systems aligned.
2. Keep the Editor UI generation workflow consolidated through `CompanyGameplayLoopGenerator`; do not create duplicate screen generators or repeatedly re-audit the same files.
3. Prepare the scene integration sequence and dependency checklist below.
4. Preserve the Android-first runtime constraints: bounded chunk operations per frame, local saves, no mandatory network connection for single-player, and no unnecessary always-on services.
5. Keep the future multi-map design compatible with a locally installed base map, but do not implement remote content delivery before the first APK is playable.

## Required source inputs before Unity integration

- Latest `chatgpt-edits` branch.
- Completed `Temp/AtbaraGIS/processed/AtbaraGIS_Handoff.zip` from the owner’s PC.
- Production DAF FBX and other truck models when available. The current Meshy FBX is the DAF, not the Shacman.
- The agreed first-release fleet and construction-material definitions already recorded in project documentation.

Do not commit the GIS source ZIP, raw DEM, raw PBF, or temporary processing files to the Unity source tree. Keep large source data in the ignored `Temp/AtbaraGIS` workspace and import only optimized runtime outputs.

## Single-session execution order

### 1. Open and compile the project

- Open the repository root in Unity 6.6.
- Allow package resolution and asset import to finish.
- Record compile errors before generating scenes; fix only genuine blockers.
- Do not hand-edit `Packages/manifest.json`, `packages-lock.json`, or generated `ProjectSettings` files.

### 2. Generate the company UI once

Run the existing **Heavy Haulers → Generate Complete Career UI Loop** command.

The orchestrator is expected to generate/connect the current main menu, company hub, garage, workshop, contracts, material loading, driving HUD and settings UI. Do not run each generator repeatedly unless a specific generator reports a failure.

### 3. Assemble the first gameplay scene

Create one persistent first-playable scene containing:

- `CompanyCareerBootstrap` with explicit new-career configuration and save loading.
- `CompanySaveSystem` and the company/business runtime bootstrap services.
- The active owned-truck spawn service and a selected production truck prefab.
- A `WorldMapCatalog` containing the Atbara launch `WorldMapDefinition`, backed by a complete `WorldContentValidationProfile`.
- A `WorldMapRuntimeLoader` configured with the active truck transform; it configures the existing `WorldChunkStreamer` with the selected map's chunk/region catalogs and local origin.
- The `WorldChunkStreamer`, focused on the active truck and using the same map coordinate origin.
- The navigation/road-network services and the driving HUD/minimap binders.
- The company career screen router and the generated UI roots.

Use one stable owner for each persistent service. Avoid duplicate save systems, duplicate business systems, or multiple chunk streamers.

### 4. Import and build the Atbara launch world

After the GIS handoff is complete:

- Inspect the provenance manifest and attribution files before converting source data.
- Derive the verified connected playable polygon from mapped roads, settlements and industrial catchments; the acquisition rectangle is not the final game boundary.
- Preserve Arabic/English names, source IDs, original tags, coordinates, source URLs, dates, licences and confidence.
- Run **Heavy Haulers → World → Create Atbara Asset Shells** once to create and wire the Atbara geographic reference, empty world catalogs, validation profile, launch-map definition and map catalog. The command refuses to overwrite existing assets.
- Set the production WorldGeographicReference from the confirmed GIS origin, horizontal CRS and EGM2008 vertical datum; use UTM 36N for the approved Atbara envelope and confirm the origin elevation sampled from FABDEM.
- Convert named point/site anchors into WorldMapFeatureCatalog records while retaining Arabic/English names, original tags, IDs, provenance and confidence.
- Convert the FABDEM surface to Unity terrain chunks using the same geographic reference and preserve real relative positions and distances.
- Populate the production region/chunk catalogs and connect roads, waterways, settlements and verified industrial anchors.
- Keep broad rural terrain lighter than town, quarry, factory and construction-site areas.
- The 30 m DEM is regional terrain, not a source for potholes, road camber or small quarry benches. Do not fabricate those details.

The Atbara map is part of the base game install: the first APK must include the optimized Atbara runtime assets and must be playable offline after installation.

### 5. Connect the core gameplay loop

The first playable acceptance path is:

1. Start or load a local company career.
2. Spawn an owned dump truck.
3. Accept a construction-material delivery contract.
4. Reach a valid supplier/loading station.
5. Load a supported material within body-volume and payload-mass limits.
6. Drive on-road or take a valid off-road shortcut.
7. Reach the assigned destination and physically discharge the load.
8. Persist delivery progress and contract reward.
9. Save, exit, relaunch and recover the same career/truck state.

Do not treat UI presence alone as proof that a gameplay loop is connected.

### 6. First Android APK gate

Only after Unity integration and the core loop are stable:

- Run focused Edit Mode tests for save integrity, payload calculations and transaction boundaries.
- Run the core loop in Play Mode.
- Configure Android player settings through Unity UI.
- Build a development APK.
- Install on the owner’s Android phone and check startup, save/load, memory, chunk streaming, touch controls and thermal/frame-time behaviour.
- Fix P0/P1 blockers before spending time on visual polish.

## First APK acceptance criteria

- Installs directly on the owner’s Android phone without Google Play.
- Contains the Atbara launch map and required assets inside the APK/install footprint.
- Starts offline and supports a complete single-player construction-material delivery loop.
- Saves and restores company, truck, payload, fuel, maintenance and contract state reliably.
- Does not require a cloud account, paid hosting, remote map download or always-on server.
- Reports clearly which vehicle models, world areas and gameplay features are still placeholders.

## Explicitly deferred until after the first playable APK

- Remote map catalogue, cloud hosting, Addressables remote groups and on-demand map downloads.
- Multiplayer transport/session architecture (LAN, peer-to-peer internet or dedicated server).
- Additional cities/maps and their downloadable content packages.
- Advanced employee simulation, dynamic construction progression and expanded recovery equipment.
- High-detail quarry/road microgeometry that cannot be supported by the current source resolution.

## Verification discipline

This document is a preparation plan, not evidence of a completed build. Source code, generated Unity assets, compiled project, Play Mode behaviour, APK output and target-device verification must be reported as separate states. Never mark an unexecuted Unity step as complete.
