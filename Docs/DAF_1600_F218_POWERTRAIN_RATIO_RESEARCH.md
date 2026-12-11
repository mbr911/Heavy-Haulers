# DAF 1600 F218 — Powertrain Ratio Research

## Scope and fitment warning

The launch vehicle is represented in the project as **DAF 1600 F218**. The surviving DAF F1600 family instruction material documents gearbox and rear-axle ratios, but the exact gearbox/axle identification plate for the selected F218 truck has not been supplied. Therefore, these are documented F1600-family configurations, not a claim that every F218 chassis left the factory with every listed option.

## Gearbox — ZF AK 5-35/2 / S5-35/2 family

The DAF F1600 technical-data page reproduced by Oudedaftechniek lists the five forward ratios and reverse ratio:

| Gear | Ratio |
|---|---:|
| 1 | 7.65:1 |
| 2 | 4.03:1 |
| 3 | 2.26:1 |
| 4 | 1.42:1 |
| 5 | 1.00:1 |
| Reverse | 6.86:1 |

The F1600 instruction material identifies AK 5-35/2 and S5-35/2 variants. The S5 is described as synchronized; the AK 5-35/2 is described as non-synchronized in the relevant F1600 instruction text. The 1971 DF/DTD manual notes a fifth direct-or-overdrive variant, but the exact overdrive ratio is not stated in the sourced page. The game therefore applies only the documented 1.00 direct fifth and does not invent an overdrive ratio.

## Rear axle — DAF 1635 family

The F1600 technical data lists these rear-axle reductions:

- 5.14:1
- 5.72:1
- 6.33:1

The 1971 DF/DTD instruction book identifies the rear axle as DAF 1635 or 1635 switchable axle, with the oil quantity differing by axle type. Oudedaftechniek's F1600 parts index separately lists 1635 TS and 1635 SS variants. These references establish F1600-family axle and ratio options, but do not identify which exact ratio or TS/SS variant is fitted to the selected F218 chassis.

## Why gearbox and final drive are separate

The gearbox ratios are the individual ratios selected by the gear lever. The final-drive ratio is the reduction inside the driven rear axle. Overall reduction in a selected gear is:

`overall reduction = selected gearbox ratio × rear-axle final-drive ratio`

They must remain separate workshop configuration fields because they are different physical assemblies and can change independently.

## Project implementation

- AK 5-35/2 and S5-35/2 options use the documented F1600-family forward ratio set and reverse ratio above.
- The fifth direct ratio is 1.00:1. No unverified overdrive fifth is offered.
- The DAF 1635 final-drive options are 5.14:1, 5.72:1 and 6.33:1.
- Generic percentage-based "shorter/taller gearbox" prototype options have been removed from the starter catalogue; they were not documented physical gearbox assemblies.
- The exact factory-installed F218 gearbox suffix, fifth-gear variant, rear-axle ratio and 1635 TS/SS identification remain pending a chassis/gearbox/axle plate or matching build record.

## References

1. DAF Trucks, *Instructieboek F 1600 DF/DTD*, May 1971, technical data section (gearbox type AK 5-35/2, fifth direct or overdrive; rear axle 1635 / 1635 switchable axle): https://www.oudedaftechniek.nl/wp-content/uploads/2021/05/Daf-F-1600-DF-DTD-Instructieboekje.pdf
2. Oudedaftechniek, *Instructieboek F 1600* (technical-data transcription, including 7.65 / 4.03 / 2.26 / 1.42 / 1.00 forward ratios, 6.86 reverse, and 5.14 / 5.72 / 6.33 rear-axle reductions): https://www.yumpu.com/nl/document/view/13944362/instructieboek-f-1600-oudedaftechniek
3. Oudedaftechniek, *DAF F 1600* parts index (1635 TS and 1635 SS axle references): https://www.oudedaftechniek.nl/daf-f-1600/
