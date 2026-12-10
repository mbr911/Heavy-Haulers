# Launch Fleet — Technical Catalog (Draft)

This is the structured technical catalog for all six approved launch vehicles. It is not a claim that every vehicle has been fully performance-calibrated or has a production-ready 3D prefab.

## Fleet identity and launch defaults

| Vehicle | Drivetrain | Game body volume | Engine identity |
|---|---:|---:|---|
| DAF 1600 F218 | 4×2 | 6 m³ | DAF 615: DF615 / DT615 variants |
| Toyota DA116 | 4×2 | 6 m³ | Toyota 2D diesel |
| Ural NEXT 55571-5121-74 | 6×6 | 8 / 8.5 / 10 / 11.5 m³ factory body capacities | YaMZ-53613-10, 6.65 L, 310 hp, approx. 1,226 Nm |
| Shacman F3000 | 6×4 | 16 m³ | Weichai WP10.380E22 |
| Renault Kerax 380.34 | 6×4 | 16 m³ | Renault DXi 11 |
| Hino 700 ZS 4041 | 6×4 | 18 m³ | Hino E13C-YR |

Body volumes above are configuration choices, not certified payload capacities. Ural's four entries are distinct factory body types/capacities; Shacman's approved game body remains 16 m³.

The Ural's default launch gearbox is ZF 9S1310TO (9 forward gears). KP-1105 (5 forward gears) is a second factory-listed alternative exposed in the workshop as a replacement in the same `gearbox-assembly` slot. The selected part is persisted with the truck's installed build. Switching options changes the live forward gear count; no two gearboxes can be installed together. Exact ratios for both options remain unsourced, so the current physics profile deliberately uses its provisional ratio spread until verified manufacturer data is available. Prices remain quote-only.

## Research findings currently safe to encode

- **Toyota DA116:** parts/catalog references identify the 2D engine as a 6,494 cc six-cylinder diesel; the DA116-Q catalog lists a 5-speed manual transmission. A 4,500 mm wheelbase is listed for the DA116 family in a secondary overview, so it remains a provisional family-level dimension.
- **Ural NEXT 55571-5121-74:** 6×6, YaMZ-53613-10, 6.65 L, 310 hp and 125 kgf·m (about 1,226 Nm) in the 1,300–1,600 rpm band. The default game configuration is the factory-listed ZF 9S1310TO 9-speed. KP-1105 5-speed is a second factory-listed option, selectable in the Ural workshop; both occupy the same gearbox-assembly slot and replace one another. Transfer case High 1.04 / Low 2.15, drive-axle ratio 7.49, pneumatic brakes and ABS. The 10,000 kg current factory payload is retained; other published dealer variants can differ. Five documented factory body configurations are represented in code, including the 8 m³ bucket without a tailgate; its no-tailgate lift angle remains unspecified and uses the prefab's game-tuned default. The factory supplement also documents gearbox-PTO hydraulic pump alternatives, a telescopic lift cylinder, an angle-limiting valve, oil reservoir/filter and remote electro-pneumatic body controls. The chosen pump variant remains unselected until a matching build sheet is available. The workshop now changes the actual forward gear count between 9 and 5 and saves the factory-listed gearbox options. Individual forward/reverse ratios for both options remain unknown; provisional ratio spacing is used and must not be mistaken for factory calibration. Gearbox mounting/clutch interface still needs a matching build sheet. Transfer-case controls, axle geometry, body tare masses and production meshes remain open.
- **Shacman F3000:** the WP10.380E22 is listed at 9.726 L, 279 kW / 380 hp and 1,600 Nm. Published 6×4 configurations show differing FAST gearboxes and axle ratios; these are not interchangeable without selecting the exact truck variant.
- **Renault Kerax 380.34 6×4:** DXi 11 is listed at 10.8 L, about 380 hp and 1,800 Nm; a 16-forward / 2-reverse ZF transmission is reported for the tested 380.34 configuration.
- **Hino 700:** the E13C family displacement is 12.913 L. A retrieved ZS 4141 sheet lists E13C-YR and its ratings, but this is not silently assigned to the project's ZS 4041. Exact 4041 ratings remain unverified.
- **DAF 1600 F218:** project reference retains the DF615 naturally aspirated and DT615 turbo variants and approximate power figures. Exact chassis gearbox, axle ratios, and torque curves remain to be verified.

## Ural implementation status

The Ural is included in the launch roster and its source-backed identity, two mutually exclusive workshop-selectable gearbox options (ZF 9-speed default / KP-1105 5-speed), transfer-case ratios, lock hardware, brake architecture and five dump-body configurations are recorded in the runtime specification and data catalog. Legacy generic prototype entries include the Ural in their research compatibility lists for its confirmed turbocharged engine and pneumatic brake architecture, but those entries remain blocked from production installation until measured per-truck fitment records are added.

