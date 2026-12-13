#!/usr/bin/env python3
"""Convert the local Atbara GIS handoff into Unity-friendly projected vector data and DEM metadata."""

from __future__ import annotations

import json
import re
import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
WORK = ROOT / "Temp" / "AtbaraGIS"
INPUT = WORK / "processed"
OUTPUT = WORK / "unity_import"
WORKING = WORK / "working"
GPKG = INPUT / "atbara_ad_damar_abu_saffar.gpkg"
DEM = INPUT / "atbara_ad_damar_abu_saffar_fabdem_v1-2.tif"
MANIFEST = INPUT / "acquisition_manifest.json"
LAUNCH_SCOPE = ROOT / "Assets" / "HeavyHaulers" / "World" / "Atbara" / "atbara_launch_area_scope.json"
ORIGIN_LAT = 17.735
ORIGIN_LON = 33.9


def tool(name: str) -> str:
    path = shutil.which(name)
    if not path:
        raise RuntimeError(f"Required GDAL tool not found: {name}")
    return path


def run(args: list[str]) -> str:
    print("+ " + " ".join(args), flush=True)
    try:
        result = subprocess.run(args, check=True, capture_output=True, text=True)
    except subprocess.CalledProcessError as error:
        if error.stdout:
            print(error.stdout, file=sys.stdout, flush=True)
        if error.stderr:
            print(error.stderr, file=sys.stderr, flush=True)
        raise
    if result.stderr:
        print(result.stderr, file=sys.stderr, flush=True)
    return result.stdout


