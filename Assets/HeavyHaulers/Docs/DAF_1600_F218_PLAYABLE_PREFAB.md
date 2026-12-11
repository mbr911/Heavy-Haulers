# DAF 1600 F218 — playable prefab handoff

This is the first production-style vehicle prefab for the Heavy Haulers prototype. It uses the recovered DAF geometry; it is not a replacement or proxy truck.

## Geometry pack

Import the 24 files from DAF1600F218_UnityParts_LOD0.zip into:

Assets/HeavyHaulers/Vehicles/DAF1600F218/Models/LOD0_Parts/

The part files were reconstructed from the 92,071-triangle mobile OBJ using the matching per-part triangle counts in the optimization report. The original 24-part separation is restored. The source axes are X = vehicle length (cab at negative X), Y = up, Z = width. The authoring tool rotates this into Unity's +Z-forward convention.

The mesh analysis identifies these functional groups:

- model_part2 and model_part3: front wheel ends.
- model_part20: rear-left dual-wheel visual group.
- model_part7, model_part8 and model_part9: rear-right dual-wheel visual group and hub detail.
- model_part22: dump-body shell candidate, placed on a rear hinge pivot.
- model_part19: cab shell.
- model_part23: long chassis/frame geometry.

The rear dual tyres are represented by one WheelCollider per wheel end, not one collider per tyre.

## Build in Unity

1. Extract the ZIP so all 24 OBJ files are directly inside Models/LOD0_Parts.
2. Wait for Unity to finish importing the OBJ assets.
3. Open Heavy Haulers → Vehicle Tools → Build DAF 1600 F218 Production Truck.
4. Keep the 2.3 m prototype width unless the imported model visibly needs a scale correction. This is a visual game-authoring estimate, not a verified factory dimension.
5. Leave Create mobile test-drive scene enabled and click Build DAF truck prefab.

The tool creates:

- Prefabs/DAF_1600_F218.prefab
- DAFTruckPrefabCatalog.asset with the DAF as the only configured truck
- Three flat-color materials (paint, chassis and rubber)
- Assets/HeavyHaulers/Scenes/DAF1600F218_TestDrive.unity, added to Build Settings

The generated test scene is saved without replacing or closing the scene that was already open in the Editor. Open the generated scene from the Project window to test it.

## Included vehicle setup

- Four wheel ends: front steering, rear driven.
- WheelColliders sized from the recovered wheel meshes.
- Rear-wheel dual-tyre visual groups and a source-aligned wheel visual rotation.
- Rigidbody, chassis collision box, axle groups and suspension foundations.
- Five forward gears, reverse, automatic/manual mode, throttle, service brake, clutch and steering.
- DAF dump-body mesh on a rear pivot, with raise/lower controls in the test scene.
- Fuel, powertrain condition, workshop and vehicle identity components.
- Chase camera, speed/RPM/gear/fuel/payload telemetry, Input System touch controls and keyboard controls.

## Provisional values — not factory claims

The exact F218 build variant is still unidentified. The prefab therefore uses a playable baseline and keeps uncertain values explicit:

- Engine baseline: DAF 615 DF naturally aspirated reference, 6.17 L, 126 DIN hp and approximately 382.4 Nm. This is a selected prototype baseline, not proof of the exact engine installed in the modelled chassis.
- Five-speed gearbox family is referenced by the DAF instruction book; individual ratios and the final-drive setting remain provisional.
- 120 L fuel tank is the lower of the two capacities listed in the reference material; exact installation is unconfirmed.
- 3,500 kg kerb mass, 5,000 kg payload ceiling, 5.7 final drive, 2.3 m width, brake torque and suspension tuning are game calibration values.
- The source lists three different DAF brake architectures. Because the exact chassis/brake variant is not identified, the prototype uses the controller's direct wheel-brake fallback. No air or hydraulic architecture is claimed as factory-correct.

## Known art limitations

- The reconstructed geometry has no UV maps, textures or texture atlas. The prefab uses flat materials so the truck is visible and testable.
- The supplied pack contains LOD0 only (92,071 triangles). LOD1/LOD2, final Android GPU profiling, texture work and detailed material recreation remain art-production tasks.
- The dump-body pivot is an authoring approximation around the rear of the shell. Confirm its hinge position and direction in Unity before treating it as final.
- The source model's absolute real-world scale is unverified. The 2.3 m width is a prototype calibration target.

## Validation boundary

The Editor utility runs the project's TruckVehicleController.ValidateProductionSetup check when it creates the prefab and writes the report to the Console. This source change has not been executed inside Unity in this environment; no Unity compile, Play Mode run or Android APK build is claimed. The first Unity run is the required integration checkpoint.


## Visual reference and reversible prefab authoring

The accepted DAF reference is the supplied five-view image of the 6 m³ dump truck. The reconstructed OBJ files and their names are intentionally preserved. All appearance assignments are made by the editor setup tool while building the prefab.

### Render pipeline decision — open question

**Which render pipeline is this project intended to use: Built-in Render Pipeline or URP?**

This remains an open project decision. No URP package is added and no project render-pipeline setting is changed by this work. The material builder selects an available shader based on the currently active pipeline (URP/Lit when a Scriptable Render Pipeline is active; Standard first for Built-in, with fallbacks). If an existing material stores a different shader, the setup tool deletes and recreates that material asset with the currently selected shader.

