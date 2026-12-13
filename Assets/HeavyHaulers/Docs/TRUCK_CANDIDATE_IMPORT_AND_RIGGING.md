# Tevy and MAN TGS 8×4 — mobile-first model integration

## Current source assets

The two owner-selected source GLBs were converted successfully to FBX by Blender 5.2.5 LTS in GitHub Actions. Each candidate now has LOD0, LOD1 and LOD2 FBX variants. The sizes below are the original LOD0 files:

| Candidate | FBX | Size | Source geometry |
|---|---|---:|---|
| Tevy | `dump-truck-v1-lod0.fbx` | 913,164 bytes | 47,410 source triangles (publisher) |
| MAN TGS 8×4 | `tipper-truck.fbx` | 4,994,268 bytes | 159,490 source triangles |

The permanent v6 package contains all six FBX variants, the conversion report, a Blender-generated hierarchy/transform manifest and SHA-256 checksums. Total FBX size is 11,104,376 bytes (10.59 MiB). Tevy uses the publisher's official LOD1/LOD2 files with their textures embedded in each FBX; MAN TGS 8×4 uses generated LOD1/LOD2 variants and reuses LOD0 materials by matching material names. The installer uses checked-in assets when present, otherwise downloads the same package from the public release, and verifies every file before import.

## Mobile-first import path

1. Open the Unity project on the owner's PC when available.
2. Wait for scripts to compile.
3. Open **Heavy Haulers → Assets → Install Tevy and MAN TGS 8×4 Candidates**.
4. Select **Download, import and create visual prefabs** (the installer uses the checked-in package when available).
5. The installer verifies the checked-in package under `Assets/HeavyHaulers/Vehicles/ExternalCandidates`; if any required file is missing, it downloads the permanent release package there.
6. It imports FBX with animation disabled and external material names retained for all LODs. LOD1/LOD2 slots are remapped by name to shared LOD0 materials when names match; legitimate LOD-specific materials are retained, and reduced slot counts are not overwritten with an incompatible LOD0 array. Mesh compression is enabled and texture maximum size is limited to 2048.
7. It creates candidate rig prefabs with three LOD levels:
   - `Tevy/Prefabs/Tevy_Visual.prefab`
   - `MAN TGS 8×4/Prefabs/MAN TGS 8×4_Visual.prefab`
8. It normalizes the source front direction to Unity +Z using the named front/rear wheel pairs.
9. Before moving shared frame/bed/tailgate hierarchies between LOD roots, the installer caches each LOD's wheel and Tevy hydraulic anchor transforms. It creates one disabled `WheelCollider` anchor per wheel end, parents Tevy's front wheel colliders to its articulated front frame, and maps MAN TGS 8×4's first two axles as steering candidates and rear tandem as drive candidates. It adds `WheelVisualSync` bindings from each collider to the matching wheel transform in LOD0, LOD1 and LOD2, and stores wheel, axle, dump-body and actuator references in the candidate descriptors.
10. The installer creates a three-level LODGroup per candidate (LOD0 58%, LOD1 28%, LOD2 8% screen-relative transition thresholds), reuses LOD0 materials, shares moving bed/frame/tailgate pivots across LODs, adds Tevy articulation and hydraulic controllers, and adds MAN TGS 8×4 tailgate plus procedural front-ram controls. Wheel visual rotation offset is initialized to zero because the source wheel meshes are modelled with their axle thickness along local X; confirm the imported result in Unity. Existing dump-body pivot and lift-axis setup is intentionally frozen until the owner's first model test.
11. Run **Heavy Haulers → Assets → Validate Tevy and MAN TGS 8×4 Rig Scaffolds** to generate a structural report after import.
12. Run **Heavy Haulers → Assets → Generate Candidate Inspection Scene** to create a side-by-side visual inspection scene.

The permanent release is hosted in the public model-review repository and includes SHA-256 checksums; the installer verifies every downloaded asset before importing it. The importer does not require the owner to manually download, rename or copy model files.

