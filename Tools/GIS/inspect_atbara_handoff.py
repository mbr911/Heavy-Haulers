#!/usr/bin/env python3
"""Inspect the Atbara GIS handoff without modifying its source archive."""

from __future__ import annotations

import json
import sys
import zipfile
from datetime import datetime, timezone
from pathlib import Path

from osgeo import gdal, ogr, osr

ROOT = Path(__file__).resolve().parents[2]
ARCHIVE = ROOT / "Temp" / "AtbaraGIS" / "processed" / "AtbaraGIS_Handoff.zip"
OUTPUT = ROOT / "Temp" / "AtbaraGIS" / "processed" / "handoff_inventory.json"
EXPECTED = {
    "atbara_ad_damar_abu_saffar_smart.osm.pbf",
    "atbara_ad_damar_abu_saffar.gpkg",
    "atbara_ad_damar_abu_saffar_fabdem_v1-2.tif",
    "acquisition_manifest.json",
    "ATTRIBUTION.txt",
}


def inspect_geopackage(path: Path) -> dict:
    dataset = ogr.Open(str(path), 0)
    if dataset is None:
        raise RuntimeError("GDAL could not open the GeoPackage.")
    layers = []
    for index in range(dataset.GetLayerCount()):
        layer = dataset.GetLayerByIndex(index)
        definition = layer.GetLayerDefn()
        extent = layer.GetExtent(force=1)
        layers.append({
            "name": layer.GetName(),
            "geometry_type": ogr.GeometryTypeToName(definition.GetGeomType()),
            "feature_count": layer.GetFeatureCount(force=1),
            "extent_wgs84": list(extent) if extent else None,
            "fields": [
                {
                    "name": definition.GetFieldDefn(field_index).GetName(),
                    "type": definition.GetFieldDefn(field_index).GetFieldTypeName(),
                }
                for field_index in range(definition.GetFieldCount())
            ],
        })
    dataset = None
    return {"layer_count": len(layers), "layers": layers}


def inspect_dem(path: Path, manifest: dict) -> dict:
    dataset = gdal.Open(str(path), gdal.GA_ReadOnly)
    if dataset is None:
        raise RuntimeError("GDAL could not open the FABDEM GeoTIFF.")
    band = dataset.GetRasterBand(1)
    minimum, maximum, mean, standard_deviation = band.ComputeStatistics(False)
    transform = dataset.GetGeoTransform()
    projection = osr.SpatialReference()
    projection.ImportFromWkt(dataset.GetProjection())
    origin = manifest["coordinate_reference"]["recommended_origin_wgs84"]
    source_srs = osr.SpatialReference()
    source_srs.ImportFromEPSG(4326)
    transform_srs = osr.CoordinateTransformation(source_srs, projection)
    origin_x, origin_y, _ = transform_srs.TransformPoint(
        origin["longitude"], origin["latitude"]
    )
    if abs(transform[2]) > 1e-12 or abs(transform[4]) > 1e-12:
        raise RuntimeError("Rotated DEM grids are not supported by this origin sampler.")
    if transform[1] == 0 or transform[5] == 0:
        raise RuntimeError("The DEM geotransform has an invalid pixel size.")
    sample_x = int((origin_x - transform[0]) / transform[1])
    sample_y = int((origin_y - transform[3]) / transform[5])
    if not (0 <= sample_x < dataset.RasterXSize and 0 <= sample_y < dataset.RasterYSize):
        raise RuntimeError("The provisional geographic origin falls outside the DEM.")
    sample = band.ReadAsArray(sample_x, sample_y, 1, 1)
    elevation = float(sample[0][0])
    nodata = band.GetNoDataValue()
    if nodata is not None and elevation == nodata:
        raise RuntimeError("The provisional origin samples a DEM NoData cell.")
    result = {
        "width": dataset.RasterXSize,
        "height": dataset.RasterYSize,
        "band_count": dataset.RasterCount,
        "data_type": gdal.GetDataTypeName(band.DataType),
        "projection": projection.GetAuthorityCode(None),
        "geotransform": list(transform),
        "statistics": {
            "minimum_metres": minimum,
            "maximum_metres": maximum,
            "mean_metres": mean,
            "standard_deviation_metres": standard_deviation,
            "nodata": nodata,
        },
        "provisional_origin_sample": {
            "latitude": origin["latitude"],
            "longitude": origin["longitude"],
            "pixel_x": sample_x,
            "pixel_y": sample_y,
            "elevation_metres": elevation,
            "status": "sampled_from_supplied_DEM_not_yet_production_origin",
        },
    }
    dataset = None
    return result


def main() -> int:
    if not ARCHIVE.is_file():
        raise FileNotFoundError(f"GIS handoff archive was not found: {ARCHIVE}")
    with zipfile.ZipFile(ARCHIVE) as archive:
        names = {Path(name).name for name in archive.namelist() if not name.endswith("/")}
        missing = sorted(EXPECTED - names)
        if missing:
            raise RuntimeError("Handoff is missing required files: " + ", ".join(missing))
        bad_member = archive.testzip()
        if bad_member:
            raise RuntimeError(f"ZIP integrity check failed at: {bad_member}")
        manifest = json.loads(archive.read("acquisition_manifest.json").decode("utf-8"))
        OUTPUT.parent.mkdir(parents=True, exist_ok=True)
        extraction = OUTPUT.parent / "_handoff_inspection"
        extraction.mkdir(parents=True, exist_ok=True)
        for name in EXPECTED:
            target = extraction / name
            if not target.exists():
                with archive.open(name) as source, target.open("wb") as destination:
                    while block := source.read(8 * 1024 * 1024):
                        destination.write(block)

    gpkg = extraction / "atbara_ad_damar_abu_saffar.gpkg"
    dem = extraction / "atbara_ad_damar_abu_saffar_fabdem_v1-2.tif"
    report = {
        "created_utc": datetime.now(timezone.utc).isoformat(),
        "archive": str(ARCHIVE.relative_to(ROOT)),
        "archive_size_bytes": ARCHIVE.stat().st_size,
        "archive_integrity": "passed",
        "members": sorted(names),
        "manifest_region": manifest.get("region"),
        "coordinate_reference": manifest.get("coordinate_reference"),
        "geopackage": inspect_geopackage(gpkg),
        "elevation": inspect_dem(dem, manifest),
        "next_stage": (
            "Review OSM layer coverage and DEM origin sample before deriving "
            "the connected playable polygon and Unity terrain tiles."
        ),
    }
    OUTPUT.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"Atbara handoff inspection complete: {OUTPUT}", flush=True)
    print(f"Archive size: {report['archive_size_bytes']:,} bytes", flush=True)
    print(f"GeoPackage layers: {report['geopackage']['layer_count']}", flush=True)
    print(
        "Sampled provisional-origin elevation: "
        f"{report['elevation']['provisional_origin_sample']['elevation_metres']:.2f} m",
        flush=True,
    )
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, RuntimeError, ValueError, KeyError, zipfile.BadZipFile) as error:
        print(f"Atbara handoff inspection failed: {error}", file=sys.stderr)
        raise SystemExit(1)
