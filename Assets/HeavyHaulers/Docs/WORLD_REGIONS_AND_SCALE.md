# World Regions and Geographic Scale

## Approved world rules

- The world is open: terrain is not constrained by the road network.
- Trucks may leave roads and travel across suitable desert, sand, plains, rural ground and other authored terrain.
- Roads make travel easier and faster; they are not invisible barriers.
- Chunk streaming is an internal performance technique and must not introduce city-transition screens.
- Road surfaces may be damaged, uneven, sloped, partially missing or change material along a route.
- Navigation is advisory. It must not force the driver back onto a road or prevent a valid off-road shortcut.

**Owner decision (2026-12-10):** The first region is inspired by Khartoum as a design reference only. This does not set a world boundary, geographic coverage, travel distance, compressed scale or fixed city list. All remaining decisions below stay open. See [`../../../Docs/OWNER_DECISIONS.md`](../../../Docs/OWNER_DECISIONS.md).

## Geographic decisions still open

The final map boundary, geographic coverage, city list, regional layout and compressed travel scale have not been approved. Khartoum, Omdurman, Bahri and Atbara have been discussed as geographic design references, not as a finalized map specification. Do not convert those references into fixed world bounds or distances without an explicit project decision.

## Current repository implementation

The current branch contains:

- WorldChunkCoordinates: world-position/chunk-coordinate conversion, including negative coordinates.
- WorldChunkCatalog: coordinate-to-prefab data.
- WorldChunkStreamer: truck-following chunk loading/unloading, hysteresis and a per-frame operation budget.
- WorldTerrainPrototypeGenerator: an Editor command that can generate a deterministic 5×5 terrain prototype and its catalog.

The current branch now contains a runtime region catalog with explicit chunk membership, connection validation and chunk-streamer region-change events. It still does not contain generated terrain assets or a production world bootstrap scene. Do not treat the generator source as proof that its generated assets have been created or tested.

## Required production work

1. Create a region catalog asset in Unity, populate approved regions/chunks, and validate its IDs, unique chunk membership and connections.
2. Decide the geographic coverage and compressed travel scale before authoring production geography.
3. Run the terrain generator in Unity and inspect chunk seams, colliders, surface assignments and streaming behaviour.
4. Create the world bootstrap scene and connect the truck, chunk catalog, streamer, terrain and road network.
5. Author the production terrain and roads only after the geographic layout is approved.
6. Validate loading/unloading at chunk boundaries and on Android, including memory and frame-time behaviour.

## Scale and realism

Do not select a world size or travel compression from prototype chunk dimensions. The 256 m chunk size is an internal prototype value, not a statement about the final map scale or geographic accuracy.