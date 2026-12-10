# Launch Fleet Baseline

The approved launch roster contains six trucks: DAF 1600 F218, Toyota DA116, Ural NEXT 55571-5121-74, Shacman F3000, Renault Kerax 380.34 and Hino 700 ZS 4041. All six are launch-fleet identities in code and catalog data. This roster decision does not claim that every chassis/build detail, 3D model, prefab or scene integration is complete.

| Truck | Approved body / drive | Source-backed reference configuration | Remaining build-specific boundary |
|---|---|---|---|
| DAF 1600 F218 (1970–1976) | 6 m³ tipper; 4×2 | F1600 DF615 naturally aspirated or DTD615 turbo, 6.17 L; factory manual documents 5-speed S5-35/2 or AK5-35/2 alternatives | Exact F218 engine, gearbox, axle ratio, brake system, wheel/tyre and body-builder installation not selected |
| Toyota DA116 (1976) | 6 m³ tipper; 4×2 | Toyota 2D engine family; DA116-H OEM catalogue identifies 5FD transmission and 5F shift type | Exact 1976 chassis suffix and performance ratings remain unknown. OEM DA116-H body code BTR is a cab-behind-engine truck, not proof of a factory tipper; treat the 6 m³ body as a body-builder installation |
| Ural NEXT 55571-5121-74 | Five documented body configurations; 6×6 | YaMZ-53613-10, 6.65 L, 310 hp, 1,226 Nm peak at 1,300–1,600 rpm; factory-listed ZF 9S1310TO 9-speed (default) or KP-1105 5-speed, selectable in workshop; two-speed transfer case High 1.04 / Low 2.15; 7.49 drive-axle ratio; 10,000 kg current factory payload, 21,300 kg GVW; 300+180 L tanks when auxiliary tank is fitted; 425/85R21; 85 km/h | Exact game torque curve, individual forward/reverse ratios for both gearboxes, build-specific gearbox mounting/clutch interface, transfer-case engagement logic, axle/suspension geometry and component masses remain uncalibrated. Gear-count switching is implemented; ratio spacing remains provisional until factory ratios are sourced. Factory hardware documents inter-axle lock plus inter-wheel locks on middle and rear axles; exact cab switch layout is not confirmed. 3D body meshes, truck model and production prefab are still required |
| Shacman F3000 SX3255DT404 6×4 | 16 m³ tipper; white cab | WP10.380E22, 9.726 L, 380 hp; FAST 12JSD200T-B + QH50; 9.5 t front / 16 t rear axles; rear ratio 5.262; 430 mm clutch; 400 L tank; 12.00R20 | Torque curve and exact completed-body mass/capacity pairing are not verified by a serial build sheet. Do not add the separate 18 m³ option |
| Renault Kerax 380.34 6×4 | 16 m³ tipper; same approved body family/design as Hino | DXi11, 10.8 L family; a personalized 380.34 sheet reports 374 hp / 1,800 Nm and ZF 16S1830 | The hosted personalized sheet is not an authenticated factory build record. Power, torque, gearbox, axles, clutch, brakes, tank, suspension, PTO and completed-vehicle mass remain provisional/unlocked |
| Hino 700 ZS 4041 6×4 | 18 m³ tipper; same approved body family/design as Renault | Project-selected E13C-YR, 12.913 L, 404 hp, approx. 1,618 Nm; ZF 16S1830; rear ratio 5.410; 330 L tank | Distributor sheet is for ZS1EPVD-4141; a different ZS1EPVA-VRP leaflet documents E13C-TL 410 PS and ratio 5.857. Do not merge those build variants |

## Ural NEXT — launch configuration

Ural NEXT is no longer research-only. The default launch fitment is the factory-listed ZF 9S1310TO 9-speed gearbox. The KP-1105 5-speed is also a factory-listed alternative and is available as a mutually exclusive gearbox-assembly option in the truck workshop. Installing one replaces the other and changes the actual forward gear count in the powertrain controller. The two-speed transfer case remains a separate driveline stage: High 1.04 and Low 2.15. The 7.49 figure belongs to the drive axles, not the transfer case or a differential.

The factory/authorized-dealer specification gives maximum torque as 125 kgf·m (approximately 1,226 Nm) in the 1,300–1,600 rpm band. This peak band is not a complete torque curve. Do not synthesize a full curve or the nine gear ratios from it.

