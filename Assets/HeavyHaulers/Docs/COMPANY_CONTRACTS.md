# Company Contracts — Source Foundation

## Included

- `DeliveryContractDefinition` is a ScriptableObject containing a stable contract ID, display text, required material category, required volume in cubic metres and reward in integer company-fund units.
- `CompanyContractBoard` validates the configured catalog, accepts one contract at a time, permits cancellation, and validates a delivery before payment.
- `ContractDeliveryZone` detects a truck entering a configured trigger and asks the board to complete the active contract.
- Payloads created by `PayloadMaterialDefinition` now retain their material category through dump-body discharge and payload copies. Legacy payloads without a category are deliberately rejected for contract delivery.
- Delivery requires the truck to be stopped, the dump body to be fully lowered, and the payload material and volume to meet the contract definition.
- Payment is routed through `CompanySaveSystem.TryAdjustFunds`. If payment persistence fails after the payload is cleared, the board attempts to restore the payload and reports a restoration failure explicitly.

## Unity setup

1. Create contract assets with **Assets → Create → Heavy Haulers → Contracts → Delivery Contract**.
2. Enter unique IDs, material categories, required volumes and reward units. No production prices or reward values are supplied by code.
3. Add `CompanyContractBoard` to a career/gameplay manager and assign the initialized `CompanySaveSystem` and contract definitions.
4. Add a collider to each delivery site, enable **Is Trigger**, add `ContractDeliveryZone`, and assign the board.
5. Ensure truck colliders are children of the same root GameObject that owns `TruckVehicleController`.

## Explicit limitations

- Accepted contract state is currently runtime-only. It is not yet written into the company career save; quitting or restarting loses the active contract. Do not ship this lifecycle as production-ready until versioned contract progress persistence and recovery are implemented.
- There is no material stockpile, purchase/sourcing, loader, loading interaction, partial delivery, destination-specific capacity, contract expiry, reputation, penalties or customer scheduling yet.
- Delivery currently requires the complete required volume in one load. Excess material is not separately credited.
- A configured reward is a data value in the game's integer fund units; the game currency display and actual economy balance remain unapproved.
- Trigger entry is the delivery-site signal. Final collider sizing, truck stopping tolerance and body interlocks must be validated in Unity Play Mode.
- No Unity compilation or Edit Mode tests have been run in the current environment.

## Tests

`CompanyContractBoardTests` covers catalog validation, duplicate IDs, acceptance exclusivity, cancellation and material identity creation. It does not replace Play Mode validation of trigger geometry, dump-body state, or payment rollback.
