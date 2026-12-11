# Heavy Haulers — Mobile Game UI Prototype

Status: **new visual direction — SnowRunner-inspired, adapted for touch screens.** This is a browser preview only; it is not yet Unity UI and its buttons do not operate the game systems.

## Preview
Open [snowrunner-mobile-ui.html](./UI_Wireframes/snowrunner-mobile-ui.html) on GitHub, download the raw file, then open it in a mobile browser.

## Reference direction
The rejected business-dashboard style has been removed. The new concept follows the visual language and interaction structure of off-road simulation games:
- Immersive, scene-led main menu and garage with the truck as the visual focus.
- Garage actions for truck customization, parts, mission board, and leaving the garage.
- Region map with location pins, route highlight, and a mission/task ledger.
- Workshop organized around compatible truck parts, with a visual vehicle preview.
- Driving HUD layered over the world: objective, minimap, speed, fuel/damage placeholders, transmission, and touch controls.
- Delivery result screen and settings entry point.

## Mobile adaptation
- Large touch targets and separated steering / throttle / brake zones.
- Contextual driving controls are kept compact and limited to the current DAF concept; no unsupported AWD, differential-lock, or winch controls are invented.
- Map and mission ledger stack vertically on portrait screens.
- Garage and workshop panels reflow for narrow screens.
- Driving HUD keeps the world visible and places the main controls near the lower corners.

## Project constraints
- One playable truck only: DAF 1600 F218.
- No changes to vehicle identity, physics, or unverified numerical specifications.
- Contract quantities and rewards remain unfilled until owner-provided figures are available.
- The prototype is a visual interaction mockup. It does not prove Unity rendering, gameplay wiring, persistence, or device performance.
- Existing localization and career systems must be integrated when the Unity implementation is approved.

## Approval
This direction replaces the previously rejected generic dashboard wireframes. The Unity implementation still requires visual approval and then integration/testing in Unity.
