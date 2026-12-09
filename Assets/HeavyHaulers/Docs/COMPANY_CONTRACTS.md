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
6. Add `CompanyContractBoardUI` to a Canvas panel, assign the board, a content root, and a button prefab containing a legacy UI `Text` child. Optionally assign active-contract/status Text fields and a cancel Button. The UI builds available/completed rows, disables new acceptance while another contract is active, and shows persisted delivery progress.

## Explicit limitations

- Accepted contract ID, acceptance timestamp, completed contract IDs and physical delivery progress are stored in career save schema version 5. Version 1–4 career files migrate in memory without discarding funds, owned trucks, contract history, stockpiles or adding empty per-truck state; the next save writes schema 5. Completion updates funds and contract history in one save transaction.
- Material stockpiles and loading stations exist separately; atomic stockpile purchasing is available with explicitly configured integer-unit prices and stopped-truck supplier-zone validation. Physical loader vehicles/animations, destination stock capacity, contract expiry, reputation, penalties and customer scheduling are not implemented yet.
- Partial deliveries can accumulate across visits and trucks as long as the material category and destination match. Excess material is not separately credited.
- Each contract is bound to one configured destination site ID; delivery zones must use the matching ID. A different site cannot add delivery progress or complete the active contract.
- Progress is saved periodically and on normal application pause/quit. If a flush fails during trigger exit or component disable, the board detaches the discharge callback but retains the delivery session and pending volume for retry; it removes the session only after the shared career-save transaction succeeds. This prevents a failed save from silently discarding in-memory delivery progress. Delivery registration requires the truck workshop to reference the exact same CompanySaveSystem as the contract board. Each discharge commits reduced per-truck cargo state and increased contract progress in one career JSON transaction; completion commits final truck state, reward and completed-contract history together. Legacy PlayerPrefs preview trucks are rejected for production delivery rather than risking non-atomic cargo loss.
- A configured reward is a data value in the game's integer fund units; the game currency display and actual economy balance remain unapproved.
- The delivery trigger registers the truck and subscribes to actual dump-body discharge events. Final collider sizing, truck stopping tolerance and body interlocks must be validated in Unity Play Mode.
- No Unity compilation or Edit Mode tests have been run in the current environment.

## Tests

`CompanyContractBoardTests` covers catalog validation, duplicate IDs, acceptance exclusivity, cancellation, saved-contract restoration, material identity, and deferred unregister retention/retry after a failed shared-save commit. `TruckDumpBodyDischargeTests` covers physical discharge events. These do not replace Play Mode validation of trigger geometry, dump-body hydraulics, or payment rollback.


## Vehicle cargo persistence boundary

Truck payload volume, density, material category and centre of mass are stored in the per-truck workshop state (version 6) inside the company career save when the garage injects `CompanySaveSystem`. For production-owned trucks, physical discharge progress and the updated truck state are committed together through the career save transaction. The isolated PlayerPrefs preview fallback still cannot provide this cross-system atomicity.


## Atomic delivery enforcement

The delivery board rejects trucks whose workshop is not configured with the same `CompanySaveSystem` instance. This is intentional: physical discharge changes the truck payload before the discharge event is recorded, so both the reduced payload and increased contract progress must be committed in one transaction. Final completion likewise commits the truck's final payload state, reward and contract history together. Do not use the legacy PlayerPrefs workshop fallback for production contract deliveries.
