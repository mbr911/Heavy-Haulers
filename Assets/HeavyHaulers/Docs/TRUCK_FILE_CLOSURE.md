# Heavy Haulers — Truck File Closure Record

Date: 9 December 2026  
Branch: `chatgpt-edits`

## Closure decision

The truck-definition and factory-research phase is closed at the **verified-baseline level** for the six approved vehicles below. This does not mean every vehicle has a fully identified serial-number build, every aftermarket component has been measured, or all 3D/prefab/scene/physics work is complete.

The governing rule is to preserve the approved vehicle identity and body class while leaving unsupported build details unavailable. A missing value is intentionally unknown; it is not an invitation to guess.

## Approved vehicle list

1. DAF 1600 F218 (1970–1976), two-axle 6 m³ tipper.
2. Toyota DA116 (1976), 6 m³ tipper; tipper body treated as body-builder equipment unless exact Toyota completed-vehicle evidence is found.
3. Shacman F3000 SX3255DT404, 6×4, white cab, 16 m³ tipper.
4. Renault Kerax 380.34, 6×4, 16 m³ tipper.
5. Hino 700 ZS 4041, 6×4, 18 m³ tipper.
6. Ural NEXT 55571-5121-74, 6×6, rear tipper, grouped with the DAF/Toyota small-capacity family.

The original five-truck group is preserved. Ural is the subsequently added sixth vehicle.

## Per-truck configuration lock

### 1. DAF 1600 F218

**Locked identity:** F218 cab/body family, 1970–1976 period, two axles, 6 m³ tipper.

**Factory-supported family alternatives:** DF615 naturally aspirated and DTD615 turbocharged, both 6.17 L. The May 1971 DAF F1600 manual gives variant-specific DIN power/torque, clutch diameters, five-speed gearbox alternatives, rear axle alternatives, brake architectures, wheel/tyre sizes and 120/200 L tank options.

**Not selected:** exact F218 engine, gearbox code and fifth-gear type, rear axle ratio, brake architecture, tank size, rim/tyre selection and completed dump-body builder. Do not show these as user-selectable combinations until the exact F218 build compatibility is resolved.

Reference: https://www.oudedaftechniek.nl/wp-content/uploads/2021/05/Daf-F-1600-DF-DTD-Instructieboekje.pdf

### 2. Toyota DA116 (1976)

**Locked identity:** DA116, 1976 project year, 6 m³ tipper body.

**OEM catalogue evidence:** DA116-H catalogue selection identifies 2D engine, 5FD transmission, 5F shift type and 2SR rear axle. The catalogue spans 1974–2001 and is not a year-specific build sheet.

**Not selected:** exact 1976 chassis suffix, engine rating/torque, ratios, brakes, axle ratio, suspension, tyre, tank and body-builder equipment. The catalogue's BTR body code is not proof of a factory dump body; treat the 6 m³ tipper as a body-builder installation.

Reference: https://www.megazip.net/zapchasti-dlya-avtomobilej/toyota/heavy-duty-truck-38581/da116-56991/da116-h-933186

### 3. Shacman F3000 SX3255DT404

**Locked project identity:** 6×4, white cab, 16 m³ tipper.

**Closest model-specific configuration source:** SX3255DT404, WP10.380E22, 9.726 L, 380 hp, FAST 12JSD200T-B + QH50, 9.5 t front axle, 16 t rear axle with 5.262 ratio, 430 mm clutch, 400 L tank, 12.00R20 tyres and dual-circuit compressed-air service brakes with spring parking brake and engine exhaust brake.

**Not selected:** torque curve, serial build details, completed tipper tare mass, exact body usable-volume drawing, detailed suspension spring data and optional cab equipment. The published 5,800 × 2,300 × 1,500 mm body dimensions are not a verified 16 m³ usable-volume calculation. Preserve 16 m³ as the approved project body; do not add an 18 m³ selectable alternative.

Reference: https://www.shacman-truck.com/dump-truck/shacman-f3000-6x4-380hp-heavy-duty-dump-truck-for-mining-construction.html

### 4. Renault Kerax 380.34

**Locked project identity:** 6×4, 16 m³ tipper. Its body design family is the same approved design as the Hino body, while its own capacity remains 16 m³.

**Reference evidence:** DXi11 10.8 L engine family. A personalized Kerax 380.34 specification-sheet copy reports 374 hp, 1,800 Nm, ZF 16S1830, PMR3361 tandem axle/hub reduction and 430 mm clutch. This is a third-party-hosted personalized sheet, not an authenticated factory build sheet. Renault's Euro 5 brochure describes a separate 380 hp DXi11 family and must not be merged with the personalized Euro 3 record.

**Not selected in the code:** rated power, torque, forward gear count, installed gearbox, axle/tandem, clutch, compressor, brake architecture, tank, suspension, PTO/hydraulics and completed dump-truck mass. These remain research candidates, not confirmed game configuration values.

References:
- https://www.scribd.com/document/400536345/Kerax-380-34-6x4-Hd-Le
- https://mvcommercial.s3.amazonaws.com/uploads/model/brochure/120/renault-kerax-euro5-uk.pdf

### 5. Hino 700 ZS 4041

**Locked project identity:** 6×4, 18 m³ tipper; body design family shared with Renault.

**Selected regional distributor configuration:** E13C-YR, 12.913 L, 404 hp, approximately 1,618 Nm, ZF 16S1830, rear ratio 5.410 and 330 L tank from the ZS1EPVD-4141 sheet.

**Version boundary:** the separate ZS1EPVA-VRP / HINO 74041 leaflet documents E13C-TL at 410 PS, 1,618 Nm, rear ratio 5.857, 300 L tank and 325/95R24 tyres. It is a different product code. Never combine its engine/axle/tank/tyre data with the E13C-YR project selection.

