# DAF 1600 F218 — Mobile preparation handoff

This asset is the **DAF 1600 F218**, not the Shacman F3000.

## Prepared on mobile
- Preserved the original FBX source unchanged.
- Retained 24 independent named mesh parts.
- Rebuilt three geometry LOD candidates with VTK DecimatePro, topology preservation enabled, boundary-vertex deletion disabled, and splitting disabled.
- Exported 24 separate OBJ files for each LOD (72 OBJ files total), plus GLB previews.
- Added a Unity Editor setup wizard and geometry validation report.

## Current geometry counts
| Level | Triangles | Parts |
|---|---:|---:|
| LOD0 | 92,071 | 24 |
| LOD1 | 55,349 | 24 |
| LOD2 | 51,683 | 24 |

Boundary-preserving simplification prioritizes stable topology over an exact reduction target. Inspect LOD silhouette and transitions in Unity; LOD2 is a distant-view candidate only.

## Unity handoff
1. Copy `LOD0_Parts`, `LOD1_Parts`, and `LOD2_Parts` under `Assets/HeavyHaulers/Vehicles/DAF1600F218_Source/`.
2. Copy `DAF1600F218Setup.cs` into an `Editor` folder under `Assets`.
3. Import all 72 OBJ files.
4. Run **Heavy Haulers > Vehicle Tools > Build DAF 1600 F218 Prefab**.
5. Enter a measured overall length from a reliable DAF specification. Do not treat the wizard's placeholder value as verified.
6. Inspect orientation, silhouette, LOD transitions, and all small parts.

## Still requires desktop Unity / 3D tools
- UV unwrapping and texture/material authoring.
- Semantic identification of the 24 generic parts.
- Wheel and cab pivots, rigging, colliders, and physics.
- Unity Editor import/compile, prefab creation, Android build, and runtime performance tests.

These items are explicitly **not complete** in the mobile package.