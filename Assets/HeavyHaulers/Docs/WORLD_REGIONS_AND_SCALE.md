# World Regions and Geographic Scale

## Approved world rules

- The world is open: terrain is not constrained by the road network.
- Trucks may leave roads and travel across suitable desert, sand, plains, rural ground and other authored terrain.
- Roads make travel easier and faster; they are not invisible barriers.
- Chunk streaming is an internal performance technique and must not introduce city-transition screens.
- Road surfaces may be damaged, uneven, sloped, partially missing or change material along a route.
- Navigation is advisory. It must not force the driver back onto a road or prevent a valid off-road shortcut.
- The world geography must represent real places and their real relative positions. Do not invent a fictional substitute city or relocate real industrial sites.

## Approved launch region: Atbara – Ad-Damar – Abu Saffar

**Owner decision (2026-12-12):** The first launch world is the real geographic area connecting Atbara, Ad-Damar and Abu Saffar in River Nile State, Sudan. The full connected region is approved; it must not be reduced to the urban centres only.

### Initial geographic data envelope

Use this rectangle as the initial data-acquisition envelope, not as a claim that every square metre must receive equal gameplay detail:

- South: 17.45° N
- North: 18.02° N
- West: 33.65° E
- East: 34.15° E
- Approximate envelope: 63 km north–south × 53 km east–west (about 3,300 km²).

This envelope deliberately includes the three approved anchors and their connecting road network, industrial edges and rural approaches. Before production terrain is authored, replace the rectangular envelope with a clipped polygon following the actual connected road/settlement/industrial catchment. Keep the outer rural/desert fringe available for off-road travel, but do not give it the same building and prop density as the urban and industrial clusters.

The rectangle is a GIS collection boundary only. It is **not** a Unity world-size or travel-compression decision. Preserve geographic distances and relative placement in the source dataset; any later gameplay scale conversion must be explicit, uniform and documented.

### Confirmed industrial seed records

These are discovery anchors for the first GIS pass, not a complete site inventory and not proof of current operating status. Preserve each record independently until aerial imagery and source data confirm whether two records refer to the same physical facility.

| Site | Available locator | Confidence / handling |
|---|---|---|
| Atbara Cement Plant | Plus Code PR35+JWG, Atbara | Named cement plant listing; verify exact gate and parcel outline from imagery. |
| Old Atbara Cement Plant | Plus Code MX2J+GWR, Atbara | Separate listed plant record; verify whether this is the legacy Mathbio site and its current use. |
| North Cement Factory | Plus Code JX9V+838, Ad-Damar | Named cement-factory listing; verify production parcel, access road and quarry links. |
| Al Takamol Cement | Plus Code VR9Q+FX2, Atbara; published site reference near 17.870031, 33.839457 | Industrial listing associates the operation with the Abu Saffar area; verify exact plant footprint and reconcile the address/coordinate sources. |
| Al Takamol quarry | Plus Code RRJ8+JC4, Abu Saffar | Quarry listing associated with the cement operation; verify extraction boundary and haul-road connection. |

Do not place a named factory, quarry, sand pit, gravel pit, block yard or construction site merely because a satellite image looks industrial. Classify every candidate as:
1. **Verified:** supported by a reliable named record and a matching visible footprint or authoritative source.
2. **Probable:** visible industrial/extraction footprint but activity or ownership is not confirmed.
3. **Unverified:** imagery suggests a possible site but evidence is insufficient.
4. **Excluded/stale:** no longer present or not suitable for launch gameplay.

### Geographic source pipeline

