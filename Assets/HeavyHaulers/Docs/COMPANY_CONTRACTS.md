# Company Contracts — Source Foundation

## Included

- `DeliveryContractDefinition` is a ScriptableObject containing a stable contract ID, display text, destination site ID, required material category, required volume in cubic metres and reward in integer company-fund units.
- `CompanyContractBoard` validates the configured catalog, accepts one contract at a time, permits cancellation, and listens for actual material discharge while the truck is inside the assigned destination site.
- `ContractDeliveryZone` registers trucks inside a destination trigger. The board counts only material physically discharged by the dump-body controller, and only the contract's required material at its assigned site.
- Payloads created by `PayloadMaterialDefinition` now retain their material category through dump-body discharge and payload copies. Legacy payloads without a category are deliberately rejected for contract delivery.
- Delivery completes only after the required material volume has physically discharged at the assigned site, the truck has stopped, and the dump body is fully lowered. Material still in the truck is not counted as delivered.
- Reward payment, active-contract clearing and completed-contract history are committed together through `CompanySaveSystem.TryCompleteActiveContract`. Physical cargo is discharged by the dump-body system; the board does not magically clear the truck's payload.

## Unity setup

1. Create contract assets with **Assets → Create → Heavy Haulers → Contracts → Delivery Contract**.
2. Enter unique IDs, material categories, required volumes and reward units. No production prices or reward values are supplied by code.
3. Add `CompanyContractBoard` to a career/gameplay manager and assign the initialized `CompanySaveSystem` and contract definitions.
4. Add a collider to each delivery site, enable **Is Trigger**, add `ContractDeliveryZone`, and assign the board.
5. Ensure truck colliders are children of the same root GameObject that owns `TruckVehicleController`.

## Explicit limitations

- Accepted contract ID, acceptance timestamp, completed contract IDs and physical delivery progress are stored in career save schema version 4. Version 1–3 career files migrate in memory without discarding funds, owned trucks, contract history or stockpiles; the next save writes schema 4. Completion updates funds and contract history in one save transaction.
- Material stockpiles and loading stations exist separately; physical loader vehicles/animations, material purchasing, destination stock capacity, contract expiry, reputation, penalties and customer scheduling are not implemented yet.
- Partial deliveries can accumulate across visits and trucks as long as the material category and destination match. Excess material is not separately credited.
- Each contract is bound to one configured destination site ID; delivery zones must use the matching ID. A different site cannot add delivery progress or complete the active contract.
- Progress is saved periodically and on normal application pause/quit. Legacy PlayerPrefs fallback remains non-atomic and is intended only for isolated test/preview trucks; production owned trucks must receive the career save from the garage spawn service.
- A configured reward is a data value in the game's integer fund units; the game currency display and actual economy balance remain unapproved.
- The delivery trigger registers the truck and subscribes to actual dump-body discharge events. Final collider sizing, truck stopping tolerance and body interlocks must be validated in Unity Play Mode.
- No Unity compilation or Edit Mode tests have been run in the current environment.

## Tests

`CompanyContractBoardTests` covers catalog validation, duplicate IDs, acceptance exclusivity, cancellation, saved-contract restoration and material identity. `TruckDumpBodyDischargeTests` covers physical discharge events. These do not replace Play Mode validation of trigger geometry, dump-body hydraulics, or payment rollback.


## Vehicle cargo persistence boundary

Truck payload volume, density, material category and centre of mass are stored in the per-truck workshop save (version 6). During delivery, the truck's reduced payload is saved before its accumulated physical discharge is committed to career schema v4. The workshop state and career progress use separate stores (PlayerPrefs and career JSON), so a process crash between the two writes can still leave a cross-system mismatch. A unified transactional save is required before release.
