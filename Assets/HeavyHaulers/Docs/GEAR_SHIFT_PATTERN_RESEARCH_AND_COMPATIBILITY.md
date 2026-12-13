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


## 9. Agreed gameplay control modes — manual-pattern mode and easy mode

The owner clarified that the in-game REALISTIC/EASY selector is a **player convenience setting**, not a claim that the physical truck's installed gearbox changes type. Preserve the truck's real installed gearbox and its source-backed selector pattern in both modes.

### REALISTIC mode (player selects REALISTIC)

- The player operates the real gearbox selector pattern represented by the installed gearbox data, regardless of whether a future truck configuration has a mechanically automatic/AMT gearbox.
- The interaction follows the real selector topology and available controls: gate tracks, gear positions, neutral, reverse, range and splitter controls where fitted.
- The mode name REALISTIC means the player directly chooses the transmission state through the represented pattern. It does not relabel the physical gearbox as a manual gearbox.
- Do not invent a manual H-gate for an automatic gearbox. If an installed automatic/AMT's actual selector does not provide a conventional H-pattern, its real selector pattern/operating controls must be represented instead.
- Clutch handling follows the actual gearbox and its documented control requirements; do not force a clutch on a transmission that does not use one.

### EASY mode (player selects EASY)

- This is the game's assisted/easy driving mode, not a physical gearbox replacement and not proof that the truck has an automatic gearbox.
- The selector presented to the player is the project's simplified forward / neutral / reverse control (D/N/R concept). It replaces the detailed pattern interaction only while EASY mode is selected.
- The game chooses and changes the actual gear internally using the installed gearbox's real gear count, ratios, range/splitter configuration and engine operating limits.
- Gear changes must occur at suitable engine RPM and under suitable load/vehicle conditions. The controller must not use a single arbitrary RPM threshold for every truck; shift decisions should account for the truck's engine torque/power operating range, current load, road grade/speed demand and selected drive profile.
- The physical transmission remains the same. The assist automates operation of its real gears; it does not silently substitute a different gearbox or invented ratios.
- Add a drive-profile selector that is visible only in EASY mode:
  - **Economy:** prioritize fuel-efficient engine operation and earlier/lower-load upshifts where safe, with downshifts when needed to avoid lugging or loss of required tractive effort.
  - **High Performance:** hold useful engine speed longer, downshift more readily when acceleration or grade demand requires it, and prioritize response over economy.
- These profile names describe control strategy, not a change to engine output, gearbox ratios, or truck hardware.
- The selected profile must not bypass mechanical limits, overspeed protection, clutch/gearbox interlocks, reverse engagement safety, or the installed gearbox's available ratios.

### UI visibility and state rules

- REALISTIC and EASY are the labels for the two player control modes: Pattern mode and Easy mode.
- Pattern mode: show the installed gearbox's real selector interface and any real auxiliary selector controls. Hide the Easy-mode drive-profile selector.
- EASY mode: show the simplified D/N/R selector and the Economy / High Performance profile selector. Hide the detailed H-gate/pattern interaction while this mode is active.
- Switching modes must preserve the installed gearbox configuration and current valid driveline state. A mode switch must not invent a gear change or bypass safe transition rules.
- Changing trucks or changing the gearbox in the workshop must refresh both the pattern-mode selector definition and the Easy-mode automatic shift strategy from the newly active truck/gearbox data.
- The existing screen-8 drag interaction remains the reference for Pattern mode. Other HUD layout and screen instructions remain out of scope until the owner provides the next UI design file/instructions.

### Implementation implications

- Keep two separate concepts in data: (1) physical gearbox/selector specification, and (2) player driving-assist mode/profile.
- The gearbox specification is immutable with respect to the player's MANUAL/AUTO convenience toggle.
- Easy mode's shift controller must request gear changes through the same transmission validation path as Pattern mode; it must not write gear numbers around the vehicle controller's safety checks.
- Engine RPM shift points and Economy/High Performance calibration must be derived from each truck's engine/gearbox operating data. Where exact data is missing, keep tunable values explicitly provisional and validate them in Unity; do not describe them as factory shift points.
- This clarification authorizes documenting and preparing the compatibility design. It does not authorize changing the rest of the driving HUD before the new UI reference arrives.


