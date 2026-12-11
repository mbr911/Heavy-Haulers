# Factory Specification Audit

Branch: `chatgpt-edits`

## Governing rule

Only exact manufacturer-documented configurations may be selectable. A list of model-level options does not prove every possible combination is compatible. Keep unknown values unset; never fill gaps with estimates.

## Ural NEXT 55571-5121-74

Manufacturer page: https://uralaz.ru/models/ural-next/ural-next-samosval/?modif=9937

The factory page identifies 55571-5121-74 6x6; payload 10,000 kg; gross mass 21,300 kg; front/rear-bogie full-mass distribution 5,300/16,000 kg; NEXT three-seat cab without sleeper; rear-discharge bucket or box dump bodies with exhaust-gas heating; capacities 8, 10 and 11.5 m3; 6.65 L turbo inline diesel, 310 hp, 1,226 Nm at 1,300–1,600 rpm; manual 9-speed or KP-1105 5-speed gearbox; two-speed transfer case (1.04 high / 2.15 low) with inter-axle differential; drive axle ratio 7.49; pneumatic brakes; 14ТС-10Е4 preheater; 300+180 L tanks; 85 km/h; 425/85 R21 tyres; dimensions 8,210 x 2,950 x 3,040 mm. Factory-listed locks: inter-axle, and inter-wheel on middle and rear axles. Factory equipment also includes ABS, tyre inflation system and other build-dependent equipment.

Factory supplement DE 137-1 (2016), covering dump trucks 55571-0005121-72/74: https://shop.uralaz.ru/upload/iblock/985/3skztedw7utmmev2gg255sri0g2kmwqq.pdf

It lists platform volumes 8 / 8.5 / 10 / 11.5 m3 and the drawings explicitly pair them as bucket 8 m3, box 8.5 m3, bucket 10 m3 and box 11.5 m3. With tailgate, maximum unloaded tipping angle is 55 degrees for bucket type and 50 degrees for box type. The supplement also documents an 8 m3 bucket without a tailgate, electro-pneumatic cab control, PTO-driven pump, control valve, telescopic cylinder with decelerator, and angle/pressure limiting. The current workshop catalogue exposes the four illustrated tailgate configurations; the no-tailgate variant is not separately selectable because its hardware is not yet modelled.

Factory supplement DE 143-1 (2018): https://shop.uralaz.ru/upload/iblock/206/8rdllnfd5nirsqqcfghn5q249yl1tmxv.pdf

### Current-code status and remaining Ural build boundaries

- The current code records the factory-listed 9-speed or KP-1105 5-speed alternatives; it does not select one installed gearbox. Do not assume every body/gearbox combination is approved.
- The current code records YaMZ-53613-10 as the authorized-dealer-listed engine submodel for this model, qualified by the fact that the factory model page itself publishes engine-family ratings rather than a serial build record.
- The current default payload is 10,000 kg, matching the current factory model page. Higher payload approvals in older factory tables require reinforced suspension and/or a chassis-specific approval protocol; they are not selectable defaults.
- The current code exposes four illustrated body configurations: 8 m3 bucket, 8.5 m3 box, 10 m3 bucket and 11.5 m3 box. The 2016 supplement drawings establish these pairings. The 8 m3 bucket without a tailgate remains unselectable until its distinct rear-gate hardware is represented.
- The current code's 480 L capacity represents the listed twin-tank configuration (300+180 L). The factory page notes that some modifications omit the auxiliary tank; a 300 L-only build is not currently exposed as a selectable option.
- 7.49 is the drive axle ratio, not a differential ratio.

## Other launch fleet source status

### DAF 1600 F218 (1970–1976)
References: https://www.oudedaftechniek.nl/daf-f-1600/ and https://catalog.hengst.com/en/online-catalog/product/2828200000-01/na/

The May 1971 factory instruction book identifies DF615 and DTD615 engine families: DF 126 DIN PS / 39 mkg at 1,400 rpm; DTD 136 DIN PS / 46 mkg at 1,500 rpm. The workshop now exposes these two factory-family engine configurations, AK5-35/2 and S5-35/2 five-speed gearbox selectors, 1635 TS/SS axle selectors, and factory-listed final-drive ratios 5.14 / 5.72 / 6.33. The sourced five-speed ratio set (7.65 / 4.03 / 2.26 / 1.42 / 1.00; reverse 6.86) is applied to the gearbox selector. Engine power is converted from DIN PS to mechanical hp for the physics profile. The runtime retains a provisional torque-curve shape because a full measured curve is unavailable. These are F1600 family configurations for prototype testing, not proof that all options fit the selected F218 serial build. Exact engine/gearbox/axle codes, clutch spline and mounting interfaces remain unverified; no brake, suspension, wheel or body variants are unlocked.

