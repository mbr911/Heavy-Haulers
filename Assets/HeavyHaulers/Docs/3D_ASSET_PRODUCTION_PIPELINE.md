# Heavy Haulers — 3D Vehicle and Workshop Part Production Pipeline

Status: Mobile-first authoring workflow foundation  
Target: Unity 6.6 / Android  
Applies to: Six approved launch trucks and truck-specific workshop parts

## Goal

Produce recognisable, truck-specific 3D assets without requiring the player to become a 3D modeller. The project owner approves visual identity and important decisions; modelling, cleanup, validation, Unity integration and optimisation are handled through a mix of AI-assisted generation, sourced assets, reference-based modelling and project tooling.

This pipeline is an engineering workflow, not a claim that production geometry already exists.

## Who does what

| Work | Primary method | Owner involvement |
|---|---|---|
| First-pass truck or part geometry | AI-assisted 3D generation, existing licensed models, or reference modelling | Approve visible identity and major shape |
| Hidden mechanical geometry | Manufacturer drawings, service manuals, measured references; otherwise clearly provisional | Supply references when available; approve unresolved assumptions |
| Mesh cleanup and separation | Blender or another capable desktop modeller; automated import analysis | No manual mesh editing required |
| Unity setup | Import settings, pivots, colliders, LODs, prefab hierarchy and material setup | Review only when a visual decision is needed |
| Workshop integration | Truck-specific part definitions, fitment records, mounting points and installation dependencies | Confirm the intended real-world configuration |
| Android optimisation | Triangle/material/texture audits, LODs, compression and device profiling | Device test only at the agreed checkpoint |

The phone can be used for reference review, approval and lightweight model inspection. Heavy mesh retopology, reliable UV work, rigging and final Unity prefab authoring are desktop-class tasks; they are not required from the user personally.

## Production fidelity gates

1. **GameplayPrototype** — temporary geometry used only to validate gameplay flow. It must not be described as a real manufacturer part.
2. **ReferenceBased** — geometry derived from identified photographs, diagrams, dimensions or a measured sample. Hidden or inferred areas remain documented as assumptions.
3. **ManufacturerVerified** — geometry and fitment supported by traceable manufacturer drawings/specifications or a trustworthy measured physical reference. A nameplate or marketing photo alone is insufficient.

Do not claim dimensional accuracy, bolt-pattern accuracy or fitment from appearance alone.

## Approved launch truck identities

- `daf-1600-f218`: DAF 1600 F218, two axles, 6 m³. The existing Meshy FBX `export_Meshy_AI_2026-12-09_384d44.fbx` belongs to this DAF, not the Shacman.
- `toyota-da116-1976`: Toyota DA116 1976 long bonnet, 6 m³.
- `shacman-f3000`: Shacman F3000 6×4, 16 m³.
- `renault-kerax-380-34`: Renault Kerax 380.34 6×4, 16 m³.
- `hino-700-zs-4041`: Hino 700 ZS 4041 6×4, 18 m³.
- `ural-next-55571-5121-74`: Ural NEXT 55571-5121-74 6×6. Use its approved visual reference when available; do not invent its cab appearance.

Use approved project reference sheets as the visual authority. Do not replace them with generic internet variants.

## Asset folder convention

Create folders only when the first real asset is ready:

```text
Assets/HeavyHaulers/Vehicles/
  Shared/{Materials,Textures,Meshes,Prefabs}/
  DAF1600F218/{Models,Materials,Textures,Prefabs,References}/
  ToyotaDA116/{Models,Materials,Textures,Prefabs,References}/
  ShacmanF3000/{Models,Materials,Textures,Prefabs,References}/
  RenaultKerax38034/{Models,Materials,Textures,Prefabs,References}/
  Hino700ZS4041/{Models,Materials,Textures,Prefabs,References}/
  UralNEXT55571/{Models,Materials,Textures,Prefabs,References}/
```

Workshop part assets should be stored under a truck-specific folder, for example:

```text
Assets/HeavyHaulers/Vehicles/DAF1600F218/WorkshopParts/
  Engine/
  Cooling/
  Gearbox/
  Axles/
  Suspension/
  Brakes/
  WheelsAndTyres/
  Adapters/
```

Do not put one generic turbo, axle, gearbox, brake assembly or tyre model into every truck's catalogue.

## Part asset authoring

Use **Heavy Haulers → Workshop → Create Part Asset Definition** in Unity to create a `TruckPartAssetDefinition`. Each definition must identify:

