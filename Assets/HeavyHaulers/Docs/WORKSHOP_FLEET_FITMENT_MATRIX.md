# Launch Fleet Workshop Fitment Matrix

Status: engineering inventory and release gate. This document distinguishes a sourced factory configuration from a physically verified replacement part. A factory specification does not, by itself, prove that an aftermarket component can be installed on a particular chassis.

## Rules applied to every truck

1. Direct-fit parts need measured dimensions, a matching mounting interface, and verified operating/load ratings.
2. Fabricated fitments need measured clearance plus a named adapter part that exists in the workshop catalogue and is installed in the same build. A text note alone is not an adapter.
3. A replacement must preserve the truck's rated axle, chassis, brake, clutch, cooling, and payload limits. No generic performance multiplier can override a component rating.
4. Prototype gameplay upgrades remain blocked until the exact truck-specific fitment and physics data are supplied.
5. A factory-listed alternative may be selectable as a configuration only when the source identifies that exact truck family/variant. Exact physical interchange, mounts, clutch/bellhousing, PTO and controls remain separate checks.
6. Unknown values stay unknown. No fabricated dimensions, prices, torque curves, ratios, adapter sizes, or installation clearances are allowed.
7. Fitment approval and physics/visual approval are separate gates. A saved selection does not imply that a production mesh, WheelCollider, animation, or calibrated physics effect exists.

## Current catalogue inventory

| Workshop part | Current status | Release decision |
|---|---|---|
| Engine rebuild Stage 1 | Generic gameplay prototype; no per-truck engine build, torque curve, dimensions or calibration | Blocked |
| Turbocharger upgrade | Generic prototype; exact turbo, fuelling, exhaust, oil/coolant plumbing and engine limits absent | Blocked |
| High-flow air filter | Generic prototype; filter dimensions, sealing interface and filtration data absent | Blocked |
| Exhaust-brake assembly | Generic prototype; truck-specific exhaust integration and control evidence absent; Shacman already has an exhaust brake | Blocked; never duplicate on Shacman |
| Charge-air cooler | Generic prototype; core dimensions, pressure drop, pipe interfaces and heat rejection absent | Blocked |
| Heavy-duty radiator | Generic prototype; dimensions, fan/shroud, hose interfaces and heat rejection absent | Blocked |
| Short/tall final-drive option | Generic ratio multiplier, not a sourced ring-and-pinion set | Blocked |
| Heavy-duty clutch | Generic capacity multiplier; clutch diameter alone is insufficient without spline, cover, flywheel and bellhousing data | Blocked |
| Limited-slip differential | Generic prototype; axle family, carrier, spline, ratio and load rating absent | Blocked |
| Heavy-duty / comfort springs | Generic spring multipliers; leaf dimensions, rate, eye/shackle, axle load and travel data absent | Blocked |
| Heavy-duty dampers | Generic prototype; extended/compressed length, mounts, stroke and damping curves absent | Blocked |
| Anti-roll kit | Generic prototype; axle geometry, brackets, bar rate and articulation/clearance absent | Blocked |
| High-friction linings | Generic brake multiplier; lining compound, shoe/pad geometry and brake thermal limits absent | Blocked |
| Brake chamber/foundation overhaul | Generic service placeholder; exact brake architecture and component part numbers needed | Blocked as an upgrade; ordinary maintenance remains separate |
| All-terrain / highway tyres | Generic tyre-grip multipliers; no size, rim, load/speed rating or clearance records | Blocked |
| Ural KAMA-1260-2 425/85R21 156G | Verified Ural tyre record; 310-533 rim, load index 156, speed 90 km/h, published dimensions/radius/pressure | Configuration selectable; physics/visual swap pending |
| Ural O-184 425/85R21 156J | Verified Ural tyre record; 310-533 rim, load index 156, speed 100 km/h, published dimensions/radius/pressure | Configuration selectable; pressure must follow tyre/load tables; physics/visual swap pending |
| Ural HILO KT666 425/85R21 156 | Verified Ural aftermarket tyre record; size/rim/load/speed/dimensions/pressure documented | Configuration selectable; physics/visual swap pending |
| Wheel spacer kit | Generic track-width multiplier; wheel offset, stud length, hub pilot, bearing leverage and legal clearance absent | Blocked |
| Lightweight/reinforced chassis kits | Generic mass changes; no structural drawings, section modulus, metallurgy or approved load ratings | Blocked |
| Auxiliary fuel tank | Generic +120 L option; tank envelope, mounts, plumbing, venting, protection and homologation absent | Blocked |
| Reinforced/high-capacity dump body | Generic body mass/volume changes; body tare, subframe, hinge, hoist geometry and axle distribution absent | Blocked |
| Ural ZF 9S1310TO gearbox | Factory-listed Ural option; default configuration, 9 forward gears | Selectable configuration; ratios and exact interface/build sheet pending |
| Ural KP-1105 gearbox | Factory-listed Ural alternative; replaces ZF option, 5 forward gears | Selectable configuration; ratios and exact interface/build sheet pending |