### Toyota DA116 (1976)
Reference: https://www.megazip.net/zapchasti-dlya-avtomobilej/toyota/heavy-duty-truck-38581/da116-56991/da116-h-933186

The OEM parts-catalogue listing identifies DA116 frame, 2D engine, 5F shift type, 5FD transmission and 2SR rear axle across a broad range beginning 1974. It does not prove every 1976 chassis/body combination. Exact chassis suffix, output/torque, gear ratios, axle ratio, brakes, suspension, tyres, dimensions, fuel tank and dump-body fitment remain unconfirmed. Do not reuse DA115 power figures as DA116 facts.

### Shacman F3000 6x4
Exact-variant reference: https://www.shacman-truck.com/dump-truck/shacman-f3000-6x4-380hp-heavy-duty-dump-truck-for-mining-construction.html

The page lists SX3255DT404: 6x4; 3,975+1,400 mm wheelbase; WP10.380E22, 9.726 L, 380 hp; FAST 12JSD200T-B + QH50; HANDE/MAN 9.5 t front and 16 t rear axle with 5.262 ratio; 430 mm clutch; 400 L tank; 12.00R20 tyres; dual-circuit compressed-air service brakes, spring parking brake and exhaust brake; 5,800 x 2,300 x 1,500 mm body. It is not yet proven that this exact suffix/market package is identical to the project's selected truck. Torque curve, body tare/capacity, brake details, suspension and equipment need matching build evidence.

### Renault Kerax 380.34 6x4
Available detailed specification-sheet copy: https://www.scribd.com/document/400536345/Kerax-380-34-6x4-Hd-Le

It lists DXi11, 10.8 L, 374 hp at 1,900 rpm and 1,800 Nm at 1,150 rpm. As a hosted copy of a personalized sheet, it is not yet a directly retrieved factory build record. Exact gearbox/ratios, axle/hub ratio and locks, brake/EBS variant, suspension, tyres, fuel tank, completed dump-truck mass, PTO/hydraulics and cab equipment remain unconfirmed.

### Hino 700 ZS-4041 6x4
References: https://hino.grupomavesa.com.ec/hubfs/FICHA%20TECNICA/HINO/FT%2BH700%2BZS1EPVD%2B-%2B4141.pdf and https://hino.com.sa/wp-content/uploads/2020/12/ZS-leaflet.pdf

Regional distributor sheet ZS1EPVD-4141 lists E13C-YR Euro 3, 12.913 L, 404 hp at 1,800 rpm, 165 kgf.m at 1,700 rpm, ZF 16S1830 16-speed plus 2 reverse, 5.410 differential ratio, 430 mm clutch, 330 L tank and 12.00/R24 tyres. The ZS-4041 leaflet confirms 6x4, 39,500 kg GVM, full-air brakes, ABS, engine retarder, inter-axle lock and hub reduction, but identifies E13C-TL at 410 PS. Do not merge the E13C-TL engine data into the E13C-YR build. Exact suffix/market, axle, brake, tyre, body and gearbox details still need matching to the project truck.


## Additional primary-source findings (December 2026)

### DAF F1600 DF/DTD factory instruction book, May 1971

Primary source: DAF B.V. F1600 DF/DTD instruction book, May 1971 (archived scan): https://www.oudedaftechniek.nl/wp-content/uploads/2021/05/Daf-F-1600-DF-DTD-Instructieboekje.pdf

- Both engine versions are 6-cylinder, 6.17 L direct-injection diesels. DF is naturally aspirated; DTD is turbocharged.
- Factory book rates DF at 126 DIN hp / 39 mkg (about 382 Nm) at 1,400 rpm; DTD at 136 DIN hp / 46 mkg (about 451 Nm) at 1,500 rpm. SAE figures differ and must not be mixed with DIN.
- Minimum/maximum unloaded engine speeds differ by engine: DF 400–450 / 2,600 rpm; DTD 450–500 / 2,800 rpm.
- Clutch diameter differs: 310 mm DF and 350 mm DTD.
- Gearbox is listed as S5-35/2 or AK5-35/2, five-speed, with fifth direct or overdrive. The manual gives ratios 7.65 / 4.03 / 2.26 / 1.42 / 1.00 and reverse 6.86 for the listed gearbox data; exact box designation must be matched to the truck build.
- Rear axle 1635 or 1635 shift axle; ratios 5.14, 5.72 or 6.33. The correct axle ratio is configuration-dependent, not one universal F1600 value.
- Brake options in the manual are: vacuum-assisted single-circuit hydraulic; air-assisted dual-circuit hydraulic; or air-operated dual-circuit mechanical. Rear spring brake cylinders apply to the air-operated mechanical system. Do not choose a brake architecture without the exact chassis record.
- Wheel/rim sizes 6.5x20 or 7.5x20; tyre sizes 9.00x20 14-ply or 10.00x20 14-ply. Fuel tank is 120 or 200 L in the technical table. Exact option still depends on chassis/build.
- The manual explicitly locates chassis and engine serial identifiers; a real build can be resolved from its plate/serial if ever available, but no such reference is required from the user to continue the research.