- Stable part ID, display name, category, truck ID and workshop slot.
- A real visual prefab for ReferenceBased and ManufacturerVerified assets.
- Traceable source reference and a short evidence summary.
- Measured part envelope in metres.
- Truck-specific fitment record with measured available envelope and mounting-interface evidence, or an explicit fabrication adapter and procedure.
- Mount path on the truck and required/incompatible part IDs.
- Android triangle/material targets and an LOD requirement.

The editor validation command blocks production definitions without the required visual and engineering evidence. A prototype may remain provisional, but it must not pass as production-ready.

A valid part prefab should expose meaningful assemblies rather than one opaque mesh. Separate parts when they physically move, can be replaced independently, or must be inspected: e.g. turbo housing, compressor/turbine housings, actuator, inlet/outlet connections and mounting bracket. Do not split every bolt into a GameObject.

## Vehicle model analysis

Select an FBX, OBJ or prefab in the Unity Project window and run **Heavy Haulers → Assets → Analyze Selected Model**.

The generated Markdown report records:
- mesh and renderer counts;
- triangle count per mesh and in total;
- material and referenced texture counts;
- approximate combined bounds;
- hierarchy paths and submesh counts;
- presence/absence of LODGroups and review flags.

The analyzer does not modify the source model. It does not establish correct scale, real-world dimensions, material quality, fitment or runtime performance. Compare its bounds with a trusted measurement before setting the production scale.

## Mobile-first starting budgets

These are review thresholds, not universal Android limits. Profile on the target device before final approval.

| Asset | LOD0 | LOD1 | LOD2 | Material slots |
|---|---:|---:|---:|---:|
| Small exposed workshop part | 12k triangles | 5k | 1.5k | 2 |
| Medium assembly (turbo, brake, hub) | 20k | 8k | 3k | 3 |
| Large assembly (gearbox, axle group) | 35k | 14k | 5k | 4 |
| Complete truck | Per-vehicle production spec | Per-vehicle production spec | Per-vehicle production spec | Atlas/shared where appropriate |

Preserve silhouette, connectors, mount faces and physically important details in lower LODs. Do not reduce geometry by destroying the identity of the part. Use texture atlases only when they preserve readability and reduce draw calls. Avoid one object per fastener.

## Import and prefab rules

- Unity units are metres; Y-up and Z-forward.
- Keep visual meshes separate from physics roots and colliders.
- Use truck-specific measured pivots and mounting transforms.
- Keep wheels, dump body, tailgate, hydraulic elements and other moving assemblies separate.
- Use simple independent collision geometry; do not use dense render meshes as production colliders.
- Keep material and texture compression compatible with the active render pipeline and Android target.
- Never auto-apply a guessed scale or guessed mount offset to make a model appear to fit.

## DAF prefab wizard defaults

The DAF prefab wizard now reads LOD part exports from:
- `DAF1600F218/Models/LOD0_Parts/`
- `DAF1600F218/Models/LOD1_Parts/`
- `DAF1600F218/Models/LOD2_Parts/`

It writes the assembled prefab to `DAF1600F218/Prefabs/`. Each LOD folder must contain the expected 24 OBJ files. These are folder defaults only; they do not create missing model geometry or certify that the exported parts are aligned.

## Existing Meshy DAF handoff

The supplied file `export_Meshy_AI_2026-12-09_384d44.fbx` was identified as the DAF model. Its reported source inspection was approximately 92.8 MB, 3.15 million triangles, 9.46 million vertices and 24 materials, with no embedded textures or animations. It is not ready for direct mobile integration. The next asset-processing pass should preserve the original source, produce a cleaned working copy, separate meaningful parts, reduce geometry, consolidate materials and author LODs. Do not overwrite or relabel the original FBX.

## Current production status and honest limits

- The workshop runtime already supports visual prefabs, mount paths, fitment records and fidelity/source validation.
- This change adds a reusable ScriptableObject definition and Unity Editor authoring/validation tools.
- No new production part meshes, truck prefabs, UVs, textures or LOD assets are created by these scripts.
- No Unity compilation, Editor test, Play Mode test, Android build or device profiling is claimed until run in Unity on a real project checkout.
- The six-truck compatibility matrix remains evidence-driven. Unknown dimensions/interfaces stay unverified and cannot be installed as production parts.

## Next asset batch

1. Process the existing DAF FBX into a clean, separated, mobile-ready truck model.
2. Import and audit it with the model analyzer; compare its scale to a trusted dimension.
3. Build and validate the DAF production prefab before using it as a pattern for the other five trucks.
4. Start the part catalogue with one high-value assembly at a time (e.g. turbo only if the exact DAF engine variant is confirmed).
5. Add each truck's part assets only after the relevant source and mounting evidence is available.
