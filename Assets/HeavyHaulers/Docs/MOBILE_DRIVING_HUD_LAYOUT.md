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


## Authoritative screen 8 reference — 2026-12-13

The owner's uploaded `HeavyHaulers_UI_Design_Book.html`, screen 8 (Driving HUD), supersedes the earlier generic control cluster above.

- Three circular icon-only controls sit immediately left of the minimap: camera view cycle, HUD layout toggle, and pause.
- The speed/RPM dial is normally bottom-centred. The layout toggle moves only this dial into a compact upper-left position; mission title and progress stay fixed at the top centre.
- Dump-body operation is a single icon-only tipper control. It toggles raise/lower according to the current body state and retains the stopped-vehicle interlock.
- The gear selector has no surrounding panel or background. It is authored only from the active truck's manufacturer-verified selector definition: each gear, R and N use that definition's normalized selector coordinates. The knob is press-and-hold/drag: the gate and its dot appear only while shifting, then the selected defined position engages on release. Track rails and all positions come from the verified definition. If no verified manual selector definition exists, the selector positions stay hidden rather than showing guessed preview numbers. When a manufacturer-verified multi-range shift definition exists, it displays only positions for the selected range. H/L is shown only for such a verified range definition; no range pattern is fabricated for a truck whose gearbox data does not provide one.
- The speed and RPM arcs are live: speed scale derives from top-gear ratio, final drive and wheel radius; RPM fill derives from idle and redline.
- REAL selects the Realistic driver-assist mode; ECO selects Easy mode with the Economy profile. Neither changes the truck's installed physical gearbox.
- Pause menu actions: Resume, Settings, Button Layout, Contract Details, Main Menu (save first), and Quit (save first). Pausing sets `Time.timeScale` to zero.
- Camera control cycles the existing cab/external views; it does not introduce a new camera mode.

The current implementation is source-authored in `CompanyDrivingHudScreenGenerator`, `DrivingHudGearGate`, `DrivingHudLayoutModeController`, `DrivingMissionHUD`, `DrivingPauseMenuController`, `ContextAwareVehicleHUD`, and the vehicle range-selection API. This is not proof of a generated Unity prefab or runtime behavior. Unity generation, compilation and Play Mode/device verification remain pending.

- The current MAN TGS 35.400 TipMatic entry has no manufacturer-verified manual selector layout/range definition registered. Its H-pattern gate and H/L switch therefore remain hidden until that exact selector data is verified; REAL/ECO remain available. This intentionally avoids displaying the HTML preview's experimental gear positions as real MAN controls.