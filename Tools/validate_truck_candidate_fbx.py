# V6 package: Tevy official LOD1/LOD2 must carry embedded images; do not depend on conversion scratch folders.
import bpy
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets/HeavyHaulers/Vehicles/ExternalCandidates"
REPORT = json.loads((ASSETS / "Shared/conversion-report.json").read_text(encoding="utf-8"))

CANDIDATES = {
    "Tevy": {
        "files": [
            "Tevy/Models/dump-truck-v1-lod0.fbx",
            "Tevy/Models/dump-truck-v1-lod0_LOD1.fbx",
            "Tevy/Models/dump-truck-v1-lod0_LOD2.fbx",
        ],
        "wheels": ["wheel_FL", "wheel_FR", "wheel_ML", "wheel_MR", "wheel_RL", "wheel_RR"],
        "required": [
            "bed", "front_frame",
            "hoist_ram_L_barrel", "hoist_ram_L_rod",
            "hoist_ram_R_barrel", "hoist_ram_R_rod",
            "steer_ram_L_barrel", "steer_ram_L_rod",
            "steer_ram_R_barrel", "steer_ram_R_rod",
        ],
    },
    "Vinish": {
        "files": [
            "Vinish/Models/tipper-truck.fbx",
            "Vinish/Models/tipper-truck_LOD1.fbx",
            "Vinish/Models/tipper-truck_LOD2.fbx",
        ],
        "wheels": [
            f"Wheel_{axle}_{side}"
            for axle in range(1, 5)
            for side in ("Left", "Right")
        ],
        "required": ["Body", "Bed", "Tailgate"],
    },
}


def canonical(name):
    value = name.lower()
    for suffix in ("_lod1", "_lod2"):
        if value.endswith(suffix):
            value = value[:-len(suffix)]
    return value


def require(condition, message):
    if not condition:
        raise RuntimeError(message)


def import_fbx(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path), use_custom_normals=True)
    objects = list(bpy.context.scene.objects)
    require(any(obj.type == "MESH" for obj in objects), f"No mesh objects imported from {path.name}")
    return objects


def has_mesh_below(obj):
    if obj.type == "MESH":
        return True
    return any(child.type == "MESH" for child in obj.children_recursive)


def mesh_triangles(objects):
    return sum(
        max(0, len(poly.vertices) - 2)
        for obj in objects if obj.type == "MESH"
        for poly in obj.data.polygons
    )


def material_details(material_name):
    material = bpy.data.materials.get(material_name)
    if material is None:
        return {"name": material_name, "available": False}
    images = []
    if material.node_tree:
        for node in material.node_tree.nodes:
            if node.type == "TEX_IMAGE" and node.image:
                images.append({
                    "name": node.image.name,
                    "path": node.image.filepath,
                    "packed": node.image.packed_file is not None,
                })
    return {
        "name": material.name,
        "available": True,
        "diffuse": [round(float(value), 4) for value in material.diffuse_color],
        "metallic": round(float(material.metallic), 4),
        "roughness": round(float(material.roughness), 4),
        "images": images,
    }