References:
- https://hino.grupomavesa.com.ec/hubfs/FICHA%20TECNICA/HINO/FT%2BH700%2BZS1EPVD%2B-%2B4141.pdf
- https://hino.com.sa/wp-content/uploads/2020/12/ZS-leaflet.pdf

### 6. Ural NEXT 55571-5121-74

**Locked identity:** 6×6, NEXT three-seat conventional cab without sleeper, 10,000 kg current factory payload, 21,300 kg GVW, 6.65 L turbo diesel, 310 hp, 1,226 Nm, 85 km/h and 425/85R21 tyres.

**Powertrain boundary:** the authorized dealer identifies YaMZ-53613-10. The factory model page verifies the engine displacement/output/torque but lists the gearbox as a mechanical 9-speed or KP-1105 5-speed. Exact installed gearbox and exact 5-speed model remain build-dependent. The two-speed transfer case has 1.04 high / 2.15 low; drive axle ratio is 7.49. Hardware locks are documented at the inter-axle, middle and rear axle differentials; no unsupported driver switch behaviour is inferred.

**Fuel:** 300+180 L on the listed configuration. The second tank is absent on some modifications; 480 L must not be treated as universal across all build variants.

**Factory dump-body configurations currently represented:**

| ID | Type | Capacity | Tailgate | Maximum unloaded angle |
|---|---|---:|---|---:|
| bucket-8-tailgate | Bucket | 8 m³ | Yes | 55° |
| box-8_5-tailgate | Box | 8.5 m³ | Yes | 50° |
| bucket-10-tailgate | Bucket | 10 m³ | Yes | 55° |
| box-11_5-tailgate | Box | 11.5 m³ | Yes | 50° |

These pairings are shown in the 2016 factory supplement drawings. A bucket 8 m³ body without tailgate is also documented, but is not separately selectable until its distinct rear-gate hardware is represented. The body selector currently changes saved configuration, capacity and maximum lift angle only; it does not swap a mesh or change empty-body mass.

**Tyre configurations:** KAMA-1260-2 156G (factory replacement), O-184 156J (listed in Ural NEXT family tyre data) and HILO KT666 156 (aftermarket). Their current implementation validates tyre size, 310-533 rim, load index, speed, diameter/width and pressure metadata. It does not change tyre mesh, WheelCollider radius, friction, rolling resistance or CTIS pressure profile. HILO's static loaded radius is unpublished and remains unset.

References:
- Factory model page: https://uralaz.ru/models/ural-next/ural-next-samosval/?modif=9937
- Factory supplement DE 137-1 (2016): https://shop.uralaz.ru/upload/iblock/985/3skztedw7utmmev2gg255sri0g2kmwqq.pdf
- Authorized dealer: https://www.ural.apksouz.ru/products/avtomobili-ural/ural-next/ural-next-samosval-55571-5121-74
- Ural wheel/rim data: https://shop.uralaz.ru/upload/iblock/c55/4tyhl8axu43yr63xwl12d2jhbabhw8yu.pdf
- Ural tyre replacement notice: https://shop.uralaz.ru/upload/iblock/061/10yhgu7vtflamua2v9ojgg8rltipveyp.pdf
- KAMA catalogue: https://www.td-kama.com/upload/kama_catalog_2024_web.pdf
- O-184 technical data: https://www.truck-sc.ru/katalogi-proizvoditeley/Tyrex.pdf
- HILO KT666 technical data: https://www.tnr-international.com/products/radial-otr/hilo-425-85r21-kt666/

## Engineering fitment policy

OEM-only restrictions are not used. An aftermarket part may be accepted if the evidence proves compatibility with the exact truck/build:
- measured three-dimensional part envelope and installation envelope;
- mounting-interface geometry, dimensions and fasteners;
- clearance through full suspension/steering/articulation travel;
- load, speed, pressure, thermal and duty ratings as applicable;
- adapter/fabrication specification where direct bolt-on fitment is not possible;
- evidence-backed mass, centre-of-gravity and physics values before physical effects are applied.

A part with no verified fitment record is not a production workshop option. Generic starter-catalogue upgrades remain prototype gameplay items and are now blocked from installation. The three Ural tyre configurations are the only current non-prototype production parts with measured fitment records.

## What is implemented in the repository

- Canonical six-vehicle specification catalogue with unknown values intentionally left unset where exact build evidence is missing.
- Ural NEXT driveline hardware metadata and factory dump-body configuration data.
- Ural tyre fitment metadata and compatibility validation.
- Workshop compatibility gate for measured fitment records.
- Workshop body selector component, capacity/angle application, and persistence support.
- Automated EditMode test source covering fleet variant boundaries, body-angle limits, engineering fitment, tyre validation and workshop catalogue uniqueness.
- Factory audit, fitment rules, launch fleet baseline and this closure record.

## What is not complete

- No verified complete 3D models/prefabs for the six vehicles are present in the repository tree.
- No Unity scene or workshop prefab is present to connect the dump-body selector's Inspector references.
- No body mesh swap, body tare-mass model or body-specific centre-of-gravity implementation is connected.
- Ural tyre selections do not yet change the rendered tyre or tyre physics/CTIS.
- Exact build-sheet gaps listed above remain intentionally unresolved.
- Unity compilation, EditMode/PlayMode tests and Android build have not been run in this environment.

## Final status

**Truck specification/research baseline: closed with explicit evidence boundaries.**  
**Vehicle art, prefab/scene integration, measured aftermarket catalog expansion and in-Unity validation: separate remaining production work.**
