# Gear Shift Pattern Research & Compatibility

**Status:** Research and source-side requirements; no driving-HUD or transmission implementation changed in this batch.  
**Branch:** `chatgpt-edits`  
**Scope:** The six approved launch-fleet identities and the gearbox configurations currently recorded for them.  
**Owner instruction:** Research each installed gearbox's real shift gate and operating method. Keep the existing screen-8 design reference limited to the shift-pattern work; all other HUD instructions remain frozen until the owner supplies the next UI design file/instructions.

## 1. Research rules

1. A gear count and ratio list do not define a shift gate. Store the physical lever positions, neutral corridor, reverse lock, range/splitter controls and transition constraints separately.
2. Bind the active pattern to the exact gearbox assembly selected for the active truck. Replacing the gearbox must replace its pattern and operating rules.
3. Do not infer an exact gate from a gearbox family name, a generic H-pattern, or a different model/year/market variant.
4. Distinguish a gearbox range/splitter selector from a two-speed rear axle or transfer case. They are different driveline controls.
5. Do not show or implement R/N/D or +/- unless the selected transmission actually has those controls.
6. Mark secondary-source findings as provisional until confirmed against the exact gearbox operator/service manual or an exact-build control diagram.
7. The interactive mobile gate must preserve the screen-8 reference behaviour: hold the knob to reveal the gate, constrain finger travel to permitted tracks, choose a valid position, and hide the gate on release. The actual gate geometry and gear mapping come from the selected gearbox data, not the generic 5+R sample.
8. A clutch requirement, double-declutch sequence, range-change interlock, reverse lock and any other special operation must be gearbox-specific. Do not impose one generic rule on every manual box.

## 2. Fleet gearbox inventory and findings

| Truck | Gearbox recorded in project | Current evidence | Pattern finding | Status |
|---|---|---|---|---|
| DAF 1600 F218 | AK5-35/2 or S5-35/2 family alternatives | DAF F1600 DF/DTD May 1971 factory instruction book | For the described five-speed gearbox, neutral is between 2nd and 3rd; reverse requires moving the lever left against a spring lock. The book specifies double-declutching on upshifts and downshifts. A two-speed rear axle, when fitted, has a separate L/H switch on the gear lever; it is not a gearbox splitter. | AK5 gate/operation documented at family level. S5 variant's exact gate must be checked separately. Exact F218 fitment remains unselected. |
| Toyota DA116 (1976) | Toyota 5FD, 5F shift type | DA116-H OEM catalogue mirror | Confirms manual 5FD and 5F shift type for the catalogue selection, but no exact gear-gate diagram or shift sequence has been located. | Pattern unresolved; do not draw a guessed 5-speed H gate as final. Exact chassis/body variant remains open. |
| Ural NEXT 55571-5121-74 | ZF 9S1310TO (default) or KP-1105 (alternative) | Ural NEXT operator manual 4320N-3902035 RE, figure 4.2 and 4.3 | ZF9S1310 diagram: top row C/2/4/6/8, bottom row R/1/3/5/7, with neutral corridor between rows. C is the crawler/creep gear, giving nine forward positions when counted with 1–8. Figure 4.3 shows a 5+R layout for YaMZ-0905/1105, not explicitly for the project's KP-1105 designation. | ZF9S pattern documented by vehicle manual. KP-1105 must not inherit the YaMZ-1105 pattern until gearbox identity/equivalence is confirmed. |
| Shacman F3000 SX3255DT404 | FAST 12JSD200T-B + QH50 | Exact-configuration SHACMAN listing plus secondary Shacman-group shift guide and knob image | The project gearbox is a 12-speed manual. The secondary guide describes a six-position base gate with L/H range selection on the knob: L covers 1–6 and H covers 7–12; it reports two reverse gears. Exact positions of R1/R2 and exact shift-gate variant still need the FAST/SHACMAN operator manual for 12JSD200T-B. | Provisional architecture only. Do not finalize the gate coordinates or reverse slots from the secondary guide. |
| Renault Kerax 380.34 | ZF 16S1830 is a research candidate only | Project build sheet is not authenticated; ZF 16S training material is secondary | ZF 16S Ecosplit material describes 16 ratios as 2 splitter states × 4 main lever positions × 2 ranges, with range and splitter switches on the knob. This is useful for designing support, but the gearbox itself is not confirmed installed in the selected Kerax. | Do not assign this pattern to the truck until its gearbox is confirmed. |
| Hino 700 ZS 4041 | ZF 16S1830 (project-selected, exact variant/build still open) | Hino ZS1EPVD-4141 distributor sheet plus Hino 700 ZF16S training material | Training material for ZF16S describes a four-position main H gate, low/high range, and a splitter switch on the knob. The training diagram shows R plus eight main positions, with low/high range and splitter creating 16 forward ratios. The project must still confirm the exact ZF suffix, knob/control variant and whether the selected Hino build matches this control arrangement. | Strong pattern candidate, not final manufacturer-verified truck build. Two reverse gears are recorded in the project spec; exact reverse gate/splitter behavior must be verified for the exact ZF variant. |

