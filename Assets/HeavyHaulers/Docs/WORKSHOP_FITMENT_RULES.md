# Workshop Part Fitment Rules

## Approved project policy

The workshop supports both manufacturer-listed equipment and non-original parts. A part does not need to be sold by the truck manufacturer, but it must be physically and mechanically compatible with the exact truck configuration.

## Fitment classifications

- **Direct bolt-on**: measured part envelope fits the verified installation envelope, and the part/truck mounting-interface identifiers match.
- **Requires fabrication**: measured envelope fits, and the record identifies a concrete workshop adapter part ID plus the fabrication procedure required before installation. The adapter must be installed in the same candidate build and must pass its own truck-specific fitment validation.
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
- adapter ID, required workshop adapter part ID, and fabrication description for modified installations.

If a part contains fitment records, the workshop requires a matching record for the selected truck and validates it before preview, installation, build restore, or removal validation. A broad compatible-truck list cannot override a failed engineering record.

## Current implementation boundary

The engineering validator and workshop integration are in place. Fabricated fitments now require a concrete `requiredAdapterPartId`; build validation rejects the main part unless that adapter exists in the catalogue, uses the mounting-adapter category, exposes the exact matching adapter interface ID, is installed in the same build, and passes its own fitment check. Existing generic starter-catalogue entries still use legacy compatibility lists and remain marked as prototype gameplay parts. They have no measured dimensions or mounting-interface evidence and are blocked from installation. They must receive measured per-truck records before being promoted to production workshop upgrades.

The Ural workshop contains three measured tyre configurations: factory replacement KAMA-1260-2, O-184 and aftermarket HILO KT666. Each is validated against the documented 425/85R21 size, 310-533 rim, load index, speed rating, overall diameter and section width. The Ural also has the two factory-listed gearbox configurations (ZF 9S1310TO and KP-1105); their exact ratios and physical clutch/bellhousing installation interfaces remain open. Tyre selections do not yet change wheel visuals or physics. No other non-tyre aftermarket part is approved until its mounting points, clearances, load paths and any adapter requirements are evidenced.

## Physical-effects requirement

Fitment approval is separate from physics approval. A fitted component that changes mass, centre of gravity, track, power, torque, braking, suspension, cooling, or payload must also have evidence-backed physical values before those effects are applied to the vehicle.


## Ural NEXT 55571-5121-74 — verified tyre fitments

The truck's documented tyre size is **425/85R21**. The Ural NEXT wheel specification uses disc wheel **533-310 (310-533), 12.00-21**, with 100 mm wheel offset. Tyre-to-rim compatibility uses the 310-533 rim size; the 100 mm offset belongs to the wheel-to-hub interface and must not be treated as part of the tyre bead specification.

Three tyre configurations have been added to the Ural workshop catalogue:

- **KAMA-1260-2 425/85R21 156G** — factory replacement. Ural's change notice replaces KAMA-1260 with KAMA-1260-2 while retaining the same size. The tyre catalogue specifies load index 156 (4,000 kg), speed category G (90 km/h), static loaded radius 585 mm and 560 kPa nominal pressure.
- **O-184 425/85R21 156J** — cross-country tyre listed in Ural NEXT family tyre documentation. Its manufacturer data specifies recommended rim 310-533, load index 156 (4,000 kg), speed J (100 km/h), static loaded radius 580 mm and 490 kPa tyre pressure.
- **HILO KT666 425/85R21 18PR 156** — non-original aftermarket tyre. Its technical sheet specifies 12.00-inch rim, 1,260 mm overall diameter, 425 mm section width, 4,000 kg load, 90 km/h and 550 kPa standard pressure. It matches the truck's tyre size, rim and minimum load/speed ratings. Its static loaded radius is not published, so no radius value is invented or applied.

Both meet the truck's 425/85R21 size, 310-533 rim, 156 load-index and 85 km/h vehicle top-speed requirements. The O-184 has a different loaded radius and tyre pressure, so the truck's central tyre-inflation pressure must follow the tyre and vehicle load tables; do not reuse the KAMA pressure blindly.

**Physics boundary:** these selections currently change the saved workshop configuration and verified fitment metadata only. They do not yet swap a 3D tyre mesh, change WheelCollider radius, or apply a different friction/rolling-resistance curve. Those effects remain neutral until the tyre-specific physics and visual assets are implemented and measured.

### Sources

- Ural factory change notice replacing KAMA-1260 with KAMA-1260-2: https://shop.uralaz.ru/upload/iblock/061/10yhgu7vtflamua2v9ojgg8rltipveyp.pdf
- KAMA 2024 technical catalogue (425/85R21 KAMA-1260-2, load/speed/radius/pressure/rim): https://www.td-kama.com/upload/kama_catalog_2024_web.pdf
- Ural NEXT technical manual wheel/rim specification: https://shop.uralaz.ru/upload/iblock/c55/4tyhl8axu43yr63xwl12d2jhbabhw8yu.pdf
- Ural NEXT family manual tyre alternatives for 55571 series: https://ural-tsvostok.ru/servis-zapchasti/servisnoe-obslujivanie/tech-dokumentaciya/rukovodstva/docs/re_21.02.20.pdf
- O-184 manufacturer technical data: https://www.truck-sc.ru/katalogi-proizvoditeley/Tyrex.pdf
- HILO KT666 tyre technical data: https://www.tnr-international.com/products/radial-otr/hilo-425-85r21-kt666/


## Whole-fleet fitment inventory

The six-truck component-by-component inventory, including known interfaces, unresolved build variants, candidate adapter families and release gates, is maintained in [WORKSHOP_FLEET_FITMENT_MATRIX.md](WORKSHOP_FLEET_FITMENT_MATRIX.md). Do not expose candidate adapters as purchasable parts until their dimensions, materials, fasteners, load/pressure ratings and installation procedure are documented.
