# Touch Driving Controls

## Source foundation

- `TruckTouchDrivingInput` provides steering slider input and gear up/down, reverse, neutral and transmission-mode buttons.
- `TruckPedalInput` keeps throttle, service brake and clutch independently configurable as sliders or press-and-hold buttons.
- Pedal sensitivity, rise/release rates and clutch bite shaping are configurable per binding.
- Automatic transmission disables the clutch control and clears its input.
- `TruckGameplayHUDBinder` rebinds steering, transmission and pedal input components whenever `TruckGarageSpawnService` changes the active truck.
- Rebinding resets steering and held pedal values and sends zero throttle/brake/clutch to the outgoing truck before the new truck receives input.

## Unity setup

1. Add `TruckTouchDrivingInput` and `TruckPedalInput` to the persistent gameplay Canvas/controller.
2. Assign the active truck or use `TruckGameplayHUDBinder` with the garage spawn service.
3. Assign steering slider and transmission buttons to the touch-driving component.
4. Configure independent throttle, brake and clutch bindings in the pedal component.
5. Add `TruckPedalButton` to press-and-hold pedal buttons and assign them to the corresponding bindings.
6. Assign a persistent EventSystem and active UI input module in the production scene.

## Limits

The scripts provide input behaviour and safe rebinding, not final button art or Canvas placement. The production HUD still needs authored layout/prefabs, per-device scaling and Play Mode testing. No Android input latency or touch interruption validation has been run here.
