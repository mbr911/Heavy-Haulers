# Heavy Haulers: Project Plan and Working Rules

Read this file first, at the start of every session, before any action. Then state the current phase and the next step, and wait for confirmation if the step is not already listed as approved.

---

## 1. Game goal

A realistic, open-map heavy-truck career game built in Unity 6000.6.0f1 (uGUI, C#). Platform: Android. Primary test device: Redmi Note 13 Pro+ 5G, landscape, 2712×1220.

The player runs a growing trucking company: accepts contracts, loads materials, drives to delivery sites, earns money, and upgrades the truck. The game is a growing career, not a game-over game.

Driving should feel realistic. Performance parts matter. Visual parts are secondary.

## 2. MVP scope (first release)

- One truck: MAN TGS 8×4 tipper (stock configuration in `Docs/TRUCK_UPGRADE_CATALOG.md`).
- One map: Atbara (OSM-based roads, FABDEM terrain).
- Open off-road driving in the map boundary. Destinations are on the road network only.
- Career loop: contract → load → drive → unload → reward → save → repeat.
- Two driving modes: Easy (D/N/R automatic) and Realistic (manual H-gate, gear count from installed gearbox).
- Three steering modes: wheel, arrows, drag bar.
- Workshop: upgrades apply to the truck and to driving immediately.

**Out of MVP:** game over, contract expiry, reputation, penalties, staff automation, crane, multiple trucks, second map, cosmetic parts.

## 3. Phases and status

| Phase | Content | Status |
|---|---|---|
| 0 | Stabilize: missing `.meta`, deprecated APIs, build order, texture metas | Partly done (merge completed, Unity compile verified in GUI) |
| 1 | Prove the career loop in Play Mode, fix cargo-mass and auto-load issues | Pending |
| 2 | MVP decisions, off-road in boundary, navigation routing | Pending (navigation routing merged) |
| 3 | Driving options: Easy/Realistic, steering modes, gear count | Pending |
| 4 | Visual theme and screens (Hub done; Workshop, Settings, Pause, Driving HUD, Contracts pending) | In progress |
| 5 | Arabic localization review (`PlayerText.csv`, many entries are placeholders) | Pending |
| 6 | Size and performance (asset bloat ~683 MB, LOD, compression) | Pending |
| 7 | Build and device test (Android APK/AAB, Redmi test) | Pending |

**Current step:** Phase 4, Workshop restyle, on a separate branch `workshop-restyle`.

## 4. Decisions (fixed, do not change without owner approval)

1. **Licensing:** the owner takes responsibility for licensing. The agent does not use or suggest pirated or unlicensed assets. Use owned assets, CC0, or Asset Store assets with a personal-use license. Record every asset source in a credits file.
2. **Navigation:** the approved map is in `Docs/SCREEN_NAVIGATION_AUDIT.md` (latest version). Removed: Customize truck, Hub NavCloseButton, Garage close, Workshop close (Back stays), Game over (never built), Retry delivery from Delivery result. Merged: FPS into one dropdown, Confirm/Cancel into one step. Moved: layout buttons into "HUD Layout" inside Settings.
3. **Screens are generated, not hand-edited.** Each screen is built by its `*ScreenGenerator.cs` script. Change the script, then regenerate with `Atbara_Main.unity` open and active. Do not edit a `.prefab` directly.
4. **Theme:** all screens use `HeavyHaulersTheme.cs`. Colors: Background #0D141B, Panel #18232E, PanelAlt #1F2C39, Line #2B3B4A, Accent #34D1B0, Accent2 #FF8A3D, Text #E8F1F5, Muted #7F93A3, Danger #FF5D54. Flat panels, no gradients, no blur.
5. **Physics and save logic do not change** in visual passes.
6. **Truck configuration:** stock values and upgrade tiers come from `Docs/TRUCK_UPGRADE_CATALOG.md`. No number is hard-coded in scripts.
7. **Workshop:** a real repair bay (lifts, parts wall, tools, oil stains). Only catalog parts change performance; props are decorative. Layout and rules in `Docs/WORKSHOP_SCENE_SPEC.md`.
8. **Map:** open off-road inside a boundary (GIS area plus a margin). A soft warning near the edge, then a hard invisible wall further out. Off-road surface varies (sand, rock).

## 5. Reference files

- `Docs/SCREEN_NAVIGATION_AUDIT.md`: navigation map (approved).
- `heavy_haulers_screens_v1.html`: visual reference for all screens (approved layout and colors).
- `Docs/TRUCK_UPGRADE_CATALOG.md`: performance parts and stock config.
- `Docs/WORKSHOP_SCENE_SPEC.md`: workshop scene spec.
- `Docs/HUB_RESTYLE_REPORT.md`: example of the report format expected.

## 6. Working rules (mandatory)

1. **Read this file first** and state the current phase and next step before any change.
2. **One change at a time.** Finish one screen or one system, verify it, then move on.
3. **Work on a branch.** Use the branch named for the current task. Never work directly on `chatgpt-edits`. Never merge or push unless the owner asks.
4. **Verify before claiming done.** Use Unity GUI (not batchmode, which has license issues on this machine). Check Console for `error CS`. Report what the Play Mode screen shows. A compile result alone is not proof of a visual change.
5. **Do not say "done" or "PASS"** without evidence: before/after values, file names, commit hash, and compile status.
6. **Stop at the checkpoint.** After each screen or system, stop and wait for the owner's Play Mode check before the next one.
7. **Do not invent data.** Every value comes from a source recorded in the catalog or the reference files. If a value is missing, ask.
8. **Do not touch files outside the current task scope.** No changes to Settings, Contracts, Pause, or Driving HUD during the Workshop pass.
9. **Report in the requested format,** short and direct. The owner prefers concise reports.
10. **If the state is unclear,** run `git status` and `git log --oneline -5` first and report, before editing.

## 7. Session start checklist

1. Read this file.
2. Run `git status` and `git branch --show-current`. Report.
3. Confirm the current phase and the next step.
4. Proceed only with the approved step.
