# MAN TGS 8x4 Tipper — MAN TGS Factory Reference & Preparation

**Status:** Owner-confirmed MAN TGS 8×4 model; approved fleet entry and runtime prefab authoring are committed. Unity prefab generation and Play Mode validation remain pending.  
**Selected runtime reference build:** `TGS 35.400 8x4 BB CH` — MAN TGS 8×4 Medium Height Tipper, UK technical sheet, May 2022.  
**Reference donor:** MAN TGS 8x4 Medium Height Tipper, UK technical sheet issue May 2022.  
**Project branch:** `chatgpt-edits`  
**Date:** 2026-12-13

## 1. Scope and hard constraints

The owner confirmed that the imported model is a MAN TGS 8×4. The exact VIN/build code of the imported asset is not supplied; the selected TGS 35.400 8×4 BB CH is the documented reference configuration used for its initial runtime setup.

The owner's constraint is binding:

- Keep the imported MAN TGS 8x4 model exactly as supplied.
- Keep all four axle groups and eight wheel ends.
- Do not change the wheelbase, track, cab, chassis, dump body, tailgate, or overall body geometry to imitate MAN.
- Only prepare mechanical configurations that can be represented by components/data while preserving the existing mesh.
- MAN TGS 8×4 is now included in `TruckFleetSpecifications` as an approved fleet vehicle.
- The editor installer authors its runtime Rigidbody, chassis/bed collision, eight enabled WheelColliders, four axle groups, powertrain, pneumatic disc-brake model/ABS, fuel, dump controls, identity and workshop components.
- The Atbara release-scene generator now installs the MAN asset package automatically when the runtime prefab is missing, then registers the MAN prefab in the generated garage catalog.

The structured source data is stored in `Assets/HeavyHaulers/Data/MAN_TGS_8x4_MediumHeight_2022_Reference.json`.

## 2. Exact MAN 8x4 reference build

The most useful source is the MAN TGS 8x4 Medium Height Tipper sheet, reference TGS 8X4TIP/10, issued May 2022. It lists these actual 8x4 BB CH variants:

| Factory variant | Engine code | Displacement | Rated power | Peak torque | Peak-torque band |
|---|---|---:|---:|---:|---:|
| TGS 35.400 8x4 BB CH | D1556LF17 | 9.037 L | 400 PS | 1,800 Nm | 1,000–1,500 rpm |
| TGS 35.430 8x4 BB CH | D2676LFAJ | 12.419 L | 430 PS | 2,200 Nm | 930–1,350 rpm |
| TGS 35.470 8x4 BB CH | D2676LFAI | 12.419 L | 470 PS | 2,400 Nm | 930–1,350 rpm |
| TGS 32.510 8x4 BB CH | D26LFAF | 12.419 L | 510 PS | 2,600 Nm | 930–1,350 rpm |

All four are six-cylinder diesel variants in the same 8x4 medium-height tipper family. Rated engine speed is 1,800 rpm. The sheet gives peak torque and its operating band, not a full torque curve; do not fabricate intermediate RPM/torque points.

### Transmission and clutch

- Standard listed transmission: 12-speed MAN TipMatic automated manual.
- Forward ratios: 12.92, 9.98, 7.67, 5.94, 4.57, 3.53, 2.83, 2.19, 1.68, 1.30, 1.00, 0.77.
- Reverse ratios: 12.03 and 9.92.
- The sheet lists an optional 16-speed manual transmission (+69 kg), but does not provide its ratios or selector pattern. It is a research option only until a matching gearbox sheet is found.
- Single-plate clutch, 430 mm.

Do not create a 16-speed REALISTIC gate from the gear count alone. The exact selector topology and pattern are not in this source.

### Axles and differential hardware

- Fixed 8x4 configuration.
- Straight-beam steering axles.
- Rear drive axle family: single reduction.
- Cross-axle and inter-axle differential locks are documented.
- Documented final-drive ratio in the performance table: 3.70:1.
- Rear hub reduction is listed as an optional equipment item (+410 kg); its ratio and exact axle code are not supplied.

The reference sheet confirms hardware locks, but not the exact cab switch arrangement. Do not expose generic lock buttons until the installed hardware/control method is verified.

### Brakes, suspension, wheels

- EBS with ABS.
- Disc service brakes, air dryer, rear-axle spring parking brakes.
- Front and rear bogie: three-leaf parabolic springs with shock absorbers and stabiliser.
- Steel rims 9.00 × 22.5.
- Steer and drive tyres: 295/80R22.5.

This exact build sheet does not list air suspension as an available alternative. MAN's broader construction brochure describes other suspension/axle families, but those are not automatically transferable to this exact 8x4 build.

### Mass, axle ratings and dimensions

| Item | Reference value |
|---|---:|
| Design GVW | 35,000 kg |
| UK legal GVW | 32,000 kg |
| Standard unladen mass | 9,697 kg |
| Front axle group design rating | 14,200 kg |
| Optional front axle group rating | 15,000 kg |
| Rear bogie design rating | 23,000 kg |
| Rear bogie UK legal rating | 19,000 kg |
| Wheelbase | 3,205 mm |
| Front axle spread | 1,759 mm |
| Rear bogie spread | 1,400 mm |
| Cab width over wings | 2,499 mm |
| Cab height laden / unladen | 3,185 / 3,248 mm |