## Truck-by-truck engineering matrix

### DAF 1600 F218

| Assembly | Evidence in project | Missing before a workshop replacement can be approved |
|---|---|---|
| Engine | DAF 615 family; DF naturally aspirated and DTD turbo alternatives | Exact installed variant, engine number/build, torque curve, turbo plumbing and mount dimensions |
| Gearbox/driveline | S5-35/2 or AK5-35/2 family alternatives; exact installed box not selected | Exact gearbox, ratios, bellhousing, input spline, clutch match, prop-shaft lengths and flange pattern |
| Clutch | 310 mm DF or 350 mm DTD reference alternatives | Exact engine/gearbox combination, spline, flywheel, cover, release bearing and pedal actuation |
| Axles | DAF 1635 rear axle; published 5.14/5.72/6.33 ratios | Exact axle and ratio, hub/wheel interfaces, load rating and brake-end configuration |
| Brakes | Three materially different architectures are listed: vacuum hydraulic single circuit; air-assisted hydraulic dual circuit; air-operated mechanical dual circuit with rear spring brakes | Exact F218 chassis brake variant, master/booster/chambers, drums, lining dimensions and parking brake |
| Suspension/chassis | Leaf springs | Spring pack dimensions/rate, axle rating, hanger/shackle geometry, damper lengths and chassis mounting points |
| Wheels/tyres | 6.5x20 or 7.5x20 rims; 9.00x20 or 10.00x20 14-ply tyres in manual alternatives | Exact rim/tyre selection, offset, stud pattern, load/speed ratings and body/fender clearance |
| Dump body/PTO | 6 m³ game body baseline only | Exact body tare/subframe, hinge, hoist cylinder, PTO/pump, reservoir, valve and hydraulic pressure/flow |

**Workshop decision:** no non-original DAF powertrain, axle, brake, suspension, wheel or body part is approved yet. First identify the exact F218 build variant; the factory alternatives cannot be mixed into one assumed truck.

### Toyota DA116 (1976)

| Assembly | Evidence in project | Missing before a workshop replacement can be approved |
|---|---|---|
| Engine | Toyota 2D six-cylinder diesel, 6.494 L | Exact engine suffix, output/torque curve, mounts, flywheel and cooling interfaces |
| Gearbox | Toyota DA116-H catalogue lists 5FD, five-speed shift type | Exact chassis suffix, gearbox ratios, bellhousing, input spline, clutch and prop-shaft interfaces |
| Clutch | No confirmed diameter for selected 1976 build | Diameter, spline, cover, release mechanism and torque capacity |
| Axles/differential | Exact axle family and ratio not confirmed | Axle code, ratio, carrier, spline, hub and rated loads |
| Brakes | Air-brake parts appear for some DA115/116 variants | Exact 1976 chassis brake code and whether air, hydraulic or assisted system is installed |
| Suspension/chassis | Not confirmed for exact build | Frame dimensions, spring pack, mounts, axle ratings, steering clearance and damper travel |
| Wheels/tyres | Not confirmed | Rim diameter/width, offset, PCD, hub pilot, tyre size/load/speed ratings and clearance |
| Dump body/PTO | 6 m³ game body baseline only | Body tare/subframe, hinge/hoist, PTO, pump, hydraulic circuit and axle distribution |

**Workshop decision:** all replacement assemblies remain blocked until the exact DA116 suffix and brake/chassis variant are identified. Do not assume the air-brake parts catalogue proves the selected truck has air brakes.

### Shacman F3000 6x4

