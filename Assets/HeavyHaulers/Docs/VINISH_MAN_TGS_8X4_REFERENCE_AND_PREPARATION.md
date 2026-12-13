# MAN TGS 8x4 Tipper — MAN TGS Factory Reference & Preparation

**Status:** Research reference only; not a real identification of the MAN TGS 8x4 model.  
**Working candidate:** `man-tgs-8x4-medium-height-tipper`  
**Reference donor:** MAN TGS 8x4 Medium Height Tipper, UK technical sheet issue May 2022.  
**Project branch:** `chatgpt-edits`  
**Date:** 2026-12-13

## 1. Scope and hard constraints

The MAN TGS 8x4 model is a MAN TGS 8x4 model, owner-confirmed MAN TGS 8x4 model and has no factory build sheet. MAN data below is a donor reference for plausible, documented 8x4 hardware and configurations only.

The owner's constraint is binding:

- Keep the imported MAN TGS 8x4 model exactly as supplied.
- Keep all four axle groups and eight wheel ends.
- Do not change the wheelbase, track, cab, chassis, dump body, tailgate, or overall body geometry to imitate MAN.
- Only prepare mechanical configurations that can be represented by components/data while preserving the existing mesh.
- Do not register this candidate as an approved fleet truck or make it drivable until the Unity-side geometry and mass calibration gates are passed.

The structured source data is stored in `Assets/HeavyHaulers/Data/MAN TGS 8x4ManTgs8x4Reference.json`.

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

The stated unladen mass includes full fuel and AdBlue tanks and a driver. These values belong to the MAN reference build, not the MAN TGS 8x4 model. They must not be copied into MAN TGS 8x4 physics or payload limits.

### Fuel, electrical and PTO

- Diesel tank: 300 L.
- AdBlue tank: 35 L.
- Electrical system: 24 V; 110 A alternator; two 12 V 175 Ah batteries.
- NH/4c PTO is listed.

The PTO confirms a PTO interface on the reference vehicle, but this sheet does not state the installed hydraulic pump model, flow, pressure, oil tank capacity, or lift-cylinder dimensions. Keep those fields unresolved. Do not use a guessed pump curve to animate or size the MAN TGS 8x4 ram.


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

## 3. What can be prepared for MAN TGS 8x4 now

| Area | Preparation decision | Runtime status |
|---|---|---|
| Axle layout | Preserve source 4-axle / 8-wheel mesh | Candidate only |
| Steering | First two axle groups remain steering candidates, pending Unity geometry check | Not enabled |
| Drive | Rear tandem remains drive candidates, pending source/Unity confirmation | Not enabled |
| Engine choices | Four factory reference variants listed above | Not installed |
| Gearbox | 12-speed TipMatic reference; optional 16-speed manual remains incomplete | Not installed |
| Final drive | 3.70 reference ratio for the documented build | Not applied |
| Differential locks | Cross-axle + inter-axle hardware documented | No cab controls assigned |
| Suspension | Three-leaf parabolic reference | Not calibrated |
| Brakes | EBS/ABS, discs, rear spring parking brakes | Not configured |
| Tyres | 295/80R22.5 reference | Source mesh radius not confirmed |
| PTO | NH/4c interface documented | Hydraulic pump/circuit unresolved |
| Mass and payload | Do not inherit MAN figures | Unknown for MAN TGS 8x4 |

## 4. Geometry compatibility gate

The source Blender manifest records MAN TGS 8x4 bounds of approximately 8.084 m long × 3.12 m wide × 3.212 m high, four axle groups and eight wheel ends. These are source-model measurements, not yet Unity-calibrated dimensions.

The MAN reference sheet has a 3.205 m wheelbase, 1.759 m front axle spread and 1.400 m rear bogie spread. A visual resemblance or matching axle count does not prove these distances match the MAN TGS 8x4 model. The source model's measured axle centres must be compared with the MAN reference only as a compatibility study; the mesh must not be reshaped to force a match.

The existing Unity installer already creates the MAN TGS 8x4 visual prefab scaffold, LODs, wheel anchors and visual sync bindings. Its WheelColliders remain disabled by design. Preserve the current bed pivot and procedural front-ram anchors until the first owner Unity inspection; both are geometry estimates.

## 5. Required next Unity session

1. Run the existing **Install Tevy and MAN TGS 8x4 Candidates** editor command.
2. Run the existing **Validate Tevy and MAN TGS 8x4 Rig Scaffolds** command.
3. Open the generated candidate inspection scene and verify scale, +Z forward direction, materials, wheel centres, tyre radii, axle grouping and ground contact.
4. Compare actual MAN TGS 8x4 axle-centre distances against the 3.205 m / 1.759 m / 1.400 m MAN reference dimensions. Record differences; do not alter the mesh.
5. Verify whether the first two axle groups can be steered and rear tandem driven using the existing candidate rig without geometry edits.
6. Calibrate wheel collider radii, suspension travel, spring/damper values, mass distribution and centre of mass from the actual imported model and selected game-approved class configuration.
7. Test the existing dump-body pivot, lift direction, front ram and tailgate visually before adjusting any pivot or axis.
8. Only after mass, axle load distribution, powertrain, brakes and suspension are coherent, enable WheelColliders and register a drivable candidate profile.
9. Keep the candidate out of `TruckPrefabCatalog` and the approved launch fleet until the owner explicitly approves the game configuration.

## 6. Sources and evidence status

1. [MAN TGS 8x4 Medium Height Tipper — TGS 8X4TIP/10, May 2022](https://www.man-bodybuilder.co.uk/specs/pdf/2022/TGS/8x4-Medium-Height-Tipper.pdf) — detailed variant-specific data used above. The PDF is a MAN Truck & Bus UK technical sheet copy.
2. [MAN official TGS specifications](https://www.man.eu/uk/en/truck/all-models/the-man-tgs/specifications/tgs-specifications.html) — manufacturer family-level chassis and engine availability; not a substitute for the exact 2022 8x4 build sheet.
3. [MAN Body Builder Management](https://www.man.eu/bodybuilder/en/bodybuilder/truck.html) — manufacturer guidance and MANTED body-fitting requirements. Full guide access requires login.
4. [MAN Tipper brochure](https://www.man.eu/content/dam/man/countries/doc/bw-master/truck/broschueren/industry/man-lkw-branchen-bau-tr.pdf) — broader construction options such as axle families, suspension families, high-torque engines and off-road systems; options are not assumed to fit this exact 8x4 reference variant.

**Evidence labels:** FactoryVerifiedForReferenceBuild = values in the MAN 2022 8x4 sheet; CandidateSourceGeometry = source GLB/Blender measurements; Unknown = not supplied or not yet measured; GameApproved = none for MAN TGS 8x4 at this checkpoint.

## 7. Explicit non-claims

- MAN TGS 8x4 is not a MAN TGS and has no known factory identity.
- No Unity import, prefab visual inspection, physics calibration, runtime driving test, APK build or device test is claimed by this research batch.
- No MAN reference weight, payload, tyre, axle rating, PTO, engine or gearbox value is yet assigned to MAN TGS 8x4 runtime physics.
