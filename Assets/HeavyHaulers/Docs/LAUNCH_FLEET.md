# Launch Fleet Baseline

The approved launch roster contains five trucks: DAF 1600 F218, Toyota DA116, Shacman F3000, Renault Kerax 380.34 and Hino 700 ZS 4041. Ural NEXT 55571-5121-74 remains a research-only reference and is not part of the launch roster. This is a vehicle roster decision, not a claim that every chassis/build detail or 3D asset is complete.

| Truck | Approved body / drive | Source-backed reference configuration | Remaining build-specific boundary |
|---|---|---|---|
| DAF 1600 F218 (1970–1976) | 6 m³ tipper; two axles | F1600 DF615 naturally aspirated or DTD615 turbo, 6.17 L; factory manual documents 5-speed S5-35/2 or AK5-35/2 alternatives | Exact F218 engine, gearbox, axle ratio, brake system, wheel/tyre and body-builder installation not selected |
| Toyota DA116 (1976) | 6 m³ tipper | Toyota 2D engine family; DA116-H OEM catalogue identifies 5FD transmission and 5F shift type | Exact 1976 chassis suffix and performance ratings remain unknown. OEM DA116-H body code BTR is a cab-behind-engine truck, not proof of a factory tipper; treat the 6 m³ body as a body-builder installation |
| Shacman F3000 SX3255DT404 6×4 | 16 m³ tipper; white cab | WP10.380E22, 9.726 L, 380 hp; FAST 12JSD200T-B + QH50; 9.5 t front / 16 t rear axles; rear ratio 5.262; 430 mm clutch; 400 L tank; 12.00R20 | Torque curve and exact completed-body mass/capacity pairing are not verified by a serial build sheet. Do not add the separate 18 m³ option |
| Renault Kerax 380.34 6×4 | 16 m³ tipper; same approved body family/design as Hino | DXi11, 10.8 L family; a personalized 380.34 sheet reports 374 hp / 1,800 Nm and ZF 16S1830 | The hosted personalized sheet is not an authenticated factory build record. Power, torque, gearbox, axles, clutch, brakes, tank, suspension, PTO and completed-vehicle mass remain provisional/unlocked |
| Hino 700 ZS 4041 6×4 | 18 m³ tipper; same approved body family/design as Renault | Project-selected E13C-YR, 12.913 L, 404 hp, approx. 1,618 Nm; ZF 16S1830; rear ratio 5.410; 330 L tank | Distributor sheet is for ZS1EPVD-4141; a different ZS1EPVA-VRP leaflet documents E13C-TL 410 PS and ratio 5.857. Do not merge those build variants |

## Research-only truck: Ural NEXT 55571-5121-74

The following Ural reference data is retained for future research and does not add the truck to the approved launch roster. Its factory body options are documented below.

| Truck | Research reference configuration | Remaining build-specific boundary |
|---|---|---|
| Ural NEXT 55571-5121-74 6×6 | Rear tipper; 6.65 L turbo diesel, 310 hp, 1,226 Nm; 10,000 kg current factory payload, 21,300 kg GVW; 300+180 L tanks; 425/85R21; 85 km/h | Gearbox and some equipment are build-dependent; use only verified body configurations and do not infer cab lock-switch behaviour from hardware locks |

## Ural NEXT factory body configurations

Research reference only: Ural's current factory model page states 10,000 kg payload and 21,300 kg GVW. The 2016 factory supplement lists higher payload/GVW approvals for reinforced or specially approved builds; those are not default selectable ratings.

The Ural factory supplement DE 137-1 (2016) explicitly illustrates the following body-type/capacity pairings for the 55571-0005121-72/74 family. The bucket body is rated to 55° ±1° unloaded; the box body is rated to 50° ±1° unloaded. Both are rear-discharge, exhaust-gas-heated steel bodies with the stated tailgate arrangement.

| Configuration ID | Body type | Capacity | Tailgate | Maximum unloaded lift angle |
|---|---|---:|---|---:|
| bucket-8-tailgate | Bucket | 8 m³ | Yes | 55° |
| box-8_5-tailgate | Box | 8.5 m³ | Yes | 50° |
| bucket-10-tailgate | Bucket | 10 m³ | Yes | 55° |
| box-11_5-tailgate | Box | 11.5 m³ | Yes | 50° |

The 2016 supplement also shows a bucket 8 m³ version without a tailgate. It is not exposed as a separate selectable option yet because the current option record does not model its distinct rear-gate hardware. The body selector changes capacity and maximum lift angle only; it does not yet swap a 3D body mesh or change body tare mass.

## Fleet-wide rules

- Body capacity is volume, not payload mass. Payload mass is calculated from the selected material's bulk density and must also respect the truck's rated payload and axle limits.
- The Shacman remains 16 m³; do not expose 18 m³ as a user-selectable variant.
- Renault and Hino share the approved body design family, while retaining their respective 16 m³ and 18 m³ capacities.
- DAF and Toyota remain 6 m³ small-class tippers. Toyota's tipper body is a body-builder installation unless an exact factory-completed vehicle record is found.
- Factory equipment and aftermarket parts are selectable only when the exact mounting interfaces, clearances, dimensions, load/speed ratings and required fabrication are evidenced.
- Do not invent torque curves, gear ratios, tyre physics, part masses, prices or body tare weights to fill missing data.
- A specification being recorded in the audit does not mean the corresponding 3D model, prefab, scene or physics behaviour is complete.
