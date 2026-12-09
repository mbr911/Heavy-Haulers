# Fuel Station UI

## Source foundation

`TruckFuelStationUI` provides a slider-driven interaction for the existing `TruckFuelStation.TryRefuel` transaction.

- Shows current fuel and tank capacity.
- Displays the explicitly configured price per litre and estimated total charge before confirmation.
- Limits the requested volume to the truck's remaining tank capacity.
- Disables refuelling when the truck has no configured fuel system, the tank is full, the price is not configured, or no positive volume is selected.
- Calls the station's existing checks for trigger presence, stopped vehicle, tank capacity, company funds and persistent vehicle state.
- Reports the actual dispensed volume and total charge or the returned failure reason.
- `Configure(station, truck)` allows the gameplay bootstrap/garage flow to update the panel when the active truck changes.

## Unity setup

1. Add `TruckFuelStationUI` to a fuel station Canvas panel.
2. Assign the station trigger, current truck, requested-litres Slider, refuel Button and optional Text fields.
3. Ensure the Slider is configured for a continuous positive volume; the controller sets its maximum to remaining tank capacity.
4. Call `Configure` when the player changes trucks, and keep the panel available only when the truck is interacting with the station.
5. The station must already have an initialized `CompanySaveSystem` and an explicitly configured non-zero price.

## Limits

This controller does not create the station trigger, pump animation, hose model, fuel sound/effects, currency symbol or a station menu Canvas. Trigger presence and vehicle speed are authoritatively checked by `TruckFuelStation.TryRefuel` when the player confirms. Production UI wiring and Play Mode validation remain pending.
