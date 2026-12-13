# Atbara GIS world integration plan

Branch: `chatgpt-edits`

## Published GIS handoff

The Unity-ready handoff is published under:

`Assets/HeavyHaulers/World/Atbara/GISData/unity_import`

The publication contains the manifest, five GeoJSON vector layers, the Float32 ENVI heightmap payload and its metadata. The original PBF, GeoPackage, source DEM and acquisition archive remain outside Git by design.

The manifest defines:
- Region: Atbara–Ad-Damar–Abu Saffar, River Nile State, Sudan.
- Vector source coordinates: EPSG:4326.
- Terrain horizontal coordinates: EPSG:32636 (UTM zone 36N).
- Heightmap: 2049 x 2049 Float32 little-endian samples.
- Heightmap pixel spacing: approximately 26.03 m east-west and 30.92 m north-south.
- Origin: 17.735 N, 33.9 E; the DEM sample is 370.470 m.
- Source licences: OpenStreetMap ODbL 1.0 and FABDEM CC BY-NC-SA 4.0.

The 370.470 m value is a DEM sample only. It is not owner-approved vertical calibration and must not be treated as confirmed production origin.

## Integration gates

### Gate 1 — isolated terrain asset

Use the editor command:

`Heavy Haulers > World > Import Atbara GIS Terrain (Unplaced)`

The importer creates a TerrainData asset and an unplaced prefab. It does not place the terrain in a scene, create a playable chunk, or activate the launch map.

The importer now reads latitude and longitude from the published manifest rather than duplicating the coordinates as hard-coded constants. The configured UTM zone remains 36N, matching the manifest CRS.

Before production placement:
- explicitly confirm the origin elevation and vertical datum;
- inspect the NoData sample count and edge behaviour (the current importer substitutes minimum elevation for NoData samples);
- confirm the imported terrain bounds and orientation against known geographic control points.

Unity import has not yet been executed. Do not describe the generated TerrainData or prefab as already created.

### Gate 2 — connected playable boundary

The DEM acquisition rectangle is not the playable-area boundary. Select a connected polygon that supports the intended first-release driving area and has sensible terrain coverage around roads, worksites and navigation destinations.

Do not enable the entire acquisition rectangle as the launch world by default. The current scaffolder's 256 m chunk size is only an empty-catalog default; applying it mechanically to the full raster would create tens of thousands of tiny chunks. Choose chunk dimensions, terrain tiling and streaming after the playable boundary and target-device memory budget are defined.

### Gate 3 — vector normalization

The five published GeoJSON layers retain source coordinates in EPSG:4326. Any importer must project coordinates through the shared geographic reference and preserve source provenance.

Normalize source features into distinct categories:
- road and track ways, with OSM surface, highway, access, bridge, tunnel and name tags retained;
- railway and waterway features;
- named settlements and landmarks;
- buildings and industrial/construction-related sites;
- quarries, loading candidates and delivery candidates, with confidence kept separate from verified gameplay status.

Do not turn every mapped building into an active job site. OSM tags are source evidence, not confirmation that a place is currently operational. Preserve source dataset, source ID, original tags, retrieval date and licence with imported records.

### Gate 4 — road graph and gameplay sites

Build a routable graph from eligible road geometries:
- split ways at real intersections and preserve junction topology;
- keep road surface and access metadata for vehicle suitability;
- distinguish mapped roads from tracks and service access;
- retain off-road terrain as traversable space rather than forcing navigation onto roads;
- avoid fabricating route connections where source geometry does not meet.

Only after the graph is normalized should road meshes, junctions, navigation and job locations be authored. Runtime road meshes and gameplay sites are not part of the current GIS publication.

### Gate 5 — launch-map activation

The existing Atbara map definition is an asset shell, not proof of a playable world. Keep launch-map activation blocked until:
- the geographic origin and vertical reference are confirmed;
- the playable boundary and chunk/streaming plan are approved;
- terrain, road graph, region catalog and feature catalog are connected;
- required attribution is preserved in the shipped credits;
- the resulting world can be validated in the authorized Unity workflow.

## Current status

- [x] GIS conversion completed locally.
- [x] Nine Unity-ready GIS files published to `chatgpt-edits`.
- [x] Large source and intermediate datasets excluded from Git.
- [x] Terrain importer authored; manifest-driven geographic origin alignment corrected.
- [ ] Terrain importer executed in Unity.
- [ ] Origin elevation and vertical reference approved.
- [ ] Playable boundary and terrain streaming strategy defined.
- [ ] GeoJSON features normalized into project catalogs.
- [ ] Road graph, road meshes and gameplay sites authored.
- [ ] Atbara launch world validated and activated.

## Verification restriction

Do not run Unity, tests, builds, validators or device checks without the owner's explicit authorization. Continue with source review, data-format design and documentation until that authorization is given.
