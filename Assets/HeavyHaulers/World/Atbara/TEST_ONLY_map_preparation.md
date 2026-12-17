# TEST_ONLY — Atbara Map Preparation (Buildings, Roads, Labels)

Status: preparation only. No scene objects changed yet. Nothing here is placed on the map.
All names below come from the project's own OSM GIS payload or the cited web sources.
Street-level label positions must be derived from the GIS vectors at implementation
time; do not hand-invent coordinates or prices.

## 1. Audit of the current world (evidence)

- City data is already real GIS: `GISData/unity_import/vectors/` (OSM lines/polygons,
  FABDEM terrain). Line features: 13,139 `name` tags, 13,138 `highway` tags.
  Polygon features: 111,823 `building` tags (mostly `yes`; also school 54, warehouse 7,
  train_station 3, stadium 3, mosque 3).
- Roads are built from the real polylines in
  `Editor/AtbaraReleaseSceneGenerator.cs`: continuous ribbon with miter joins,
  junction fans at sharp bends, and dirt shoulder ribbons for trunk/primary/secondary
  (`AddRoadRibbon`/`AddJunctionFan`, shoulder ribbons at width+1.6m, y-0.06).
  Surface materials are real CC0 textures (PolyHaven asphalt/dirt diffuse JPGs under
  `World/Atbara/Textures/`, applied through per-vertex UVs); widths, buckets,
  colliders unchanged.
- Buildings are OSM footprints extruded into Ground/Trim/Upper buckets by style
  (`CreateBuildingMasses`, line 458+; log line 511-512). Defect: every building is a
  finished flat-shaded mass; there is no variety of roof/parapet treatment beyond the
  trim bucket and no unfinished/under-construction state.
- Labels: none anywhere. The minimap is a camera render only
  (`Scripts/World/NavigationMinimapHUD.cs`); no street/area/building names are drawn.

## 2. Buildings — style direction (Sudanese identity, owner to review)

Atbara/Nile-valley urban fabric to aim for in the generator variants (visual direction
only; no invented dimensions/prices):
- Flat roofs with parapet trim (existing Trim bucket), sand and red-brick tones.
- Unfinished buildings: concrete frame stopped mid-floor with protruding reinforcement
  bars on the roof edge — a defining sight in Sudanese cities. Deterministic subset
  (hash of footprint) gets this state in the generator; never placed on gameplay paths.
- Courtyard houses (footprint ring with inner court where the OSM polygon provides it),
  small domes/minarets only where the source tag is mosque/religious.
- Market activity near the souq unit (already in world scope file:
  `atbara_launch_area_scope.json` lists the Al Souq market unit).

External asset prepared (downloaded, converted, not yet placed):
- `LowPolyConstructionSite_CC0.glb` (1,746,232 bytes, verified glTF magic) and
  `LowPolyConstructionSite_CC0.fbx` (converted with Blender 5.3 headless glTF import +
  FBX export, Kaydara binary header verified) — both directly under
  `Assets/HeavyHaulers/World/Atbara/`, attribution in `LowPolyConstructionSite_CC0_ATTRIBUTION.txt`.
  Source https://mint.gg/free-3d-models/low-poly-construction-site
- License: CC0 1.0 Universal (personal/commercial, no attribution required),
  18,712 triangles, textures embedded. It is a single-mesh diorama (crane, excavator,
  mixer, brick walls, hut) delivered at ~1.9m; scale uniformly in-scene.
- Import: the .fbx imports natively in Unity (preview + drag into Scene). The .glb needs
  the glTFast package (not in `Packages/manifest.json`; AGENTS forbids hand-editing the
  manifest), so the FBX is the working copy. Neither file is referenced by any scene yet.
- Orientation fix (verified): the first FBX export stored the 1.315 height along file Z
  while declaring UpAxis=Y, so Unity tipped it 90 degrees. Re-exported after rotating the
  mesh data -90 deg about X in Blender; the fixed FBX file-space bounds are now
  X=1.901, Y=1.315 (height), Z=1.905, matching its Y-up declaration. Reimport in Unity
  (right-click FBX > Reimport) before placing; place with Rotation (0,0,0), uniform
  scale ~12 (about 23m plot), snapped to terrain height, off-road.