The stated unladen mass includes full fuel and AdBlue tanks and a driver. The runtime authoring uses 9,697 kg as the selected reference-build baseline. The 32,000 kg UK legal GVW less that kerb mass is only a gross-mass budget; it is not a certified payload rating for the imported completed body. Actual body tare, axle load split and payload acceptance remain provisional until Unity geometry and mass validation.

### Fuel, electrical and PTO

- Diesel tank: 300 L.
- AdBlue tank: 35 L.
- Electrical system: 24 V; 110 A alternator; two 12 V 175 Ah batteries.
- NH/4c PTO is listed.

The PTO confirms a PTO interface on the reference vehicle, but this sheet does not state the installed hydraulic pump model, flow, pressure, oil tank capacity, or lift-cylinder dimensions. Those values remain unresolved; the current procedural ram is a visual/gameplay actuator and does not claim a factory hydraulic calibration.


## 2A. Additional factory options and second 8x4 build

A second MAN Truck & Bus UK sheet covers the **TGS 8x4 Normal Height Tipper** (TGS 8X4RIGTIP/10, May 2022). It also retains the same four axle groups and offers TGS 32.400 / 32.430 / 32.470 / 32.510 8x4 BB CH variants. It is a separate chassis build, not a cosmetic body-height switch.

| Item | Medium Height build | Normal Height build |
|---|---:|---:|
| Wheelbase | 3,205 mm | 3,205 or 3,505 mm |
| Front axle spread | 1,759 mm | 1,795 mm (3,205 WB) or 1,759 mm (3,505 WB) |
| Rear bogie spread | 1,400 mm | 1,400 mm |
| Design GVW | 35,000 kg | 34,000 kg |
| UK legal GVW | 32,000 kg | 32,000 kg |
| Rear bogie design rating | 23,000 kg | 21,000 kg |
| Standard unladen mass | 9,697 kg | 9,432 / 9,461 kg by wheelbase |
| Cab height laden / unladen | 3,185 / 3,248 mm | 3,095 / 3,158 mm |

The Normal Height sheet documents these factory optional equipment mass changes: D2676 engine +230 kg; 16-speed manual +69 kg; rear hub-reduction axles +410 kg; TN cab +110 kg; TM cab +125 kg; air conditioning +30 kg; 15,000 kg front axle +38 kg; 9.00 × 22.5 alloy wheels -156 kg; roof beacons +10 kg; rear cab window guard +3 kg.

The Medium Height sheet separately lists its own option deltas. These options are not all automatically interchangeable between builds. The structured JSON keeps the Normal Height build separate. We must compare MAN TGS 8x4's actual axle-centre geometry in Unity before selecting either chassis reference.

## 2B. Tipper PTO and hydraulic configuration

MAN Truck & Bus UK provides a PTO configurator with single-output PTOs for typical tipper applications and twin-output PTOs for tip-and-blow applications. It requires the truck model, engine power, gearbox type/model, PTO torque, PTO ratio, rotation, operating time and mounting location to select a unit. The reference build sheet lists an NH/4c PTO but does not identify a hydraulic pump or hydraulic circuit.

For MAN TGS 8x4, the next data to establish is the required cylinder force/stroke and desired tipping time from the existing mesh/rig, then select a compatible PTO and pump. Until that demand is measured and matched, PTO presence is reference-only: no flow, pressure, pump model or oil tank size is assigned.

## 3. Implemented MAN runtime authoring

| Area | Committed implementation | Evidence status |
|---|---|---|
| Fleet identity | `man-tgs-8x4-medium-height-tipper` registered in the approved fleet | Source committed |
| Model geometry | Original 4-axle / 8-wheel mesh preserved; LOD0 geometry drives wheel and body bounds | Generated by Unity installer, not yet inspected |
| Axles | Axles 1-2 steer; rear tandem axles 3-4 drive; eight enabled WheelColliders | Source authoring committed |
| Suspension | Per-axle sprung-mass setup with parabolic-leaf gameplay calibration | Provisional until Play Mode |
| Engine | D1556LF17, 9.037 L, 400 PS (394.5 hp), 1,800 Nm peak | Factory reference build |
| Gearbox | TipMatic 12-speed with all 12 forward ratios and first reverse ratio | Factory ratios applied; second reverse ratio not represented by the current controller |
| Final drive | 3.70:1 | Factory reference build |
| Brakes | Dual-circuit pneumatic pressure model, disc foundation-brake mode, ABS modulation, rear spring parking brakes | Brake architecture sourced; actuator/friction calibration provisional |
| Fuel | 300 L diesel tank and full starting fill | Factory reference build |
| Dump body | Existing geometry-derived rear hinge, procedural front ram and top-hinged tailgate; moving bed collider | Geometry-derived; hydraulic rates are gameplay calibration |
| Camera | Existing scene follow camera resolves the model's `Steering_Wheel` mesh for cab view | Source path present; visual position awaits Unity check |
| Garage | MAN runtime prefab is registered in `TruckPrefabCatalog`; Atbara scene authoring preserves the MAN entry | Source committed; Unity asset generation pending |