This is not yet a production vehicle integration. The repository has no truck prefabs or imported truck model assets for the launch fleet. Ural-specific mesh/prefab setup, body mesh swapping and tare masses, suspension/chassis geometry, nine individual gearbox ratios, reverse ratio, calibrated torque curve, transfer-case and differential-lock physics/controls, and Unity scene wiring remain open. Tests for the catalog and workshop coverage are authored but have not been executed in Unity in this workflow.

## Why performance values are blank

Acceleration, top speed, gradeability, loaded braking distance, and fuel consumption depend on the exact chassis, axle ratio, transmission ratios, tires, vehicle mass, body, and test conditions. They are deliberately null in the data until reliable matching references or explicit game-tuning targets are available.

## Unity integration contract

1. Load `Assets/HeavyHaulers/Data/TruckCatalog.json` as the single source for static truck identity/specification data.
2. Keep authored game tuning (mass, tire radius, shift logic, engine torque curve, brake torque) in a separate tuning layer. Never overwrite reference facts with gameplay balancing values.
3. Keep each engine torque curve as sampled RPM/torque points; interpolate at runtime. Do not synthesize a curve from peak torque alone.
4. Calculate wheel tractive force from engine torque × selected gear ratio × final drive ratio × drivetrain efficiency ÷ effective tire radius.
5. Calculate loaded mass from chassis mass + body tare + material density × filled volume. A cubic-metre box does not imply a universal payload mass.
6. Add brake and hill tests only after mass, tire radius, gear ratios, axle ratio, and torque curves are populated.

## Sources

- Toyota DA116-Q model/engine/transmission catalog: [Toyota catalog](https://penza.japancars.ru/index.php?area=GR&blk_id=4712&cat=821210&mdf_id=15226&pn=1740176030&route=catalog%2Ftoyota)
- Toyota 2D displacement and DA116 family application: [NPR Toyota diesel catalog](https://www.npramerica.com/attachement/export_pr/TOYOTADIESEL.pdf)
- Shacman WP10.380E22 specifications and variant examples: [Shacman F3000 6×4 tipper](https://www.shacman.co/shacman-f3000-6x4-u-shape-dump-truck-380hp/), [HS Group F3000 6×4](https://hsg.com.my/product/shacman-4/)
- Renault Kerax 380.34 6×4 road-test specification: [Truck Press](https://gruzovikpress.ru/article/9845-samosval-renault-kerax-380-34-6x4-hd-2010-goda-assimilirovanniy-frantsuz/)
- Ural NEXT factory model page: [Ural factory specification](https://uralaz.ru/models/ural-next/ural-next-samosval/?modif=9937); [authorized dealer exact-model specification](https://www.ural.apksouz.ru/products/avtomobili-ural/ural-next/ural-next-samosval-55571-5121-74); [factory supplement DE 137-1 / RDR No. 1184 (2016), including body and hydraulic/PTO details](https://shop.uralaz.ru/upload/iblock/985/3skztedw7utmmev2gg255sri0g2kmwqq.pdf); [factory technical document RDR No. 505](https://shop.uralaz.ru/upload/iblock/206/8rdllnfd5nirsqqcfghn5q249yl1tmxv.pdf).
- Hino 700 ZS 4141 reference (not assumed identical to 4041): [Hino ZS brochure](https://hino.grupomavesa.com.ec/hubfs/FICHA%20TECNICA/HINO/FT%2BH700%2BZS1EPVD%2B-%2B4141.pdf?hsLang=es-ec)
- DAF 615 variants: project technical reference; source confirmation still pending.

## Status

- [x] Establish a structured six-truck catalog.
- [x] Separate fixed game body volumes from factory payload ratings.
- [x] Separate sourced specifications from unknown values.
- [ ] Confirm exact variant-specific gearbox ratios and axle/build data for every truck; Ural's launch game selects the sourced 9-speed option but its individual ratios remain unpopulated.
- [ ] Obtain torque curves / rated power curves for each engine.
- [ ] Populate masses, tire dimensions, and brake data.
- [ ] Connect catalog and tuning layer to the Unity vehicle physics implementation.
- [ ] Compile and validate in Unity; desktop-only.


The current six-truck workshop part inventory, per-assembly fitment evidence, unresolved interfaces, and adapter requirements are tracked in [WORKSHOP_FLEET_FITMENT_MATRIX.md](../../Assets/HeavyHaulers/Docs/WORKSHOP_FLEET_FITMENT_MATRIX.md). A fabricated installation is not considered complete until its exact adapter part and interface are present in the installed build.
