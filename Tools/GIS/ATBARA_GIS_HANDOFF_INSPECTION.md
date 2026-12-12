# Atbara GIS handoff inspection

The 20.1 MB handoff archive is not assumed to be complete merely because it exists. This inspection step checks the ZIP member list and CRC integrity, reads the acquisition manifest, inventories every GeoPackage layer and its schema/count/extent, and samples FABDEM at the provisional geographic origin.

## Run

1. Keep `AtbaraGIS_Handoff.zip` at `Temp/AtbaraGIS/processed/AtbaraGIS_Handoff.zip`.
2. Double-click `Tools/GIS/Inspect_Atbara_GIS_Handoff.bat`.
3. The report is written to `Temp/AtbaraGIS/processed/handoff_inventory.json`.

The launcher reuses the existing `heavyhaulers-gis` Conda environment created by the acquisition step. It does not download data, modify the source ZIP, create Unity assets, or run Unity.

## Why this comes before Unity import

The archive size alone cannot establish whether OSM layers, named features, road geometry and elevation are all present. The report records actual layer names, feature counts, fields, extents, raster dimensions/statistics and the DEM-derived provisional-origin elevation. The origin sample is evidence only; the final production origin still depends on the connected playable polygon review.

The extracted inspection copies and JSON report remain under the Git-ignored `Temp/AtbaraGIS` directory and must not be committed.
