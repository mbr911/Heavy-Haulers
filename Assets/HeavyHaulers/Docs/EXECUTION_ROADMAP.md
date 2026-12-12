# Heavy Haulers — Execution Roadmap

Branch: `chatgpt-edits`

## How to read progress

The old 27/77 figure is only a raw checkbox count. It is not a weighted completion percentage, remaining effort, or a delivery forecast. This roadmap replaces that misleading interpretation with deliverable-based phases.

Estimates below are **engineering effort ranges**, not calendar promises. They exclude waiting for unavailable assets, PC access, Unity import time, and device access. No Unity, build, test, or device validation is authorized or claimed by this roadmap.

## Phase A — Finish source-level work remotely

**Target: 3–6 focused implementation days**

Work that can be done directly in repository files without opening Unity:
- Complete the remaining source-side screen/controller integration where existing APIs and serialized contracts allow it.
- Finish save-safe company/business reporting and expose existing accounting data through usable management UI controllers.
- Complete source-level operating-cost and component-condition foundations without inventing truck specifications or prices.
- Improve career save compatibility and failure handling where a concrete gap is found.
- Finish localization keys and source-level UI state/feedback for existing gameplay systems.
- Update the completion checklist only when implementation evidence exists.

**Exit evidence:** commits for each implemented feature, source-level wiring documented, no claim that generated prefabs/scenes are live.

## Phase B — Unity integration (requires project editor on a computer)

**Target: 3–7 focused days, plus issue resolution**

- Import the project in the pinned Unity 6.6 editor and let Unity generate its own metadata.
- Resolve package/import/compiler issues without manually editing package lock or ProjectSettings files.
- Generate the production gameplay scene, bootstrap, Canvas, and screen prefabs from the committed generators.
- Wire menu, company hub, garage, workshop, contracts, loading, settings, driving HUD, and company identity screens.
- Create and configure the six approved production truck prefabs and catalog.
- Run the existing validators and focused Edit Mode/Play Mode checks.

**Exit evidence:** committed production scenes/prefabs, successful Unity compile, recorded validator/test results.

## Phase C — World and vehicle content

**Target: 4–10 focused days, dependent on source assets and GIS handoff**

- Import the approved DAF geometry kit and remaining approved truck models; preserve each truck's identity.
- Configure scale, hierarchy, pivots, wheels, colliders, materials, lights and truck-specific components.
- Import Atbara GIS deliverables when the PC-side conversion output is available.
- Generate terrain and author connected roads, junctions, rough surfaces, loading areas and delivery sites.
- Wire streaming, navigation and minimap to the production scene.
- Add production workshop/loading-site assets and essential audio/visual feedback.

**Exit evidence:** integrated playable Atbara area, six configured truck prefabs, connected delivery loop.

## Phase D — Release verification and Android optimization

**Target: 2–5 focused days, plus fixes discovered**

- Run Unity tests and acceptance checks for driving, loading, unloading, contracts, persistence, garage, workshop and UI.
- Build and install a development APK.
- Check target-device touch/layout, lifecycle, save/load, thermal behaviour, memory and frame pacing.
- Tune Low/Medium/High/Ultra settings against measured device performance.
- Fix release blockers, then produce signed release build and store/release materials.

**Exit evidence:** reproducible Android build, recorded device acceptance results, release checklist complete.

## Delivery forecast

With the computer and all required assets available, the combined rough effort is **12–28 focused engineering days**, plus unknown time for defects, missing assets, or data recovery. This is not a promise of completion by a specific date.

While the computer is unavailable, Phase A is the active lane. Phases B–D are clearly gated by Unity/editor access, approved assets/GIS data, and Android device validation. The project must not be described as complete or release-ready before all four phase exit criteria are met.

## Operating rules

- Continue source-level work without repeatedly asking the owner to open Unity.
- Do not run tests, builds, Unity, validators, or device checks unless explicitly authorized.
- Do not change truck identity, physics, powertrain, brakes, suspension, or factory specifications without explicit approval.
- Do not invent model dimensions, factory specifications, prices, or missing assets.
- Do not mark source foundations as production-integrated.
- Prefer implementation commits over repeated audits and status-only documentation.
