# Mobile Driving HUD Layout

## Design reference

The first-release touch layout follows the familiar Truckers of Europe 3 driving arrangement: steering wheel at the lower-left, driving pedals grouped at the lower-right, and transmission controls in the lower middle-right. The reference is used for control placement and hierarchy, not copied artwork.

Reference reviewed:
- Truckers of Europe 3 gameplay/control overview: https://www.youtube.com/watch?v=YQJY5piyss4
- Control descriptions and lower-left steering-wheel / right-side pedal placement: https://www.levelwinner.com/truckers-of-europe-3-beginners-guide-tips-tricks-strategies/

## Current generated layout

- Steering: large circular wheel graphic in the lower-left. The wheel is a dedicated radial touch control: finger rotation around its centre steers the truck, and the wheel graphic follows the finger and recentres using the existing vehicle-speed/payload steering-return behaviour.
- Parking brake: functional toggle beside the upper-right edge of the steering wheel. It reads the actual vehicle handbrake state.
- Pedals: accelerator and service brake are grouped at the lower-right. Clutch is in the same group and is automatically hidden while automatic transmission is active.
- Transmission: up/down, reverse, neutral and automatic/manual controls form a compact cluster centred in the open space between the steering wheel and pedal group; gear and mode feedback sit directly below it.
- Dump body: raise/lower buttons remain at the upper-right and are wired to the real dump-body controller.
- Telemetry: compact panel at the upper-left shows speed, RPM, gear, fuel, payload, engine/clutch temperatures and warnings.

## Interaction and safety

- The radial wheel input writes directly to the existing vehicle steering command. Its return behaviour preserves the existing speed, payload and lateral-motion calibration; steering physics are unchanged.
- Pedals remain independently bound through TruckPedalInput; the existing clutch bite settings are unchanged.
- The parking-brake control toggles TruckVehicleController.SetHandbrake and displays the current state.
- Gearbox mode switching retains its existing stopped-vehicle restriction.
- Dump-body interlocks and the existing controller remain authoritative.
- Decorative UI images do not intercept pointer events.

## Validation still required in Unity

Open the generated DAF test-drive scene in the target landscape aspect ratio and verify:
1. The centred transmission cluster has clear separation from the steering wheel and pedal group; all touch regions are reachable without overlap.
2. Wheel rotation follows the finger and recentres smoothly after release.
3. Accelerator, brake and manual clutch can be operated independently.
4. Parking brake toggles and remains visibly indicated.
5. Gear buttons, transmission mode and dump-body controls respond.
6. HUD remains within safe areas on the target phone and at a narrower landscape aspect ratio.

This document records the intended layout. It does not claim that a Unity device test has been completed.
