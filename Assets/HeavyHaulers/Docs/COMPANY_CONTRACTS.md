# Company Contracts — Source Foundation

## Included

- `DeliveryContractDefinition` is a ScriptableObject containing a stable contract ID, display text, destination site ID, required material category, required volume in cubic metres and reward in integer company-fund units.
- `CompanyContractBoard` validates the configured catalog, accepts one contract at a time, permits cancellation, and validates a delivery before payment.
- `ContractDeliveryZone` detects a truck entering a configured trigger and asks the board to complete the active contract.
- Payloads created by `PayloadMaterialDefinition` now retain their material category through dump-body discharge and payload copies. Legacy payloads without a category are deliberately rejected for contract delivery.
- Delivery requires the truck to be stopped, the dump body to be fully lowered, and the payload material and volume to meet the contract definition.
- Payment and completion history are committed together through `CompanySaveSystem.TryCompleteActiveContract`. If the save fails after the payload is cleared, the board attempts to restore the payload and reports a restoration failure explicitly.

## Unity setup

1. Create contract assets with **Assets → Create → Heavy Haulers → Contracts → Delivery Contract**.
2. Enter unique IDs, material categories, required volumes and reward units. No production prices or reward values are supplied by code.
3. Add `CompanyContractBoard` to a career/gameplay manager and assign the initialized `CompanySaveSystem` and contract definitions.
4. Add a collider to each delivery site, enable **Is Trigger**, add `ContractDeliveryZone`, and assign the board.
5. Ensure truck colliders are children of the same root GameObject that owns `TruckVehicleController`.

## Explicit limitations

- Accepted contract ID, acceptance timestamp and completed contract IDs are stored in career save schema version 2. Version 1 career files migrate in memory without discarding funds or owned trucks; the next save writes schema 2. Completion updates funds and contract history in one save transaction.
- There is no material stockpile, purchase/sourcing, loader, loading interaction, partial delivery, destination-specific capacity, contract expiry, reputation, penalties or customer scheduling yet.
- Delivery currently requires the complete required volume in one load. Excess material is not separately credited.
- Each contract is bound to one configured destination site ID; delivery zones must use the matching ID. A different site cannot complete the active contract.
- A configured reward is a data value in the game's integer fund units; the game currency display and actual economy balance remain unapproved.
- Trigger entry is the delivery-site signal. Final collider sizing, truck stopping tolerance and body interlocks must be validated in Unity Play Mode.
- No Unity compilation or Edit Mode tests have been run in the current environment.

## Tests

`CompanyContractBoardTests` covers catalog validation, duplicate IDs, acceptance exclusivity, cancellation and material identity creation. It does not replace Play Mode validation of trigger geometry, dump-body state, or payment rollback.


## Vehicle cargo persistence boundary

Truck payload volume, density, material category and centre of mass are now stored in the per-truck workshop save (version 6). Delivery saves the truck after clearing its cargo, then commits the company reward and completed-contract record. These writes are in separate storage systems (PlayerPrefs and the career JSON file), so a process crash between them can still leave a cross-system mismatch. A unified transactional save is required before release.
