# Technical Baseline

## Unity and target
- Unity Editor: 6000.6.0f1 (Unity 6.6 line; confirm exact installed patch in Unity Hub before opening if it differs).
- Primary platform: Android.
- Target test device: Redmi Note 13 Pro+ 5G, 16 GB RAM / 512 GB storage.
- Development machine: legacy Core i5, 12 GB RAM, NVIDIA GT 630 4 GB; keep editor tooling lean and avoid expensive editor-only packages.

## Runtime boundaries
- Vehicle configuration is data-driven through TruckPhysicsProfile.
- Payload mass is derived from volume × bulk density; volume is never used as a substitute for mass.
- SurfaceGrip contains per-surface traction and rolling-resistance tuning.
- TruckVehicleController is an early prototype only. Its simplified RPM, gear ratio, torque and braking curves are placeholders pending measured reference data and in-editor vehicle testing. It is not yet a validated heavy-truck physics simulation.

## Performance strategy
- Do not create one Rigidbody per grain or stone.
- Use aggregate payload mass and center-of-mass calculations, with lightweight visual meshes.
- Use scalable quality settings and profile on the target Android device before choosing final rendering features.
- Keep scene content streamable while preserving the player's continuous-world experience.

## Verification status
- Repository scaffold and source files are committed.
- Unity compilation, Play Mode, Android build, and on-device performance have not yet been run in this environment.
