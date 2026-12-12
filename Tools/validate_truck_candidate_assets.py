#!/usr/bin/env python3
"""Validate checked-in Tevy/Vinish model assets and source rig wiring without Unity."""

from __future__ import annotations

import hashlib
import json
from pathlib import Path
import sys

REPO_ROOT = Path(__file__).resolve().parents[1]
ASSET_ROOT = REPO_ROOT / "Assets/HeavyHaulers/Vehicles/ExternalCandidates"
SHARED = ASSET_ROOT / "Shared"
TEVY_FILES = (
    "dump-truck-v1-lod0.fbx",
    "dump-truck-v1-lod0_LOD1.fbx",
    "dump-truck-v1-lod0_LOD2.fbx",
)
VINISH_FILES = (
    "tipper-truck.fbx",
    "tipper-truck_LOD1.fbx",
    "tipper-truck_LOD2.fbx",
)
CHECKSUMMED_FILES = set(TEVY_FILES + VINISH_FILES + ("conversion-report.json", "model-manifest.json"))


def require(condition: bool, message: str) -> None:
    if not condition:
        raise RuntimeError(message)


def load_json(path: Path):
    require(path.is_file() and path.stat().st_size > 0, f"Missing or empty file: {path}")
    return json.loads(path.read_text(encoding="utf-8"))


def validate_checksums() -> None:
    checksum_path = SHARED / "SHA256SUMS.txt"
    require(checksum_path.is_file(), "SHA256SUMS.txt is missing.")
    seen = set()
    for line in checksum_path.read_text(encoding="utf-8").splitlines():
        if not line.strip():
            continue
        digest, filename = line.split(maxsplit=1)
        filename = Path(filename.lstrip("*")).name
        require(filename in CHECKSUMMED_FILES, f"Unexpected checksum entry: {filename}")
        require(filename not in seen, f"Duplicate checksum entry: {filename}")
        path = (ASSET_ROOT / "Tevy/Models" / filename) if filename in TEVY_FILES else (
            ASSET_ROOT / "Vinish/Models" / filename) if filename in VINISH_FILES else SHARED / filename
        require(path.is_file(), f"Checksum target is missing: {path}")
        actual = hashlib.sha256(path.read_bytes()).hexdigest()
        require(actual.lower() == digest.lower(), f"SHA-256 mismatch: {filename}")
        seen.add(filename)
    require(seen == CHECKSUMMED_FILES, "Checksum manifest does not cover every expected model/report file.")


def validate_model_assets() -> None:
    for relative in TEVY_FILES:
        path = ASSET_ROOT / "Tevy/Models" / relative
        require(path.is_file() and path.stat().st_size > 0, f"Missing Tevy LOD file: {path}")
        require(Path(str(path) + ".meta").is_file(), f"Missing Unity metadata: {path}.meta")
    for relative in VINISH_FILES:
        path = ASSET_ROOT / "Vinish/Models" / relative
        require(path.is_file() and path.stat().st_size > 0, f"Missing Vinish LOD file: {path}")
        require(Path(str(path) + ".meta").is_file(), f"Missing Unity metadata: {path}.meta")
    for filename in ("conversion-report.json", "model-manifest.json", "SHA256SUMS.txt"):
        path = SHARED / filename
        require(path.is_file() and Path(str(path) + ".meta").is_file(), f"Missing shared asset or metadata: {path}")
    require(Path(str(ASSET_ROOT) + ".meta").is_file(), "ExternalCandidates folder metadata is missing.")


def validate_conversion_report() -> None:
    report = load_json(SHARED / "conversion-report.json")
    require(len(report) == 2, "Conversion report must contain exactly the two approved candidates.")
    by_source = {entry["source"]: entry for entry in report}
    expected = {
        "dump-truck-v1-lod0.glb": (TEVY_FILES[0], "official"),
        "tipper-truck.glb": (VINISH_FILES[0], "generated"),
    }
    for source, (base_file, lod_source) in expected.items():
        entry = by_source.get(source)
        require(entry is not None and entry.get("status") == "converted", f"Conversion failed or missing: {source}")
        require(entry.get("fbx") == base_file, f"Unexpected base FBX for {source}")
        require(len(entry.get("lods", [])) == 2, f"Expected LOD1 and LOD2 for {source}")
        for lod in entry["lods"]:
            require(lod.get("source") == lod_source, f"Unexpected LOD source for {source}/{lod.get('name')}")
            if source.startswith("dump-truck"):
                require(lod.get("textures_embedded") is True,
                        f"Tevy {lod.get('name')} textures are not marked as embedded in the FBX report.")
            fbx_path = (ASSET_ROOT / "Tevy/Models" / lod["fbx"]) if source.startswith("dump-truck") else (
                ASSET_ROOT / "Vinish/Models" / lod["fbx"])
            require(fbx_path.is_file() and fbx_path.stat().st_size == lod.get("fbx_bytes"),
                    f"LOD file size does not match conversion report: {fbx_path}")


