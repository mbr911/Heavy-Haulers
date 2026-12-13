# Heavy Haulers — Atbara GIS interruption checkpoint

Last updated: 2026-12-13
Repository: https://github.com/mbr911/Heavy-Haulers
Working branch: `chatgpt-edits`

## Exact stop point on 2026-12-12

The owner successfully completed the local GIS handoff extraction and the Unity-preparation conversion on the Windows PC. The PC then lost power before the GIS publication completed.

Confirmed local handoff outputs under `Temp/AtbaraGIS/processed`:
- `atbara_ad_damar_abu_saffar_smart.osm.pbf`
- `atbara_ad_damar_abu_saffar.gpkg`
- `atbara_ad_damar_abu_saffar_fabdem_v1-2.tif`
- `acquisition_manifest.json`
- `ATTRIBUTION.txt`

Expected conversion output under `Temp/AtbaraGIS/unity_import`:
- `unity_gis_manifest.json`
- `vectors/` containing exported GeoJSON layers
- `terrain/` containing the Unity-ready Float32 heightmap and header

The user confirmed the conversion batch completed. The exact vector layer count and output sizes were not captured. Local file survival after the PC power loss is unknown and must be checked on that PC.

## GIS scripts and their actual roles

- `Tools/GIS/prepare_atbara_region.py`: actual GIS acquisition/preparation script. Without `--handoff-zip`, it downloads the Geofabrik Sudan OSM PBF and FABDEM bundle, clips/processes them, and creates `Temp/AtbaraGIS/processed/AtbaraGIS_Handoff.zip`. With `--handoff-zip`, it imports an existing ZIP into `processed` without downloading.
- `Tools/GIS/convert_atbara_for_unity.py`: reads the processed GeoPackage and DEM, exports GeoJSON vector layers, samples the documented origin elevation, and creates the Unity-ready Float32 heightmap plus `unity_gis_manifest.json` under `Temp/AtbaraGIS/unity_import`. It does not create Unity Terrain assets or road meshes.
- `Tools/GIS/Run_Atbara_GIS_Acquisition.bat`: despite its name, the current version opens a file picker and imports an existing handoff ZIP using Miniforge Python. It does not download source data.
- `Tools/GIS/Run_Atbara_Unity_Conversion.bat`: activates the existing `heavyhaulers-gis` Conda environment and runs the conversion script.
- `Tools/GIS/Publish_Atbara_GIS_Output.bat` and `.ps1`: publish the already prepared `processed` and `unity_import` outputs to the Unity project tree and push a GIS-only commit.

## Publication status — NOT UPLOADED

The first publisher script stopped because the local working tree had unrelated changes. It reported:
`Your working tree has other changes. Commit or stash them before publishing GIS data. Nothing was changed.`

Commit `24e3392e5cc7351e669a184410a11c8bd79231da` revised the publisher to use a temporary isolated Git index, preserving unrelated staged/unstaged edits.

A live GitHub check confirmed the GIS payload was not present at the time: the expected GISData manifest, attribution and conversion manifest returned 404. Treat the payload as NOT published until the next successful push and remote verification.

## Follow-up audit and correction on 2026-12-13

A comparison of the branch against commit `24e3392e5cc7351e669a184410a11c8bd79231da` showed many unrelated project changes after the GIS publisher fix. Among the GIS scripts, `convert_atbara_for_unity.py` had subsequent edits; the acquisition script and publisher had no later changes before this correction. The publisher's isolated Git index stages only the GISData directory, so unrelated gameplay, truck, HUD, UI and asset commits are not swept into the GIS commit.

A critical destination-path typo was found in the publisher: it used `Assets/Heavy-Haulers` (hyphen), while the actual Unity project root and Atbara scaffolder use `Assets/HeavyHaulers` (no hyphen). This was corrected in commit:
- `004c7ff29afc2365300bb095d3c832b7a2e9a4e0`

The corrected destination is:
`Assets/HeavyHaulers/World/Atbara/GISData`

The publisher now:
- verifies the real Unity asset root exists;
- requires the `chatgpt-edits` branch and both local Temp output folders;
- requires Git LFS;
- resumes an interrupted local copy by keeping identical files and copying only missing files;
- stops without overwriting any conflicting existing file;
- uses a temporary isolated Git index and pushes only the GISData folder as a separate commit;
- does not checkout, stash, reset, or stage unrelated working-tree changes.