### Toyota DA116-H catalogue boundary

Toyota OEM-catalogue mirror: https://www.megazip.net/zapchasti-dlya-avtomobilej/toyota/heavy-duty-truck-38581/da116-56991/da116-h-933186

- The DA116-H catalogue range begins 04.1974 and runs to 12.2001; it is not a 1976-only specification. It identifies 2D engine, 5F shift type, 5FD transmission and 2SR rear axle for this catalogue selection.
- The catalogue body code is BTR (cab-behind-engine truck, excluding dump truck). This is important: it does not prove the project's 6 m3 tipper body was a Toyota factory body. Treat the tipper body as a body-builder installation unless an exact Toyota-approved completed-vehicle document is found.
- Separate DA116-Q and DA116L variants exist. Do not mix their market/steering/frame-specific parts or assumptions with DA116-H.
- Engine output/torque, ratios, brakes, axle ratio, suspension, tyres, tank and the exact 1976 chassis suffix remain unverified for the project's exact vehicle.

### Hino 700 ZS-4041 market/version split

Hino ZS-4041 leaflet: https://hino.com.sa/wp-content/uploads/2020/12/ZS-leaflet.pdf

- The leaflet's exact product code is ZS1EPVA-VRP / HINO 74041, application "For Dump". It specifies E13C-TL, 410 PS (302 kW) at 1,800 rpm, 1,618 Nm at 1,100 rpm, ZF 16S1830 (16 forward / 2 reverse), rear axle ratio 5.857, 39,500 kg GVM, 8,000 kg front and 32,000 kg rear ratings, full-air dual-circuit S-cam drum brakes, ABS without ASR, rear spring parking brake, Hino engine retarder, 300 L tank, 325/95R24 tyres, wheelbase 4,145+1,500 mm, 2-seat cab, and a driver differential-lock switch.
- This leaflet does **not** certify the project's E13C-YR 404 hp engine. It is a different engine code/version. Keep the E13C-YR project selection separate until its matching Hino build document is found.
- The ZS1EPVD-4141 distributor sheet and ZS1EPVA-VRP factory-market leaflet are not interchangeable build records. Use each only for the exact code printed on it.

### Shacman F3000 source boundary

SHACMAN 2024 F3000 brochure: https://www.shacmantruks.com/wp-content/uploads/2025/06/Shacman-F3000-product-manual.pdf

- The brochure describes F3000 Super Edition features such as reinforced bumper, independent lamp guards, oil-pan protection, protected fuel tank, reinforced brake drums, and steel-plate spring/balanced suspension. These are Super Edition features, not automatic standard equipment on every F3000.
- The brochure's configuration matrix shows engine, axle, ratio, wheelbase and tyre options vary by configuration. Do not transfer a ratio or accessory from a different row/model.
- For the SX3255DT404 export configuration, the model-specific published page currently lists WP10.380E22, 12JSD200T-B + QH50, 9.5 t front axle, 16 t rear axle at 5.262, 400 L, 12.00R20 and the 5,800 x 2,300 x 1,500 mm body. This remains a model-specific export listing rather than a serial-number build sheet. Exact torque and payload should not be inferred from another F3000/SX3255 suffix.

### Renault Kerax 380.34 build boundary

A 2010 Kerax 380.34 6x4 HD dump-truck test/spec article gives 34,000 kg GVW, 9,400 kg kerb mass, 24,600 kg payload, DXi11 379 hp / 1,800 Nm at 1,000–1,400 rpm, ZF 16-speed, electro-pneumatic dual-circuit brakes, leaf springs, 415 L tank and 385/65 R22.5 tyres: https://www.gruzovikpress.ru/article/9845-samosval-renault-kerax-380-34-6x4-hd-2010-goda-assimilirovanniy-frantsuz/