## 10. Owner note — range selection through the neutral gate or a separate knob switch

When the selected gearbox uses a Low/High range change, the pattern/UI must reproduce the **actual control method of that exact gearbox**. Do not assume every ZF or multi-range gearbox uses the same mechanism.

### A. Range change routed through the neutral gate

- Some gearbox patterns perform the Low/High range transition by moving the lever through a designated neutral corridor/path rather than operating a separate range switch.
- The drawn gate must therefore encode the real neutral-corridor geometry for each range state. Where the documented pattern requires it, the Low-range neutral corridor can be wider than the High-range corridor at the corresponding lever position; do not draw one uniform neutral lane by default.
- The width, shape, alignment and valid transition path are gearbox-specific data, not decorative UI choices. The pattern must make the required movement understandable and constrain touch/drag input to the valid path.
- The transition logic must know the current range and accept the Low/High change only through the documented neutral path and its mechanical interlocks. Do not change range merely because the lever visually crossed an arbitrary line.

### B. Range change using a separate switch on top of the gear lever

- For a gearbox whose real control is a Low/High switch mounted on the gear knob, represent it as a separate interactive control, not as an invented widening/extra branch of the H-gate.
- While the player is dragging the lever and it enters the gearbox's valid neutral corridor, reveal the range switch above the gear lever/knob in the UI.
- The player can then select Low or High using that switch. Keep the switch available only while the lever is in the valid neutral position/corridor and the gearbox permits the range change; hide or disable it when the lever leaves neutral or the transition is otherwise prohibited.
- The UI must visibly communicate the active range and the pending/selected state. Commit the range change through the same gearbox validation/interlock path as every other selector action.
- The exact reveal timing, placement, touch target and visual treatment belong to the driving-HUD/UI code. The range state, valid-neutral requirement and transition permission belong to the gearbox/pattern data and transmission-control logic. Keep those responsibilities separate.

### Implementation checklist for the future pattern/UI pass

1. Add an explicit range-control method to each gearbox definition, such as `neutral_gate_path` or `knob_switch`; do not infer it from the manufacturer name alone.
2. For `neutral_gate_path`, store separate Low/High neutral-corridor geometry where the exact pattern requires different widths or paths.
3. For `knob_switch`, expose the Low/High switch only when the lever reaches the documented neutral corridor and the gearbox interlocks allow a range change.
4. Bind the visible range indicator and the lever's valid paths to the same authoritative gearbox range state.
5. Keep separate driveline controls distinct: for example, the DAF's optional two-speed rear-axle L/H switch is an axle-ratio control, not automatically a gearbox range selector.
6. Verify each truck's exact gearbox/control variant before assigning either method. This note is a design requirement for later implementation; it does not authorize changing the current HUD or gameplay code now.


### Reusable UI behavior for all knob-mounted range switches

The neutral-gated, on-demand Low/High switch is a **reusable UI interaction pattern for every supported gearbox whose verified physical control is a separate switch mounted on the gear knob**. It is not a Shacman-specific feature and must not be hard-coded to one truck or gearbox.

- Implement the interaction as a shared, data-driven UI capability. Each gearbox definition opts into it only when its exact installed control arrangement is verified as a knob-mounted range switch.
- For every opted-in gearbox, reveal the same reusable switch interaction when the lever reaches that gearbox's valid neutral corridor; use that gearbox's own neutral geometry, range labels/states and interlock rules.
- The shared UI behavior must not imply that all gearboxes use the same switch shape, labels, neutral path or transition conditions. Those remain gearbox-specific data.
- Shacman F3000 / FAST 12JSD200T-B is a candidate for this capability only. Do not enable it for Shacman until its exact knob/control arrangement and range-change procedure are confirmed from an authoritative source.
- Any other launch or future truck gearbox verified to use the same physical knob-switch method should reuse this interaction without creating a truck-specific UI implementation.


