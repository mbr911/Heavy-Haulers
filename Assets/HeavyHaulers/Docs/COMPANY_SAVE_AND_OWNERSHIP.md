# Company Save and Owned-Truck Records

## Implemented source foundation

`CompanySaveSystem` stores the career-level company balance, owned-truck records and active owned truck. The save is JSON under Unity's `Application.persistentDataPath`, with a versioned schema and a `.bak` recovery copy.

The current schema deliberately stores money as integer currency units. The game's currency name, display formatting, starting balance and vehicle prices have not been approved here; callers must supply values rather than relying on invented prices.

Each owned truck record contains:
- a unique ownership ID;
- the approved fleet truck ID;
- acquisition cost in integer currency units;
- acquisition timestamp in UTC Unix seconds.

The service supports:
- creating a new career with an explicitly supplied starting balance and optional starter truck;
- purchasing only one of the six approved fleet identities when funds are sufficient;
- selecting only a truck present in the owned fleet;
- selling an owned truck for an explicitly supplied sale value;
- applying persisted income and expenses through a checked funds transaction API;
- saving on application pause and quit in addition to immediate transaction saves;
- saving and loading the active fleet;
- rejecting duplicate ownership IDs, unknown fleet IDs, negative balances/costs and invalid active-truck references;
- recovering from the previous backup when the primary JSON file is missing, unreadable or invalid.

A new career cannot overwrite an existing primary or backup save. The game must explicitly handle the existing career before offering a new-career flow.

## Spawn and workshop integration still required

The service records ownership; it does not instantiate or render trucks. The future garage/spawn controller must:

1. Load the career save and display only its owned-truck records.
2. Resolve the selected record's truck ID to the matching production prefab.
3. Instantiate the prefab and assign the record's ownership ID through `TruckInstanceIdentity.InitializePersistentId` before the first runtime frame.
4. Set the active ownership ID only after a valid owned truck is selected/spawned.
5. Save workshop configuration and per-truck condition using that same stable ownership ID.
6. Restore the selected truck's fuel, powertrain condition, workshop build and other approved state without duplicating or resetting another truck's record.

The existing workshop component currently maintains its own per-truck PlayerPrefs record. Consolidating that state into the career save is a future integration task; do not assume the new career file already contains installed parts, fuel, condition, payload or vehicle damage.

## Transaction and failure behaviour

Purchase and sale operations update the in-memory state, write the career file, and roll back the in-memory change if the save fails. The file writer first writes a temporary file and preserves the previous valid file as a backup before replacing the primary save.

The career save now includes contract acceptance/completion and physical delivery progress (schema v4), plus persistent material stockpiles (schema v3). Company reputation, employees, general job progress beyond delivery contracts, world position, and offline time simulation remain outstanding.

## Verification boundary

Edit Mode tests are provided for round-trip serialization, invalid ownership records, backup recovery, purchase affordability, purchase/sale/selection and reload behaviour. They have not been run in Unity in this environment.


## Contract identity and completion history (introduced in schema version 2)

Career schema version 2 adds the active contract ID, its acceptance timestamp and a unique list of completed contract IDs. Existing schema version 1 saves migrate with an empty contract history while retaining the company balance and owned-truck records. The current loader continues that migration through schemas 3 and 4 before validation.

Contract acceptance and cancellation are saved with rollback on write failure. Contract completion updates the reward balance, completed-contract history and active-contract fields in one save transaction. This prevents a successful reward payment from being persisted without its corresponding completion record.


## Material inventory (schema version 3)

Career schema version 3 introduced persistent material stockpiles keyed by stable stockpile ID, material category and available cubic metres. The current loader migrates schema-v1, v2 and v3 files to schema v4 while preserving existing funds, trucks and contract history. Stockpile adjustments validate IDs, categories, finite volumes and non-negative inventory, and roll back in-memory changes if the save fails.


## Physical contract delivery progress (schema version 4)

Career schema version 4 stores the active contract's delivered material category and accumulated discharged volume. Version 1–3 files migrate through the required schema steps while preserving funds, owned trucks, contract history and material stockpiles. Contract delivery progress is saved as physical discharge is flushed by the contract board, and completion clears the progress while adding the reward and completed ID in one career-save transaction.


## Owned-truck vehicle state (schema version 5)

Career schema version 5 adds a serialized `vehicleStateJson` field to each owned-truck record. `TruckWorkshopSystem` uses the company career JSON as the primary vehicle-state store when the garage injects the initialized `CompanySaveSystem`. The state includes workshop part IDs, selected dump-body configuration, fuel, powertrain temperatures and wear, payload volume/density/centre of mass and material identity.

Schema-v4 owned-truck records migrate with an empty central vehicle state. On first spawn, the workshop can migrate a legacy per-truck PlayerPrefs record into the career save. PlayerPrefs remains a fallback for isolated test objects or trucks that have not been connected to a company save.

The company save now exposes atomic transactions that update vehicle state together with company funds, material stockpile volume, physical contract delivery progress, or contract reward/completion. Production garage-spawned trucks use these transactions for refuelling, material loading, maintenance and contract delivery. This removes the ordinary two-file crash window for those operations when the central career save is correctly injected.

Vehicle-state JSON is limited to 1 MB per owned truck. A failed transaction restores the in-memory career data and does not commit the associated fund/inventory/progress change.