The body volume is estimated from the imported dump-body bounds. The payload ceiling is calculated from the reference 32,000 kg legal GVW less the 9,697 kg unladen baseline; it is not represented as a certified completed-body payload. Compressor delivery, full torque curve, AdBlue simulation, PTO pump flow/pressure and cylinder force/stroke remain unspecified rather than fabricated.

## 4. Geometry and physics calibration

The source geometry manifest records approximately 8.084 m × 3.12 m × 3.212 m overall bounds, four axle groups and eight wheel ends. The installer measures wheel centres/radii and dump-body bounds from the imported LOD0 hierarchy, creates the collision hulls, enables WheelColliders, and assigns the two steering/two driven axle groups. These are automated source-side measurements, not yet Unity-validated measurements.

The runtime setup preserves the source mesh and does not reshape the wheelbase, track, cab, chassis, dump body or tailgate. Spring rates are recalculated by the existing controller from Unity sprung masses after the first physics step. Centre-of-mass height, tyre friction, disc actuator geometry and body payload limits remain provisional calibration values.

## 5. Next Unity session

1. Open the project and run **Heavy Haulers → Release → Generate Atbara MVP Scene**. If the MAN runtime prefab is absent, this command now downloads/verifies the model package, creates the MAN runtime prefab and catalog entry, then resumes scene generation automatically.
2. Open the generated Atbara MVP scene and enter Play Mode once.
3. Confirm the MAN spawns from the garage, accelerates through all forward gears, steers on both front axles, brakes with both circuits/ABS, follows the cab/external camera toggle, and raises/lowers/discharges the body.
4. Record only actual Unity failures or geometry corrections. Do not repeat source audits or change the mesh to force a factory match.

Unity import, C# compilation, generated prefab integrity, Play Mode driving and Android behavior have not been executed in this source-editing session. The vehicle is prepared in committed authoring code; it must not be called Play-Mode-verified until that one Unity session is completed.

## 6. Sources and evidence status

1. [MAN TGS 8x4 Medium Height Tipper — TGS 8X4TIP/10, May 2022](https://www.man-bodybuilder.co.uk/specs/pdf/2022/TGS/8x4-Medium-Height-Tipper.pdf) — detailed variant-specific data used above. The PDF is a MAN Truck & Bus UK technical sheet copy.
2. [MAN official TGS specifications](https://www.man.eu/uk/en/truck/all-models/the-man-tgs/specifications/tgs-specifications.html) — manufacturer family-level chassis and engine availability; not a substitute for the exact 2022 8x4 build sheet.
3. [MAN Body Builder Management](https://www.man.eu/bodybuilder/en/bodybuilder/truck.html) — manufacturer guidance and MANTED body-fitting requirements. Full guide access requires login.
4. [MAN Tipper brochure](https://www.man.eu/content/dam/man/countries/doc/bw-master/truck/broschueren/industry/man-lkw-branchen-bau-tr.pdf) — broader construction options such as axle families, suspension families, high-torque engines and off-road systems; options are not assumed to fit this exact 8x4 reference variant.

**Evidence labels:** FactoryVerifiedForReferenceBuild = values in the MAN 2022 8×4 sheet; CandidateSourceGeometry = source GLB/Blender measurements; RuntimeAuthoringCommitted = source code prepares the prefab; UnityValidated = not yet achieved; Unknown = not supplied or not yet measured; GameApproved = MAN TGS 8×4 is registered in the approved fleet.

## 7. Explicit non-claims

- The imported model is identified by the owner as MAN TGS 8×4; its exact factory VIN/build code is not known.
- No Unity import, prefab visual inspection, physics calibration, runtime driving test, APK build or device test is claimed by this source-authoring batch.
- The reference kerb mass and legal GVW are baseline inputs, not a certified completed-body payload approval. Hydraulic circuit values and the full torque curve remain unknown.


## 8. Gearbox options committed after the reference preparation

The workshop now exposes both gearbox assemblies for this same MAN TGS 35.400 8×4:

- **MAN TipMatic 12-speed** remains the default. It uses the 2022 factory ratios, automated clutch behavior and right-hand stalk-style manual override controls.
- **ZF 16S222 OD 16-speed manual reference configuration** is selectable in the gearbox assembly slot. It applies the sourced 16-speed ratio set, clutch pedal requirement, four-position H-gate and independent range/splitter controls. The manual gearbox adds the factory-listed 69 kg mass difference.

The 2022 sheet confirms an optional 16-speed manual transmission but does not state the gearbox code or ratios. ZF 16S222 OD is the best-documented earlier TGS 35.400 8×4 manual reference found, so the implementation records that provenance and does not claim a chassis-number-confirmed 2022 installation. Full detail and sources: [MAN TGS 8×4 gearbox options](MAN_TGS_8X4_GEARBOX_OPTIONS.md).

The new controls and workshop selection are committed source code only. Unity compilation, prefab regeneration, selector operation, save/restore and vehicle driving remain untested.