### DAF material palette

The editable part assignment is a single 24-entry table in `DAF1600F218Setup.cs`. Part 18 has a null assignment and therefore keeps its imported material.

| Material family | Parts | Color / source |
|---|---|---|
| Cream cab | 19 | RGB (220, 216, 206), sampled/estimated from the supplied reference as requested |
| Cream dump body | 22 | RGB (209, 205, 194), sampled/estimated from the supplied reference as requested |
| Dark charcoal | 17, 10, 11, 13, 15, 16 | Approximate authoring color (0.105, 0.112, 0.108); not a factory specification |
| Black | 0, 1, 21, 23, 6 | Approximate authoring color (0.025, 0.028, 0.030); not a factory specification |
| Rubber | 2, 3, 7, 8, 20 | Approximate authoring color (0.035, 0.038, 0.040); not a factory specification |
| Grey metal | 4, 5, 9, 12, 14 | Approximate authoring color (0.36, 0.37, 0.38); not a factory specification |
| Unchanged | 18 | Existing imported material retained; renderer can be hidden independently |

The reference RGB values are converted to linear numeric color inputs by dividing each channel by 255. No additional colors are claimed as pixel-sampled because a separate pixel-sampling pass against the reference image has not been performed. All other palette values are visual authoring estimates, not factory paint codes or material specifications.

Material response values are explicit visual decisions, not factory specifications: cream (metallic 0.00, smoothness 0.18), charcoal (0.02, 0.16), black (0.00, 0.12), rubber (0.00, 0.08), and grey metal (0.24, 0.20). Rubber and metal are deliberately kept low-gloss.

### Spare-wheel visibility

Part 18 remains in the generated prefab and is not deleted. The setup window exposes **Hide part 18 spare-wheel renderer** (enabled by default for the supplied reference); this disables only its Renderer components. The part and its source OBJ remain intact.

### OBJ normal import

The setup tool sets each of the 24 OBJ ModelImporter normal settings to **Calculate** before reading the part bounds and building the prefab. The resulting shading must be inspected visually in Unity before acceptance; calculated normals can change the appearance of hard edges and smoothing.

### UV-dependent appearance work — proposal only

Do not claim glass, grille mesh detail, or a “6 m³” body marking at this stage. The current reconstructed geometry has no UV maps or texture atlas.

After the prefab has been opened and visually confirmed in Unity, the proposed follow-up is:
1. Inspect the cab and dump-body meshes for existing UV channels and identify material submeshes.
2. Generate non-overlapping UV islands for the cab exterior and dump-body panels, with seams placed along panel boundaries and hidden edges.
3. Create separate UV layouts/texture sets for cab and dump body to avoid wasting texel density.
4. Bake or author base-color, roughness/smoothness and normal maps; add glass as actual geometry/material only after window boundaries are confirmed.
5. Create grille geometry or a grille texture only after the front reference and mesh topology are checked.
6. Place the “6 m³” marking as a decal or texture only after UVs and the correct panel placement are confirmed.

This is a proposal, not an implemented texture or UV workflow.

### Visual verification boundary

The code changes are authoring instructions only. The prefab must be rebuilt/opened in Unity and visually checked against the five-view reference before the colors, part assignments, calculated normals, renderer visibility, or geometry are approved. No Unity Editor visual check is claimed by this repository edit.


### Prefab-only geometry adjustments

The setup tool applies reversible transform changes to instantiated prefab children; it does not modify any OBJ geometry or source filenames:

- Visible wheel meshes in parts 2, 3, 7, 8 and 20 receive a 1.06 visual scale multiplier around their wheel-visual roots.
- Dump-body part 22 receives a 0.93 scale along source X (approximately 7% shorter). The child transform is translated to keep the source mesh's maximum-X/rear edge fixed.
- The dump hinge remains located from the rear-side source bound and its lateral rotation axis is derived in truck-local coordinates when configuring the dump controller.

**Physics conflict / intentionally not changed:** the earlier request asked for WheelCollider radius to follow the 6% visual wheel enlargement, but the later explicit scope says “no physics”. Therefore this revision leaves all WheelCollider radii and other physics values unchanged. The visual tyre/collider radius mismatch must be reviewed in Unity. If the user wants the collider radii changed to match, that requires explicit approval to amend the no-physics restriction.

The wheel and dump-body transform multipliers are visual authoring estimates based on the supplied reference, not factory dimensions. Confirm their appearance and hinge alignment in Unity before acceptance.


### OBJ axis-conversion verification — open question

**Does Unity mirror the X axis when importing these OBJ files, and how should this be verified inside Unity?**

This is intentionally left unanswered until the actual imported parts are inspected in Unity. Do not assume that Unity mirrors or preserves the source X axis. Proposed verification: import a known asymmetric test mesh with clearly labeled positive/negative X directions (or inspect an asymmetric OBJ part with its source orientation documented), compare its orientation in the Unity Scene view against the source viewer, and inspect the imported mesh transform and bounds. Record the observed result before changing any axis conversion or wheel/hinge placement.
