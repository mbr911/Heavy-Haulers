# Company Save and Owned-Truck Records

## Implemented source foundation

`CompanySaveSystem` stores the career-level company balance, owned-truck records, active truck, contract history/progress, material stockpiles and per-truck serialized state. The save is JSON under Unity's `Application.persistentDataPath`, with a versioned schema and a `.bak` recovery copy.

The current schema is **v5**. Money is stored as integer currency units. The game's currency name, display formatting, starting balance and vehicle prices have not been approved; callers must supply values rather than relying on invented prices.

Each owned truck record contains:
- a unique ownership ID;
- the approved fleet truck ID;
- acquisition cost in integer currency units;
- acquisition timestamp in UTC Unix seconds;
- a serialized vehicle-state JSON field.

The service supports:
- creating a new career with an explicitly supplied starting balance and optional starter truck;
- purchasing only an approved fleet identity when funds are sufficient;
- selecting and selling only trucks present in the owned fleet;
- checked income and expense transactions;
- saving on application pause and quit in addition to immediate transaction saves;
- contract acceptance, cancellation, delivery progress and completion history;
- persistent material stockpiles with material-category and volume validation;
- recovery from the previous backup when the primary JSON file is missing, unreadable or invalid;
- migration from career schemas v1 through v4 to v5 without discarding the existing company, fleet, contract or stockpile data.

A new career cannot overwrite an existing primary or backup save. The game must explicitly handle the existing career before offering a new-career flow.

## Vehicle identity, garage spawning and workshop persistence

The source integration is implemented through:
- `TruckInstanceIdentity` for a stable owned-truck ID;
- `TruckPrefabCatalog` for mapping approved truck IDs to prefab references and validating required root components;
- `TruckGarageSpawnService` for spawning the active or another owned truck;
- `TruckWorkshopSystem` for loading and saving per-truck workshop and vehicle state through the injected company save.

The spawn service assigns the ownership ID before injecting the career save into the workshop. This ensures that the workshop loads the state belonging to the selected owned-truck record rather than a temporary runtime identity. When switching vehicles, it saves the outgoing truck first; if that save fails, it refuses to destroy the current truck or complete the switch.

The saved vehicle state currently includes workshop part IDs, selected dump-body configuration, fuel, powertrain temperatures and wear, and payload volume/density/centre of mass/material identity. Vehicle-state JSON is limited to 1 MB and is checked for a supported version, required part-ID collection and finite physical values before it can be committed with a career transaction. A legacy per-truck PlayerPrefs record can be migrated into the career save on first load. PlayerPrefs remains a fallback for isolated preview/test objects that are not connected to a company save.

**Unity asset integration is not complete:** no production truck prefab catalog asset or production gameplay scene is present in the repository yet. The source services and validation rules do not mean that truck prefabs have been created, assigned, or tested in Unity.

## Atomic transactions and failure behaviour

The company save exposes transactions that update vehicle state together with:
- company funds (fuel purchases and maintenance);
- material stockpile volume (loading);
- physical contract delivery progress;
- contract reward and completion history.

Production garage-spawned trucks use these transactions when their workshop is connected to the same initialized company save. This avoids the ordinary two-file crash window for those operations. If a transaction fails, its in-memory career values are rolled back; station callers also restore the affected in-memory fuel, payload or wear state where applicable.

The file writer validates the career data, writes a temporary file, preserves the previous valid file as a backup, and attempts backup recovery if replacing the primary file fails.

## Schema history

- **v1:** company funds and owned-truck records.
- **v2:** active contract ID, acceptance timestamp and completed contract IDs.
- **v3:** persistent material stockpiles keyed by stable ID and material category.
- **v4:** active contract delivered material category and accumulated physical discharge volume.
- **v5:** per-owned-truck `vehicleStateJson`.

The loader migrates v1 through v4 sequentially. In particular, v4 records receive an empty central vehicle-state value, after which the workshop may migrate a legacy PlayerPrefs record for that owned truck.

## Verification boundary

Edit Mode tests cover career serialization/migration, ownership validation, backup recovery, funds and stockpile transactions, contract progress/completion, vehicle-state validation, prefab-catalog validation and garage spawning/switching. They have **not** been run in Unity in this environment. C# delimiter checks were performed on the modified source files, but they are not a substitute for Unity compilation or Edit Mode tests.

The repository still needs real production prefab assets, a prefab catalog asset, scene wiring and Unity/Android validation. Do not treat these source foundations as a built or playable APK.


## Career bootstrap preflight

`CompanyCareerBootstrap` now resolves the authoritative save, garage, contract board and delivery zones before loading or creating a career. It rejects missing truck-spawn dependencies and delivery zones without a contract board before changing career state. Initialization is idempotent after success, preventing a second call from spawning another active truck. Unity scene wiring and runtime behaviour still require the consolidated integration session.