1. **Roads, buildings, land use, waterways and named points:** OpenStreetMap public Sudan extract from Geofabrik (PBF/GPKG/SHP). Clip locally to the approved envelope; do not import the entire Sudan extract into Unity.
2. **Satellite context and land-cover interpretation:** use openly licensed Sentinel-2 imagery where coverage and cloud conditions permit. Treat 10 m imagery as a mapping/reference layer, not as a source of exact building dimensions or a shippable satellite-texture atlas.
3. **Elevation:** obtain a suitable public DEM and retain its native resolution and vertical datum in the GIS source project. Do not infer road camber, potholes or small construction details from a coarse DEM; author those from mapped/field references.
4. **Historical regional cartography:** use the Nile Basin Atbara sub-basin remote-sensing and road-network maps as regional cross-checks, not as current parcel-level truth.
5. **Site verification:** reconcile OSM tags, business/facility records, satellite footprints and available official/company material. Store source URL, retrieval date, source licence, confidence, coordinates and verification note for each work site.

Primary references:
- Geofabrik Sudan OpenStreetMap extract: https://download.geofabrik.de/africa/sudan.html
- Nile Basin Atbara sub-basin remote-sensing map: https://nilebasin.org/sites/default/files/2023-09/SDN_FTP_Project_Implementation_Plan_0.pdf
- Nile Basin Atbara sub-basin road-network map: https://nilebasin.org/sites/default/files/2023-09/7_2_3_ENWM_CRA_SDN_Transboundary_Analysis.pdf
- Atbara/Ed-Damer study-area map with geographic extent: https://www.ijasm.org/administrator/components/com_jresearch/files/publications/IJASM_300_FINAL.pdf
- Sudan GIS data-source catalogue: https://www.technicalgis.com/data-sources/sudan/

### Data and runtime strategy for Android

- Keep the full GIS source data outside the runtime scene; convert only required clipped layers into optimized Unity assets.
- Split the region into streamed chunks using the existing WorldChunkCoordinates, WorldChunkCatalog and WorldChunkStreamer systems. The existing 256 m prototype chunk size is an internal starting point only; it is not an approved geographic scale.
- Use higher detail around the three towns, factories, quarries, loading yards and delivery sites. Use progressively lighter terrain/vegetation/building detail in the rural fringe.
- Keep roads, rail, river crossings and industrial access routes in their real relative positions. Where a real road is unmapped, mark it as a survey gap rather than silently generating a fictional public road.
- Do not create a Unity production catalog, terrain prefabs or bootstrap scene from unverified coordinates. Those are generated/connected in Unity and require a later explicit authoring and validation pass.

## Current repository implementation

The branch contains:
- WorldChunkCoordinates: world-position/chunk-coordinate conversion, including negative coordinates.
- WorldChunkCatalog: coordinate-to-prefab data.
- WorldChunkStreamer: truck-following chunk loading/unloading, hysteresis and a per-frame operation budget.
- WorldTerrainPrototypeGenerator: an Editor command that can generate a deterministic 5×5 terrain prototype and its catalog.
- WorldRegionCatalog: runtime region metadata, chunk membership, connection validation and chunk-streamer region-change events.

These are runtime foundations only. The repository does not yet contain the production Atbara–Ad-Damar–Abu Saffar GIS extract, authored real-world terrain chunks, a populated production chunk/region catalog, production roads, or a connected world bootstrap scene. Do not describe the real map as implemented until those assets exist and have been validated.

## Required production work

1. Acquire and clip the real geospatial source layers to the approved envelope.
2. Convert the rectangle to a verified connected-area polygon and produce a source-backed inventory of roads, settlements, buildings, industrial sites, quarries and loading/delivery candidates.
3. Resolve coordinate systems, vertical datum, source licences and a documented geographic-to-Unity transform.
4. Create the region catalog and chunk catalog in Unity, populate approved regions/chunks, and validate IDs, unique chunk membership and connections.
5. Generate and inspect terrain chunks, including seams, colliders, surface assignments, real road alignment and streaming behaviour.
6. Create the world bootstrap scene and connect the truck, chunk catalog, streamer, terrain and road network.
7. Validate loading/unloading, memory and frame time on the target Android device before increasing detail or active chunk radius.



## Owner requirement: true-to-place terrain and complete geographic naming

