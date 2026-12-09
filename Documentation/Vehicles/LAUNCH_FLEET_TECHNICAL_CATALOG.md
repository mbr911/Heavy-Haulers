# Launch Fleet — Technical Catalog (Draft)

This catalog is the next mobile-feasible project workstream after the DAF mesh preparation. It is structured data, not a claim that all five vehicles have been fully performance-calibrated.

## Fleet identity and fixed game configuration

| Vehicle | Drivetrain | Game body volume | Engine identity |
|---|---:|---:|---|
| DAF 1600 F218 | 4×2 | 6 m³ | DAF 615: DF615 / DT615 variants |
| Toyota DA116 | 4×2 | 6 m³ | Toyota 2D diesel |
| Shacman F3000 | 6×4 | 16 / 18 m³ | Weichai WP10.380E22 |
| Renault Kerax 380.34 | 6×4 | 16 m³ | Renault DXi 11 |
| Hino 700 ZS 4041 | 6×4 | 18 m³ | Hino E13C-YR |

Body volumes above are the game's chosen configurations, not certified payload capacities.

## Research findings currently safe to encode

- **Toyota DA116:** parts/catalog references identify the 2D engine as a 6,494 cc six-cylinder diesel; the DA116-Q catalog lists a 5-speed manual transmission. A 4,500 mm wheelbase is listed for the DA116 family in a secondary overview, so it remains a provisional family-level dimension.
- **Shacman F3000:** the WP10.380E22 is listed at 9.726 L, 279 kW / 380 hp and 1,600 Nm. Published 6×4 configurations show differing FAST gearboxes and axle ratios; these are not interchangeable without selecting the exact truck variant.
- **Renault Kerax 380.34 6×4:** DXi 11 is listed at 10.8 L, about 380 hp and 1,800 Nm; a 16-forward / 2-reverse ZF transmission is reported for the tested 380.34 configuration.
- **Hino 700:** the E13C family displacement is 12.913 L. A retrieved ZS 4141 sheet lists E13C-YR and its ratings, but this is not silently assigned to the project's ZS 4041. Exact 4041 ratings remain unverified.
- **DAF 1600 F218:** project reference retains the DF615 naturally aspirated and DT615 turbo variants and approximate power figures. Exact chassis gearbox, axle ratios, and torque curves remain to be verified.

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
- Hino 700 ZS 4141 reference (not assumed identical to 4041): [Hino ZS brochure](https://hino.grupomavesa.com.ec/hubfs/FICHA%20TECNICA/HINO/FT%2BH700%2BZS1EPVD%2B-%2B4141.pdf?hsLang=es-ec)
- DAF 615 variants: project technical reference; source confirmation still pending.

## Status

- [x] Establish a structured five-truck catalog.
- [x] Separate fixed game body volumes from factory payload ratings.
- [x] Separate sourced specifications from unknown values.
- [ ] Confirm exact variant-specific gearbox and axle ratios for every truck.
- [ ] Obtain torque curves / rated power curves for each engine.
- [ ] Populate masses, tire dimensions, and brake data.
- [ ] Connect catalog and tuning layer to the Unity vehicle physics implementation.
- [ ] Compile and validate in Unity; desktop-only.
