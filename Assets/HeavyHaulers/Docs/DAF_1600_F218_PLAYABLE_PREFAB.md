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
