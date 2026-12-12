# Open World Chunk Streaming

## Implemented runtime foundation

The world is authored as independent chunk prefabs and registered in a WorldChunkCatalog asset. WorldChunkStreamer keeps nearby chunks around a moving focus (normally the active truck) and destroys distant chunks. Loading and unloading are spread across frames using a configurable operation budget to avoid large one-frame spikes on Android.

### Runtime files

- Scripts/World/WorldChunkCatalog.cs: data-driven chunk coordinate to prefab mapping, with duplicate-coordinate validation.
- Scripts/World/WorldChunkCoordinates.cs: world-to-chunk mapping, chunk origin placement and circular radius checks.
- Scripts/World/WorldChunkStreamer.cs: distance-based loading/unloading with separate load/unload radii and a per-frame operation budget, plus bounded route-corridor pinning for off-road navigation.
- Scripts/World/SurfaceGrip.cs and SurfaceGripSurface.cs: physical surface profiles attached to terrain colliders.
- Scripts/World/SurfaceGripPhysics.cs: soft-ground slip and rolling-resistance response consumed by the truck controller.

## Authoring a chunk

1. Create a terrain chunk prefab with its root positioned at the chunk's lower-left world origin.
2. Set its TerrainData X/Z size to the catalog's chunkSizeMetres. Keep neighboring edge heights aligned to avoid visible gaps.
3. Keep terrain rendering and collision on the same chunk prefab. Add SurfaceGripSurface to each collider object that should report a physical ground type, then assign its SurfaceGrip profile.
4. Create an asset using Assets → Create → Heavy Haulers → World → Chunk Catalog.
5. Set chunkSizeMetres and add one entry per available chunk. Coordinates are integer X/Z grid positions; coordinate (0,0) begins at worldOrigin.
6. Add WorldChunkStreamer to the world bootstrap object, assign the catalog and active truck transform, and optionally assign a parent for loaded chunk instances.
7. Start with a load radius of 2 chunks and an unload radius of 3 chunks. Keep the unload radius at least as large as the load radius to prevent boundary thrashing.

The streamer loads only catalog entries that exist. Missing coordinates remain unloaded; it does not fabricate flat terrain or silently substitute another chunk.

Off-road route requests can pin a bounded corridor from the truck to its destination. Corridor
chunks are prioritized ahead of ordinary nearby loads and are protected from unloading until
the planner releases the request. The configurable route-corridor budget prevents a distant
destination from triggering an unbounded world load.

## Coordinate and scale rules

- X maps to the first chunk coordinate; Z maps to the second.
- Negative world positions use floor-based indexing, so positions just west/south of the origin belong to coordinate -1.
- Chunk prefabs are placed at worldOrigin + (x * chunkSize, 0, z * chunkSize).
- Radius checks use circular distance in chunk coordinates.
- A larger unload radius provides hysteresis so small movements near a chunk edge do not repeatedly destroy and recreate neighboring chunks.

## Procedural terrain prototype

Run **Heavy Haulers → World → Generate Prototype Terrain (5x5)** to create 25 Terrain chunk prefabs, matching TerrainData assets, five provisional SurfaceGrip profiles and a WorldChunkCatalog under `Assets/HeavyHaulers/GeneratedWorld`. See [procedural prototype terrain](PROCEDURAL_PROTOTYPE_TERRAIN.md). The command must be run in Unity; generated assets are not part of this source-only change.

## Region metadata

WorldRegionCatalog groups explicit chunk coordinates into named wilderness, rural, urban, industrial, route-corridor or loading-area regions. Assign it optionally to WorldChunkStreamer to receive RegionChanged events as the truck enters or leaves a defined region. This metadata does not create or constrain terrain. See [world regions and geographic scale](WORLD_REGIONS_AND_SCALE.md).

## Realistic road surface sections

RoadSurfaceSection builds a curved collision mesh from control points with independent elevation, width and crossfall. Authored damage entries deform the mesh into potholes, ruts, bumps, broken edges or washboard. Each section has its own SurfaceGrip profile, so adjoining sections can transition between asphalt, compacted dirt, gravel, sand and mud. See [realistic road surface authoring](ROAD_SURFACE_AUTHORING.md). Roads remain optional easier routes, not movement boundaries.

## Current limitations

This is the runtime streaming framework, not a completed playable world. The repository still has no authored terrain chunk prefabs, catalog asset, world bootstrap scene, roads, bridges, loading yards or settlement assets. Those must be authored and connected in Unity before the truck can drive through a populated open world. There is no terrain deformation, procedural world generation, saveable world edits, or Addressables/AssetBundle remote content pipeline yet.

The current streamer uses prefab instantiation/destruction. For very large worlds, profile memory and frame time on the target Android device before increasing the active radius; a later pooling or Addressables layer may be justified by measured results rather than assumed necessary.


## Geographic data and cross-layer integration

All production terrain, road vertices and named map anchors must use the same WorldGeographicReference (WGS84 / UTM 36N, EGM2008 vertical origin). Do not set independent per-layer offsets. The source-backed WorldMapFeatureCatalog retains Arabic/English names and provenance; it does not replace native road/building geometry.

For the consolidated Unity integration session, create a WorldContentValidationProfile and assign the geographic reference, chunk catalog, region catalog, feature catalog and road network catalog. The **Heavy Haulers → World → Validate Assigned World Content** command checks catalog integrity, region-to-chunk membership, feature coordinate conversion and road route endpoint region references. It is editor-only and does not repair or modify content. See [world content integration](WORLD_CONTENT_INTEGRATION.md).
