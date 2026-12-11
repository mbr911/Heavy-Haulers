# DAF 1600 F218 Visual Materials

## Applied material pass

The DAF prefab authoring step assigns six physically based material profiles across the supplied 24 OBJ parts:

- Cab paint: warm cream base colour with a higher clear, painted-metal surface response.
- Dump body: slightly darker cream with a more restrained, work-worn surface response.
- Dark charcoal: chassis and dark structural components.
- Black trim: bumpers and black exterior details.
- Rubber: tyre surfaces with low reflectivity.
- Metal grey: metallic mechanical and wheel details.

The test scene also receives a dark-earth ground material, warm directional sunlight, soft shadows, ambient fill and distance fog. The material values are visual authoring values, not claimed factory paint codes.

## Important source-mesh limitation

The supplied OBJ parts are geometry-only and the inspected parts contain no OBJ texture-coordinate records (no UV coordinates). Therefore the current pass is a set of real Unity PBR materials with authored base colours, metallic response and smoothness; it is not a finished set of painted image textures.

Do not paint or assign conventional 2D base-colour/roughness/normal maps to these meshes until proper UVs have been authored and inspected. A per-triangle automatic UV split would create poor texture continuity and is not an acceptable final truck-texturing workflow.

## Required final texture pass

1. Preserve the 24-part naming and existing part-to-material assignment.
2. Unwrap UV0 for each part with suitable seams and non-overlapping islands.
3. Inspect UV density and distortion on the cab, dump body, tyres, glass and small trim pieces.
4. Author base-colour, normal and roughness maps where each surface needs them; use metallic maps only for metallic regions.
5. Reimport the UV-authored meshes, assign the texture sets, and verify the result under the actual Android render pipeline.
6. Check texture memory, mipmaps and compression on the target Android device.

The current PBR pass improves the model's appearance without pretending that UV-based final texturing has been completed.