**Owner decision (2026-12-12):** The launch world must use the real landforms and the real expanded local names. A flat placeholder landscape with decorative hills is not acceptable as the production world.

### Terrain fidelity

- Build terrain from georeferenced elevation data, not from a flat plane or hand-invented generic hills.
- Use FABDEM V1-2 as the first bare-earth DEM candidate for the regional terrain because it removes estimated building/tree height bias from Copernicus GLO-30. Its native grid is approximately 30 m, so it captures broad valleys, wadis, ridges, escarpments and mountain forms but cannot reproduce every small pit, road ditch, embankment or quarry face. Its published licence is CC BY-NC-SA 4.0; **commercial-use permission must be resolved before shipping it in the game**.
- Cross-check the elevation surface against Copernicus DEM GLO-30 and available Sentinel imagery / authoritative topographic references. Copernicus GLO-30 is a digital surface model and can include buildings and vegetation; do not blindly treat it as bare earth.
- Preserve real drainage patterns and landform continuity: wadis remain depressions and channels, hills/ridges retain their real positions, slopes and relative heights, and known quarries retain their excavated footprints and benches when source imagery supports them.
- Do not exaggerate vertical relief or invent mountains to make the game look dramatic. Any visual enhancement must be measured, documented and must not change the real identity or relative geometry of the place.
- 30 m DEM is a regional foundation, not "100% ground truth". For high-detail locations (quarries, road cuts, embankments, settlement edges), use finer licensed elevation sources or carefully traced stereo/imagery/engineering references when available. If no finer source exists, preserve the known broad landform and mark fine-scale geometry as unresolved rather than fabricating it.
- Model river channels, seasonal drainage and floodplain lows from elevation + hydrography + imagery together. Do not infer a watercourse from a single dark satellite pixel.

### Full names and labels

- Preserve all available official and locally used names for towns, neighbourhoods, villages, localities, administrative units, wadis, hills, mountains, roads, bridges, railway features, industrial sites, quarries and named landmarks.
- Use OSM `name`, `name:ar`, `name:en`, `official_name`, `alt_name`, `short_name`, `loc_name`, `old_name`, `ref`, `place`, `boundary`, `highway`, `waterway` and related tags where present. Reconcile spelling variants instead of discarding them.
- For roads, preserve the road's mapped name/reference and road class; for streets inside towns, retain street names wherever mapped. Do not invent street names when none are recorded. Keep unnamed roads navigable and identify them as unnamed in source metadata.
- Keep Arabic and English labels separately where the source provides both. Do not machine-translate a proper local name and present it as official. Record transliteration/translation as an alternate label with its provenance.
- Every imported feature must retain source ID, source URL/dataset, retrieval date, licence, original tags, coordinates/geometry and confidence. Keep a provenance trail so a label can be corrected without losing its source.

### Source limitations and shipping gate

- FABDEM V1-2: approximately 30 m bare-earth terrain candidate; CC BY-NC-SA 4.0 is non-commercial/share-alike, so it is **not approved for commercial game redistribution** without a separate licence/permission. See University of Bristol dataset record and paper.
- Copernicus DEM GLO-30: approximately 30 m global DSM; access conditions and redistribution terms must be checked for the exact downloaded product before packaging.
- OpenStreetMap: use the Sudan extract for roads, named places, buildings, boundaries and feature tags; comply with ODbL attribution/share-alike obligations and review derivative database obligations before release.
- Sentinel imagery is a reference/interpretation source only unless its exact product licence and derivative-texture use are cleared.
- Never claim centimetre-level or 100% accuracy from 30 m elevation or incomplete map data. The target is maximum defensible fidelity to available real-world evidence, with source gaps explicitly tracked.

## Scale and realism

Do not select a world size or travel compression from prototype chunk dimensions. Preserve real relative distances and the real layout of settlements, roads and industrial sites. The 256 m chunk size is an internal prototype value, not a statement about final map scale or geographic accuracy.
