# DAF 1600 F218 — Mobile preparation handoff

This asset is the **DAF 1600 F218**, not the Shacman F3000.

## Prepared on mobile
- Preserved the original FBX source unchanged.
- Retained 24 independent mesh parts with generic source names.
- Rebuilt three geometry LOD candidates with VTK DecimatePro, topology preservation enabled, boundary-vertex deletion disabled, and splitting disabled.
- Exported 24 separate OBJ files for each LOD (72 OBJ files total), plus one GLB preview per level.
- Included a part manifest, per-part geometry report, import instructions and a Unity Editor setup wizard.
- Verified the 80-file ZIP archive and checked the OBJ face totals against the rebuild report.

## Verified geometry counts

| Level | Triangles | Parts | GLB size |
|---|---:|---:|---:|
| LOD0 | 92,071 | 24 | 2,158,860 bytes |
| LOD1 | 55,349 | 24 | 1,275,656 bytes |
| LOD2 | 51,683 | 24 | 1,187,656 bytes |

These are geometry-only LOD candidates. LOD2 is a distant-view candidate only until its silhouette and transitions are visually inspected in Unity. Simplification preserves the separate part structure, but does not assign semantic roles to the generic part names.

## Unity handoff
1. Extract the mobile kit.
2. Copy `LOD0_Parts`, `LOD1_Parts`, and `LOD2_Parts` under `Assets/HeavyHaulers/Vehicles/DAF1600F218_Source/`.
3. Copy `DAF1600F218Setup.cs` into an `Editor` folder under `Assets`.
4. Import all 72 OBJ files.
5. Run **Heavy Haulers > Vehicle Tools > Build DAF 1600 F218 Prefab**.
6. Enter the measured overall vehicle length from a reliable specification. The wizard intentionally starts with no default length and will not build until a valid measured value is entered.
7. Inspect orientation, overall dimensions, silhouette, all small parts and LOD transitions before accepting the prefab.

## Still requires desktop Unity / 3D tools
- Confirm physical dimensions and coordinate orientation against a measured real vehicle.
- UV unwrapping and texture/material authoring.
- Semantic identification of the 24 generic parts.
- Wheel and cab pivots, rigging, colliders, and vehicle physics mapping.
- Unity Editor import/compile, prefab creation, Play Mode validation, Android build and runtime performance tests.

The geometry kit does **not** mean the production DAF prefab is complete.