## 11. Driving UI change description — approved behavior, layout still pending

This section describes the functional UI changes implied by the owner's approved control-mode decisions. It is a behavior/content specification, not a final screen layout or visual mockup. Exact placement, sizing, colors, typography, animation and the rest of the driving HUD remain pending the next UI design reference.

### Shared mode selector
- Retain a clear player-facing mode choice labeled REALISTIC and EASY. These labels select the player's interaction style only; they never change the installed physical gearbox.
- Switching modes must not silently shift the transmission. Preserve the current valid mechanical state and validate any required transition through the transmission's normal safety path.

### REALISTIC — real selector/pattern interaction
- Replace a universal numbered-gear control with the active truck gearbox's verified selector interface.
- When the player presses/holds the gear lever control, reveal that gearbox's own gate/selector guide. Constrain dragging to its valid tracks and commit only a valid selector position on release; then hide the guide.
- For a conventional manual gearbox, show its verified lever gate, neutral corridor, reverse lock and any real range/splitter controls.
- For an automatic/AMT gearbox, show its actual selector and operating controls instead of inventing an H-pattern.
- Show a separate knob-mounted Low/High switch only for gearboxes verified to use that physical control, and only while the lever is in the valid neutral corridor and interlocks permit the change. Reuse the same interaction component across all qualifying gearboxes, while loading each gearbox's own labels, neutral geometry and rules.
- If Low/High is selected through a special neutral-gate path, represent that gearbox's own Low/High neutral corridor geometry; do not show a separate knob switch.
- Keep the DAF optional two-speed rear-axle control distinct from gearbox range selection.
- Do not add generic +/- controls. Show them only when the installed transmission has a verified manual-override control that genuinely supports them.
- Clutch prompts/controls appear only when required by the installed gearbox and its current operating action.

### EASY — assisted selector
- Replace the detailed gear gate with a simplified Forward / Neutral / Reverse selector (D/N/R concept).
- Add a drive-profile selector visible only in EASY mode: Economy and High Performance.
- Economy requests efficient, safe shifts and avoids lugging; High Performance keeps the engine in its useful response range longer and requests downshifts sooner when power is needed.
- The UI must not imply that EASY has converted the truck to a physical automatic gearbox. The actual gear and ratio remain those of the installed transmission and are managed internally by the assist controller.
- Do not show the detailed REALISTIC gate or the Economy/High Performance selector while the other mode is active.

### Visual/state feedback
- The selected mode must be unambiguous.
- Show the currently active physical gear/range/splitter state in a way that follows the active gearbox data; do not assume one universal set of states.
- During a blocked range change or invalid selector action, communicate that the action is unavailable rather than accepting an invalid state.
- Keep this change limited to gear-selection and its directly related state feedback. Do not alter speed/RPM arcs, fuel/air indicators, pedals, steering, minimap, prompts, camera, HUD composition or general visual style without the next UI file and explicit instructions.

### Deferred visual decisions
- Final control placement, dimensions, touch-target sizes, visual style, transitions and exact screen composition.
- Whether the mode selector or gear-state feedback occupies a particular screen region.
- Any other screen-8/HUD redesign outside the gear-selection controls described above.


## 12. Owner naming correction — REALISTIC and EASY

The two player-facing driving modes must be named exactly **REALISTIC** and **EASY** in the interface and project-facing UI descriptions. Do not use MANUAL/AUTO as the mode labels.

- **REALISTIC:** the player directly operates the installed gearbox's actual selector/pattern and its real auxiliary controls. This mode name describes the interaction/experience; it does not assert that the physical gearbox is necessarily manual.
- **EASY:** the player uses the simplified Forward / Neutral / Reverse selector while the game assists with operating the same installed gearbox internally. This mode name does not assert that the physical gearbox is automatic.
- The Economy / High Performance drive-profile selector appears only while EASY is active.
- All earlier behavior, gearbox invariants, interlocks and implementation boundaries remain unchanged; this correction changes the player-facing mode names only.

