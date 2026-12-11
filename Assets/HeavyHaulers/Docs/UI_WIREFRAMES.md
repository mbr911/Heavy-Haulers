# Heavy Haulers — UI Wireframes (Approval Required)

Status: **visual proposal only**. No gameplay code, scene wiring, localization implementation, or Arabic shaping changes are included in this phase.

## Screens
1. Main menu: Continue, New Career, Garage & Workshop, Contracts, Settings (language and quality), Exit.
2. Company hub: Workshop, Contracts, Garage, Start Driving.
3. Workshop: category list, part preview, before/after comparison, Apply, Restore Default.
4. Contract board: material, quantity, destination, reward, Accept, Cancel.
5. Delivery result: delivered cargo summary, contract result, reward credited, Continue to hub.
6. Driving HUD: landscape layout; touch targets are at least 48 dp, with steering and pedals separated from gear/dump controls.

## Localization
The project already contains `PlayerTextLocalization`. The eventual Unity UI must use that existing layer for Arabic and English. These HTML previews provide an Arabic/English switch solely to review copy and direction. No Arabic shaping/font solution is proposed here; correct Arabic rendering must be verified in Unity before any shaping change is considered.

## Approval gate
**Do not start Phase 3 gameplay code until the owner approves these wireframes.** Changes requested by the owner should be applied to the previews first.

## Owner decisions required
- Default language on first launch: Arabic or English?
- Interface direction: RTL for Arabic and LTR for English, or one fixed direction?
- Real contract reward values: provide the approved amounts and currency when ready. Until then, contract figures remain unspecified; no market prices or real locations are invented.

## Unity verification record
- Arabic shaping/rendering: **not yet verified in Unity**.
- English rendering: **not yet verified in Unity**.
- These are browser previews only, not evidence of Unity rendering.
