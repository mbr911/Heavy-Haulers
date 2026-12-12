# Atbara GIS — one-session Windows handoff

This is the single computer session needed to acquire the first real geographic source package for Heavy Haulers. It does not open Unity, build the game, or alter project scenes.

## What this session produces

The approved acquisition envelope is 33.65–34.15° E, 17.45–18.02° N, covering the connected Atbara–Ad-Damar–Abu Saffar region.

The launcher downloads and processes:
- The current public Geofabrik Sudan OSM PBF extract (about 200 MB at the time this guide was prepared). The original PBF retains source tags and IDs, including Arabic/English name tags when contributors have mapped them.
- The FABDEM V1-2 10° bundle N10E030-N20E040_FABDEM_V1-2.zip (1,764,421,046 bytes in the University of Bristol index). Only the four one-degree tiles intersecting the approved envelope are extracted.
- The OSM extract uses Osmium's smart strategy and completes multipolygon and route relations. Related boundary relations are retained, but are not force-completed: administrative boundaries can extend far beyond the acquisition area and expanding them can pull in very large regional or national geometries.
- Elevation tiles are mosaicked at their native grid and cropped without resampling or vertical exaggeration.

Final output:
Temp/AtbaraGIS/processed/AtbaraGIS_Handoff.zip

It contains the clipped OSM PBF, a GeoPackage conversion, the cropped FABDEM GeoTIFF, a provenance/checksum manifest with explicit WGS84-to-UTM 36N coordinate metadata and attribution text. Source downloads and intermediate files remain under Temp/AtbaraGIS; that directory is ignored by Git and must not be committed.

## Before starting

- Windows 10/11, 64-bit.
- At least 8 GB free disk space on the drive containing the repository; 10 GB free is recommended.
- Stable internet. The FABDEM archive alone is about 1.76 GB; allow a long download if the connection is slow.
- Do not run Unity during this data-acquisition session.

## One-time setup and run

1. Download the official Miniforge Windows x86_64 installer: https://github.com/conda-forge/miniforge/releases/latest/download/Miniforge3-Windows-x86_64.exe
2. Run it for Just Me, keep the default installation folder (%USERPROFILE%\miniforge3), and enable Start Menu shortcuts. Leave the option to add Miniforge to the global PATH disabled.
3. Download the repository branch ZIP: https://github.com/mbr911/Heavy-Haulers/archive/refs/heads/chatgpt-edits.zip
4. Extract the ZIP to a normal folder, for example C:\Heavy-Haulers. Do not extract it inside Unity's Assets folder.
5. Open the extracted Heavy-Haulers folder, then open Tools\GIS.
6. Double-click Run_Atbara_GIS_Acquisition.bat.

The launcher creates a dedicated Conda environment named heavyhaulers-gis with Python 3.12, GDAL and Osmium Tool, then runs the acquisition script. No manual command typing or QGIS installation is required for this first data package.

Keep the black window open. It prints each processing command and creates the handoff ZIP only after the data and manifest have been written.

## When it finishes

Upload Temp\AtbaraGIS\processed\AtbaraGIS_Handoff.zip in the Heavy Haulers conversation. Keep the original Temp\AtbaraGIS folder until I confirm the package has been received and its provenance has been reviewed.

If the download is interrupted, do not delete the Temp folder. Double-click the same BAT file again; the downloader resumes partial downloads where the source server supports HTTP range requests. If an error appears, send one screenshot of the black window and leave all downloaded files untouched.

## Important geographic limits

- The rectangle is a source-acquisition crop, not the final playable-world polygon.
- FABDEM is approximately 30 m and provides regional landforms: wadis, ridges, broad valleys and slopes. It cannot truthfully recreate small quarry benches, potholes, road camber or narrow drainage cuts.
- The OSM extract reflects mapped data, not guaranteed ground truth. Preserve source IDs, tags and provenance; mark missing names/features as unmapped instead of inventing them.
- The next GIS stage, after receiving this ZIP, is to inventory named places, roads, railways, waterways, land use, buildings and candidate industrial footprints, then derive the connected production polygon. Unity terrain authoring remains a later, separate step.

## Sources and data terms

- FABDEM V1-2 dataset and CC BY-NC-SA 4.0 licence: https://research-information.bris.ac.uk/en/datasets/fabdem-v1-2/
- FABDEM tile index: https://data.bris.ac.uk/datasets/s5hqmjcdj8yo2ibzi9b4ew3sn/
- Geofabrik Sudan OSM PBF: https://download.geofabrik.de/africa/sudan.html
- Osmium extract strategies: https://docs.osmcode.org/osmium/latest/osmium-extract.html
- GDAL OSM/PBF driver: https://gdal.org/en/stable/drivers/vector/osm.html
- Miniforge Windows installation: https://github.com/conda-forge/miniforge

FABDEM attribution and CC BY-NC-SA 4.0 terms are recorded in the output. OSM attribution and ODbL 1.0 are recorded in the output manifest and attribution file.


## Coordinate reference recorded in the manifest

The manifest records source EPSG:4326, runtime WGS 84 / UTM zone 36N (EPSG:32636), Unity X/easting, Y/elevation and Z/northing axes, and EGM2008 vertical datum. It also records a provisional acquisition-envelope centre at 17.735° N, 33.9° E. That point is only a recommended origin: the final Unity geographic-reference asset must use the chosen documented origin and sample its elevation from the cropped FABDEM raster. The manifest intentionally leaves origin elevation unset so the project never silently assumes sea level.