## 3. Important distinctions

### DAF two-speed rear axle

The DAF operator book describes an optional two-speed rear axle controlled by a red switch on the gear lever. This switch changes axle ratio between L and H; it does not add a gearbox gear position and must be represented as a separate driveline control. Do not confuse it with the range/splitter mechanism on modern multi-range gearboxes.

### Ural ZF 9-speed versus KP-1105

The Ural operator manual explicitly supplies the ZF9S1310 shift gate. Its separate 5-speed drawing is captioned for YaMZ-0905 and YaMZ-1105. The project catalogue calls the alternative KP-1105. Until an authoritative source confirms that exact KP-1105 is the same shift-control version as YaMZ-1105, the 5-speed gate remains unresolved.

### Shacman 12-speed versus AMT

The selected F3000 configuration uses FAST 12JSD200T-B manual transmission. The same secondary guide describes AMT R/N/D controls for newer Shacman families, but those AMT examples are not the selected F3000 gearbox. They do not justify adding R/N/D or +/- to this F3000. The 12JSD200T-B is a range-change manual; its knob's L/H switch is a gearbox control, not automatic +/- mode.

### ZF 16S1830

A 16-speed ZF Ecosplit pattern is not a simple 16-position H gate. It combines a four-position mechanical gate with two ranges and two splitter states. The UI and input model must expose those controls and prevent invalid changes while range/splitter transitions are in progress. The pattern must remain tied to the exact 16S variant and vehicle build.

## 4. Source-side compatibility requirements

The current source has forward gear counts and ratios, workshop gearbox model/count/ratio fields, direct numbered gear selection, and generic +/-/R/N/AUTO-MANUAL input bindings. It does not yet contain a gearbox-specific shift-gate model or translate a pointer path through a real gate.

The implementation should add a data-driven gearbox pattern definition with, at minimum:

- Exact gearbox identifier and evidence/status label.
- Gate topology and normalized lever-track geometry.
- Each lever position mapped to a physical gear/state (including reverse and crawler).
- Neutral corridor and any reverse lock/gate detent.
- Range states and their lever/knob controls.
- Splitter states and their lever/knob controls.
- Allowed transition graph and range/splitter interlocks.
- Clutch requirements and any staged/double-declutch input sequence when sourced.
- Gearbox-specific reverse engagement restrictions.
- A clear unsupported/unverified state that prevents guessed patterns from appearing as confirmed.

Runtime responsibilities:

1. The workshop's selected gearbox assembly is the single source of truth for the active pattern.
2. The HUD draws the selected gearbox's gate from data and accepts only paths that follow its tracks.
3. The input path resolves to a physical selector state; the vehicle controller validates that transition before applying the gear.
4. Gear count, gear ratios, selector positions, ranges and splitter states stay synchronized.
5. Rebinding to another truck or changing its gearbox refreshes the gate and clears any held lever/pedal input safely.
6. Manual mode uses the actual lever and gearbox-specific auxiliary controls. Do not show generic +/- buttons in manual mode unless that specific gearbox has a separate control that genuinely maps to +/-.
7. Automatic/AMT mode may use +/- only if the installed transmission supports a manual override and the actual selector provides it. Otherwise show only its documented selector positions and functions.
8. Clutch visibility and required operation follow the selected transmission mode and gearbox definition.