The publisher has NOT been run after this correction. No local data was accessed by the cloud review, and no GIS payload has been uploaded by this correction commit.

## Next time the PC is available

1. Open the actual Heavy-Haulers Git working copy on branch `chatgpt-edits`.
2. Fetch/Pull the latest branch so commit `004c7ff29afc2365300bb095d3c832b7a2e9a4e0` and the corrected publisher are present.
3. Confirm `Temp/AtbaraGIS/processed` and `Temp/AtbaraGIS/unity_import` still exist and contain the completed outputs. Do not rerun acquisition or conversion if the outputs are intact.
4. Run `Tools/GIS/Publish_Atbara_GIS_Output.bat`.
5. Confirm the terminal prints `SUCCESS: Atbara GIS data committed and pushed to origin/chatgpt-edits.`
6. Verify `Assets/HeavyHaulers/World/Atbara/GISData` and its manifests appear in GitHub before proceeding to Unity import.

If the publisher reports a conflicting existing file, stop and inspect it; do not delete the folder or overwrite it blindly. If a push fails after the local copy is prepared, resolve the reported network/LFS issue and rerun the same BAT; identical files are now accepted safely.

## Unity/GIS integration status

Existing project support already present:
- `WorldGeographicProjection.cs`: WGS84 to UTM projection and local Unity coordinates.
- `WorldGeographicReference.cs`: UTM zone 36N, origin 17.735 N / 33.9 E, source-confirmed elevation gate.
- `WorldMapFeatureCatalog.cs`: feature catalog data model.
- `AtbaraWorldAssetScaffolder.cs`: creates empty Atbara world asset shells under `Assets/HeavyHaulers/World/Atbara` only.
- `Tools/GIS/convert_atbara_for_unity.py`: exports GeoPackage layers and DEM preparation data; it does not create Unity Terrain, road meshes, or a playable map.

No actual Atbara terrain, road meshes, feature assets, or playable map have been generated/imported yet. No Unity Editor, build, device check, or tests were run as part of this audit.

## Constraints

- Do not run tests, builds, Unity, validations, or device checks unless explicitly authorized.
- Do not edit package manifests, lockfiles, or ProjectSettings manually.
- Do not alter truck physics, gearbox, brakes, suspension, or truck identities unless explicitly requested.
- Preserve existing systems; extend them.
- Keep the Atbara launch map offline-capable, with source attribution/licence retained.

## Critical publication-size correction — 2026-12-13

The original publisher copied the entire `processed` directory into the Unity project and used Git LFS. That would include large source/intermediate files such as the FABDEM archive, source DEM, PBF, GeoPackage and handoff ZIP. This is not the agreed delivery policy and must not be used.

The corrected publisher now follows a strict split:

- Keep the complete local working set at `Temp/AtbaraGIS` (including `source`, `processed`, and `unity_import`). The repository already ignores `Temp/`, so these files are not committed.
- Publish only `Temp/AtbaraGIS/unity_import` into `Assets/HeavyHaulers/World/Atbara/GISData/unity_import`, plus the small `ATTRIBUTION.txt` file.
- Never copy or stage `processed`, the handoff ZIP, PBF, GeoPackage, original FABDEM raster, or the original 1.76 GB FABDEM bundle.
- The publisher rejects any Unity-ready output file at or above 95 MB and stages only the exact `unity_import` and `ATTRIBUTION.txt` paths in its isolated Git index. Git LFS is not required for this publication.
- The project `.gitignore` additionally excludes any old local `GISData/source` and `GISData/processed` folders, as a second safety barrier.

The local source package is retained for provenance and future regeneration; it is not part of the GitHub payload. Do not delete it.

### Corrected next action

Place the full `AtbaraGIS` folder under the repository's ignored `Temp` directory. Do not move any of its internal folders out, rename them, or delete the large archive. Pull the latest `chatgpt-edits` changes before running the publisher. Verify the publisher reports that only Unity conversion files were uploaded.


## Metric heightmap export correction — 2026-12-13

