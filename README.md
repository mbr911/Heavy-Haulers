# Heavy Haulers

A Sudan-inspired heavy dump-truck simulation for Android, built with Unity 6.6.

## Current milestone

The repository now contains the first Unity foundation and a one-click vehicle physics test-scene generator. This is a prototype baseline, not a finished or validated truck simulation.

## Open the project

1. Clone the repository and switch to `chatgpt-edits`.
2. Open the repository root in Unity Hub with Unity 6.6.
3. Wait for package resolution and script compilation.
4. In Unity, select **Heavy Haulers → Create Vehicle Physics Test Scene**.
5. Open `Assets/HeavyHaulers/Scenes/VehiclePhysicsTest.unity` if it is not opened automatically.
6. Press Play.

### Prototype controls

- **W / Up Arrow:** throttle
- **Space / S:** service brake
- **E:** upshift
- **Q:** downshift / reverse
- **N:** neutral

The first test scene uses a simple four-wheel-drive placeholder chassis. It exists to validate the input, WheelCollider, Rigidbody, and camera pipeline before building the production truck models.

## Project structure

- `Assets/HeavyHaulers/Scripts/Vehicle`: vehicle data, payload mass, prototype drivetrain, wheel visuals, keyboard input.
- `Assets/HeavyHaulers/Scripts/World`: terrain grip definitions.
- `Assets/HeavyHaulers/Scripts/Camera`: prototype chase camera.
- `Assets/HeavyHaulers/Editor`: editor utilities, including test-scene generation.
- `Assets/HeavyHaulers/Tests/Editor`: Edit Mode unit tests.
- `Assets/HeavyHaulers/Docs`: approved fleet baseline, technical baseline, and roadmap.

## Design principles

- Android-first, with scalable quality settings.
- One connected, geographically inspired Sudanese world.
- Five launch trucks with model-specific powertrains.
- Payload volume (m³), mass (tonnes), density, and center of gravity are separate simulation properties.
- Physics and performance must be profiled on target hardware; no unverified performance promises.

## Verification status

The repository files have been committed, but Unity compilation, Edit Mode tests, Play Mode, Android builds, and target-device profiling still need to be run in the Unity editor.