def main() -> int:
    ogrinfo = tool("ogrinfo")
    ogr2ogr = tool("ogr2ogr")
    gdalinfo = tool("gdalinfo")
    gdallocationinfo = tool("gdallocationinfo")
    gdal_translate = tool("gdal_translate")
    gdalwarp = tool("gdalwarp")

    for path in (GPKG, DEM, MANIFEST):
        if not path.is_file():
            raise RuntimeError(f"Required imported GIS file is missing: {path}")

    source_manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
    if not LAUNCH_SCOPE.is_file():
        raise RuntimeError(f"Approved Atbara launch-scope configuration is missing: {LAUNCH_SCOPE}")
    launch_scope = json.loads(LAUNCH_SCOPE.read_text(encoding="utf-8"))
    if launch_scope.get("area_id") != "atbara_north_bank_mvp":
        raise RuntimeError("The Atbara launch-scope configuration has an unexpected area_id.")
    if launch_scope.get("approval", {}).get("status") != "approved_concept_pending_georeferenced_boundary":
        raise RuntimeError("The Atbara launch scope must remain explicitly marked as concept-approved until its boundary is digitized.")
    processing = launch_scope.get("processing", {})
    if any(processing.get(flag) is not False for flag in (
        "clip_vectors", "clip_dem", "allow_world_chunk_registration", "allow_launch_map_activation"
    )):
        raise RuntimeError("The conceptual Atbara scope cannot clip GIS data or activate/register a playable map.")
    OUTPUT.mkdir(parents=True, exist_ok=True)
    vector_dir = OUTPUT / "vectors"
    vector_dir.mkdir(parents=True, exist_ok=True)
    terrain_dir = OUTPUT / "terrain"
    terrain_dir.mkdir(parents=True, exist_ok=True)

    listing = run([ogrinfo, "-ro", "-q", str(GPKG)])
    layers = []
    for line in listing.splitlines():
        match = re.match(r"\s*\d+\s*:\s*(.+?)\s*(?:\(.*\))?\s*$", line)
        if match:
            name = match.group(1).strip()
            if name and name not in layers:
                layers.append(name)
    if not layers:
        raise RuntimeError("No vector layers were found in the Atbara GeoPackage.")

    exported = []
    for index, layer in enumerate(layers):
        safe_name = re.sub(r"[^A-Za-z0-9_-]+", "_", layer).strip("_") or f"layer_{index}"
        destination = vector_dir / f"{index:02d}_{safe_name}.geojson"
        run([
            ogr2ogr, "-f", "GeoJSON", str(destination), str(GPKG), layer,
            "-t_srs", "EPSG:4326", "-lco", "RFC7946=YES",
        ])
        exported.append({
            "source_layer": layer,
            "file": str(destination.relative_to(ROOT)).replace("\\", "/"),
            "coordinate_reference": "EPSG:4326",
        })

    raster_info = json.loads(run([gdalinfo, "-json", str(DEM)]))
    origin_sample = run([
        gdallocationinfo, "-valonly", "-wgs84", str(DEM),
        str(ORIGIN_LON), str(ORIGIN_LAT),
    ]).strip()
    try:
        origin_elevation = float(origin_sample.splitlines()[-1])
    except (ValueError, IndexError):
        raise RuntimeError(f"Could not sample DEM elevation at the documented origin: {origin_sample!r}")
    if not (origin_elevation == origin_elevation and abs(origin_elevation) != float("inf")):
        raise RuntimeError("DEM origin sample is not a finite elevation value.")

    # Project the DEM into metric UTM coordinates before creating Unity terrain data.
    # Keep this intermediate in the ignored working directory; it is not a publishable asset.
    WORKING.mkdir(parents=True, exist_ok=True)
    projected_dem = WORKING / "atbara_dem_utm36n.tif"
    run([
        gdalwarp, "-overwrite", "-t_srs", "EPSG:32636", "-r", "bilinear",
        "-dstnodata", "-9999", "-of", "GTiff", str(DEM), str(projected_dem),
    ])

    heightmap_raw = terrain_dir / "atbara_heightmap_float32.raw"
    run([
        gdal_translate, "-of", "ENVI", "-ot", "Float32",
        "-outsize", "2049", "2049", "-r", "bilinear",
        str(projected_dem), str(heightmap_raw),
    ])
    heightmap_info = json.loads(run([gdalinfo, "-stats", "-json", str(heightmap_raw)]))
    heightmap_transform = heightmap_info.get("geoTransform")
    heightmap_size = heightmap_info.get("size") or []
    if heightmap_transform is None or len(heightmap_transform) != 6 or len(heightmap_size) != 2:
        raise RuntimeError("Projected Unity heightmap is missing its dimensions or georeferencing transform.")
    heightmap_width, heightmap_height = heightmap_size
    heightmap_band = (heightmap_info.get("bands") or [{}])[0]
    heightmap_metadata = {
        "file": str(heightmap_raw.relative_to(ROOT)).replace("\\", "/"),
        "header_file": str(heightmap_raw.with_suffix(".hdr").relative_to(ROOT)).replace("\\", "/"),
        "width": heightmap_width,
        "height": heightmap_height,
        "geotransform": heightmap_transform,
        "coordinate_reference": "EPSG:32636",
        "bounds_utm_metres": {
            "min_easting": heightmap_transform[0],
            "max_easting": heightmap_transform[0] + heightmap_width * heightmap_transform[1],
            "max_northing": heightmap_transform[3],
            "min_northing": heightmap_transform[3] + heightmap_height * heightmap_transform[5],
        },
        "coordinate_system": heightmap_info.get("coordinateSystem", {}).get("wkt"),
        "minimum_elevation_metres": heightmap_band.get("minimum"),
        "maximum_elevation_metres": heightmap_band.get("maximum"),
        "no_data_value": heightmap_band.get("noDataValue", -9999),
        "sample_format": "IEEE Float32 little-endian ENVI",
        "resampling": "Bilinear; 2049 x 2049 samples",
        "vertical_datum": source_manifest.get("elevation", {}).get("vertical_datum", "EGM2008 (EPSG:3855)"),
    }

    result = {
        "region": source_manifest.get("region"),
        "coordinate_reference": {
            "source_vectors": "EPSG:4326",
            "runtime_horizontal": "EPSG:32636",
            "vertical_datum": source_manifest.get("elevation", {}).get("vertical_datum", "EGM2008 (EPSG:3855)"),
            "unity_axes": {"x": "UTM easting metres", "y": "elevation metres relative to origin", "z": "UTM northing metres"},
        },
        "origin": {
            "latitude": ORIGIN_LAT,
            "longitude": ORIGIN_LON,
            "elevation_metres": origin_elevation,
            "elevation_sampled_from": str(DEM.relative_to(ROOT)).replace("\\", "/"),
            "confirmation_required_before_production": True,
        },
        "elevation_raster": {
            "file": str(DEM.relative_to(ROOT)).replace("\\", "/"),
            "width": raster_info.get("size", [None, None])[0],
            "height": raster_info.get("size", [None, None])[1],
            "bands": len(raster_info.get("bands", [])),
            "coordinate_system": raster_info.get("coordinateSystem", {}).get("wkt"),
            "processing_note": "Source DEM retained unchanged; Unity-ready Float32 heightmap is reprojected to metric UTM zone 36N before export.",
        },
        "launch_area": {
            "area_id": launch_scope["area_id"],
            "display_name_ar": launch_scope.get("display_name_ar"),
            "display_name_en": launch_scope.get("display_name_en"),
            "approval_status": launch_scope["approval"]["status"],
            "southern_bank": launch_scope["approval"]["southern_bank"],
            "geometry_type": launch_scope["geographic_definition"]["geometry_type"],
            "coordinate_reference": launch_scope["geographic_definition"]["coordinate_reference"],
            "boundary_file": launch_scope["geographic_definition"].get("boundary_file"),
            "boundary_status": launch_scope["geographic_definition"]["boundary_status"],
            "vector_clip_applied": False,
            "terrain_clip_applied": False,
            "playable_world_activation_allowed": False,
            "note": "The north-bank launch scope is approved conceptually. The full acquisition coverage remains source/preparation data, not a playable boundary, until a connected georeferenced polygon is digitized and reviewed."
        },
        "unity_heightmap": heightmap_metadata,
        "vector_layers": exported,
        "attribution_file": str((INPUT / "ATTRIBUTION.txt").relative_to(ROOT)).replace("\\", "/"),
        "source_licences": {
            "OpenStreetMap": "ODbL 1.0",
            "FABDEM": "CC BY-NC-SA 4.0",
        },
    }
    output_manifest = OUTPUT / "unity_gis_manifest.json"
    output_manifest.write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"Unity GIS data prepared: {OUTPUT}", flush=True)
    print(f"Vector layers exported: {len(exported)}", flush=True)
    print("Atbara launch scope: north-bank concept approved; georeferenced clipping and world activation remain gated.", flush=True)
    print(f"DEM origin sample: {origin_elevation:.3f} metres (requires production confirmation)", flush=True)
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, RuntimeError, subprocess.CalledProcessError, json.JSONDecodeError) as error:
        print(f"Atbara Unity GIS conversion failed: {error}", file=sys.stderr)
        raise SystemExit(1)