- After the first successful GIS publication, the committed Unity heightmap manifest was reviewed for the next terrain-integration step. It showed the raw heightmap was still georeferenced in EPSG:4326 degrees, even though the runtime world uses UTM metres (EPSG:32636). The original source DEM remains geographic and is retained unchanged.
- Updated `Tools/GIS/convert_atbara_for_unity.py` to require `gdalwarp`, reproject the DEM to EPSG:32636 in the ignored `Temp/AtbaraGIS/working` directory, then export the Float32 ENVI heightmap from that metric raster. The manifest now records the projected transform, UTM bounds, no-data value and computed elevation statistics.
- This is a source-code correction only. The currently published heightmap remains the earlier geographic-coordinate export until the owner pulls the latest branch, reruns `Run_Atbara_Unity_Conversion.bat`, and republishes the Unity conversion output.
- Do not import the earlier heightmap as Unity Terrain: its horizontal georeferencing is in degrees, not metres. Do not treat the 17.735 N / 33.9 E origin elevation sample as production-confirmed; the explicit confirmation gate remains in place.
- The next terrain-authoring step still needs a connected playable-area boundary and chunk strategy. The full acquisition bounding rectangle is not itself an approved playable polygon. No Unity, build, test, validator or device operation was run.


## Owner-approved Atbara launch scope — 2026-12-13

The owner approved the conceptual first-release scope shown on the supplied Google Maps satellite screenshot:

- Launch gameplay is limited to Atbara's north-bank urban area.
- The River Nile north bank is the conceptual southern edge.
- The south bank is excluded from launch gameplay but its source GIS data is retained for future expansion.
- The north/east/west limits follow the connected north-bank urban footprint and required approach roads; they must be digitized from georeferenced GIS sources, not guessed from the unscaled screenshot.

Implementation:
- Scope configuration: `Assets/HeavyHaulers/World/Atbara/atbara_launch_area_scope.json`.
- `Tools/GIS/convert_atbara_for_unity.py` now reads this configuration and writes the approved scope, pending-boundary state, and activation gates into the generated Unity GIS manifest.
- Vector clipping, DEM clipping, chunk registration, and launch-map activation remain explicitly disabled until a connected georeferenced polygon is digitized and reviewed.
- The full acquisition rectangle remains preparation/source coverage only; it is not the playable area.
- No Unity Editor, tests, build, validator, or device operation was run.


## North-bank boundary analysis tooling — 2026-12-13

After the owner approved the conceptual north-bank launch scope, a diagnostic-only tool was added:

- `Tools/GIS/analyze_atbara_launch_boundary.py`
- It reads the published multipolygon and line GeoJSON layers.
- It extracts candidate river/water polygons and administrative/settlement polygons with source IDs and WGS84 bounds.
- It counts land-use categories and separates `highway` features from railway, power, waterway and other non-road line features.
- It writes review artifacts only under ignored `Temp/AtbaraGIS/analysis`.

Run on the PC when the repository and GIS payload are available:

```powershell
python Tools/GIS/analyze_atbara_launch_boundary.py
```

Expected local outputs:
- `atbara_launch_boundary_analysis.json`
- `atbara_river_polygon_candidates.geojson`
- `atbara_admin_settlement_candidates.geojson`

This tool has **not** been run. No candidate has been accepted as the final boundary. No GIS clipping, terrain placement, chunk registration, Unity operation, test, build, or device check was performed. The next engineering step is to inspect the generated candidates against the owner-approved north-bank scope, then create and review a connected georeferenced polygon before enabling clipping.


## Windows without Python — PowerShell boundary analysis alternative — 2026-12-13

The user attempted `python Tools/GIS/analyze_atbara_launch_boundary.py` and `py --version`; neither Python nor the Python launcher is available in the current PowerShell environment.

A native Windows PowerShell alternative was added:
- `Tools/GIS/Analyze-AtbaraLaunchBoundary.ps1`
- Run from the repository root:
  `powershell -NoProfile -ExecutionPolicy Bypass -File Tools/GIS/Analyze-AtbaraLaunchBoundary.ps1`
- It writes the same three diagnostic review artifacts under `Temp/AtbaraGIS/analysis`.
- It reads the GeoJSON layers with PowerShell's built-in JSON support; allow time and memory for the large multipolygon and line layers.

No Python installation is required for this alternative. The original Python analyzer remains available. The PowerShell tool has not been run on the user's PC; no output counts or candidate geometry have been verified yet. It remains diagnostic only and does not approve a boundary, clip data, or activate the map.