| Assembly | Evidence in project | Missing before a workshop replacement can be approved |
|---|---|---|
| Engine | Weichai WP10.380E22, 9.726 L, 380 hp | Matching engine serial/build, full torque curve, mounts and exact cooling/charge-air limits |
| Gearbox | FAST 12JSD200T-B recorded for selected reference | Gear ratios/reverse, input/output spline, bellhousing, clutch cover and prop-shaft flange data |
| Clutch | 430 mm reference | Exact clutch kit/spline/flywheel/release system and torque rating |
| Axles | 6x4 tandem; reported rear ratio 5.262; axle ratings recorded | Exact HANDE/MAN axle variant, inter-axle/differential options, carrier/spline and hub interfaces |
| Brakes | Dual-circuit air brakes, spring parking brake and exhaust brake | Exact chamber/diaphragm sizes, drum/cam/lining dimensions, ABS sensor/ring and compressor/air-dryer specs |
| Suspension/chassis | Leaf springs; front/rear axle ratings documented | Spring pack dimensions/rates, hanger geometry, dampers, anti-roll geometry and frame brackets |
| Wheels/tyres | Not yet exact-variant locked | Rim, offset, PCD, hub pilot, tyre size/load/speed and dual-wheel clearance |
| Dump body/PTO | 16 m³ game body baseline | Body tare, subframe, hinge, hoist cylinder, PTO/pump flow/pressure, reservoir and valve interfaces |

**Workshop decision:** no duplicate exhaust-brake upgrade. A different gearbox, clutch, axle or brake component requires exact F3000 build compatibility; same brand/model family is not sufficient.

### Renault Kerax 380.34 6x4

| Assembly | Evidence in project | Missing before a workshop replacement can be approved |
|---|---|---|
| Engine | Renault DXi 11 family, 10.8 L | Exact engine rating/build, torque curve, turbo/cooling and mounting interfaces |
| Gearbox | ZF 16S1830 is a research candidate only | Confirm installed box, exact ratio set, bellhousing, input spline, output flange and PTO provision |
| Clutch | 430 mm appears in a third-party candidate sheet only | Authenticated clutch specification, spline, cover, flywheel and release system |
| Axles | 6x4; PMR3361 tandem/hub reduction is a research candidate | Exact axle/tandem code, ratio, hub reduction, locks, carrier, shafts and ratings |
| Brakes | Exact service-brake architecture not confirmed | Exact air/hydraulic architecture, chambers, discs/drums, ABS/EBS and parking brake |
| Suspension/chassis | Not confirmed for selected build | Frame variant, spring/air-suspension type, axle loads, mounts and travel |
| Wheels/tyres | Not confirmed | Rim/hub/offset, tyre size/load/speed and clearance |
| Dump body/PTO | 16 m³ game body baseline | Exact body/subframe/hoist and engine/gearbox PTO pump configuration |

**Workshop decision:** keep gearbox, clutch, axle and brake upgrades blocked. Do not promote third-party candidate sheet data into confirmed production fitment.

### Hino 700 ZS 4041 6x4

| Assembly | Evidence in project | Missing before a workshop replacement can be approved |
|---|---|---|
| Engine | E13C-YR, 12.913 L, 404 hp, approx. 1,618 Nm project reference | Matching 4041 engine build torque curve and exact accessory interfaces |
| Gearbox | ZF 16S1830, 16 forward + 2 reverse | Exact variant ratios, clutch/bellhousing/spline and PTO interface |
| Clutch | 430 mm reference | Exact clutch kit, spline, cover/flywheel and torque rating |
| Axles | Tandem double-drive rear axles, inter-axle lock, 5.410 ratio reference | Exact axle code, inter-wheel lock availability, hub reduction, shaft and carrier dimensions |
| Brakes | Full-air dual-circuit S-cam drum service brakes, rear spring parking/emergency brakes, ABS and air dryer | Exact chamber, slack adjuster, drum, lining, compressor, ABS sensor and valve part numbers |
| Suspension/chassis | Exact spring/axle package not fully confirmed | Spring pack, hanger, damper and anti-roll mounting geometry |
| Wheels/tyres | Exact selected wheel/tyre build not locked | Rim, offset, PCD, hub pilot, tyre load/speed ratings and clearance |
| Dump body/PTO | 18 m³ game body baseline | Body tare/subframe, hinge, hoist, PTO/pump, tank, valve and axle load distribution |

**Workshop decision:** do not infer ZS 4041 engine-specific details from a ZS 4141 brake/engine sheet. Brake architecture is documented, but replacement part numbers and physical fitment still need exact variant evidence.

### Ural NEXT 55571-5121-74 6x6

