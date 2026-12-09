# Garage and Owned-Truck UI

## Source foundation

- `TruckGarageOfferCatalog` stores explicit per-truck purchase availability and integer-unit purchase prices. It does not invent starting funds, prices, discounts or sale values.
- Catalog validation rejects duplicate IDs, unknown fleet IDs and negative prices.
- `TruckGarageUI` builds rows for each owned truck and each configured offer.
- Owned trucks can be selected through `TruckGarageSpawnService.TrySpawnOwnedTruck`; the service saves the outgoing truck before replacing it and injects the stable ownership ID before restoring workshop state.
- Purchase rows are enabled only when the offer is explicitly available, its price is non-negative, the company can afford it, and a production prefab is registered.
- Purchasing adds the ownership record and deducts funds through the career save. The UI then attempts to spawn the new truck. If spawning fails, the purchase remains owned and the UI reports the reason; it does not silently refund or destroy the ownership record.
- The UI shows active/owned status and the current company fund balance. It does not offer selling because no approved resale-value model exists.
- `TruckGarageSpawnService` publishes active-truck changes so the persistent HUD can rebind telemetry, contextual controls and touch input without moving those UI objects onto the truck prefab.

## Unity setup

1. Create a `TruckGarageOfferCatalog` asset from **Assets → Create → Heavy Haulers → Garage → Truck Offer Catalog**.
2. Add only the fleet variants that should appear in the garage. Set `availableForPurchase` only after a price has been approved; otherwise leave it false. No default prices are supplied.
3. Assign the production `TruckPrefabCatalog` and ensure each purchasable truck has a valid prefab with `TruckInstanceIdentity`, `TruckVehicleController` and `TruckWorkshopSystem` on its root.
4. Add `TruckGarageUI` to the garage Canvas/controller and assign the initialized `CompanySaveSystem`, `TruckGarageSpawnService`, offer catalog, prefab catalog, spawn point, content root, button prefab and optional fund/status Text fields.
5. The button prefab must contain a legacy Unity UI `Text` child. Add a Vertical Layout Group / Content Size Fitter to the content root as appropriate for the authored Canvas.
6. Call `Refresh()` after external career or ownership changes.

## Remaining integration

- Create and wire the actual production garage Canvas and button prefabs.
- Populate the offer catalog only after purchase prices and starting company funds are approved.
- Import production truck prefabs and validate their physics/workshop setup.
- Decide and implement resale values only after an economy model is approved.
- Validate switching and purchasing in Play Mode, including a failed outgoing-truck save and a missing prefab.

## Verification

`TruckGarageOfferCatalogTests` covers valid offer lookup, duplicate IDs, unknown fleet IDs and negative prices. The tests are source-only and have not been executed in Unity here.
