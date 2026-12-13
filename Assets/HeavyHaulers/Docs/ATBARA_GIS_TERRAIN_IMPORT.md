# Atbara GIS terrain import

Branch: `chatgpt-edits`

## Current conversion output

The local conversion script `Tools/GIS/Run_Atbara_Unity_Conversion.bat` produces the Unity-ready data under the ignored local folder:

`Temp/AtbaraGIS/unity_import`

Expected payload:
- `unity_gis_manifest.json`
- `vectors/*.geojson` (five exported source layers)
- `terrain/atbara_heightmap_float32.raw`
- `terrain/atbara_heightmap_float32.hdr`

The DEM is reprojected to EPSG:32636 before heightmap export. The original source PBF, GeoPackage, DEM and acquisition archive remain local under `Temp/AtbaraGIS`; do not publish those source files.

## Publishing the converted payload

After conversion, run `Tools/GIS/Publish_Atbara_GIS_Output.bat` from the repository root on `chatgpt-edits`. The publisher copies and commits only the Unity-ready `unity_import` payload and `ATTRIBUTION.txt` into:

`Assets/HeavyHaulers/World/Atbara/GISData`

It must not stage `Temp/AtbaraGIS/processed`, source archives, PBF, GeoPackage or the original DEM.

## Creating the isolated Unity terrain asset

After the published files are present in the Unity project, open Unity and use:

`Heavy Haulers > World > Import Atbara GIS Terrain (Unplaced)`

The editor tool creates:
- `Assets/HeavyHaulers/World/Atbara/Generated/Atbara_TerrainData.asset`
- `Assets/HeavyHaulers/World/Atbara/Generated/Atbara_Terrain_Unplaced.prefab`

The importer:
- reads the Float32 little-endian ENVI samples and manifest metadata;
- requires a square Unity-compatible heightmap and EPSG:32636;
- aligns the terrain to the DEM pixel-centre coordinates;
- creates TerrainData and a Terrain prefab without placing it in a scene;
- refuses to overwrite existing generated assets.

The prefab is intentionally not registered in `WorldChunkCatalog` and is not a playable map. The owner has approved the **conceptual Atbara north-bank urban scope** for the first release; the south bank is excluded from launch gameplay and retained for future expansion.

The approval is recorded in:
`Assets/HeavyHaulers/World/Atbara/atbara_launch_area_scope.json`

This is a scope decision, not a georeferenced polygon. The supplied satellite screenshot has no usable scale or coordinate grid, so its yellow concept outline must not be converted into guessed coordinates. The exact north-bank shoreline and the northern/eastern/western urban limits still need to be digitized against the source GIS data. Until that polygon exists and is reviewed:
- keep vector and DEM clipping disabled;
- treat the full acquisition rectangle as source/preparation coverage only;
- do not register chunks or activate the launch map.

The GIS conversion script now carries the approved scope and its pending-boundary/activation gates into the generated manifest. Roads and feature points/areas are not yet converted into runtime road meshes or gameplay sites.

## Origin elevation gate

The conversion sampled the configured origin (17.735 N, 33.9 E) at 370.470 metres from the selected FABDEM raster. This is a source sample, not owner-approved production calibration. Keep `originElevationConfirmedFromSource` false until the owner explicitly confirms that datum and origin. Do not activate or place the terrain as the launch world before that confirmation.

## Verification policy

Do not run Unity, tests, builds, validators or device checks without the owner's explicit authorization. The importer is authored but has not been executed in Unity.


## North-bank boundary evidence preparation

The approved conceptual scope is recorded in `Assets/HeavyHaulers/World/Atbara/atbara_launch_area_scope.json`. To prepare the exact georeferenced boundary without guessing from the unscaled screenshot, run this diagnostic on the PC after the repository and published GIS payload are available:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/GIS/Analyze-AtbaraLaunchBoundary.ps1
```

The Windows PowerShell tool reads the published `vectors/03_multipolygons.geojson` and `vectors/01_lines.geojson` and writes local, ignored review files under `Temp/AtbaraGIS/analysis`. A Python implementation is also available for machines with Python installed: `python Tools/GIS/analyze_atbara_launch_boundary.py`.

- `atbara_launch_boundary_analysis.json`: counts of river polygons, administrative/settlement polygons, land-use categories, highway classes, and non-road line classes.
- `atbara_river_polygon_candidates.geojson`: candidate water/river polygons with source IDs and WGS84 bounds.
- `atbara_admin_settlement_candidates.geojson`: candidate administrative and settlement polygons with source IDs and WGS84 bounds.

This is evidence gathering only. It does not select a riverbank, construct the final north-bank polygon, clip vectors or terrain, register chunks, or activate the map. Inspect candidate geometries against the approved screenshot and source data before setting `boundary_file` and enabling any clipping.
