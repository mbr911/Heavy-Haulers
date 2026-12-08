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
- Suspension spring and damping are recalculated from Unity's COM-aware WheelCollider.sprungMass after calling WheelCollider.ResetSprungMasses(). The controller logs each wheel's sprung mass, total, rear axle subtotal, and delta from Rigidbody mass after Awake and after the first FixedUpdate. Payload changes are logged immediately and after the next FixedUpdate.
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
- For an empty run, leave Starting Payload unassigned. Press Play and filter the Console for `[Suspension]`; capture the Awake and After first FixedUpdate lines.
- For a loaded run, stop Play Mode, expand Starting Payload on Prototype Truck, and set a valid volume and bulk density. Use a negative `longitudinalCenterMetres` value to place the payload toward the rear in this scene. Press Play and capture the loaded Awake and After first FixedUpdate lines.
- Compare the sprung-mass sum with Rigidbody mass. The rear subtotal should increase when the combined center of mass shifts rearward. Do not treat the expected trend as verified until the Play Mode logs confirm it.
- The controller logs a warning if Unity reports a non-positive sprung mass after ResetSprungMasses; the equal-share fallback is used only to size the spring and is never assigned back to WheelCollider.sprungMass.

## Verification status
- Prototype code fixes are committed to chatgpt-edits.
- Unity compilation, Edit Mode tests, Play Mode, Android build, and on-device performance have not yet been run in this environment.
