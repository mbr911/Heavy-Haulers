# Material Loading Station UI

## Source foundation

`MaterialLoadingStationUI` presents the existing material loading transaction to the player.

- Shows the configured material category and persisted stockpile volume.
- Shows the truck's current payload mass and body volume against configured limits.
- Computes the maximum safe load from remaining stock, body volume and rated payload mass.
- Rejects mixed material categories and invalid existing payloads.
- Enables loading only when the truck is inside the station trigger, stopped within the configured loading-speed threshold, and the dump body is fully lowered.
- Allows the player to request a partial load using a volume slider.
- Calls `MaterialLoadingStation.TryLoad` for the authoritative inventory/payload transaction and reports actual transferred volume or the failure reason.
- `Configure(station, truck)` and `ConfigureTruck(truck)` support station assignment and active-truck rebinding.

## Unity setup

1. Add `MaterialLoadingStationUI` to the loading-site Canvas panel.
2. Assign the `MaterialLoadingStation`, active truck, requested-volume Slider, load Button and optional Text fields.
3. Ensure the station collider covers the loading position and the truck has a configured dump body and workshop persistence.
4. Initialize the station stockpile after loading the company career save.
5. Use `TruckGameplayHUDBinder` to keep the panel attached to the active truck when the garage switches vehicles.

## Limits

This is a volume-request interaction, not an animated loader/conveyor/excavator. It does not simulate loading time, bucket geometry, pile deformation, material spill or loader operator behaviour. Production Canvas wiring and Play Mode validation remain pending.


## Supplier restock purchase UI

`MaterialRestockStationUI` adds the supplier-side purchase interaction without changing the existing truck loading flow.

- Displays the persisted stockpile volume, company funds and the configured price per cubic metre.
- Lets the player choose a partial restock volume with a Slider; configure the Slider maximum in the Inspector for each supplier.
- Previews the rounded-up total cost in whole company-fund units and disables purchase when the estimate is invalid or unaffordable.
- Enables purchasing only after the station stockpile is initialized, the active truck is inside the supplier trigger, the truck is stopped within the station speed limit, and a positive unit price is configured.
- Calls `MaterialLoadingStation.TryPurchaseRestock`, which delegates to the existing atomic company-save transaction. Funds and stockpile inventory are committed together or rolled back together on save failure.
- Configure `Restock Price Per Cubic Metre Fund Units` on the `MaterialLoadingStation`; zero intentionally disables purchases until a real economy price is approved.
- Assign the station, active truck, Slider, purchase Button and optional Text fields in the Inspector. Use `Configure` / `ConfigureTruck` when rebinding the active truck.

The purchase UI is source-complete; production Canvas wiring and Unity Play Mode validation remain pending. Supplier prices are deliberately not assigned default values.