This is a road-test publication, not the matching factory build sheet. It is useful as a coherent same-model-year configuration candidate, but its payload/body mass and components must not be merged with another Kerax sheet. The project still needs an exact market/chassis/body configuration before these values become authoritative game defaults.

## Implementation gate

For every selectable option, establish either (a) a factory-listed configuration for the exact model/build, or (b) measured engineering compatibility for the exact truck, including dimensions, interfaces, clearances, load and speed ratings, and any adapter/fabrication work. Non-original parts are allowed when that evidence demonstrates safe fitment. Keep unverified options unavailable rather than guessing. Physical effects are connected only when their values are supported by component data and the vehicle physics model. This is a living audit, not a claim that all trucks are fully verified. No Unity compile, Edit Mode, Play Mode or Android build is claimed.


## Ural NEXT 55571-5121-74 — tyre compatibility work

The workshop now contains three measured 425/85R21 tyre options for the Ural entry:

- KAMA-1260-2, 156G: 4,000 kg single-tyre load, 90 km/h, 585 mm static loaded radius, 560 kPa nominal pressure. Ural's 2020 factory change notice identifies KAMA-1260-2 as the replacement for KAMA-1260 while preserving the 425/85R21 size.
- O-184, 156J: 4,000 kg single-tyre load, 100 km/h, 580 mm static loaded radius, 490 kPa tyre pressure. Manufacturer data gives recommended rim 310-533; Ural NEXT family documentation lists O-184 among the 425/85R21 tyre alternatives.
- HILO KT666, 18PR 156: aftermarket tyre with 4,000 kg load, 90 km/h, 1,260 mm overall diameter, 425 mm section width, 12.00-inch rim and 550 kPa standard pressure. It meets the truck's size/rim/load/speed envelope. Its static loaded radius is not published, so no rolling-radius change is applied.

The truck wheel is 533-310 (310-533), 12.00-21, with 100 mm wheel offset. Tyre/rim validation checks the 310-533 rim size separately from the wheel-to-hub offset. Both tyre options meet the truck's 425/85R21 size, 156 load index and 85 km/h maximum vehicle speed.

The O-184's pressure differs from KAMA-1260-2. The central tyre inflation system must use the applicable tyre and vehicle load/pressure chart; a tyre's catalogue pressure must not be copied blindly into the truck controller.

These are currently saved workshop configuration choices with validated fitment metadata. They do not yet change the wheel visual, WheelCollider radius, tyre friction or rolling-resistance physics. Those effects remain unmodified until the tyre model and measured coefficients are implemented.

Sources:
- Ural factory replacement notice: https://shop.uralaz.ru/upload/iblock/061/10yhgu7vtflamua2v9ojgg8rltipveyp.pdf
- KAMA technical catalogue: https://www.td-kama.com/upload/kama_catalog_2024_web.pdf
- Ural NEXT wheel/rim specification: https://shop.uralaz.ru/upload/iblock/c55/4tyhl8axu43yr63xwl12d2jhbabhw8yu.pdf
- Ural NEXT family tyre table: https://ural-tsvostok.ru/servis-zapchasti/servisnoe-obslujivanie/tech-dokumentaciya/rukovodstva/docs/re_21.02.20.pdf
- O-184 manufacturer data: https://www.truck-sc.ru/katalogi-proizvoditeley/Tyrex.pdf
- HILO KT666 technical data: https://www.tnr-international.com/products/radial-otr/hilo-425-85r21-kt666/


## Configuration lock review — 9 December 2026

### Approved vehicle set

The project now treats the original five approved trucks plus the subsequently approved Ural NEXT 55571-5121-74 as the six-truck working roster. Ural is grouped with the DAF and Toyota small-capacity tipper family; it does not replace either vehicle.

### Corrections applied to the source-backed data model

