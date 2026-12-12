# Heavy Haulers — First Playable Release

## Release target

Ship one coherent Android opening release set in Atbara. The first release is intentionally narrow in world and fleet size, but its player-facing interface must feel complete and connected.

## Must be present for the first release

1. **Front end:** main menu, continue/new career entry, company hub, garage and starter-truck selection, contracts, workshop entry, settings, and clear navigation/back behavior.
2. **Driving interface:** speed, RPM, gear, fuel and payload telemetry; touch steering and pedals; transmission controls; camera control; dump-body controls; contextual warnings; minimap/navigation; pause and resume.
3. **Playable vehicle:** one correctly configured dump truck with steering, acceleration, service/parking brakes, transmission, suspension, wheel visuals, camera follow, and mobile input.
4. **Atbara gameplay space:** one launch area with a connected road, loading point, delivery site, and enough surrounding terrain to complete the first job.
5. **Core job loop:** accept one construction-material contract, load a valid quantity, drive to the assigned site, discharge, receive payment, and see the completed receipt.
6. **Persistence:** career funds, owned/active truck, active/completed contract state, and delivery progress survive app pause/quit and relaunch.
7. **Release UX:** loading/empty/error states, confirmation for destructive actions, readable touch targets, responsive layout, and no dead visible buttons.

## Explicitly deferred

Additional cities and fleets, advanced company staffing/accounting, rescue/winch systems, deep truck customization breadth, cosmetic variety, night/weather cycles, and nonessential world simulation.

## Current repository state — authoring source versus generated Unity assets

- Runtime systems exist for vehicle physics/input, career saves, contract acceptance/delivery, material loading, garage spawning, HUD telemetry, and navigation.
- The editor generator now authors a one-truck DAF 1600 F218 prototype prefab, a prefab catalog, sand material definition, a 3 m3 delivery contract, a supplier stockpile, a delivery trigger, a career bootstrap, and the starter spawn point.
- The generated starter truck uses a deliberately provisional rear-drive 4x2 setup and prototype powertrain calibration. The exact DAF F218 engine/chassis variant is not established; these values are gameplay calibration and must not be represented as confirmed factory specifications. A 120 L tank is selected as a provisional documented DAF F1600 option.
- The Atbara MVP scene generator creates the complete career UI set, normalizes the scene to the main menu, adds an in-scene driving HUD and pause flow, and saves the scene as `Atbara_MVP.unity`.
- The Atbara environment and starter truck geometry remain procedural blockouts, not production-grade meshes or GIS-derived terrain. The starter truck has four wheel colliders, rear-drive prototype configuration, dump-body animation, fuel, steering, transmission, touch controls, and follow camera; its powertrain values are explicitly provisional gameplay calibration.
- These are Unity authoring scripts committed to the repository. When the PC is available, the single generation entry point is **Heavy Haulers → Release → Generate Atbara MVP Scene**. Unity has not been run in this work session, so the prefab, ScriptableObject assets, UI prefabs, and scene have not yet been generated or verified in the editor.
- The first player journey is authored as: new/continue career → hub → contracts → loading zone and 3 m3 sand load → drive to the assigned delivery zone → tip payload → reward and receipt. It still requires a Unity Editor generation pass and a single end-to-end verification before it can be called playable or release-ready.
- The MVP navigation authoring starts with a sand-supplier destination and switches to the delivery-site destination once the accepted contract load is complete. It uses terrain-aware off-road route planning rather than a complete connected Atbara road graph, and still needs in-editor and device verification.

## Mobile driving HUD

The generated MVP driving HUD now uses a finger-rotated virtual steering wheel rather than a narrow horizontal steering slider. The wheel binds to whichever truck is active and clears stale touch state when the active truck changes or the app loses focus. Throttle, service brake, and manual-only clutch remain separate touch pedals; gearbox, camera, parking brake, dump-body controls, telemetry, and minimap remain part of the same driving HUD.

The driving HUD also registers its controls with the persistent layout customizer. The Settings screen creates the layout editor when the generated HUD profile is present, allowing the player to move, resize, adjust opacity where supported, save, and reset the touch layout. Layout values are stored locally with PlayerPrefs and do not alter truck physics or vehicle specifications.

## First PC session — exact handoff

Use the repository's pinned Unity Editor version from `ProjectSettings/ProjectVersion.txt` (Unity 6000.6.0f1). The first session should be limited to generating the one MVP scene; do not run the individual screen-generation menu items because the release generator already creates and connects the complete UI set.

1. Open the project and allow Unity to finish its initial import and script compilation.
2. If the Console reports compilation errors, stop there and preserve the first complete error list; do not generate a partial scene.
3. Run **Heavy Haulers → Release → Generate Atbara MVP Scene** once. Confirm the replacement prompt only if intentionally regenerating an existing MVP scene or replacing unsaved scene work.
4. Let the generator finish saving. Expected outputs include `Assets/HeavyHaulers/Scenes/Atbara_MVP.unity` and generated content under `Assets/HeavyHaulers/Generated/MVP` and `Assets/HeavyHaulers/Generated/UI`.
5. Confirm that `Atbara_MVP` is the first enabled scene in Build Settings. The checked-in Build Settings file is intentionally empty before generation; the generator adds the scene after creating it.
6. Only after scene generation succeeds should the first Android build and end-to-end gameplay check begin. Do not treat the presence of generated files alone as proof that the game works.

The project currently uses Unity UI's legacy `StandaloneInputModule` for generated touch UI. Keep the existing input handling configuration unchanged during the first generation pass; any input-system migration should be a separate, deliberate change after the first playable loop is verified.

## Working rule

Prefer the smallest complete player journey over additional systems. A screen is part of the release only when its visible actions are connected to a real service or have an explicit, understandable unavailable state.
