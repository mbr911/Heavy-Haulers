# MAN TGS 35.400 8x4 — gearbox configurations

## Selected truck

Both configurations belong to the same MAN TGS 35.400 8x4 BB CH, Medium Height Tipper reference chassis (May 2022). The truck model, engine, axles, brakes, final drive baseline and dump body remain unchanged when the gearbox is selected.

## Option A — MAN TipMatic 12-speed (default)

- Semi-automated manual transmission with automated clutch control.
- Factory 2022 ratios: 12.92, 9.98, 7.67, 5.94, 4.57, 3.53, 2.83, 2.19, 1.68, 1.30, 1.00, 0.77.
- Published reverse ratios: 12.03 and 9.92. The current vehicle controller supports one reverse ratio, so 12.03 is applied and the second reverse is documented but not simulated.
- Cab control: MAN TipMatic gearbox control on the right-hand drop arm.
- Driving HUD: ECO delegates shifting to the automated gearbox logic. REAL exposes +/− manual override controls; it does not turn the physical TipMatic unit into a conventional H-pattern gearbox.
- Clutch pedal is not required for the automated transmission.

## Option B — 16-speed manual (ZF 16S222 OD reference configuration)

- The May 2022 TGS 8x4 Medium Height Tipper specification explicitly lists a 16-speed manual transmission as optional equipment (+69 kg), but does not identify the exact gearbox model or publish its ratios.
- A previous MAN TGS 35.400 8x4 Heavy Duty Tipper specification identifies a ZF 16S222 OD manual gearbox and publishes this ratio set: 13.80, 11.54, 9.49, 7.93, 6.53, 5.46, 4.57, 3.82, 3.02, 2.53, 2.08, 1.74, 1.43, 1.20, 1.00, 0.84.
- That earlier sheet publishes reverse low 12.92 and reverse high 10.80. The current controller supports one reverse ratio, so low reverse 12.92 is applied; high reverse is recorded but not simulated.
- Selector operation uses the MAN/ZF 16-speed manual arrangement: four H-gate lever positions, a two-state range group and a two-state splitter group. The HUD range control is only available in neutral while stationary. The splitter control is separate and can preselect the paired ratio while moving.
- Clutch input is required for manual gear changes and for an engaged splitter shift. The splitter control is disabled until the clutch pedal is sufficiently depressed; changing the range group requires neutral and a stationary truck.
- The selected 2022 chassis final-drive baseline remains 3.70. The 2022 optional-manual sheet does not publish a manual-specific axle ratio, so no unverified axle change is applied.
- The 16S222 OD ratio/selector reference is a documented earlier TGS 8x4 family configuration, not proof that every 2022 35.400 chassis used that exact gearbox code. The 2022 sheet proves the optional 16-speed manual fitment class, not its precise build code. The option is therefore identified in the workshop as the researched ZF 16S222 OD reference configuration; it must not be represented as a chassis-number-confirmed factory build.

## Workshop and save behavior

- The gearbox is a real assembly slot choice, not a cosmetic driving-mode toggle.
- TipMatic is the default selected assembly.
- Installing the 16-speed manual replaces the TipMatic configuration and changes the forward ratio table, reverse ratio, clutch requirement and selector topology.
- Removing the manual assembly restores the TipMatic configuration.
- The selected assembly is persisted with the truck's installed workshop parts.
- The manual option applies the documented +69 kg kerb-mass delta; no centre-of-mass shift is invented because the transmission's exact mounting position is not supplied.

## Sources

1. MAN UK Bodybuilder, **TGS 8x4 Medium Height Tipper**, May 2022. Lists TGS 35.400 8x4 BB CH, 12-speed TipMatic ratios and the optional 16-speed manual transmission (+69 kg): https://www.man-bodybuilder.co.uk/specs/pdf/2022/TGS/8x4-Medium-Height-Tipper.pdf
2. MAN official TGS equipment page. Describes TipMatic as a semi-automatic manual gearbox and locates its control on the right-hand drop arm: https://www.man.eu/mea/en/trucks/all-models/the-man-tgs/equipment/tgs-equipment.html
3. MAN TGS/TGX/TGA operator quick reference, manual ZF 16 S selector. Describes range-change and splitter controls and the H-pattern selector: https://public.man.eu/media/service/asp/media/en/auftritte/service_dokumente_/handbuchpannenhilfe/pdf_31/Pannenhilfe_Bergen_Abschleppen_multi.pdf
4. MAN TGS 8x4 Heavy Duty Tipper, TGS 35.400 reference sheet (earlier generation; third-party-hosted scan of MAN specification). Identifies ZF 16S222 OD and the 16 forward/reverse ratios: https://www.scribd.com/document/296924731/TGS-8x4-Heavy-Duty-Tipper

## Validation boundary

Source code and generated-prefab authoring have been updated, but Unity has not been run in this session. C# compilation, editor prefab regeneration, workshop installation/save/restore, selector interaction, Play Mode driving and Android build/device testing remain unverified and must be checked in the next Unity session.
