# AI Handover Summary — Heavy Haulers

Scope of this file: repository root (`C:\Users\M\.local\share\opencode\worktree\f6ba63\new-game-hud-fix`).
All paths below are relative to that root unless stated otherwise.

Status legend used in section 2 (honest status; nothing is claimed as verified unless a Unity run is recorded):

- `DONE` — code exists and is wired into other code; execution has NOT been verified in Unity.
- `PARTIAL` — implemented but incomplete or known-defective.
- `BROKEN` — known defect with a root cause hypothesis.
- `WRITTEN (not tested)` — code exists on disk, not executed in Unity or on a phone.
- `NOT_DONE` — does not exist yet.

---

## 1. Project Overview

- Game name: **Heavy Haulers** (README: `# Heavy Haulers`).
- Genre: heavy dump-truck simulation (Unity 6.6, C#), target platform: **Android** (menu `Heavy Haulers/Release/Build Android Development APK`); editor/PC scenes are also used for testing.
- Setting: Sudan-inspired / "Atbara" Nile-valley city (Atbara - Port Sudan, Atbara - Shendi, etc.), dump trucks, construction sites, quarries, workshops.
- Goal (single truck): Main Menu → Career → Hub (Workshop, Garage, Contracts) → Loading → Driving → Delivery → Reward → Save → Continue.
- Starter truck: **MAN TGS 8×4** (must not be substituted by DAF). Registered id: `man-tgs-8x4-medium-height-tipper`.
- No URP: `Packages/manifest.json` has no `com.unity.render-pipelines`; shaders fall back to `Standard`, whose main texture property is `_MainTex`.

---

## 2. What is ACTUALLY Implemented and Working

### 2.1 Truck runtime (MAN TGS 8×4)

| Feature | File(s) | Status | What it does |
|---|---|---|---|
| MAN TGS 8×4 prefab | `Assets/HeavyHaulers/Vehicles/ExternalCandidates/MAN_TGS_8x4/Prefabs/MAN_TGS_8x4.prefab` | WRITTEN (not tested) | Truck prefab (3 LODs + enabled 8-wheel physics + powertrain + disc brakes/ABS + fuel + dump controls). |
| MAN runtime authoring | `Assets/HeavyHaulers/Editor/TruckCandidateModelInstaller.cs`, `Assets/HeavyHaulers/Editor/AtbaraMvpRuntimeAuthoring.cs` | WRITTEN (not tested) | Installs Rigidbody, chassis collider, moving dump-body collider, 8 WheelColliders, 4 axle groups (front two steer, rear tandem drive), D1556LF17 engine, 12 TipMatic forward ratios, 3.70 final drive, dual-circuit pneumatic disc-brake model with ABS and rear spring parking brakes, 300 L fuel, dump/tailgate controls, workshop identity, garage catalog registration. |
| Truck registration | `Assets/HeavyHaulers/Scripts/Vehicle/TruckFleetSpecifications.cs` | WRITTEN (not tested) | MAN entry `man-tgs-8x4-medium-height-tipper`. |
| Vehicle controller / input | `Assets/HeavyHaulers/Scripts/Vehicle/TruckVehicleController.cs`, `TruckTouchDrivingInput.cs`, `TruckSteeringWheelTouchInput.cs`, `TruckPedalInput.cs`, `TruckHandbrakeTouchInput.cs` | WRITTEN (not tested) | Drive loop: throttle/brake/clutch/steering/handbrake/gear shifting; reverse only near standstill (see README prototype controls). |
| Brakes / powertrain systems | `TruckAbsController.cs`, `TruckAirBrakeSystem.cs`, `TruckHydraulicBrakeSystem.cs`, `TruckProceduralHydraulicActuator.cs`, `TruckGearboxShiftPattern.cs`, `TruckTipperTailgateController.cs`, `TruckDumpBodyController.cs` | WRITTEN (not tested) | ABS, dual-circuit pneumatic disc brakes with governor/leak behavior, hydraulic actuators, gearbox shift pattern, tailgate/dump body. |
| Payload model | `Assets/HeavyHaulers/Scripts/Vehicle/PayloadMassModel.cs`, `PayloadMaterialDefinition.cs` | WRITTEN (not tested) | Payload mass = volume × bulk density; mass and volume capacity checked; CoM weighted combination; payload updates Rigidbody mass, wheel collider sprung masses, suspension tuning. |
| Test scenes / builder | `Assets/HeavyHaulers/Scenes/VehiclePhysicsTest.unity`, `Assets/HeavyHaulers/Scenes/MAN_TGS_8x4_TestDrive.unity`, `Assets/HeavyHaulers/Scenes/DAF1600F218_TestDrive.unity`, `Assets/HeavyHaulers/Editor/VehiclePhysicsTestSceneBuilder.cs` | WRITTEN (not tested) | Vehicle physics test scene builder and truck test-drive scenes. |

### 2.2 HUD

| Feature | File(s) | Status | What it does |
|---|---|---|---|
| Context-aware vehicle HUD | `Assets/HeavyHaulers/Scripts/Vehicle/ContextAwareVehicleHUD.cs` | WRITTEN (not tested) | Binds throttle/service brake/clutch to vertical sliders or momentary touch buttons with per-pedal sensitivity and progressive response; manual clutch bite; auto mode disables clutch input. |
| Driving HUD | `Assets/HeavyHaulers/Scripts/Vehicle/DrivingMissionHUD.cs`, `DrivingHudArcGraphic.cs`, `DrivingHudTelemetryArcs.cs`, `DrivingHudGateTrackGraphic.cs`, `DrivingHudGearGate.cs`, `DrivingHudSelectorHandle.cs`, `DrivingPauseMenuController.cs`, `TruckTelemetryHUD.cs`, `TruckGameplayHUDBinder.cs` | WRITTEN (not tested) | Telemetry arcs, gear gate track, gate selector handle, pause menu. |
| Localization | `Assets/HeavyHaulers/Scripts/Vehicle/PlayerTextLocalization.cs`, `PlayerLocalizationBootstrap.cs`, `PlayerLanguageSelectionUI.cs`, `ArabicTextShaper.cs`, `UiFontLibrary.cs`, `Assets/HeavyHaulers/Resources/HeavyHaulers/PlayerText.csv` | WRITTEN (not tested) | Arabic/English via PlayerTextLocalization; language changes only in Settings. |
| Driving screen stays LTR / contextual controls | (design-book rule) | NOT_DONE (rule compliance unverified) | Driving screen must not be mirrored; controls shown only when truck has the equipment and use is currently possible. |

### 2.3 Career, save, contracts, hub, garage

| Feature | File(s) | Status | What it does |
|---|---|---|---|
| Versioned career save (schema v5) | `Assets/HeavyHaulers/Scripts/Vehicle/CompanySaveSystem.cs` | WRITTEN (not tested) | Stores integer-unit funds, owned-truck records, active-truck selection; commits vehicle state with delivery progress, final reward/completion, fuel purchases, maintenance payments, material loading in one transaction. |
| Career bootstrap | `Assets/HeavyHaulers/Scripts/Vehicle/CompanyCareerBootstrap.cs`, `CompanyCareerRuntimeServices.cs` | WRITTEN (not tested) | Preflights scene dependencies, connects material-stockpile, contract-board and garage services, spawns active truck; idempotent. |
| Main menu / hub / garage / contract screens | `Assets/HeavyHaulers/Editor/CompanyMainMenuScreenGenerator.cs`, `CompanyHubScreenGenerator.cs`, `CompanyGarageScreenGenerator.cs`, `CompanyContractScreenGenerator.cs`; runtime: `CompanyMainMenuController.cs`, `CompanyHubDashboardUI.cs`, `TruckGarageUI.cs`, `CompanyContractBoardUI.cs`, `ContractDeliveryZone.cs`, `DeliveryContractDefinition.cs` | WRITTEN (not tested) | Screen generators (Editor menu actions) and runtime controllers/UI. |
| Contracts / deliveries | `Assets/HeavyHaulers/Scripts/Vehicle/CompanyContractBoard.cs`, `CompanyContractBoardUI.cs`, `ContractDeliveryZone.cs`, `DeliveryContractDefinition.cs` | WRITTEN (not tested) | Delivery contracts require physical dump-body discharge at the assigned destination; partial deliveries and progress persist. |
| Garage / prefab catalog | `Assets/HeavyHaulers/Scripts/Vehicle/TruckGarageSpawnService.cs`, `TruckPrefabCatalog.cs`, `TruckGarageOfferCatalog.cs` | WRITTEN (not tested) | Spawn service injects saved truck ID before first runtime frame; catalog + offers. |
| Market prices, material loading/restock, maintenance, fuel, business system | `MarketPriceSystem.cs`, `MarketPriceRuntimeBootstrap.cs`, `MaterialLoadingStation.cs`, `MaterialRestockStationUI.cs`, `TruckMaintenanceStation.cs`, `TruckFuelStation.cs`, `CompanyBusinessSystem.cs`, `CompanyBusinessCalendar.cs` | WRITTEN (not tested) | Prices, loading/restock stations, maintenance, fuel, company business calendar. |

### 2.4 Atbara world generator and roads (this session's work)

Main file: `Assets/HeavyHaulers/Editor/AtbaraReleaseSceneGenerator.cs`
Menu item: `Heavy Haulers/Release/Generate Complete Atbara Game Scene`.

| Feature | File(s) | Status | What it does |
|---|---|---|---|
| Generator entry | `AtbaraReleaseSceneGenerator.cs` (`Generate()`, menu at line 62) | WRITTEN (not tested) | Validates manifest, builds terrain, roads, buildings, environment (sun/light/ambient), career screen wiring, MAN prefab registration, scene registration. |
| Terrain | `ConfigureDesertTerrainLayer()` in same file | PARTIAL | Creates a procedural terrain layer; pixel loop was changed to add a third Perlin noise term (`mid`) for more variation; ground is still effectively flat (no real non-flat ground/elevation). |
| Roads from real GIS polylines | `CreateRoadNetwork()` / `AddRoadLine()` / `AddRoadRibbon()` / `AddJunctionFan()` in same file | PARTIAL | Continuous ribbon (one vertex pair per polyline point; side from next/prev segment direction via cross(up, dir)*width/2); junction fans at sharp interior bends (dot < 0.9), radius width/2, 8 segments; dirt shoulder ribbons for trunk/trunk_link/primary/primary_link/secondary/secondary_link (width+1.6, yOffset -0.06). Widths (`RoadWidth()`) and buckets/colliders unchanged. |
| Per-vertex road UVs | `RoadBucket.uvs`, `AddRoadRibbon()`, junction fan uv fill, `mesh.SetUVs(0, uvs)` in road mesh loop (line ~325) and building mesh loop (line ~662) | PARTIAL | `uPerPoint` = arc-length parameter; v = 0/1 per vertex; junction fan verts get (0.5, (k+0.5)/segments). Note: the AddRoadRibbon rewrite (removed miter code) has not been compile-verified. |
| Road surface textures | `RoadMaterial()`, `IsDirtRoadKind()`, `LoadRoadTexture()` in same file; textures `Assets/HeavyHaulers/World/Atbara/Textures/Asphalt03_CC0_Diffuse_2k.jpg`, `Dirt_CC0_Diffuse_2k.jpg` (+ hand-written `.meta`) | PARTIAL | Dirt kinds (`track`, `construction`, `shoulder` kinds) get the Dirt CC0 texture via `mat.mainTexture` and `mat.SetTexture("_MainTex", ...)`; other kinds get the Asphalt03 CC0 texture. URP is absent, so `Standard` is used; assignment targets `_MainTex` because Standard's main texture property is `_MainTex`. The JPG `.meta` files are hand-written; Unity import acceptance unconfirmed. |
| Road dressing (center line, edge lines, potholes, cracks, worn patches, curbs) | none in `AtbaraReleaseSceneGenerator.cs` | NOT_DONE | Not added. Recorded as "Not yet added" in `Assets/HeavyHaulers/World/Atbara/TEST_ONLY_map_preparation.md`. |
| Buildings | `CreateBuildingMasses()`, `CreateBuildingMeshes()`, `BuildingKind()`, `BuildingMaterial()`, `BuildingTint()`, `BuildingFacadeTexture()`, `BuildingGroundTexture()`, `EnsureBuildingTexture()` in same file | PARTIAL | OSM footprints extruded into Ground/Trim/Upper buckets by style; per-kind/variant/layer tints; procedural facade/ground textures (window frames, sills, awning stripes, dark glass). |
| Atbara scene | `Assets/HeavyHaulers/Scenes/Atbara_Main.unity` | WRITTEN (not tested) | Scene file exists; regeneration via the generator menu has not been run in Unity. |
| Release camera / environment | `CreateEnvironment()`, `CreateReleaseCamera()` in same file | WRITTEN (not tested) | Sun (directional, intensity 1.15), flat ambient; release camera authored. |

### 2.5 Separate road surface system (RoadSurfaceSection, not the Atbara ribbon generator)

| Feature | File(s) | Status | What it does |
|---|---|---|---|
| RoadSurfaceSection | `Assets/HeavyHaulers/Scripts/World/RoadSurfaceSection.cs` | WRITTEN (not tested) | Road sections with control points, independent elevation/width/crossfall; damage entries (pothole, ruts, raised bumps, broken edges, washboard) deform the collision mesh. |
| Surface grip | `Assets/HeavyHaulers/Scripts/World/SurfaceGrip.cs`, `SurfaceGripPhysics.cs`, `SurfaceGripSurface.cs` | WRITTEN (not tested) | Per-section surface grip (asphalt, compacted dirt, gravel, sand, mud transitions). |
| Navigation / route view | `Assets/HeavyHaulers/Scripts/World/RoadNavigationTracker.cs`, `RoadNavigationRouteView.cs`, `RoadRoutePlanner.cs`, `OffRoadTerrainRoutePlanner.cs`, `RoadJunction.cs`, `NavigationMinimapHUD.cs` | WRITTEN (not tested) | Nearest authored route on straight segments; Catmull-Rom sampling for the rendered route line (visual only); off-road route planner; minimap HUD (camera render only). |
| Road surface editor + tests | `Assets/HeavyHaulers/Editor/RoadSurfaceSectionEditor.cs`, `Assets/HeavyHaulers/Tests/Editor/RoadSurfaceSectionTests.cs` | WRITTEN (not tested) | Editor window to author sections/damage; EditMode tests exist on disk. |
| Prototype region authoring | `Assets/HeavyHaulers/Editor/PrototypeRegionAuthoringGenerator.cs` | WRITTEN (not tested) | Authors one 25-chunk region and a continuous three-section road route (asphalt/compacted dirt surfaces) plus prototype pothole, washboard and raised-bump geometry. |

---

## 3. What is NOT Implemented / Missing

- No Unity import/execution evidence: the two road texture JPGs have hand-written `.meta` files; Unity import has not been confirmed.
- No in-Unity regeneration of the Atbara scene; no screenshot of a road; road appearance (asphalt/dirt texture, UVs, ribbons) is unverified.
- No road dressing in the Atbara generator: center line, edge lines, potholes, cracks, worn patches, curbs.
- Terrain ground is not truly non-flat (only increased Perlin variation; no real elevation/non-flat ground).
- Game-loop screens (Main Menu → Career → Hub → Loading → Driving → Delivery → Reward → Save → Continue) are generated as separate screen generators/controllers but not confirmed wired into one playable scene flow.
- Building variety requirements from the design docs are not implemented in the Atbara generator (flat roofs only; no unfinished-building state, courtyard houses, domes/minarets, market activity).
- No labels anywhere in the world (minimap is camera render only).
- External assets not placed: `LowPolyConstructionSite_CC0.glb`/`.fbx` (prepared, import pending), road center lines/edge lines/curls/curbs datasets.
- Android APK build not done.
- `TestOnlyKeyboardDrivingInput.cs` is a temporary test driver (keys: W/Up throttle, S/Down brake, A/D or Left/Right steer, C clutch, Space handbrake, E/Q gear up/down, R reverse, F forward). It must be removed once real controls exist.
- D-mirror copies (e.g., `D:\HeavyHaulers-Work\Heavy-Haulers\...`) must be re-synced after any generator edit.

---

## 4. What is BROKEN / Has Problems

- **Road texture not showing (reported symptom)**: likely causes, in order of confidence:
  1. The JPG `.meta` files were hand-written and Unity may reject/overwrite them; import not confirmed.
  2. No URP is installed, so `Standard` is used; road material assignment sets `mainTexture` and `SetTexture("_MainTex", ...)` (Standard's property is `_MainTex`). Assignment code exists but has never been exercised in Unity.
  3. The Atbara scene has never been regenerated in Unity (batchmode `-quit` exits immediately without importing assets).
- **AddRoadRibbon was rewritten** (miter code removed, replaced with per-point direction selection); the file has not been compile-verified (brace check is unreliable because regex strings contain braces).
- **Terrain** still renders as flat beige sand (only Perlin variation was increased).
- Batchmode Unity invocation does not import assets or regenerate scenes.

---

## 5. Project Structure

Root: `C:\Users\M\.local\share\opencode\worktree\f6ba63\new-game-hud-fix`

- `Assets/HeavyHaulers/Editor/` — generator/editor tools: `AtbaraReleaseSceneGenerator.cs`, `AtbaraGisTerrainImporter.cs`, `AtbaraMvpRuntimeAuthoring.cs`, `AtbaraVisualSliceGenerator.cs`, `AtbaraUiReferenceBuild.cs`, `PrototypeRegionAuthoringGenerator.cs`, `RoadSurfaceSectionEditor.cs`, `RoadJunctionEditor.cs`, `RoadNetworkCatalogEditor.cs`, `RoadSurfaceSectionEditor.cs`, `TruckCandidateModelInstaller.cs`, `VehiclePhysicsTestSceneBuilder.cs`, `TruckPrefabCatalogEditor.cs`, screen generators (`Company*ScreenGenerator.cs`), validators (`WorldContentValidator.cs`, `WorldGameplayIntegrationAudit.cs`, `UiFidelityReport.cs`, etc.).
- `Assets/HeavyHaulers/Scripts/` — runtime: `Vehicle/` (truck, HUD, career, contracts, save, workshop, input), `World/` (roads, navigation, chunks, maps), `Audio/`, `Camera/`, `UI/`.
- `Assets/HeavyHaulers/World/Atbara/` — GIS data, generator doc: `TEST_ONLY_map_preparation.md`, `GISData/unity_import/vectors/` (OSM lines/polygons), `Textures/` (Asphalt03, Dirt JPGs + metas).
- `Assets/HeavyHaulers/Vehicles/` — truck candidates: `ExternalCandidates/` (MAN_TGS_8x4 with Models, Prefabs, Materials), other candidate folders.
- `Assets/HeavyHaulers/Scenes/` — `Atbara_Main.unity`, `VehiclePhysicsTest.unity`, `MAN_TGS_8x4_TestDrive.unity`, `DAF1600F218_TestDrive.unity`.
- `Assets/HeavyHaulers/Tests/Editor/` — EditMode tests (e.g., `RoadSurfaceSectionTests.cs`, `AtbaraMainSceneTests.cs`).
- `Assets/HeavyHaulers/Generated/`, `Assets/HeavyHaulers/GeneratedWorld/`, `Assets/HeavyHaulers/Resources/`, `Assets/HeavyHaulers/Shaders/`, `Assets/HeavyHaulers/Docs/`.
- `Docs/` (repo-level docs), `Packages/`, `ProjectSettings/`, `Tools/` (`validate_unity_metadata.py`).
- Mirrored copy of the working tree: `D:\HeavyHaulers-Work\Heavy-Haulers\` (manual sync).

---

## 6. Current Build / Test Instructions

- Open the project root in Unity Hub with Unity 6.6 (a Unity Personal license is available; batchmode connects to the licensing client).
- Let Unity import assets; confirm `Active Input Handling` is Input System Package (New) or Both.
- Regenerate the Atbara world: menu `Heavy Haulers/Release/Generate Complete Atbara Game Scene` (run in the editor, not batchmode).
- Build Android (if license allows): menu `Heavy Haulers/Release/Build Android Development APK`.
- Static metadata validation: `python Tools/validate_unity_metadata.py`.
- Drive test (temporary keyboard driver, must be removed later): in a scene with the HUD pedal sliders present, press W/Up throttle, S/Down brake, A/D or Left/Right steer, C clutch, Space handbrake (hold), E/Q gear up/down, R reverse, F forward.
- Driving test scene: `Assets/HeavyHaulers/Scenes/VehiclePhysicsTest.unity` or `MAN_TGS_8x4_TestDrive.unity`.

---

## 7. Next Steps in Priority Order

1. Get Unity to import the two road texture JPGs (open the project in the editor; check whether the hand-written `.meta` files are accepted; regenerate metas through Unity if needed).
2. Run the Atbara scene generator in the editor; take a screenshot of a road; verify asphalt/dirt texture, per-vertex UVs, continuous ribbon, junction fans, dirt shoulders.
3. Compile-verify `AtbaraReleaseSceneGenerator.cs` (open in editor / rely on Unity compilation) after the AddRoadRibbon rewrite.
4. Implement road dressing in the Atbara generator: center line, edge lines, potholes, cracks, worn patches, curbs (as separate meshes/materials where distinct colors are needed; surface mesh keeps asphalt/dirt texture).
5. Improve the terrain ground so it is visibly non-flat (real elevation/variation, not only Perlin noise).
6. Wire the full game loop (Main Menu → Career → Hub → Loading → Driving → Delivery → Reward → Save → Continue) into a scene and confirm the MAN TGS 8×4 prefab runtime in play mode.
7. Remove `TestOnlyKeyboardDrivingInput.cs` once real controls exist; then the Android build.