def validate_manifest() -> None:
    manifest = load_json(SHARED / "model-manifest.json")
    require(manifest.get("schema_version") == 1, "Unsupported model manifest schema.")
    models = {entry["source"]: entry for entry in manifest.get("models", [])}
    tevy = models.get("dump-truck-v1-lod0.glb")
    vinish = models.get("tipper-truck.glb")
    require(tevy is not None and vinish is not None, "Manifest must contain Tevy and Vinish.")
    tevy_names = {obj["name"] for obj in tevy.get("scene_objects", [])}
    vinish_objects = {obj["name"]: obj for obj in vinish.get("scene_objects", [])}
    expected_tevy_wheels = {"wheel_FL", "wheel_FR", "wheel_ML", "wheel_MR", "wheel_RL", "wheel_RR"}
    expected_vinish_wheels = {
        f"Wheel_{axle}_{side}" for axle in range(1, 5) for side in ("Left", "Right")
    }
    require(expected_tevy_wheels.issubset(tevy_names), "Tevy is missing one or more named wheel roots.")
    require(expected_vinish_wheels.issubset(vinish_objects), "Vinish is missing one or more named wheel ends.")
    require({"bed", "front_frame", "hoist_ram_L_barrel", "hoist_ram_L_rod",
             "hoist_ram_R_barrel", "hoist_ram_R_rod", "steer_ram_L_barrel",
             "steer_ram_L_rod", "steer_ram_R_barrel", "steer_ram_R_rod"}.issubset(tevy_names),
            "Tevy articulated frame/bed/hydraulic source nodes are incomplete.")
    require({"Body", "Bed", "Tailgate"}.issubset(vinish_objects), "Vinish body/bed/tailgate nodes are incomplete.")
    body_materials = set(vinish_objects["Body"].get("materials", []))
    require("Hydraulic" in body_materials and "Steel" in body_materials,
            "Vinish body does not expose the expected hydraulic/steel materials for its generated ram.")


def validate_source_wiring() -> None:
    sync = (REPO_ROOT / "Assets/HeavyHaulers/Scripts/Vehicle/WheelVisualSync.cs").read_text(encoding="utf-8")
    installer = (REPO_ROOT / "Assets/HeavyHaulers/Editor/TruckCandidateModelInstaller.cs").read_text(encoding="utf-8")
    validator = (REPO_ROOT / "Assets/HeavyHaulers/Editor/TruckCandidateRigValidator.cs").read_text(encoding="utf-8")
    require("WheelVisualBinding" in sync and "binding.visualRoots" in sync,
            "WheelVisualSync does not contain multi-LOD binding support.")
    require("wheelVisualRootsByLod" in installer and 'FindProperty("wheelBindings")' in installer,
            "Candidate installer does not cache and bind wheel visuals across LODs.")
    require("tevyBarrelAnchorsByPair" in installer and "tevyRodAnchorsByPair" in installer,
            "Candidate installer does not cache Tevy hydraulic anchors before shared LOD reparenting.")
    require('ConfigureModelImporter(ModelPaths[i][lod], true)' in installer and
            "baseMaterialsByName" in installer and "remappedMaterials" in installer,
            "Candidate installer does not preserve and remap source material names across reduced LOD slots.")
    require("WheelVisualBinding[] bindings" in validator and "visualRoots.Length != 3" in validator,
            "Candidate rig validator does not require all three wheel visual LODs.")
    require("hydraulicVisual.BarrelAnchor" in validator and "actuator.BarrelVisual" in validator,
            "Candidate rig validator does not verify Tevy and Vinish moving-part references.")
    require("IsChildOf(rig.ArticulationPivot)" in validator and "IsChildOf(rig.DumpBodyPivot)" in validator,
            "Candidate rig validator does not verify moving hydraulic anchors follow their intended parent pivots.")
    require("seenLodRenderers" in validator and "sharedMaterials.Any(material => material == null)" in validator,
            "Candidate rig validator does not detect duplicate LOD renderers or missing material slots.")
    require("suspensionDistance" in validator and "Prefab root scale" in validator,
            "Candidate rig validator does not report the wheel calibration dimensions and prefab root scale.")
    for script in (
        "TruckCandidateRigDescriptor.cs",
        "TruckArticulatedSteeringController.cs",
        "TruckHydraulicActuatorVisual.cs",
        "TruckProceduralHydraulicActuator.cs",
        "TruckTipperTailgateController.cs",
    ):
        source = REPO_ROOT / "Assets/HeavyHaulers/Scripts/Vehicle" / script
        require(source.is_file() and Path(str(source) + ".meta").is_file(),
                f"Candidate runtime component or Unity metadata is missing: {script}")


def main() -> int:
    validate_model_assets()
    validate_checksums()
    validate_conversion_report()
    validate_manifest()
    validate_source_wiring()
    total = sum((ASSET_ROOT / "Tevy/Models" / name).stat().st_size for name in TEVY_FILES)
    total += sum((ASSET_ROOT / "Vinish/Models" / name).stat().st_size for name in VINISH_FILES)
    print("PASS: Tevy and Vinish candidate assets, checksums, source hierarchy and multi-LOD wheel wiring.")
    print(f"FBX package size: {total:,} bytes ({total / (1024 * 1024):.2f} MiB)")
    print("Unity import, prefab generation, physics and device behaviour remain untested.")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except Exception as error:
        print(f"TRUCK CANDIDATE VALIDATION FAILED: {error}", file=sys.stderr)
        raise SystemExit(1)
