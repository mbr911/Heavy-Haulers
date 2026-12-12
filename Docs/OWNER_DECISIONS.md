# Owner Decisions

**Date:** 2026-12-12  
**Authority:** Decisions explicitly approved by the project owner. These decisions are fixed unless the owner replaces them in a later instruction. Do not reinterpret or reopen them.

## Approved decisions

### 1. First-release contract access

- Contracts are entered through the in-game list in the existing `CompanyContractBoardUI`.
- There is no physical company office in the first release.
- This decision resolves the first-release contract-entry question previously left open in `GAME_VISION.md`.

### 2. First-release interface languages

- The first release supports **Arabic and English**, with an in-game ability to switch between them.
- The player-visible text table must provide both an Arabic and an English value for every key.
- English is the fallback when the selected Arabic value is missing or empty.
- Language selection is stored in a settings file separate from the company career save.
- Do not decide the first-launch language. Keep it configurable and unresolved until the owner chooses it.
- Do not decide whether digits are Western (0–9) or Arabic-Indic (٠–٩). Speed, RPM and gear numeric HUD output remains unchanged.
- Do not decide the interface reading direction (RTL or LTR), and do not rearrange any Canvas before an explicit decision.
- Do not select or install an Arabic shaping / bidirectional-text solution before it has been checked inside the actual Unity 6 project.

### 3. First-release real-world map

- The first launch world is the real geographic region connecting **Atbara, Ad-Damar and Abu Saffar**, River Nile State, Sudan.
- The owner approved the full connected region, not only the built-up centres.
- Use the geographic acquisition envelope and GIS rules recorded in `Assets/HeavyHaulers/Docs/WORLD_REGIONS_AND_SCALE.md`.
- Preserve the real relative positions and distances of towns, roads, industrial facilities, quarries and other verified sites. Do not substitute a fictional city or invent facility locations.
- The initial envelope is a data-acquisition boundary, not a requirement to render every square kilometre at equal detail and not a Unity scale/compression decision.
- The exact production polygon must be derived from the real connected road, settlement and industrial catchment during GIS acquisition.

## Arabic rendering options to evaluate later (not verified)

The following are investigation candidates only. None is approved, selected, installed, or confirmed compatible with this Unity 6 project:

1. **TextMeshPro with an Arabic shaping and bidirectional-text preprocessing layer.** TextMeshPro can replace legacy UI Text for richer text rendering, but TextMeshPro alone must not be assumed to provide complete Arabic shaping and RTL ordering.
2. **RTLTMPro or a comparable Unity RTL text package.** Compatibility with the project's exact Unity 6 version, TMP version, fallback fonts, punctuation, mixed Arabic/Latin strings and Android build has not been checked.
3. **ArabicSupport or another Unicode Arabic shaping library used with TextMeshPro.** Package maintenance, license, Unity 6 compatibility, shaping coverage and interaction with TMP have not been checked.
4. **A custom Arabic shaping and Unicode bidirectional-text adapter.** This would require dedicated correctness tests for connected letter forms, ligatures, diacritics, punctuation, numerals and mixed-direction text; no implementation or validation has been performed.
5. **UI Toolkit with an external shaping / bidi solution.** Unity 6 support and actual Arabic rendering behaviour in the project's target runtime have not been tested.

No option may be installed or adopted based only on this list. Verify it in the opened Unity project, including Android output, before making a selection.


### 4. Private non-commercial project and terrain data

- The owner confirmed on 2026-12-12 that Heavy Haulers is a private personal game and will not be used commercially.
- Use FABDEM V1-2 under its published CC BY-NC-SA 4.0 terms as the primary bare-earth elevation source. Preserve attribution and comply with ShareAlike requirements if adapted data is ever shared.
- Do not delay the private terrain workflow for commercial licensing. Keep source provenance and the applicable data licence with every acquired dataset.

## Open owner questions

- What should the default interface language be on first launch: Arabic or English?
- Should numeric HUD digits use Western (0–9) or Arabic-Indic (٠–٩) digits?
- Should the interface direction be RTL or LTR, and should it vary with the selected language?
- Which Arabic shaping / bidi solution, if any, passes verification in the actual Unity 6 project?
- Which first-release contracts, materials, destinations and sites should be authored? The owner will supply these decisions later.
- What prices and currency should be used? These must come from the owner; no values are approved here.

## Change control

Do not create contract definitions, contract/site rosters, material definitions, prices or currency values from these notes. Real-world GIS acquisition and source reconciliation may proceed using the approved map region. Do not generate or connect production Unity world assets until the geographic source layers, coordinate transform and site-confidence records are ready and the project is opened for the required Unity authoring and validation pass.