## 13. Runtime implementation checkpoint — REALISTIC / EASY

The first runtime slice now separates the player's driving mode from the installed gearbox identity:

- Added TruckDrivingMode (Realistic, Easy) and EasyDriveProfile (Economy, HighPerformance) as separate concepts.
- Preserved existing serialized scene values with FormerlySerializedAs("automaticTransmission"); old scenes retain their prior assist-mode selection when migrated.
- REALISTIC uses the installed gearbox's actual clutch requirement: clutch input is required only when that gearbox physically has a clutch. EASY provides clutch assistance only for clutch-equipped gearboxes and internally selects gears while retaining the same gear count and ratios.
- EASY shift strategy uses the active truck profile's idle, peak-torque and redline RPM, plus throttle demand, payload fraction and uphill demand. Economy and High Performance apply different shift bands; these are game-assist calibrations, not factory shift points.
- EASY disables the legacy generic gear-up/gear-down controls. The input component exposes a Forward selector method alongside Neutral and Reverse for wiring to the approved D/N/R-style EASY interface.
- Mode labels use REALISTIC and EASY. Economy / High Performance profile state is exposed through the vehicle controller for later HUD wiring.
- Mode switching does not alter the installed gearbox, its ratios or the current selected gear. Gear requests continue through TrySetGear, preserving reverse-speed and raised-dump-body restrictions.

**Implementation boundary:** source-code foundation only. The new UI layout, visible profile selector, real gearbox gate, range/splitter controls and touch-drag resolver remain pending the next UI design reference and verified per-gearbox data. No Unity compile, scene wiring, build, gameplay test or device test was run.


## 14. Workshop integration — physical clutch requirement

- Added TruckGearboxClutchRequirement (Unspecified / RequiresClutch / NoClutch) to workshop gearbox options.
- Applying a configured gearbox now requires an explicit clutch-control value and passes it to TruckVehicleController.ConfigureInstalledGearboxClutch. An unspecified value is rejected rather than inferred.
- The current DAF and Ural gearbox options are marked RequiresClutch, and restoring the current fleet factory configuration restores the clutch-required state. The currently selected six launch trucks remain manual; no automatic/AMT gearbox is being claimed.
- REALISTIC applies clutch-pedal gating only when the installed gearbox physically requires a clutch. EASY assists the clutch only on clutch-equipped gearboxes. Both modes retain the same gearbox ratios and pass gear changes through TrySetGear safety validation.
- EASY Neutral is now held explicitly: throttle input alone cannot engage first gear. Forward must be selected through the EASY selector; Neutral and Reverse remain separate selector actions. Reverse-speed and raised-dump-body validation still applies.

## 15. Data-driven selector pattern foundation

- Added TruckGearboxShiftPatternDefinition with selector topology, evidence status/source, normalized lever positions and tracks, neutral-corridor geometry, range-control method, range/splitter labels, reverse-lock and manual-override flags.
- Pattern definitions are stored on the selected TruckWorkshopPart and rebound to TruckVehicleController when the gearbox assembly changes. A pattern whose gearbox ID does not match the selected assembly is rejected.
- The runtime exposes HasVerifiedGearboxShiftPattern / HasVerifiedRealisticSelector. A pattern is eligible for a REALISTIC gate only when its evidence is Verified and all position, track, neutral, range and splitter references pass validation. Unverified or provisional patterns cannot be treated as usable selector layouts.
- No pattern has been assigned to the launch fleet in this batch. Existing research still contains unresolved exact-build gates; this schema deliberately prevents guessed H-patterns or range controls from appearing as final.
- This is data/runtime plumbing only. The visual gate renderer, constrained touch-path resolver, knob-switch widget and range/splitter HUD remain pending verified pattern data and the owner's next UI design reference.
- Legacy generic gear-up/gear-down buttons are now usable only when the active verified gearbox pattern explicitly declares a genuine manual-override control. They remain disabled in EASY and for all currently unverified selector configurations; no +/- control is invented for the launch fleet.
