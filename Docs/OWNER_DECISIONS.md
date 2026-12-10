# Owner Decisions

**Date:** 2026-12-10  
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

### 3. First region design reference

- The first region is **inspired by Khartoum as a design reference only**.
- Khartoum is not thereby made into a world boundary, a geographic scale, a travel-distance specification, or a fixed city list.
- All other map, region, geographic coverage and scale decisions remain open exactly as recorded in `WORLD_REGIONS_AND_SCALE.md`.

## Arabic rendering options to evaluate later (not verified)

The following are investigation candidates only. None is approved, selected, installed, or confirmed compatible with this Unity 6 project:

1. **TextMeshPro with an Arabic shaping and bidirectional-text preprocessing layer.** TextMeshPro can replace legacy UI Text for richer text rendering, but TextMeshPro alone must not be assumed to provide complete Arabic shaping and RTL ordering.
2. **RTLTMPro or a comparable Unity RTL text package.** Compatibility with the project's exact Unity 6 version, TMP version, fallback fonts, punctuation, mixed Arabic/Latin strings and Android build has not been checked.
3. **ArabicSupport or another Unicode Arabic shaping library used with TextMeshPro.** Package maintenance, license, Unity 6 compatibility, shaping coverage and interaction with TMP have not been checked.
4. **A custom Arabic shaping and Unicode bidirectional-text adapter.** This would require dedicated correctness tests for connected letter forms, ligatures, diacritics, punctuation, numerals and mixed-direction text; no implementation or validation has been performed.
5. **UI Toolkit with an external shaping / bidi solution.** Unity 6 support and actual Arabic rendering behaviour in the project's target runtime have not been tested.

No option may be installed or adopted based only on this list. Verify it in the opened Unity project, including Android output, before making a selection.

## Open owner questions

- What should the default interface language be on first launch: Arabic or English?
- Should numeric HUD digits use Western (0–9) or Arabic-Indic (٠–٩) digits?
- Should the interface direction be RTL or LTR, and should it vary with the selected language?
- Which Arabic shaping / bidi solution, if any, passes verification in the actual Unity 6 project?
- What exact geographic coverage and scale should the first region use? The Khartoum reference does not answer this.
- Which first-release contracts, materials, destinations and sites should be authored? The owner will supply these decisions later.
- What prices and currency should be used? These must come from the owner; no values are approved here.

## Change control

Do not create contract definitions, contract/site rosters, material definitions, prices or currency values from these notes. Do not create or generate the world, map or terrain before the owner confirms that Unity has been opened and the project has compiled.
