#!/usr/bin/env python3
"""Inspect published Atbara OSM vectors for evidence to digitize the approved north-bank launch boundary.

This tool is intentionally diagnostic: it never creates or approves a playable boundary,
clips source data, modifies the Unity GIS manifest, or changes the terrain.
"""

from __future__ import annotations

import json
import re
import sys
from collections import Counter
from pathlib import Path
from typing import Any, Iterator

ROOT = Path(__file__).resolve().parents[2]
GIS = ROOT / "Assets" / "HeavyHaulers" / "World" / "Atbara" / "GISData" / "unity_import"
VECTORS = GIS / "vectors"
MULTIPOLYGONS = VECTORS / "03_multipolygons.geojson"
LINES = VECTORS / "01_lines.geojson"
SCOPE = ROOT / "Assets" / "HeavyHaulers" / "World" / "Atbara" / "atbara_launch_area_scope.json"
OUTPUT = ROOT / "Temp" / "AtbaraGIS" / "analysis"

HSTORE_PAIR = re.compile(r'"((?:[^"\\]|\\.)*)"\s*=>\s*"((?:[^"\\]|\\.)*)"')


def parse_hstore(value: Any) -> dict[str, str]:
    """Parse the OSM hstore text emitted by GDAL's GeoJSON exporter."""
    if not isinstance(value, str) or not value:
        return {}
    result: dict[str, str] = {}
    for match in HSTORE_PAIR.finditer(value):
        key, item = match.groups()
        try:
            key = json.loads('"' + key + '"')
            item = json.loads('"' + item + '"')
        except json.JSONDecodeError:
            continue
        result[str(key)] = str(item)
    return result


def tags_for(properties: dict[str, Any]) -> dict[str, str]:
    tags = {str(k): str(v) for k, v in properties.items() if v is not None}
    tags.update(parse_hstore(properties.get("other_tags")))
    return tags


def feature_bounds(geometry: dict[str, Any] | None) -> list[float] | None:
    if not geometry:
        return None
    coords = geometry.get("coordinates")
    if coords is None:
        return None
    values: list[tuple[float, float]] = []

    def visit(node: Any) -> None:
        if isinstance(node, (list, tuple)):
            if len(node) >= 2 and all(isinstance(v, (int, float)) for v in node[:2]):
                values.append((float(node[0]), float(node[1])))
            else:
                for child in node:
                    visit(child)

    visit(coords)
    if not values:
        return None
    xs = [p[0] for p in values]
    ys = [p[1] for p in values]
    return [min(xs), min(ys), max(xs), max(ys)]


def feature_name(tags: dict[str, str]) -> str | None:
    return tags.get("name:ar") or tags.get("name") or tags.get("name:en")


def iter_features(path: Path) -> Iterator[dict[str, Any]]:
    """Stream Feature objects from a FeatureCollection without loading the whole file."""
    decoder = json.JSONDecoder()
    with path.open("r", encoding="utf-8") as stream:
        prefix = ""
        while True:
            char = stream.read(1)
            if not char:
                raise ValueError(f"{path} is not a valid GeoJSON FeatureCollection.")
            prefix += char
            if '"features"' in prefix:
                break
        while True:
            char = stream.read(1)
            if not char:
                raise ValueError(f"Unexpected end of GeoJSON while reading {path}.")
            if char == "[":
                break

        buffer = ""
        while True:
            char = stream.read(1)
            if not char:
                break
            if char in " \r\n\t,":
                continue
            if char == "]":
                break
            buffer = char
            while True:
                try:
                    feature, end = decoder.raw_decode(buffer)
                    buffer = buffer[end:]
                    if isinstance(feature, dict):
                        yield feature
                    break
                except json.JSONDecodeError:
                    chunk = stream.read(1024 * 1024)
                    if not chunk:
                        raise ValueError(f"Could not decode a GeoJSON feature in {path}.")
                    buffer += chunk


