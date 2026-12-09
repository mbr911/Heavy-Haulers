# Factory Specification Audit

Branch: `chatgpt-edits`

## Governing rule

Only exact manufacturer-documented configurations may be selectable. A list of model-level options does not prove every possible combination is compatible. Keep unknown values unset; never fill gaps with estimates.

## Ural NEXT 55571-5121-74

Manufacturer page: https://uralaz.ru/models/ural-next/ural-next-samosval/?modif=9937

The factory page identifies 55571-5121-74 6x6; payload 10,000 kg; gross mass 21,300 kg; front/rear-bogie full-mass distribution 5,300/16,000 kg; NEXT three-seat cab without sleeper; rear-discharge bucket or box dump bodies with exhaust-gas heating; capacities 8, 10 and 11.5 m3; 6.65 L turbo inline diesel, 310 hp, 1,226 Nm at 1,300–1,600 rpm; manual 9-speed or KP-1105 5-speed gearbox; two-speed transfer case (1.04 high / 2.15 low) with inter-axle differential; drive axle ratio 7.49; pneumatic brakes; 14ТС-10Е4 preheater; 300+180 L tanks; 85 km/h; 425/85 R21 tyres; dimensions 8,210 x 2,950 x 3,040 mm. Factory-listed locks: inter-axle, and inter-wheel on middle and rear axles. Factory equipment also includes ABS, tyre inflation system and other build-dependent equipment.

Factory supplement DE 137-1 (2016), covering dump trucks 55571-0005121-72/74: https://shop.uralaz.ru/upload/iblock/985/3skztedw7utmmev2gg255sri0g2kmwqq.pdf

It lists platform volumes 8 / 8.5 / 10 / 11.5 m3; with tailgate, maximum unloaded tipping angle 55 degrees for bucket type and 50 degrees for box type; electro-pneumatic cab control; PTO-driven hydraulic pump, control valve, telescopic cylinder with decelerator, angle and pressure limiting. These are platform-family facts; exact compatibility pairings still need the matching build configuration.

Factory supplement DE 143-1 (2018): https://shop.uralaz.ru/upload/iblock/206/8rdllnfd5nirsqqcfghn5q249yl1tmxv.pdf

### Existing-code discrepancies

- Code hard-selects ZF 9S1310TO, while the current factory model page lists 9-speed and KP-1105 5-speed. The game must represent both only as separately compatible factory configurations; it must not assume every body/gearbox combination is approved.
- Code labels the engine YaMZ-53602-10. The current factory model page gives displacement/output/torque but does not identify the engine submodel. Dealer sources name YaMZ-53613-10; match engine submodel to exact production year/build before fixing it.
- Code uses 10,500/11,200 kg payload variants; current factory model page states 10,000 kg. Other factory tables show differing mass/load approvals. Do not expose alternate payload ratings until exact approval/build conditions are identified.
- Code has only three body options. Factory documents show more body volumes, but don't add all possible body/volume combinations until exact pairings are evidenced.
- Code stores 480 L total; factory page lists 300+180 L and notes exceptions without the additional tank. Preserve separate tank fitment.
- 7.49 is the drive axle ratio, not a differential ratio.

## Other launch fleet source status

### DAF 1600 F218 (1970–1976)
References: https://www.oudedaftechniek.nl/daf-f-1600/ and https://catalog.hengst.com/en/online-catalog/product/2828200000-01/na/

The available 1971 DF/DTD manual archive and parts catalogue identify DF615 and DTD615 engine families; the catalogue lists F1600 DF at 126 kW and DTD615 at 101 kW. Exact F218 engine, gearbox code/ratios, brakes, axle ratio, wheelbase, tyres, fuel fitment and dump-body builder remain unconfirmed. Do not make brake or engine variants selectable without the exact chassis/build record.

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

## Implementation gate

For every selectable option, identify the exact model, chassis/build code, production year and market; obtain the matching factory manual/spec/build sheet; record the complete compatible package; and only then expose it in the workshop and connect physical effects. If compatibility is not proven, keep the option unavailable rather than guessing. This is a living audit, not a claim that all trucks are fully verified. No Unity compile, Edit Mode, Play Mode or Android build is claimed.