### Factory dump-body configurations

The factory supplement DE 137-1 (2016) illustrates the following pairings for the 55571-0005121-72/74 family. Bucket bodies have a 55° ±1° maximum unloaded tipping angle; box bodies have a 50° ±1° maximum unloaded tipping angle. These bodies are rear-discharge, exhaust-gas-heated steel bodies with the documented tailgate arrangement.

| Configuration ID | Body type | Capacity | Tailgate | Maximum unloaded lift angle |
|---|---|---:|---|---:|
| bucket-8-tailgate | Bucket | 8 m³ | Yes | 55° |
| bucket-8-no-tailgate | Bucket | 8 m³ | No | Not specified in the extracted factory table |
| box-8_5-tailgate | Box | 8.5 m³ | Yes | 50° |
| bucket-10-tailgate | Bucket | 10 m³ | Yes | 55° |
| box-11_5-tailgate | Box | 11.5 m³ | Yes | 50° |

The 8 m³ bucket without a tailgate is now represented as a separate selectable workshop configuration. The source table does not state a maximum unloaded tipping angle for that no-tailgate variant, so the game returns to the prefab's game-tuned default angle instead of reusing the 55° value documented for the tailgate version. The selector records body type, capacity, tailgate and exhaust-heating configuration, but it does not yet swap a 3D body mesh or change body tare mass. Those remain production integration tasks, not completed features.

### Ural driveline and equipment boundary

- Confirmed hardware: 6×6 with all three axles driven; inter-axle differential lock in the transfer case; inter-wheel differential locks on the middle and rear axles.
- Confirmed equipment in the matching model listing: pneumatic service brakes, pneumatic parking-brake control, ABS, pneumatic transfer-case control, SCR, engine preheater 14ТС-10Е4, heated fuel filters and fuel intake, and 300+180 L tanks when the additional tank is fitted.
- The game must not expose an invented selectable 4WD switch: this is a permanent 6×6 driveline. Dedicated lock and High/Low controls require their own functional control/physics integration; recording hardware is not equivalent to implementing those controls.
- Do not treat 11,200 kg figures published for some dealer/build variants as the default rating. The current factory model page used for this launch data gives 10,000 kg payload and 21,300 kg GVW.

## Fleet-wide rules

- Body capacity is volume, not payload mass. Payload mass is calculated from the selected material's bulk density and must also respect the truck's rated payload and axle limits.
- The Shacman remains 16 m³; do not expose 18 m³ as a user-selectable variant.
- Renault and Hino share the approved body design family, while retaining their respective 16 m³ and 18 m³ capacities.
- DAF and Toyota remain 6 m³ small-class tippers. Toyota's tipper body is a body-builder installation unless an exact factory-completed vehicle record is found.
- Ural's factory body options are 8 m³ bucket, 10 m³ bucket, 8.5 m³ box and 11.5 m³ box. They are not interchangeable visual assets until their meshes, tare masses, mounting interfaces and hydraulics are implemented.
- Factory equipment and aftermarket parts are selectable only when the exact mounting interfaces, clearances, dimensions, load/speed ratings and required fabrication are evidenced.
- Do not invent torque curves, gear ratios, tyre physics, part masses, prices or body tare weights to fill missing data.
- A specification being recorded in the catalog does not mean the corresponding 3D model, prefab, scene or physics behaviour is complete.

## Source references

- Ural factory model page: https://uralaz.ru/models/ural-next/ural-next-samosval/?modif=9937
- Ural authorized dealer listing for the exact 55571-5121-74 model and YaMZ-53613-10 / gearbox alternatives: https://www.ural.apksouz.ru/products/avtomobili-ural/ural-next/ural-next-samosval-55571-5121-74
- Ural factory supplement DE 137-1, RDR No. 1184 (19 April 2016), including body configurations and hydraulic/PTO equipment: https://shop.uralaz.ru/upload/iblock/985/3skztedw7utmmev2gg255sri0g2kmwqq.pdf
- Ural factory technical document, RDR No. 505 (20 February 2018): https://shop.uralaz.ru/upload/iblock/206/8rdllnfd5nirsqqcfghn5q249yl1tmxv.pdf