Permanent package: [truck-model-candidates-2026-12-12-v6](https://github.com/mbr911/heavy-haulers-model-review/releases/tag/truck-model-candidates-2026-12-12-v6).

## Source identity and licence

- Tevy is the generic six-wheel articulated dump truck by tevy.dev, not a real manufacturer model. Its source provides three official LODs and separate front-frame, bed, steering-ram and hoist-ram nodes. Licence: CC0 1.0. Source: https://tevy.dev/models/dump-truck.
- MAN TGS 8×4 is the generic 8x4 Tipper Truck by man-tgs-8x4.dev, not a real manufacturer model. The first two axles steer, the rear tandem is the expected driven pair, the bed and tailgate are separate nodes, and the author describes a front ram. The downloaded mesh has no separate hydraulic ram object, so the installer adds a simple procedural front-ram visual with estimated mounting points. Licence: CC BY 4.0; attribution is shown in the main menu and recorded in [THIRD_PARTY_ASSET_CREDITS.md](THIRD_PARTY_ASSET_CREDITS.md). Source: https://man-tgs-8x4.dev/free-3d-models/trucks.

## Geometry extracted from the Blender manifest

Coordinates below are from the source GLB scene before FBX axis conversion. The Unity installer uses the named front/rear wheel pairs to rotate each imported visual model so its forward direction is Unity +Z; Unity must still confirm the result.

| Geometry | Tevy | MAN TGS 8×4 |
|---|---:|---:|
| Wheel ends | 6 | 8 |
| Axle groups | 3 | 4 |
| Source wheel diameter estimate | 1.66 m | 1.04 m |
| Overall mesh bounds | 3.24 × 9.35 × 3.63 m | 3.12 × 8.084 × 3.212 m |
| Source wheel-root names | FL/FR, ML/MR, RL/RR | Wheel_1 through Wheel_4, left/right |

| FBX triangles LOD0 / LOD1 / LOD2 (Blender 5.2.5 import) | 47,386 / 29,436 / 6,286 | 159,274 / 79,636 / 31,849 |

Tevy's LOD1 stays close to LOD0 because most of its source parts are already small; its LOD2 reduces the mesh count substantially. MAN TGS 8×4 receives the larger reduction at both lower levels. LOD thresholds are 58%, 28% and 8% screen-relative height.

- Tevy has a separate `bed` transform at the rear hinge candidate, plus separate left/right hoist ram barrel/rod and steering ram barrel/rod transforms.
- MAN TGS 8×4 has a `Bed` mesh root and `Tailgate` child. Its rear-bottom hinge is estimated from the bed renderer bounds. The source page describes a front ram, but the GLB has no separate ram mesh; the installer now adds a procedural barrel/rod visual with estimated mounting points, which must be visually calibrated.
- Wheel radii are estimated from imported renderer bounds and written to disabled WheelCollider anchors. These are source-scale estimates, not confirmed tyre specifications.
- MAN TGS 8×4 is labelled as an 8x4 candidate from the source review, but the exact real truck identity and axle hardware still need confirmation. Tevy's drive layout is not assigned.


## What has been completed without Unity

- GLB validation and source geometry review.
- KTX2/Basis Universal texture preprocessing.
- FBX conversion and successful non-empty output checks.
- A clean FBX package with three geometry LODs per candidate, conversion report, hierarchy manifest, SHA-256 checksums and stable Unity .meta files. Tevy's official LOD1/LOD2 texture images are embedded in their FBX files; no `_preprocessed` texture folder is needed at import time.
- A Blender-generated model manifest for source hierarchy, transforms, dimensions, mesh counts and material slots.
- All six FBX LODs re-imported in Blender 5.2.5 LTS and structurally verified: Tevy has 43 objects/25 meshes and six wheel roots at every LOD; MAN TGS 8×4 has 12 objects/12 meshes and eight wheel roots at every LOD. Required Tevy bed/front-frame/hoist/steering nodes and MAN TGS 8×4 Body/Bed/Tailgate nodes were found in all three LODs.
- A repeatable Blender-based FBX hierarchy validation step in GitHub Actions, in addition to checksum/package validation.
- A standalone GitHub Actions candidate-package validator that verifies all six FBX files, SHA-256 coverage, conversion/LOD report consistency, required source nodes and multi-LOD wheel-sync source wiring; latest run passed without Unity.
- Unity Editor installer, candidate metadata/rig descriptor components and a candidate scaffold validator.
- Automatic candidate prefab creation, forward-axis normalization, three-level LODGroup setup with shared materials, wheel-anchor generation, one collider-to-visual binding per wheel end across all three LODs, axle-role mapping, Tevy articulation and hydraulic visuals, MAN TGS 8×4 tailgate and procedural ram, and shared moving-part pivots.

## What is intentionally not fabricated

The uploaded models are candidate meshes, not confirmed factory truck identities/build sheets. Do not infer engine, torque curve, gearbox ratios, brake architecture, payload rating, fuel capacity or hydraulic PTO from a mesh. These are generic designs with no real make or factory specification to retrieve. Keep them out of `TruckPrefabCatalog` and the approved fleet until the owner chooses whether to assign fictional game-balanced profiles or select real-world equivalents.

The candidate prefabs produced by the installer contain three render LODs, Tevy articulated steering and source hydraulic visuals, MAN TGS 8×4 conventional steering/tailgate and a procedural front ram, plus geometry-derived wheel anchors. The generic cab camera now resolves MAN TGS 8×4's separate `Steering_Wheel` mesh at runtime and positions the cab view relative to it, instead of using only a fixed truck-root offset. The eye offset is a starting calibration value and must be visually checked in Unity. These candidates are not drivable yet. Their WheelColliders are deliberately disabled because the exact vehicle mass, suspension and drive/brake specifications are not confirmed. The MAN TGS 8×4 dump-body pivot is a rear-bottom geometry estimate; Tevy uses its separate source bed transform as a pivot candidate. The remaining Unity-side work is:

- Verify scale, forward axis, imported material/texture appearance and bounds.
- Confirm wheel transform centres/radii and axle grouping from the imported hierarchy.
- Confirm the generated WheelCollider centres/radii, then verify the existing three-LOD wheel visual synchronization after suspension calibration and collider enablement.
- Verify the MAN TGS 8×4 cab camera sits at driver eye height, looks through the windscreen, and does not clip the steering wheel, dashboard or cab shell. The runtime anchor is the imported `Steering_Wheel` transform; its initial offset is intentionally adjustable.
- Test the existing Tevy and MAN TGS 8×4 dump-body pivot/lift setup without changing it beforehand; only calibrate a model if the owner's Unity test shows a real defect.
- Confirm the Tevy articulation and hydraulic actuator alignment; calibrate the MAN TGS 8×4 procedural front-ram anchors/extension and top-hinged tailgate.
- Owner selected MAN TGS 8x4 as the real-world reference donor for MAN TGS 8×4. The exact research build/options and evidence labels are in [VINISH_MAN_TGS_8X4_REFERENCE_AND_PREPARATION.md](VINISH_MAN_TGS_8X4_REFERENCE_AND_PREPARATION.md) and `Data/MAN TGS 8×4ManTgs8x4Reference.json`. This does not identify the selected MAN TGS 8×4 mesh as MAN or authorize copying MAN mass/payload values into MAN TGS 8×4 runtime physics.
- The candidate marker now stores a research-only `factoryReferenceId`. The installer assigns `man-tgs-8x4-man-tgs-8x4-medium-height-tipper-uk-2022` to MAN TGS 8×4 only, and the structural validator checks that link while ensuring Tevy does not inherit it. This is metadata only; it does not add drivetrain values, enable WheelColliders or approve either candidate.
- Run Unity prefab validation and the owner's requested play/device tests.

## MAN TGS 8×4 reference donor update (2026-12-13)

The owner selected MAN TGS 8x4 as the primary reference family for researching MAN TGS 8×4 mechanical equipment while keeping the selected MAN TGS 8×4 mesh unchanged. Two 2022 UK factory 8x4 tipper build sheets (Medium Height and Normal Height) have been collected. Their engine, gearbox, axle, brake, suspension, tyre, cab and optional-equipment data are recorded separately from the candidate geometry.

This is a reference donor, not a real identity for MAN TGS 8×4. No reference values have been assigned to a runtime physics profile. MAN TGS 8×4 still requires Unity import and visual/geometry inspection, axle-centre comparison, mass and payload definition, and hydraulic PTO/pump selection. Keep all eight wheel ends and four axle groups; do not reshape the source model to force a MAN dimension match.

## Important boundary

A successful FBX conversion is not a successful Unity import. A visual prefab is not a drivable truck. This document tracks source preparation and editor automation only; no Unity execution, runtime, APK or device result is claimed.

## Unity-side calibration sequence (owner-run)

The following is the first-import checklist. Keep the candidate prefabs as non-drivable visual/rig scaffolds until the checks are complete.

1. Open the project in Unity 6.6 and allow the first asset import and script compilation to finish. Resolve any compile error before running candidate menu commands.
2. Run **Heavy Haulers → Assets → Install Tevy and MAN TGS 8×4 Candidates**. The installer verifies package SHA-256 values, imports all six FBX files, creates both prefabs and keeps every candidate WheelCollider disabled.
3. Run **Heavy Haulers → Assets → Validate Tevy and MAN TGS 8×4 Rig Scaffolds**. Review `Docs/Asset_Reports/TRUCK_CANDIDATE_RIG_VALIDATION.md`. The validator checks three LOD levels, renderer ownership and uniqueness, material assignments, wheel bindings, collider state and calibration ranges, candidate root scale, articulated/hydraulic references, the tailgate relationship, and the MAN TGS 8×4 `Steering_Wheel` cab-camera anchor. It also reports each wheel collider's estimated radius, suspension distance and world-space centre.
4. Run **Heavy Haulers → Assets → Generate Candidate Inspection Scene** and open `Scenes/TruckCandidates_Inspection.unity`. Inspect both trucks at LOD0 first: overall scale, forward direction (+Z), ground contact, material/texture appearance, cab/body orientation and wheel placement.
5. Inspect LOD1 and LOD2 by forcing the LOD level on each instance. Confirm the correct model variant appears, no part disappears, no texture turns pink/white, and moving bed/frame/tailgate parts remain visually aligned. Return each instance to automatic LOD after inspection.
6. For Tevy, inspect the front-frame hierarchy, front wheel attachment and all four source hydraulic pairs. Do not alter the frame pivot or dump-body pivot while checking. Articulation angle and hydraulic visual extension are provisional visual settings, not factory specifications.
7. For MAN TGS 8×4, inspect the cab camera from the driver eye position using the imported `Steering_Wheel` transform as its anchor; then inspect the first two steering-axle hints, rear tandem drive hints, tailgate attachment and generated front ram. The front ram anchor locations and dimensions are estimates; adjust them only after observing the imported prefab in Unity, and keep the bed pivot/lift axis unchanged unless the owner confirms a real motion defect.
8. Do not enable WheelColliders, add a production TruckVehicleController, or register either candidate in the launch fleet at this stage. Engine, transmission, axle drive, brake, payload, mass and suspension specifications have not been assigned.
9. Record the validation report and any visual issues separately for Tevy and MAN TGS 8×4. Only after both visual scaffolds are accepted should the next phase add an explicitly approved vehicle profile and calibrated physics.

### What the source validator now reports

The editor validator additionally detects null or duplicate renderers across LOD levels, renderers outside the prefab, missing material slots, non-unit prefab root scale and invalid WheelCollider suspension distances. Its wheel measurements are geometry estimates only; passing the checks does not certify real-world wheel, suspension or factory dimensions.
