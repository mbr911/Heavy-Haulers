# DAF 1600 F218 Visual Finish Pipeline

## Implemented in the editor builder

The DAF production builder now creates a reusable material set for the cab paint, dump body, charcoal trim, black trim, rubber, grey metal and window glass.

Opaque surface materials receive small generated 256 × 256 grayscale albedo-variation maps. The maps use subtle deterministic noise, repeat wrapping, mipmaps and texture compression so the material response is less flat without introducing large texture assets. Material response remains separated by surface type: painted panels, rubber, dark trim and metal do not share one flat response.

A transparent, double-sided glass material is generated at:

- `Assets/HeavyHaulers/Vehicles/DAF1600F218/Materials/DAF_Window_Glass.mat`

The builder automatically assigns it only when the cab source exposes a renderer or material slot whose name identifies it as glass, a window, windshield, windscreen or quarterlight. Other cab surfaces retain the cab paint material.

## Inspection of the current cab source

The committed `model_part19.obj` was inspected directly. It contains one OBJ object, 5,167 vertices and 10,930 faces, with no UV coordinates, no material library, no material assignments and no separate OBJ groups. Its geometry is one dominant connected component plus a tiny disconnected component. There is therefore no reliable window-only material slot or mesh object to which the new glass material can currently be assigned.

The windows may be represented as faces merged into the main cab shell, but their boundaries cannot be identified safely from the available OBJ metadata alone. The builder deliberately does not guess which faces are glass.

## Source geometry requirement for visible windows

The current 24-part source pack groups the cab as part 19. The builder must not paint the entire cab shell with transparent glass, because that would make the body disappear. If part 19 contains no separately identifiable window geometry or material slots, the builder logs a warning and leaves the cab opaque.

To complete visible glazing, update the source model so that:

1. Windshield and door-window polygons are separate mesh objects, or separate material slots/submeshes.
2. Their object or material names contain one of: `glass`, `window`, `windshield`, `windscreen`, or `quarterlight`.
3. Window surfaces have usable UVs and sit in the actual window openings; do not use a flat painted patch over the cab.
4. The opaque cab shell remains a separate surface.

After importing the revised parts, rebuild the DAF production prefab. The builder will then apply the transparent glass material to the identified surfaces and report how many cab renderers received it.

## Visual validation still required in Unity

The material and texture assets are authored by the Unity editor builder when it is run. A source-control update alone does not generate the Unity assets or rebuild the prefab.

After rebuilding in Unity, inspect the truck under the intended mobile render pipeline and confirm:

- Window transparency and reflections from exterior and interior camera angles.
- Cream paint, metal, rubber and dark trim remain visually distinct in daylight.
- Generated surface variation is subtle at normal gameplay distance and does not look like dirt or camouflage.
- Transparent surfaces sort correctly and do not reveal the cab interior through opaque body panels.

Reflection probes, final environment lighting, interior geometry and any missing window mesh must be validated against the actual imported model. No factory paint code or missing geometry is invented by this pipeline.

## Scope protection

This visual pass does not change steering, suspension, braking, drivetrain, transmission, payload, collision geometry or truck dimensions.
