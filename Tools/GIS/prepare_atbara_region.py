#!/usr/bin/env python3
"""Acquire and clip the approved Atbara–Ad-Damar–Abu Saffar GIS source package.

The script downloads source data into Unity's ignored Temp directory. It does not
modify Unity scenes, generate terrain assets, or upload source datasets to Git.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import re
import shutil
import subprocess
import sys
import urllib.request
import zipfile
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
WORK = ROOT / "Temp" / "AtbaraGIS"
SOURCE = WORK / "source"
OUTPUT = WORK / "processed"

BOUNDS = {
    "west": 33.65,
    "south": 17.45,
    "east": 34.15,
    "north": 18.02,
}
OSM_URL = "https://download.geofabrik.de/africa/sudan-latest.osm.pbf"
OSM_MD5_URL = OSM_URL + ".md5"
FABDEM_URL = (
    "https://data.bris.ac.uk/datasets/s5hqmjcdj8yo2ibzi9b4ew3sn/"
    "N10E030-N20E040_FABDEM_V1-2.zip"
)
FABDEM_MEMBERS = [
    "N17E033_FABDEM_V1-2.tif",
    "N17E034_FABDEM_V1-2.tif",
    "N18E033_FABDEM_V1-2.tif",
    "N18E034_FABDEM_V1-2.tif",
]


def require_tool(name: str) -> str:
    executable = shutil.which(name)
    if not executable:
        raise RuntimeError(
            f"Required tool '{name}' was not found. Install osmium-tool and GDAL."
        )
    return executable


def download(url: str, destination: Path) -> None:
    destination.parent.mkdir(parents=True, exist_ok=True)
    partial = destination.with_suffix(destination.suffix + ".part")
    offset = partial.stat().st_size if partial.exists() else 0
    headers = {"User-Agent": "HeavyHaulers-GIS-acquisition/1.0"}
    if offset:
        headers["Range"] = f"bytes={offset}-"
    request = urllib.request.Request(url, headers=headers)
    with urllib.request.urlopen(request, timeout=90) as response:
        if offset and response.status != 206:
            offset = 0
            partial.unlink(missing_ok=True)
        mode = "ab" if offset else "wb"
        with partial.open(mode) as output:
            shutil.copyfileobj(response, output, length=1024 * 1024)
    partial.replace(destination)


def sha256_file(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as source_file:
        for block in iter(lambda: source_file.read(8 * 1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def md5_file(path: Path) -> str:
    digest = hashlib.md5()
    with path.open("rb") as source_file:
        for block in iter(lambda: source_file.read(8 * 1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def fetch_osm_checksum() -> str | None:
    try:
        with urllib.request.urlopen(OSM_MD5_URL, timeout=30) as response:
            content = response.read().decode("ascii", errors="replace")
        match = re.search(r"([0-9a-fA-F]{32})", content)
        return match.group(1).lower() if match else None
    except Exception:
        return None


def run(command: list[str]) -> None:
    display = " ".join(command)
    print("+", display, flush=True)
    if sys.platform == "win32" and command[0].lower().endswith("osmium.exe"):
        # Keep argv[0] independent from the absolute executable path on Windows.
        subprocess.run(
            [Path(command[0]).stem, *command[1:]],
            executable=command[0],
            check=True,
        )
        return
    subprocess.run(command, check=True)


def import_existing_handoff(handoff_zip: Path) -> int:
    """Import an already-prepared handoff archive without downloading source data."""
    required = {
        "atbara_ad_damar_abu_saffar_smart.osm.pbf",
        "atbara_ad_damar_abu_saffar.gpkg",
        "atbara_ad_damar_abu_saffar_fabdem_v1-2.tif",
        "acquisition_manifest.json",
        "ATTRIBUTION.txt",
    }
    if not handoff_zip.is_file():
        raise RuntimeError(f"Selected handoff archive does not exist: {handoff_zip}")

    OUTPUT.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(handoff_zip) as archive:
        available = {Path(name).name: name for name in archive.namelist() if not name.endswith("/")}
        missing = sorted(required - available.keys())
        if missing:
            raise RuntimeError(
                "Selected ZIP is not a complete AtbaraGIS handoff. Missing: "
                + ", ".join(missing)
            )
        for filename in sorted(required):
            source_name = available[filename]
            target = OUTPUT / filename
            with archive.open(source_name) as source_file, target.open("wb") as target_file:
                shutil.copyfileobj(source_file, target_file, length=8 * 1024 * 1024)

    manifest_path = OUTPUT / "acquisition_manifest.json"
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    if manifest.get("region") != "Atbara–Ad-Damar–Abu Saffar, River Nile State, Sudan":
        raise RuntimeError("The selected archive manifest is not for the approved Atbara region.")

    print(f"Imported existing local GIS package: {handoff_zip}", flush=True)
    print(f"Prepared files are in: {OUTPUT}", flush=True)
    print("No source downloads were performed.", flush=True)
    return 0


def main() -> int:
    parser = argparse.ArgumentParser(description="Prepare or import the Atbara GIS package.")
    parser.add_argument(
        "--handoff-zip",
        type=Path,
        help="Import an existing AtbaraGIS_Handoff.zip without downloading GIS data.",
    )
    args = parser.parse_args()
    if args.handoff_zip:
        return import_existing_handoff(args.handoff_zip)

    osmium = require_tool("osmium")
    ogr2ogr = require_tool("ogr2ogr")
    gdalbuildvrt = require_tool("gdalbuildvrt")
    gdal_translate = require_tool("gdal_translate")

    SOURCE.mkdir(parents=True, exist_ok=True)
    OUTPUT.mkdir(parents=True, exist_ok=True)
    free_bytes = shutil.disk_usage(WORK).free
    if free_bytes < 8 * 1024 ** 3:
        raise RuntimeError(
            f"At least 8 GB of free disk space is required; found {free_bytes / 1024 ** 3:.1f} GB."
        )

    osm_source = SOURCE / "sudan-latest.osm.pbf"
    osm_clipped = OUTPUT / "atbara_ad_damar_abu_saffar_smart.osm.pbf"
    osm_gpkg = OUTPUT / "atbara_ad_damar_abu_saffar.gpkg"
    fabdem_zip = SOURCE / "N10E030-N20E040_FABDEM_V1-2.zip"
    tile_dir = SOURCE / "fabdem_tiles"
    vrt = OUTPUT / "fabdem_four_tile_mosaic.vrt"
    dem_output = OUTPUT / "atbara_ad_damar_abu_saffar_fabdem_v1-2.tif"

    if not osm_source.exists():
        print("Downloading public Geofabrik Sudan PBF…", flush=True)
        download(OSM_URL, osm_source)
    expected_md5 = fetch_osm_checksum()
    actual_md5 = md5_file(osm_source)
    if expected_md5 and actual_md5 != expected_md5:
        raise RuntimeError(
            f"Geofabrik MD5 mismatch: expected {expected_md5}, received {actual_md5}"
        )

    if not osm_clipped.exists():
        bbox = (
            f"{BOUNDS['west']},{BOUNDS['south']},"
            f"{BOUNDS['east']},{BOUNDS['north']}"
        )
        run([
            osmium, "extract", "--bbox", bbox, "--strategy", "smart",
            "--option", "types=multipolygon,route", "--set-bounds",
            "--output", str(osm_clipped), str(osm_source),
        ])
    if not osm_gpkg.exists():
        run([
            ogr2ogr, "-f", "GPKG", str(osm_gpkg), str(osm_clipped),
            "-clipsrc", str(BOUNDS["west"]), str(BOUNDS["south"]),
            str(BOUNDS["east"]), str(BOUNDS["north"]),
            "-nlt", "PROMOTE_TO_MULTI",
        ])

    if not fabdem_zip.exists():
        print("Downloading FABDEM 10° bundle (about 1.76 GB)…", flush=True)
        download(FABDEM_URL, fabdem_zip)

    tile_dir.mkdir(parents=True, exist_ok=True)
    extracted_tiles: list[Path] = []
    with zipfile.ZipFile(fabdem_zip) as archive:
        available = {Path(name).name: name for name in archive.namelist()}
        for member in FABDEM_MEMBERS:
            if member not in available:
                raise RuntimeError(f"Required FABDEM tile is absent from bundle: {member}")
            target = tile_dir / member
            if not target.exists():
                with archive.open(available[member]) as source_file, target.open("wb") as target_file:
                    shutil.copyfileobj(source_file, target_file, length=8 * 1024 * 1024)
            extracted_tiles.append(target)

    if not vrt.exists():
        run([gdalbuildvrt, "-overwrite", str(vrt), *map(str, extracted_tiles)])
    if not dem_output.exists():
        run([
            gdal_translate, "-projwin",
            str(BOUNDS["west"]), str(BOUNDS["north"]),
            str(BOUNDS["east"]), str(BOUNDS["south"]),
            "-co", "TILED=YES", "-co", "COMPRESS=DEFLATE",
            "-co", "BIGTIFF=IF_SAFER", str(vrt), str(dem_output),
        ])

    manifest = {
        "created_utc": datetime.now(timezone.utc).isoformat(),
        "region": "Atbara–Ad-Damar–Abu Saffar, River Nile State, Sudan",
        "acquisition_bounds_wgs84": BOUNDS,
        "bounds_are_final_playable_polygon": False,
        "coordinate_reference": {
            "source_horizontal_crs": "EPSG:4326",
            "runtime_horizontal_crs": "EPSG:32636",
            "runtime_projection": "WGS 84 / UTM zone 36N",
            "utm_zone": 36,
            "hemisphere": "north",
            "unity_axis_mapping": {
                "x": "projected easting metres",
                "y": "elevation metres relative to the production origin",
                "z": "projected northing metres",
            },
            "recommended_origin_wgs84": {
                "latitude": 17.735,
                "longitude": 33.9,
                "status": "provisional acquisition-envelope centre; replace only if the final connected playable polygon requires a better documented origin",
            },
            "origin_elevation_metres": None,
            "origin_elevation_status": "must be sampled from the cropped FABDEM raster at the selected origin during GIS import; do not assume zero elevation",
            "vertical_datum": "EGM2008 (EPSG:3855)",
        },
        "osm": {
            "source": OSM_URL,
            "source_license": "Open Database License 1.0 (ODbL)",
            "retrieved_file": str(osm_source.relative_to(ROOT)),
            "md5": actual_md5,
            "expected_md5": expected_md5,
            "clipped_pbf": str(osm_clipped.relative_to(ROOT)),
            "geopackage": str(osm_gpkg.relative_to(ROOT)),
            "source_sha256": sha256_file(osm_source),
            "clipped_pbf_sha256": sha256_file(osm_clipped),
            "geopackage_sha256": sha256_file(osm_gpkg),
            "extraction_strategy": "smart; complete multipolygon and route relations; retain related boundary relations without forcing full regional/national member expansion",
        },
        "elevation": {
            "source": FABDEM_URL,
            "dataset": "FABDEM V1-2",
            "resolution": "1 arc-second, approximately 30 m",
            "vertical_units": "metres",
            "vertical_datum": "EGM2008 (EPSG:3855)",
            "license": "CC BY-NC-SA 4.0",
            "bundle_sha256": sha256_file(fabdem_zip),
            "source_tiles": FABDEM_MEMBERS,
            "cropped_geotiff": str(dem_output.relative_to(ROOT)),
            "cropped_geotiff_sha256": sha256_file(dem_output),
            "processing": "Native-grid mosaic and geographic crop; no vertical exaggeration.",
        },
        "limitations": [
            "30 m elevation does not resolve small pits, road ditches or quarry benches.",
            "OSM completeness depends on mapped contributor coverage.",
            "The rectangular acquisition crop is not the final connected gameplay polygon.",
        ],
    }
    manifest_path = OUTPUT / "acquisition_manifest.json"
    manifest_path.write_text(
        json.dumps(manifest, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    attribution_path = OUTPUT / "ATTRIBUTION.txt"
    attribution_path.write_text(
        "Elevation: FABDEM V1-2, University of Bristol, CC BY-NC-SA 4.0. "
        "Source: https://doi.org/10.5523/bris.s5hqmjcdj8yo2ibzi9b4ew3sn\n"
        "Map data: © OpenStreetMap contributors, ODbL 1.0. "
        "Source: https://www.openstreetmap.org/copyright\n"
        "Processing: clipped to the approved Atbara–Ad-Damar–Abu Saffar "
        "acquisition envelope; see acquisition_manifest.json.\n",
        encoding="utf-8",
    )
    handoff_zip = OUTPUT / "AtbaraGIS_Handoff.zip"
    with zipfile.ZipFile(handoff_zip, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as package:
        for artifact in (osm_clipped, osm_gpkg, dem_output, manifest_path, attribution_path):
            package.write(artifact, arcname=artifact.name)
    print(f"GIS acquisition package prepared: {handoff_zip}", flush=True)
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, RuntimeError, subprocess.CalledProcessError, zipfile.BadZipFile) as error:
        print(f"GIS acquisition failed: {error}", file=sys.stderr)
        raise SystemExit(1)
