# Heavy Haulers — Claude Review Brief

**Date:** 2026-12-10  
**Repository:** `mbr911/Heavy-Haulers`  
**Branch:** `chatgpt-edits`  
**Purpose:** Independent, evidence-based review. Do not make unrelated changes.

## Review rules

1. Review the current branch, not assumptions from earlier reports.
2. Do not change truck identity, manufacturer specifications, prices, currency, materials, contract definitions, map distances, or world boundaries.
3. Do not create contracts, worksites, materials, a world, a map, or a terrain generator.
4. Do not reorder any Canvas or start a UI-wide Arabic migration.
5. Do not select or install an Arabic text-rendering solution until the project has been opened and compiled in Unity 6 and the candidate has been verified there.
6. Distinguish source-code inspection, automated checks, Unity compilation, EditMode tests, device tests, and APK build. Never report one as proof of another.
7. Report every finding with file path, line number, severity, and a minimal recommended correction. Do not silently change code during review.

## Owner decisions — fixed, do not reopen

These are approved decisions, not questions for review:

1. **First-release contract access:** through the existing in-game `CompanyContractBoardUI` list only. No physical company office in the first release. This resolves the open item in `GAME_VISION.md`.
2. **First-release interface languages:** Arabic and English, with an in-app ability to switch between them.
3. **Initial region design reference:** inspired by Khartoum as a design reference only. This does not define world boundaries, distances, or a fixed city list. Other map decisions remain open as described in `WORLD_REGIONS_AND_SCALE.md`.

## Required review scope

### A. Existing seven-item repair pass

Inspect the implementation and regression tests for all seven items:

1. A saved active contract whose catalog definition is missing remains cancellable, with a clear player-facing message and regression coverage.
2. Pending delivery volume is committed before workshop autosave, `SaveVehicleStateNow`, career-save reassignment, truck replacement/switching, and truck destruction. Confirm destroyed/orphaned truck sessions cannot strand pending volume.
3. Every file and folder under `Assets` has a matching `.meta`; GUIDs are valid and unique.
4. One vehicle-state schema version constant is used by serialization, workshop save, installed-part loading, and validation.
5. Pause/focus loss resets pedal and touch input in `TruckPedalInput`, `TruckTouchDrivingInput`, and `TruckPedalButton`; Unity object null checks use Unity-aware comparisons where required.
6. Exactly 24 DAF OBJ files exist under `Assets/HeavyHaulers/Vehicles/DAF1600F218/Models/LOD0_Parts/`, each with a `.meta`. Do not modify OBJ geometry/files.
7. Assembly-definition references cover the namespaces and assemblies used by scripts, editor tools, and tests.

Prior implementation report referenced commit `7b3c9444f34dc768e9d8ddffc05c6d011ef33f24` and branch head `cdb61c2e3fc48ac24b6b20b2418f5aaf7acaa509`. Treat these as historical pointers only; verify the actual current branch head and files before drawing conclusions.

### B. Owner-decision documentation

The owner requested a new `Docs/OWNER_DECISIONS.md` dated 2026-12-10, recording the three fixed decisions above. Update only the relevant lines in `GAME_VISION.md` to point to that file; preserve all existing text and do not delete or rewrite unrelated content.

At the time this review brief was created, the expected docs paths `GAME_VISION.md` and `Docs/GAME_VISION.md` were not found at the branch root. Locate the actual document paths from the repository tree before editing. Do not create a duplicate vision document just to match an assumed path.

### C. Bilingual player-facing text architecture

The requested implementation is deliberately limited to a preparatory data/display layer:

- Gather all player-visible text into one data table. Every key must have **both** an Arabic value and an English value; no one-language-only entries.
- Route all player-visible text through one display component or function.
- That single display layer reads a saved language preference and displays the corresponding text.
- Store the language preference in a settings file separate from career/save-game data.
- English is the fallback whenever the Arabic value for a key is missing or empty; do not display a blank string.
- Keep numeric HUD values (speed, RPM, gear) as they are. Do not apply shaping or localization to them.
- Do not decide whether numeric digits should be Western or Arabic-Indic; record this as an open owner question.
- Do not choose a default language on the owner's behalf. Make it configurable and record the first-run default as an open question.
- Record text direction (RTL/LTR) as an open question. Do not reorder Canvas objects now.
- Do not install or choose an Arabic shaping/RTL package or solution until it is verified in Unity 6.

The owner requested that `OWNER_DECISIONS.md` list possible Unity 6 Arabic display approaches and clearly state what has not been verified. Possible approaches to assess (not to select/install without Unity verification) include:
- Unity Localization package with an appropriate RTL/shaping integration.
- A dedicated RTL text component/package compatible with the project's Unity version and render pipeline.
- TextMeshPro combined with a verified Arabic shaping and bidirectional-text solution.
- A custom preprocessing/display layer only if its shaping, ligatures, punctuation, mixed Arabic/English, and RTL behavior are proven in Unity.

Do not imply that Unity's legacy `UnityEngine.UI.Text` automatically shapes Arabic or handles RTL; it does not provide that complete behavior by itself.

### D. Explicitly deferred

Do not create or populate contracts, worksites, materials, prices, currency, or economic values. These decisions will be supplied by the owner later.

Do not begin the world, map, region geometry, or terrain generator until the owner explicitly confirms that Unity has been opened and the project compiles.

## Evidence and final report format

Return a concise table with columns:

| Area | Result (implemented / not implemented / blocked / not tested) | Evidence (file:line or workflow/test result) |

Also list:
- Actual branch head SHA reviewed.
- Tests and workflows actually run, with their exact statuses.
- Unity Editor compilation status.
- EditMode test status.
- Android device test status.
- APK build status.
- Any defects found, ordered by severity.

Do not mark something as tested merely because code or a test exists. Do not claim the seven-item pass, documentation, localization layer, Unity compilation, or APK is complete unless current-branch evidence proves it.


### E. Approved future feature — persistent dynamic terrain deformation

**Owner approval recorded on 2026-12-10.** Real terrain deformation is an approved gameplay feature for Heavy Haulers, intended to support realistic off-road and construction-site driving.

Expected scope, to be designed and implemented in stages:
1. Tire impressions on dirt and mud surfaces.
2. Soil compression and ruts responding to truck weight and repeated passes.
3. Persistent, physically plausible mud/soil deformation caused by vehicle movement.
4. Saving and restoring deformation where technically and performance-feasible.

**Scheduling constraint:** This feature must not interrupt or delay the current work sequence. Keep it documented as approved future work; do not start implementation, introduce temporary substitutes, or make it a dependency of current tasks until the project is opened and successfully compiled in Unity 6 and terrain/physics work is explicitly scheduled. Implementation must be staged and profiled for Android performance.

This approval does not authorize starting a world/map/terrain generator before the owner's Unity-ready confirmation. It records the gameplay feature and intended direction only; technical design, persistence strategy, performance budgets, and exact implementation remain to be validated in Unity.
