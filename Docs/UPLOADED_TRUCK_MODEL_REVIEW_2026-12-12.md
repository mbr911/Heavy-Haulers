# Uploaded Truck Model Review — 2026-12-12

## Decision summary

Two uploaded GLB files were inspected directly from `mbr911/heavy-haulers-model-review` using a successful GitHub Actions static parser. Both are structurally valid GLB 2.0 files. Neither contains baked animation; both rely on separately named scene nodes for moving parts.

This review is a source-file/scene-graph assessment. It is not a Unity import, visual-quality, Play Mode, Android performance, or device verification.

## Candidate A — Tevy articulated dump truck

Source: `dump-truck-v1-lod0.glb`  
Attribution metadata: Tevy.dev, CC0 1.0  
Size: 2,753,508 bytes (2.63 MiB)  
Geometry: 20 meshes, 29 primitives, 25,826 accessor vertices, 24,494 triangles  
Materials / textures: 11 / 4 embedded KTX2 images  
Scene graph: 43 nodes; no animation clips  
Extensions: `EXT_meshopt_compression`, `KHR_materials_emissive_strength`, `KHR_materials_transmission`, `KHR_mesh_quantization`, `KHR_texture_basisu`

Named mechanical elements include a separate bed, two hoist-cylinder rods and barrels, steering-cylinder rods and barrels, front frame, cab door, and six individually placed wheel nodes. Wheel geometry is reused by left/right pairs.

**Assessment:** Excellent low-poly mechanical source candidate. The named hydraulic and frame parts give us useful starting points for rigging. It is an articulated off-road dump truck, not a conventional road 8x4 tipper. Articulation/pivot behavior must be authored; there are no animation clips. KTX2 and meshopt extensions need a supported conversion/import path before Unity use.

**Recommendation:** Keep as the articulated/support-vehicle candidate only if its intended gameplay role is the off-road/support truck. Do not replace the DAF 1600 F218 starter with it.

## Candidate B — Vinish 8x4 tipper

Source: `tipper-truck.glb`  
Attribution metadata: “Tipper Truck” by vinish.dev, CC BY 4.0  
Required attribution: credit vinish.dev and retain the CC BY 4.0 notice when distributing/adapting the model.  
Size: 6,625,848 bytes (6.32 MiB)  
Geometry: 12 meshes, 128 primitives, 163,330 accessor vertices, 159,490 triangles  
Materials / textures: 67 / 26 embedded JPEG images  
Scene graph: 12 nodes; no animation clips  
Extension: `KHR_materials_clearcoat`

Named parts include steering wheel, eight wheel nodes across four axles, bed, and tailgate. The body alone contains 53 primitives and 65,916 triangles.

**Assessment:** Best match of the two for a conventional road 8x4 tipper. It has separate bed and tailgate nodes and is within the project's plausible mobile geometry budget, but its 67 materials and 128 primitives are a draw-call/material-management risk. It needs material consolidation, texture review, collider simplification, and authored bed/tailgate/wheel animation. No baked animations are present.

**Recommendation:** Proceed as the road-tipper candidate after conversion and mobile asset optimization. Preserve creator attribution in the project.

## Pipeline findings and next implementation

- Both GLB containers parse successfully.
- Neither model is ready to drop directly into the current Unity project: `Packages/manifest.json` has no glTF/GLB importer dependency, and project instructions prohibit manually editing the package manifest.
- A Blender-based GLB-to-FBX conversion workflow has been added to the model-review repository. Its result must be inspected before calling either model Unity-import-ready.
- Keep source GLBs outside Unity's `Assets` folder until a supported FBX/import package and texture conversion are prepared.
- After conversion, prepare FBX + external textures, preserve meaningful part names/pivots, create simple collision meshes, author wheel rotation/steering and bed/tailgate/hydraulic movement, then integrate as candidate prefabs.
- Do not change the one-truck DAF MVP gate or claim generated prefabs/scenes until Unity is run by the owner.

## Evidence

- Static inspection workflow: https://github.com/mbr911/heavy-haulers-model-review/actions/runs/49013685514
- Conversion workflow: https://github.com/mbr911/heavy-haulers-model-review/actions/runs/49013755933
- Source repository: https://github.com/mbr911/heavy-haulers-model-review
