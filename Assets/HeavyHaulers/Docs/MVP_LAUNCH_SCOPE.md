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

## Current repository state — do not mistake authoring scripts for generated assets

- Runtime systems already exist for vehicle physics/input, career saves, contract acceptance/delivery, loading stations, garage spawning, HUD telemetry, and navigation.
- Editor generators exist for the menu, hub, garage, workshop, contracts, material loading, driving HUD, and settings.
- The Atbara visual-slice generator now creates the full set of career UI panels in one scene and saves the scene after panel generation. It no longer creates isolated menu/HUD preview scenes or an unrelated placeholder HUD overlay.
- The Atbara geometry is still a procedural visual blockout. It is not GIS-derived production terrain.
- The repository still needs a scene-level MVP bootstrap that supplies the required career services, a configured owned-truck prefab/catalog, loading and delivery station references, and a valid truck spawn point.
- The visual blockout is not yet a playable driving scene. Do not describe the game as playable or release-ready until those scene references and the complete contract loop are wired and then verified in Unity on target Android hardware.

## Working rule

Prefer the smallest complete player journey over additional systems. A screen is part of the release only when its visible actions are connected to a real service or have an explicit, understandable unavailable state.
