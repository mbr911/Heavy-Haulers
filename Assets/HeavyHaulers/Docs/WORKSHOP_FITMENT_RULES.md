# Workshop Part Fitment Rules

## Approved project policy

The workshop supports both manufacturer-listed equipment and non-original parts. A part does not need to be sold by the truck manufacturer, but it must be physically and mechanically compatible with the exact truck configuration.

## Fitment classifications

- **Direct bolt-on**: measured part envelope fits the verified installation envelope, and the part/truck mounting-interface identifiers match.
- **Requires fabrication**: measured envelope fits, and the record identifies the adapter plus the fabrication procedure required before installation.
- **Unverified**: rejected until dimensions and interface evidence are supplied.
- **Incompatible**: rejected.

Envelope checks compare all three measured dimensions while allowing the part to be rotated into the available space. A small 5 mm tolerance is reserved for measurement rounding; it is not a substitute for real installation clearance.

## Per-truck evidence

A part may carry multiple fitment records, one per truck. Each record identifies:
- truck ID;
- fitment classification;
- measured part envelope in metres;
- verified available installation envelope in metres;
- mounting-interface IDs for direct-fit parts; or
- adapter ID and fabrication description for modified installations.

If a part contains fitment records, the workshop requires a matching record for the selected truck and validates it before preview, installation, build restore, or removal validation. A broad compatible-truck list cannot override a failed engineering record.

## Current implementation boundary

The engineering validator and workshop integration are in place. Existing starter-catalogue entries still use their legacy compatible-truck lists and remain marked as prototype gameplay parts; no dimensions or mounting interfaces have been invented for them. They must receive measured per-truck records before being represented as engineering-verified upgrades.

No Ural-specific aftermarket part is declared compatible yet. The Ural fitment records must be populated only after dimensions, mounting points, clearances, load paths, and required adapters are established from real component evidence.

## Physical-effects requirement

Fitment approval is separate from physics approval. A fitted component that changes mass, centre of gravity, track, power, torque, braking, suspension, cooling, or payload must also have evidence-backed physical values before those effects are applied to the vehicle.