def validate_candidate(name, config):
    results = []
    base_mesh_layout = None
    base_material_names = set()
    report_entry = next(
        entry for entry in REPORT
        if entry["fbx"] == Path(config["files"][0]).name
    )
    for lod_index, relative in enumerate(config["files"]):
        path = ASSETS / relative
        require(path.is_file() and path.stat().st_size > 0, f"Missing FBX: {path}")
        objects = import_fbx(path)
        by_name = {}
        for obj in objects:
            by_name.setdefault(canonical(obj.name), []).append(obj)

        for wheel_name in config["wheels"]:
            matches = by_name.get(canonical(wheel_name), [])
            require(len(matches) == 1, f"{name} LOD{lod_index}: expected one {wheel_name} root, found {len(matches)}")
            require(has_mesh_below(matches[0]), f"{name} LOD{lod_index}: {wheel_name} has no mesh geometry")

        for part_name in config["required"]:
            matches = by_name.get(canonical(part_name), [])
            require(len(matches) == 1, f"{name} LOD{lod_index}: expected one {part_name} node, found {len(matches)}")

        if name == "Tevy":
            parent_expectations = {
                "front_frame": "dump-truck",
                "wheel_fl": "front_frame",
                "wheel_fr": "front_frame",
                "hoist_ram_l_barrel": "dump-truck",
                "hoist_ram_l_rod": "bed",
                "hoist_ram_r_barrel": "dump-truck",
                "hoist_ram_r_rod": "bed",
                "steer_ram_l_barrel": "dump-truck",
                "steer_ram_l_rod": "front_frame",
                "steer_ram_r_barrel": "dump-truck",
                "steer_ram_r_rod": "front_frame",
            }
            for object_name, expected_parent in parent_expectations.items():
                obj = by_name[object_name][0]
                actual_parent = canonical(obj.parent.name) if obj.parent else None
                require(actual_parent == expected_parent,
                        f"Tevy LOD{lod_index}: {object_name} parent is {actual_parent}, expected {expected_parent}.")

        if name == "Tevy" and lod_index > 0:
            embedded_images = []
            for material in bpy.data.materials:
                if material.node_tree:
                    for node in material.node_tree.nodes:
                        if node.type == "TEX_IMAGE" and node.image:
                            embedded_images.append(node.image)
            require(embedded_images, f"Tevy LOD{lod_index}: no material textures were imported.")
            require(all(image.packed_file is not None for image in embedded_images),
                    f"Tevy LOD{lod_index}: one or more material textures are external instead of embedded in the FBX.")

        if name == "Vinish":
            require(by_name["tailgate"][0].parent == by_name["bed"][0],
                    f"Vinish LOD{lod_index}: Tailgate is no longer parented to Bed.")
            if lod_index == 0:
                body = by_name["body"][0]
                material_names = {
                    slot.material.name for slot in body.material_slots if slot.material is not None
                }
                require("Hydraulic" in material_names and "Steel" in material_names,
                        "Vinish LOD0 Body is missing Hydraulic/Steel materials required by the generated ram visual.")

        require(not bpy.data.actions and not any(obj.animation_data for obj in objects),
                f"{name} LOD{lod_index}: unexpected baked animation data.")

        mesh_layout = {
            canonical(obj.name): {
                slot.material.name for slot in obj.material_slots if slot.material is not None
            }
            for obj in objects if obj.type == "MESH"
        }
        for obj in objects:
            if obj.type == "MESH" and obj.data.polygons and obj.material_slots:
                max_material_index = max(poly.material_index for poly in obj.data.polygons)
                require(max_material_index < len(obj.material_slots),
                        f"{name} LOD{lod_index}: {obj.name} has polygon material indices outside its material slots.")
        if base_mesh_layout is None:
            base_mesh_layout = mesh_layout
            base_material_names = set().union(*mesh_layout.values())
        else:
            require(set(mesh_layout) == set(base_mesh_layout),
                    f"{name} LOD{lod_index}: mesh object names differ from LOD0; LOD material remapping would be incomplete.")

        lod_specific_materials = set().union(*mesh_layout.values()) - base_material_names
        triangles = mesh_triangles(objects)
        expected_triangles = None
        if lod_index == 0:
            expected_triangles = report_entry.get("triangles")
        else:
            expected = next((item for item in report_entry["lods"] if item["name"] == f"LOD{lod_index}"), None)
            expected_triangles = expected.get("triangles") if expected else None
        if expected_triangles is not None:
            require(triangles == expected_triangles,
                    f"{name} LOD{lod_index}: triangle count {triangles} differs from report {expected_triangles}")

        mesh_count = sum(1 for obj in objects if obj.type == "MESH")
        require(mesh_count > 0, f"{name} LOD{lod_index}: empty mesh set")
        results.append({
            "candidate": name,
            "lod": lod_index,
            "file": path.name,
            "objects": len(objects),
            "meshes": mesh_count,
            "triangles": triangles,
            "wheel_roots": len(config["wheels"]),
            "lod_specific_materials": sorted(lod_specific_materials),
            "body_material_details": [
                material_details(material.name)
                for material in bpy.data.materials
                if "dump-truck_body" in material.name.lower()
            ],
        })
    return results


def main():
    results = []
    for name, config in CANDIDATES.items():
        results.extend(validate_candidate(name, config))
    print("FBX HIERARCHY VALIDATION PASS")
    print(json.dumps(results, indent=2))
    print("Unity axis conversion, prefab creation, physics and in-game motion remain untested.")


if __name__ == "__main__":
    try:
        main()
    except Exception as error:
        print(f"FBX HIERARCHY VALIDATION FAILED: {error}", file=sys.stderr)
        raise SystemExit(1)