| Assembly | Evidence in project | Missing before a workshop replacement can be approved |
|---|---|---|
| Engine | YaMZ-53613-10, 6.65 L, 310 hp, approx. 1,226 Nm | Full torque curve, engine mount envelope and exact accessory interfaces |
| Gearbox | ZF 9S1310TO (9-speed) or KP-1105 (5-speed) factory-listed alternatives | Both ratio sets/reverse ratio, clutch/bellhousing, input/output spline, mounting/crossmember and exact shift hardware |
| Transfer case/driveline | 2-speed High 1.04 / Low 2.15; 7.49 drive axle ratio; 6x6; inter-axle, middle and rear inter-wheel lock hardware | Transfer-case model/shaft/flange dimensions, lock actuator/control wiring and full axle geometry |
| Clutch | No exact clutch diameter confirmed in current selected build | Matching clutch/flywheel/release system for each gearbox option |
| Brakes | Pneumatic service brakes, ABS and pneumatic parking control | Exact chamber, drum, lining, compressor and ABS component dimensions |
| Suspension/chassis | Heavy-duty leaf springs, three driven axles | Spring rates/dimensions, axle loads, damper lengths, articulation limits and chassis hard points |
| Wheels/tyres | 425/85R21; 310-533 (12.00-21) disc wheel, 100 mm offset; KAMA-1260-2, O-184 and HILO KT666 tyre options | Wheel-to-hub/stud verification for alternate rims; tyre pressure/load tables; tyre-specific physics and visuals |
| Dump body/PTO/hydraulics | 8 m³ bucket, 8.5 m³ box, 10 m³ bucket, 11.5 m³ box; tailgate/angle variants; factory supplement lists gearbox-PTO pump alternatives, telescopic lift cylinder, angle limiter, reservoir/filter and remote electro-pneumatic controls | Exact pump variant/build sheet, PTO drive ratio, pump mounting/shaft, cylinder stroke/mounts, valve porting/flow/pressure, tank/filter sizes and control wiring |

**Workshop decision:** three tyre configurations and the two factory gearbox configurations are catalogued. Gearbox ratio/physical interchange and tyre physics/visuals remain pending. The hydraulic system is a known assembly family, but no specific pump/cylinder/valve kit is approved until the exact factory supplement/build combination is selected.

## Adapter and supporting-part policy

The workshop now distinguishes a fabrication description from a real adapter item. A fabricated fitment must reference a concrete part ID in `requiredAdapterPartId`; the candidate build must include that part, the part must use the `MountingAdapter` category, expose the same `adapterInterfaceId`, and its own truck fitment record must pass validation. A part cannot be approved merely because a note says "adapter required".

No adapter has been invented for the six trucks in this pass. Candidate supporting systems to investigate once matching drawings/build sheets are available include:

- Gearbox-to-clutch/flywheel/bellhousing adapter or matched clutch kit.
- Gearbox crossmember, mount brackets and prop-shaft flange/length conversion.
- Axle spring-seat, U-bolt, hanger and shock-mount adapters.
- Wheel hub-centric rings, correct stud hardware or wheel offset solutions (only where engineering drawings prove safe).
- Brake chamber brackets, air-line/valve adapters and ABS sensor interfaces.
- Engine radiator/intercooler hose, charge-air pipe, exhaust and intake adapters.
- PTO flange/drive adapters, hydraulic pump mounts, hose/manifold adapters, reservoir/filter and body-control wiring.
- Dump-body subframe, hinge, hoist-cylinder clevis and hydraulic valve mounting kits.

These are investigation categories, not approved purchasable parts. Each must receive dimensions, material/strength specification, fastener grade, operating pressure/load, clearance and installation procedure before being exposed as compatible.

## Implementation status

- [x] Separate direct-fit, fabricated, unverified and incompatible classifications.
- [x] Require a concrete adapter part ID and fabrication procedure for a fabricated record.
- [x] Require the named adapter part to be installed in the same candidate build.
- [x] Reject generic prototype upgrades from production installation.
- [x] Record the six launch trucks and their known component interfaces/unknowns.
- [x] Register three measured Ural tyre configurations and two factory gearbox options.
- [ ] Populate per-truck measurements and verified mounting interfaces for all remaining production parts.
- [ ] Add adapter inventory only when real dimensions and structural/operating evidence exist.
- [ ] Implement production mesh swaps, wheel/tyre physics, brake/clutch/gearbox hardware effects and hydraulic assembly variants.
- [ ] Execute the Editor test suite and Unity build on a Unity-capable desktop; source-level changes alone are not a Unity compile.

## Release gate

Until the remaining per-truck records are populated, the workshop must show those parts as unavailable/under engineering review rather than letting a player install a plausible-looking but unverified combination.