- **Toyota DA116-H:** the OEM catalogue identifies transmission model 5FD and shift type 5F. The code now records 5FD as the transmission reference instead of presenting 5F/5FO as alternative gearbox models. The catalogue spans 1974–2001 and is not a 1976-only build record.
- **Renault Kerax 380.34:** the previously copied 374 hp / 1,800 Nm, ZF 16S1830, PMR3361, hub reduction, 430 mm clutch and brake details come from a personalized specification-sheet copy, not an authenticated factory build sheet. The code now leaves power, torque, selected forward-gear count, axle, clutch, compressor and brake-architecture confirmation unset. These values remain research candidates only. Renault's Euro 5 brochure independently documents a 380 hp DXi11 family and a different generation/configuration; it must not be merged into the personalized Euro 3 sheet.
- **Ural NEXT:** the authorized dealer identifies YaMZ-53613-10 for this model, while the current Ural factory page verifies the 6.65 L / 310 hp / 1,226 Nm engine rating. The code now records the dealer-listed engine model with that source qualification. The four illustrated body configurations are now represented in code and tests: 8 m3 bucket, 8.5 m3 box, 10 m3 bucket and 11.5 m3 box. The current factory page lists 10,000 kg payload, 21,300 kg GVW, 300+180 L fuel capacity, 425/85R21 tyres and 85 km/h; the second tank is explicitly absent on some modifications.
- **Shacman F3000:** retain only the approved 16 m3 project body capacity. The 18 m3 option from an unrelated/alternate package is not a selectable project configuration. The model-specific SX3255DT404 export listing gives a 5,800 x 2,300 x 1,500 mm body envelope, but this envelope's simple rectangular product is not a verified usable body capacity or a reason to replace the user's approved 16 m3 value.
- **DAF:** use DTD615 spelling for the turbocharged family. The factory manual's DF and DTD DIN ratings remain engine-variant references, not selected F218 build values.
- **Hino:** retain the project-selected E13C-YR / 404 hp / 1,618 Nm / 5.410 reference from the ZS1EPVD-4141 distributor sheet. The separate ZS1EPVA-VRP leaflet's E13C-TL / 410 PS / 5.857 configuration remains a distinct version and must not be merged.

### Current source hierarchy and open boundaries

- Factory model-specific pages/manuals take priority over broad family catalogues and third-party summaries.
- A distributor's exact model page may identify a likely installed component, but it is not a serial-number build sheet unless it explicitly represents that exact market/build.
- The DAF F218 exact engine/gearbox/brake/axle selection and Toyota DA116 1976 chassis suffix remain unknown. Toyota's 6 m3 tipper is treated as a body-builder installation, not a proven Toyota factory body.
- Shacman's published SX3255DT404 export configuration is the closest exact variant reference; torque curve, exact body tare and serial build remain unavailable.
- Renault's exact Kerax 380.34 build sheet remains unavailable; no unsupported powertrain or brake values are used as confirmed data.
- Hino's project engine and axle values are retained as the selected regional distributor configuration, with the different factory-market leaflet kept separate.
- Ural's current factory model page and 2016 factory supplement provide a coherent model-family basis. The 9-speed/5-speed gearbox choice and exact 5-speed gearbox code remain build-dependent. The 2016 manual's higher payload approvals require reinforced suspension or a chassis-specific approval protocol and are not default options.

### Workshop/asset completion boundary

- Ural's three tyre choices (KAMA-1260-2, O-184 and HILO KT666) have measured size/rim/load/speed checks. They currently save configuration and evidence metadata only; they do not alter wheel meshes, WheelCollider radius, friction, rolling resistance or CTIS pressure.
- Generic starter-catalogue upgrades remain marked prototype gameplay parts and are not evidence of OEM availability or engineering-verified fitment.
- The dump-body selector script exists, but there is no workshop scene/prefab in the repository to wire its Inspector references. It is not yet a player-accessible scene feature.
- The repository contains no finished Unity truck prefabs/meshes for the full six-truck set. The code and specification records do not mean the vehicle models have been imported or assembled.
- No Unity Editor compile, Edit Mode/Play Mode run or Android build has been performed in this environment.

### Primary references added/confirmed

- Ural factory model page: https://uralaz.ru/models/ural-next/ural-next-samosval/?modif=9937
- Ural factory dump-body supplement DE 137-1 (2016): https://shop.uralaz.ru/upload/iblock/985/3skztedw7utmmev2gg255sri0g2kmwqq.pdf
- Ural authorized dealer exact model page: https://www.ural.apksouz.ru/products/avtomobili-ural/ural-next/ural-next-samosval-55571-5121-74
- Toyota DA116-H OEM catalogue selection: https://www.megazip.net/zapchasti-dlya-avtomobilej/toyota/heavy-duty-truck-38581/da116-56991/da116-h-933186
- Renault Kerax Euro 5 factory brochure: https://mvcommercial.s3.amazonaws.com/uploads/model/brochure/120/renault-kerax-euro5-uk.pdf
- Shacman SX3255DT404 model-specific export listing: https://www.shacman-truck.com/dump-truck/shacman-f3000-6x4-380hp-heavy-duty-dump-truck-for-mining-construction.html
- Hino ZS-4041 leaflet: https://hino.com.sa/wp-content/uploads/2020/12/ZS-leaflet.pdf
