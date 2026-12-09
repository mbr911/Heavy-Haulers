# Production Truck Prefab Catalog and Garage Spawn

## Source foundation

- `TruckPrefabCatalog` maps each approved fleet truck ID to its production prefab.
- Catalog validation rejects duplicate IDs, unknown fleet IDs, missing prefab references and prefabs without a root `TruckInstanceIdentity`.
- Complete-fleet validation reports every approved fleet vehicle that has not yet been assigned a prefab.
- `TruckGarageSpawnService` resolves an owned-truck record, instantiates its mapped prefab at a supplied spawn point, injects the persistent ownership ID, and then makes the spawned instance active.
- Selecting a different owned truck updates the career's active ownership ID only after the new prefab has spawned successfully. If saving the selection fails, the newly spawned instance is discarded and the previously active truck is retained.
- Selecting the already active truck reuses its current instance instead of spawning a duplicate.

## Unity setup still required

1. Import each approved truck's production model and build its physics-ready prefab.
2. Add `TruckInstanceIdentity` to the prefab root and keep its serialized persistent ID empty.
3. Create a `TruckPrefabCatalog` asset using **Assets → Create → Heavy Haulers → Vehicles → Truck Prefab Catalog**.
4. Add exactly one entry for each of the six approved fleet IDs and assign the matching prefab.
5. Use **Validate Complete Launch Fleet** in the catalog Inspector and resolve every error.
6. Add `CompanySaveSystem` and `TruckGarageSpawnService` to the persistent gameplay/garage manager; assign the career save, prefab catalog and spawn parent.
7. Call `CompanySaveSystem.Load` before listing or spawning owned trucks. For a new career, supply the approved starting balance and optional starter truck explicitly.
8. Call `TrySpawnActiveTruck` for the saved active vehicle, or `TrySpawnOwnedTruck` when the player selects another owned vehicle.

## Ownership lifecycle

The spawned prefab receives the exact ownership ID from its company record through `TruckInstanceIdentity.InitializePersistentId`. The ID is assigned before the first runtime frame, so the workshop component can load its per-truck build using the correct identity in `Start`.

The prefab catalog does not invent truck prices or create ownership records. The company career service remains responsible for purchase/sale records and funds. The garage UI, dealership pricing, currency display, model assets, prefab physics setup and scene integration are not yet present.

## Verification boundary

Edit Mode tests cover catalog validation and stable identity injection during spawn. They have not been run in Unity here. Production prefab validation and actual vehicle Play Mode behaviour still require the Unity Editor and imported truck assets.