def main() -> int:
    for required in (MULTIPOLYGONS, LINES, SCOPE):
        if not required.is_file():
            raise FileNotFoundError(f"Required Atbara GIS input is missing: {required}")

    scope = json.loads(SCOPE.read_text(encoding="utf-8"))
    if scope.get("area_id") != "atbara_north_bank_mvp":
        raise ValueError("Unexpected Atbara launch scope ID; refusing to analyze a different scope.")

    OUTPUT.mkdir(parents=True, exist_ok=True)
    river_candidates: list[dict[str, Any]] = []
    boundary_candidates: list[dict[str, Any]] = []
    landuse_counts: Counter[str] = Counter()
    named_place_counts: Counter[str] = Counter()
    road_class_counts: Counter[str] = Counter()
    nonroad_line_counts: Counter[str] = Counter()
    polygon_total = 0
    line_total = 0

    for feature in iter_features(MULTIPOLYGONS):
        polygon_total += 1
        properties = feature.get("properties") or {}
        tags = tags_for(properties)
        geometry = feature.get("geometry")
        bounds = feature_bounds(geometry)
        if not bounds:
            continue

        waterway = tags.get("waterway", "").lower()
        natural = tags.get("natural", "").lower()
        water = tags.get("water", "").lower()
        if waterway in {"riverbank", "river"} or (natural == "water" and water in {"river", "canal"}):
            river_candidates.append({
                "type": "Feature",
                "properties": {
                    "source_id": properties.get("osm_id") or properties.get("osm_way_id") or properties.get("id"),
                    "name": feature_name(tags),
                    "waterway": waterway or None,
                    "natural": natural or None,
                    "water": water or None,
                    "bounds_wgs84": bounds,
                    "candidate_role": "river_or_water_polygon_review_only"
                },
                "geometry": geometry
            })

        landuse = tags.get("landuse", "").lower()
        if landuse:
            landuse_counts[landuse] += 1
        place = tags.get("place", "").lower()
        if place:
            named_place_counts[place] += 1

        boundary = tags.get("boundary", "").lower()
        if boundary == "administrative" or place in {"city", "town", "suburb", "quarter", "neighbourhood"}:
            boundary_candidates.append({
                "type": "Feature",
                "properties": {
                    "source_id": properties.get("osm_id") or properties.get("osm_way_id") or properties.get("id"),
                    "name": feature_name(tags),
                    "boundary": boundary or None,
                    "admin_level": tags.get("admin_level"),
                    "place": place or None,
                    "landuse": landuse or None,
                    "bounds_wgs84": bounds,
                    "candidate_role": "administrative_or_settlement_polygon_review_only"
                },
                "geometry": geometry
            })

    for feature in iter_features(LINES):
        line_total += 1
        properties = feature.get("properties") or {}
        tags = tags_for(properties)
        highway = tags.get("highway", "").lower()
        railway = tags.get("railway", "").lower()
        power = tags.get("power", "").lower()
        waterway = tags.get("waterway", "").lower()
        if highway:
            road_class_counts[highway] += 1
        elif railway:
            nonroad_line_counts["railway:" + railway] += 1
        elif power:
            nonroad_line_counts["power:" + power] += 1
        elif waterway:
            nonroad_line_counts["waterway:" + waterway] += 1
        else:
            nonroad_line_counts["other_non_highway_line"] += 1

    river_path = OUTPUT / "atbara_river_polygon_candidates.geojson"
    boundary_path = OUTPUT / "atbara_admin_settlement_candidates.geojson"
    river_path.write_text(json.dumps({
        "type": "FeatureCollection", "features": river_candidates
    }, ensure_ascii=False, separators=(",", ":")) + "\n", encoding="utf-8")
    boundary_path.write_text(json.dumps({
        "type": "FeatureCollection", "features": boundary_candidates
    }, ensure_ascii=False, separators=(",", ":")) + "\n", encoding="utf-8")

    report = {
        "scope_id": scope["area_id"],
        "scope_status": scope.get("approval", {}).get("status"),
        "analysis_mode": "diagnostic_only_no_clipping_no_boundary_approval",
        "inputs": {
            "multipolygons": str(MULTIPOLYGONS.relative_to(ROOT)).replace("\\", "/"),
            "lines": str(LINES.relative_to(ROOT)).replace("\\", "/")
        },
        "counts": {
            "multipolygon_features_scanned": polygon_total,
            "line_features_scanned": line_total,
            "river_polygon_candidates": len(river_candidates),
            "administrative_or_settlement_polygon_candidates": len(boundary_candidates)
        },
        "landuse_polygon_counts": dict(sorted(landuse_counts.items())),
        "place_polygon_counts": dict(sorted(named_place_counts.items())),
        "highway_line_counts": dict(sorted(road_class_counts.items())),
        "nonroad_line_counts_excluded_from_road_network": dict(sorted(nonroad_line_counts.items())),
        "candidate_files": [
            str(river_path.relative_to(ROOT)).replace("\\", "/"),
            str(boundary_path.relative_to(ROOT)).replace("\\", "/")
        ],
        "safety": [
            "Candidate geometries are not an approved playable boundary.",
            "Review river candidates to identify the correct Nile bank and connected shoreline.",
            "Review settlement/admin candidates against the owner's north-bank urban scope.",
            "Do not treat all line features as roads; only features with a highway tag enter the road-class counts.",
            "No DEM/vector clipping, chunk registration, terrain placement, or map activation was performed."
        ]
    }
    report_path = OUTPUT / "atbara_launch_boundary_analysis.json"
    report_path.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"Analysis report: {report_path}")
    print(f"River polygon candidates: {len(river_candidates)}")
    print(f"Admin/settlement polygon candidates: {len(boundary_candidates)}")
    print(f"Highway classes: {dict(sorted(road_class_counts.items()))}")
    print("Diagnostic only: no playable boundary was created or approved.")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, ValueError, json.JSONDecodeError) as error:
        print(f"Atbara boundary analysis failed: {error}", file=sys.stderr)
        raise SystemExit(1)