## 5. Current UI boundary

Only the shift-pattern part of the previously supplied screen-8 HTML design reference is in scope here. Its interaction model (press/hold to reveal, constrained drag, release to commit and hide) is retained as the mobile interaction reference.

Do not implement or modify the rest of screen 8 from that old file. Wait for the owner's next UI design file and instructions before changing other HUD layout, telemetry, pedals, steering, prompts, minimap, visual style or placement.

## 6. Open research gates

- DAF: obtain the actual F218 gearbox designation/build and confirm whether the selected game option is AK5-35/2 or S5-35/2; find the exact S5 gate variant if it is selectable.
- Toyota: find a Toyota 5FD operator manual or exact DA116 shift-gate illustration for the 1976 build.
- Ural: find an exact KP-1105 shift diagram/operating manual and confirm whether it is equivalent to the YaMZ-1105 drawing.
- Shacman: obtain FAST's 12JSD200T-B operator manual or exact control diagram showing both reverse positions, H gate, range switch and transition rules.
- Renault: confirm whether ZF 16S1830 is actually installed on the selected Kerax build before assigning it.
- Hino: obtain the exact ZS 4041 / ZS1EPVD build record and exact ZF16S1830 suffix/control drawing; do not merge adjacent Hino engine/chassis variants.
- Automatic: no automatic/AMT gearbox is currently specified for any of the six selected launch trucks. Revisit +/- and R/N/D only if an actual AMT/automatic gearbox is added to a truck configuration.

## 7. References

### Project source records
- `Assets/HeavyHaulers/Docs/LAUNCH_FLEET.md`
- `Assets/HeavyHaulers/Docs/FACTORY_SPECIFICATION_AUDIT.md`
- `Assets/HeavyHaulers/Docs/WORKSHOP_FLEET_FITMENT_MATRIX.md`
- `Assets/HeavyHaulers/Docs/TOUCH_DRIVING_CONTROLS.md`
- `Assets/HeavyHaulers/Scripts/Vehicle/TruckPhysicsProfile.cs`
- `Assets/HeavyHaulers/Scripts/Vehicle/TruckVehicleController.cs`
- `Assets/HeavyHaulers/Scripts/Vehicle/TruckTouchDrivingInput.cs`
- `Assets/HeavyHaulers/Scripts/Vehicle/TruckWorkshopSystem.cs`

### External sources
- DAF F1600 DF/DTD factory operator book, May 1971: https://www.oudedaftechniek.nl/wp-content/uploads/2021/05/Daf-F-1600-DF-DTD-Instructieboekje.pdf
- Ural NEXT operator manual 4320N-3902035 RE (2015), section 4.2, figures 4.2–4.3: https://www.sibautocentr.ru/sites/default/files/downloads/rukovodstvo-po-ekspluatatsii-ural-next.pdf
- Toyota DA116-H OEM catalogue selection (5F / 5FD): https://www.megazip.net/zapchasti-dlya-avtomobilej/toyota/heavy-duty-truck-38581/da116-56991/da116-h-933186
- Shacman 12/16-speed shifting guide (secondary source; not a substitute for the FAST 12JSD200T-B operator manual): https://www.shacman-group.com/knowledge/shacman-truck-gear-shifting-guide/
- Hino 700 ZF16S Ecosplit training guide (secondary hosted copy; exact vehicle build confirmation remains required): https://www.scribd.com/document/877192514/03-Transmission-ZF-Ecosplit4
- Project's exact-configuration Shacman listing and Hino variant references are recorded in `FACTORY_SPECIFICATION_AUDIT.md`.

## 8. Verification boundary

This document records research and source-side requirements only. No Unity execution, build, tests, device checks, UI changes, or gameplay changes were made as part of this research. No exact shift-gate implementation should be marked complete until the open research gates are closed and the owner authorizes implementation.
