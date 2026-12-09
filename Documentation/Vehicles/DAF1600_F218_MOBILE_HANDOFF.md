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
| LOD2 | 24,796 | 24 | 448,392 bytes |

These are geometry-only LOD candidates. LOD2 is a hybrid distant-view candidate: selected large parts use 80% target quadric decimation, while small or drift-sensitive parts reuse LOD1 geometry. It has 55.2% fewer triangles than LOD1 and 73.1% fewer than LOD0. All 24 part objects remain separate; maximum reported LOD2 bounds-centre drift is 0.261 source units. Quadric simplification can change local topology, so inspect silhouette and transitions in Unity before production use. No semantic roles are assigned to generic part names.

## Preliminary visual part review

The 24 LOD0 parts were inspected in separate orthographic and 3D projections. The source mesh names remain unchanged.

| Part | Preliminary observation | Confidence / limitation |
|---|---|---|
| `model_part19` | Main cab shell/body | High visual confidence; attachment points are not established. |
| `model_part22` | Dump body / tipper box | High visual confidence; hinge orientation is not established. |
| `model_part21` | Chassis/frame-like structure | Medium; exact front/rear orientation and attachment points remain unresolved. |
| `model_part2`, `model_part3`, `model_part7`, `model_part8`, `model_part20` | Wheel/tire-related geometry | High for wheel-related geometry; exact axle, wheel-end and dual-wheel mapping remain unresolved. |
| `model_part0`, `model_part1` | Paired mirror/support-like pieces | Medium; exact function is not proven. |

All other parts remain generic. No steering axis, suspension point, pivot, hinge, collider, or rigidbody role has been assigned. The package includes side, plan and 3D part-preview sheets. This is a preliminary visual aid, not a production rigging map.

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