# Technical Baseline

## Unity and target
- Unity Editor: 6000.6.0f1 (Unity 6.6 line; confirm exact installed patch in Unity Hub).
- Primary platform: Android.
- Target test device: Redmi Note 13 Pro+ 5G, 16 GB RAM / 512 GB storage.
- Development machine: legacy Core i5, 12 GB RAM, NVIDIA GT 630 4 GB.

## Runtime boundaries
- Vehicle configuration is data-driven through TruckPhysicsProfile.
- Payload mass is volume × bulk density; volume and mass capacity are checked independently.
- Payload center of mass is combined through PayloadMassModel.CalculateCombinedCenterOfMass.
- Suspension spring and damping are recalculated from Unity's COM-aware WheelCollider.sprungMass after the first physics step, then calling WheelCollider.ResetSprungMasses(). No equal-share sprung-mass fallback is used. The controller logs each wheel's sprung mass, total, rear axle subtotal, and delta from Rigidbody mass after that first physics step and after payload changes.
- Suspension targetPosition is exposed as a 0–1 tuning value and currently defaults to 0.5 (mid-travel). This is a neutral prototype baseline, not a validated ride-height setting; tune per truck in Play Mode.
- Service braking is applied to all configured wheels; handbrake is applied to rear wheels.
- Engine RPM uses driven-wheel RPM with a low-speed clutch-slip approximation. The rev limiter checks both filtered engine RPM and wheel-coupled RPM with hysteresis to avoid waiting for the smoothed RPM value to catch up. Torque curve and fallback gearbox ratios remain provisional tuning, not measured truck data.
- Steering, engine braking and road-load forces are prototype systems and require Play Mode calibration.
- SurfaceGrip profiles are consumed through SurfaceGripSurface markers and update WheelCollider forward/sideways stiffness on surface changes. Per-surface rolling resistance and sink behaviour remain unimplemented.

## Asset and editor setup
- Unity creates missing .meta files during first asset import. Commit the generated files after opening the project in Unity so GUIDs remain stable.
- Unity-generated ProjectSettings and package lock files should be created/updated by the matching Unity editor, not fabricated by hand.
- Active Input Handling must be set to Input System Package (New) or Both.

## Performance strategy
- Do not create one Rigidbody per grain or stone.
- Use aggregate payload mass and center-of-mass calculations, with lightweight visual meshes.
- Profile on target Android hardware before choosing final rendering and physics settings.

## Play Mode suspension diagnostics
- Open the generated Vehicle Physics Test Scene and select the Prototype Truck.
- For an empty run, leave Starting Payload unassigned. Press Play and filter the Console for `[Suspension]`; capture the `After first physics step` line.
- For a loaded run, stop Play Mode, expand Starting Payload on Prototype Truck, and set a valid volume and bulk density. Keep both limits in range (prototype defaults: 6,000 kg and 6 m³). Use a negative `longitudinalCenterMetres` value to place the payload toward the rear in this scene. Press Play and capture the `After first physics step` line.
- Attempt an over-mass payload and an over-volume payload at runtime; each must emit a `[Payload] ... payload rejected` warning explaining the actual limit, while preserving the previous payload.
- Compare the sprung-mass sum with Rigidbody mass. The rear subtotal should increase when the combined center of mass shifts rearward. Do not treat the expected trend as verified until the Play Mode logs confirm it.
- If any sprungMass remains non-positive after the first physics step and ResetSprungMasses, the controller warns and skips spring/damper recalculation rather than applying a guessed equal-share mass.

## Verification status
- Payload rejection now emits a reasoned warning; zero-mass payload data is normalized to an empty bed for reporting.
- Edit Mode tests cover mass-limit rejection, body-volume rejection, and zero-mass payload acceptance.
- Unity compilation, Edit Mode tests, Play Mode, Android build, and on-device performance have not yet been run in this environment.
