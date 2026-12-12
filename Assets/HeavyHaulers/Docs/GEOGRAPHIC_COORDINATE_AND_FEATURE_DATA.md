# Geographic Coordinate and Feature Data Foundation

## Purpose

The Atbara GIS handoff uses georeferenced WGS84 coordinates and FABDEM elevations. Unity needs one repeatable conversion into local metre-based world coordinates before terrain, roads, sites and labels can be assembled.

## Projection and axes

- Horizontal source coordinates: WGS84 latitude/longitude.
- Runtime projection: WGS84 / UTM zone 36N (EPSG:32636), appropriate to the approved Atbara acquisition envelope.
- Unity X = projected easting, Y = elevation relative to the configured vertical origin, Z = projected northing.
- One WorldGeographicReference asset stores the local origin and elevation. Every imported layer must use that same asset.
- Distances remain in metres. Do not independently scale layers or move sites for visual convenience.

WorldGeographicProjection implements the WGS84 Transverse Mercator forward projection without a runtime GIS dependency. WorldGeographicReference stores the origin and vertical datum and converts source coordinates to Unity positions.

The GIS manifest records a provisional acquisition-envelope centre (17.735° N, 33.9° E), not a surveyed benchmark or a final origin. Confirm the final connected playable polygon, select and record the production origin, then sample its elevation from the cropped FABDEM raster. The manifest deliberately leaves origin elevation unset until that sampling step. FABDEM uses EGM2008; do not mix another vertical datum without an explicit transformation.

## Source-backed point feature catalog

WorldMapFeatureCatalog stores named point/anchor records while retaining:
- Source dataset and original feature ID.
- Feature kind and confidence.
- Arabic and English names separately, plus alternate names.
- Original WGS84 coordinates and elevation.
- Source URL, licence and retrieval date.
- Original source tags as JSON.

Display-name selection falls back between Arabic and English without translating or overwriting source names. Source IDs are scoped by dataset because datasets can reuse numeric IDs.

This catalog is for named point features and site anchors. It does not replace road-network graphs, building/polygon geometry, waterways or terrain chunks. Those geometries must retain their source geometry and use the same geographic reference.

## Import rules

1. Read the GIS provenance manifest and confirm CRS, vertical datum, licence and retrieval date.
2. Create one WorldGeographicReference asset for the production Atbara world.
3. Use its origin and UTM zone for all point features, road vertices and terrain tile origins.
4. Preserve source names and tags; never invent missing names.
5. Keep confidence explicit; do not promote unverified candidates into active gameplay sites.
6. Do not infer a factory, quarry or active construction site from imagery alone.
7. Validate source-key uniqueness and required provenance before creating runtime catalogs.

## Current boundary

These files establish coordinate conversion and point-feature data foundations. They do not automatically import the GIS handoff, create production terrain, author roads or build the gameplay scene. Those remain part of the consolidated Unity/GIS integration session.


## Cross-layer consistency

WorldContentValidationProfile provides one editor validation entry point for the geographic reference, chunk/region catalogs, source-backed feature catalog and road network. RoadNetworkCatalog can validate that each route's start and end region IDs exist in the selected WorldRegionCatalog. This catches disconnected data references before the scene is wired; it does not prove that the physical road geometry reaches the named region boundary.