- Rejected after review: Mint "Four-Way Road Intersection" / "Highway Interchange"
  dioramas (base-plate slabs, wrong for a real road network) and generic city packs
  (non-Sudanese glass/steel styles) — roads will be improved from the GIS vectors instead.

## 3. Roads — implemented in generator (ribbon, junctions, shoulders, real textures)

Implemented: continuous ribbon with averaged-direction (miter) joins, junction fans at
sharp interior bends, and dirt shoulder ribbons for trunk/primary/secondary classes
(`AddRoadRibbon`/`AddJunctionFan` in `Editor/AtbaraReleaseSceneGenerator.cs`).
Road meshes now get per-vertex UVs (`uPerPoint` along the polyline, v across the width;
junction fan vertices get (0.5, k/segments)) and `mesh.SetUVs(0, uvs)` in the road mesh
loop. Surface materials come from real CC0 textures in
`Assets/HeavyHaulers/World/Atbara/Textures/`: `Asphalt03_CC0_Diffuse_2k.jpg`
(road classes other than shoulder/track/construction) and `Dirt_CC0_Diffuse_2k.jpg`
(shoulder/track/construction kinds), assigned in `RoadMaterial` via
`IsDirtRoadKind`/`LoadRoadTexture`. Widths, buckets, colliders unchanged.
Verification still required: run Heavy Haulers/Release/Generate Complete Atbara Game
Scene in Unity, then drive the city and check curves/junctions and the asphalt/dirt
surface. Not yet tested in Unity.

Order that cannot break navigation/colliders (same buckets, same materials, same class list):
1. Continuous ribbon: one vertex pair per polyline point using averaged (miter) direction
   at interior points — removes joint gaps on curves. Keep `RoadWidth` table unchanged.
2. Junction fans: flat triangle fan at each interior point radius width/2 where direction
   changes sharply, filled into the same class bucket (no new materials/colliders).
3. Shoulders: second ribbon width+1.2m at y-0.06 with the existing dirt material color
   family, only for primary/secondary/trunk classes.
Material colors already differ by class (dirt for track/construction at line 1008+);
no surface tag exists in the payload (0 `surface` tags), so class is the only source.

## 4. Map labels — prepared name data (real names, sources cited)

Districts of Atbara (Wikipedia "Atbara"; Cities Alliance SUIDAC profile 2026):
- Umbukole district (أم بكول) — home of the First Higher School in Atbara.
- Al-Dakhla (الداخلة), Almurabaat (المربعات), Alsawdana (السودنة), Almatar (المطار),
  railway district; administrative units North (23) / South (11) / Central (20)
  neighbourhoods and the Al Souq market unit.

Main roads (also present as `name` values inside the project's own
`01_lines.geojson`, so positions can be derived from the vectors, not invented):
- Atbara - Port Sudan (طريق عطبرة بورتسودان), Atbara - Shendi (طريق عطبرة شندي),
  Atbara - Barbar, Abu Hamad - Barbar.
- Locality names present in the payload include Ed Umm Dleg, Ed Umm Higal,
  Ed Umm Milem, Ed Umm Noqara, Eden el Shwetat, Ayadi el Nadayanat (full list is
  extractable from the named line/polygon features at implementation time).

Label implementation (next step): generate label anchors from named GIS features
(major roads + districts) into the minimap as projected UI texts reusing the existing
`NavigationMinimapHUD` projection, plus optional world-space area signs at delivery/
loading sites. Arabic/English via `PlayerTextLocalization` keys only.
TEST_ONLY: neighbourhood boundary labels (North/South/Central) stay in this file until
the owner confirms the boundary digitization gate in `atbara_launch_area_scope.json`
(activation gate: digitized polygon + owner review — unchanged).

## 5. Next implementation order (after owner go-ahead)

1. Roads ribbon/junction/shoulder upgrade in `AtbaraReleaseSceneGenerator` (regenerate, drive-check).
2. Building variants: unfinished state + roof/trim variety in the same generator.
3. Import CC0 construction site via glTFast and dress 2-3 construction plots off-road.
4. Minimap labels from GIS names; world signs at named sites.
Each step regenerates through the existing editor tools; no physics/gearbox/truck changes.
