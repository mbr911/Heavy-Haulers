# Material Inventory and Loading Stations

## Source foundation

- Career save schema version 3 stores material stockpiles by stable stockpile ID, material category and available volume in cubic metres.
- Schema version 1 migrates through version 2 into version 3. Existing company funds, owned trucks, active contract and completed-contract history are preserved; the new stockpile list starts empty.
- `CompanySaveSystem.TryAdjustMaterialStockpile` performs validated, saved inventory adjustments with rollback when the save fails. It prevents negative stock, duplicate IDs and changing a stockpile's material category.
- `TryPurchaseMaterialStockpile` atomically deducts company funds and adds purchased stock in the same career save. It validates the configured non-zero integer price per cubic metre, rounds the total charge up to the next currency unit, rejects insufficient funds/overflow/material mismatch and restores both values if saving fails.
- `MaterialLoadingStation.TryPurchaseRestock` exposes this purchase only while a truck is stopped inside that supplier/loading-zone trigger.
- `MaterialLoadingStation` initializes a configured stockpile once, then reads its persisted amount on subsequent visits.
- Loading requires the truck to be inside the station trigger, stopped within the configured speed limit, with the dump body lowered.
- A load cannot mix different material categories. Requested volume is capped by stockpile volume, remaining body volume and remaining payload mass. Partial loads are allowed.
- Stockpile volume is deducted before the truck payload is changed; if the truck rejects the payload, the station attempts to restore inventory.
- Payload mass and centre of mass are recalculated for the combined load. A weighted density preserves the existing payload mass if the same material is loaded from batches with different density values.

## Unity setup

1. Create a GameObject for each material loading area and add a Collider configured as **Is Trigger**.
2. Add `MaterialLoadingStation` to the same GameObject.
3. Assign the active `CompanySaveSystem`, a `PayloadMaterialDefinition`, a unique stable stockpile ID, and the initial stock volume.
4. Configure the loading-zone collider so it covers the actual truck loading position.
5. After the career save is loaded, call `InitializeStockpile(out error)` once for each station.
6. The station's UI or interaction controller calls `TryLoad(truck, dumpBody, requestedVolume, out loadedVolume, out error)`. A partial load returns the actual transferred volume.

## Not yet production-complete

- The current operation transfers a requested volume as one interaction; it does not animate a loader, conveyor, excavator bucket or measured loading duration.
- Material purchasing now has an atomic career transaction and a stopped-truck supplier-zone entry point. Production supplier pricing still has to be explicitly configured as a non-zero value; no default price is invented. Quarry depletion rules, loader vehicles, stockpile geometry, visual pile deformation and sound/particle feedback are not implemented.
- Truck payload volume, density, centre of mass and material identity now persist in the owned-truck vehicle state inside career save schema v5 when the garage injects the company save.
- Production loading commits stockpile withdrawal and the new truck payload in one career JSON transaction. A failed save rolls back both values in memory; legacy PlayerPrefs fallback remains for isolated test/preview trucks only.
- The inventory rollback protects ordinary payload rejection and vehicle-save errors. Production garage-spawned trucks use a single career-save transaction for stockpile withdrawal and payload update. Confirm that every production truck is spawned through the garage path and receives the same initialized company save.
- The project does not assign default stock volumes or material prices. Each production station must be configured from approved game-economy data.
- Trigger dimensions, loading interaction, mass limits and payload centre-of-mass behaviour must be validated in Unity Play Mode.

## Verification

Edit Mode tests cover career stockpile persistence, material mismatch and inventory underflow. No Unity tests or Play Mode checks have been run in the current environment.
