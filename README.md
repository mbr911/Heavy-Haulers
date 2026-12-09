# Heavy Haulers

A Sudan-inspired heavy dump-truck simulation for Android, built with Unity 6.6.

## Current milestone

The repository contains an early Unity foundation and a generated vehicle physics test-scene workflow. This remains a prototype, not a validated heavy-truck simulator.

## Open the project

1. Clone the repository and switch to `chatgpt-edits`.
2. Open the repository root in Unity Hub with Unity 6.6.
3. Allow Unity to import assets, generate any missing `.meta` files, and resolve packages.
4. Confirm **Active Input Handling** is set to **Input System Package (New)** or **Both** in Project Settings → Player → Other Settings.
5. In Unity, select **Heavy Haulers → Create Vehicle Physics Test Scene**.
6. Press Play.

Unity-generated `.meta` files and editor settings should be committed after the first import. Do not hand-edit Unity's generated ProjectSettings assets.

### Prototype controls

- **W / Up Arrow:** throttle
- **A / D or Left / Right:** steering
- **Space / Down Arrow:** service brake
- **S:** handbrake
- **E / Q:** upshift / downshift
- **R:** request reverse (accepted only near standstill)
- **F:** first gear
- **N:** neutral

The generated test vehicle is a four-wheel-drive placeholder. Its suspension is sized from current Rigidbody mass and recalculated when a payload is applied. The controller supports optional starting payload assignment in the Inspector.

## Current implementation boundaries

- Payload mass is volume × bulk density; both payload mass and body volume capacity are checked.
- Payload center of mass is combined through one tested mass-weighted calculation.
- All configured wheels receive service braking; rear wheels receive the handbrake.
- Engine RPM is coupled approximately to driven-wheel RPM, with a low-speed clutch-slip approximation and a provisional torque curve.
- Gear ratios may be supplied per truck. The fallback ratios are prototype-only and must not be used as real gearbox specifications.
- Steering, engine braking, aerodynamic drag, and mass-scaled suspension are prototype implementations requiring Play Mode calibration.
- SurfaceGrip profiles can now be assigned to a SurfaceGripSurface component on terrain colliders; the controller applies forward and sideways WheelCollider stiffness when a wheel enters that surface. Rolling resistance and sink behaviour are not yet modelled per surface.

## Project structure

- `Assets/HeavyHaulers/Scripts/Vehicle`: vehicle data, payload mass, prototype drivetrain, wheel visuals, keyboard input.
- `Assets/HeavyHaulers/Scripts/World`: terrain grip definitions.
- `Assets/HeavyHaulers/Scripts/Camera`: prototype chase camera.
- `Assets/HeavyHaulers/Editor`: editor utilities, including test-scene generation.
- `Assets/HeavyHaulers/Tests/Editor`: Edit Mode unit tests.
- `Assets/HeavyHaulers/Docs`: approved fleet baseline, technical baseline, roadmap, and [vehicle asset production specification](Assets/HeavyHaulers/Docs/VEHICLE_ASSET_PRODUCTION_SPEC.md).

## Verification status

Source changes are committed, but Unity compilation, Edit Mode tests, Play Mode, Android builds, and target-device profiling have not been run in this environment. No physical accuracy claim is made for the prototype drivetrain or suspension.
