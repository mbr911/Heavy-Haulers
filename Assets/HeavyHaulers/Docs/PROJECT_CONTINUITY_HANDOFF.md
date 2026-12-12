# Heavy Haulers — Project Continuity & Recovery Handoff

**Last updated:** 2026-12-12  
**Repository:** https://github.com/mbr911/Heavy-Haulers  
**Working branch:** `chatgpt-edits`  
**Checkpoint commit when this document was created:** `876852ac95b979ea49b8168fe595227af070f6f2`  
**Purpose:** Resume work safely after a lost, reset, or new ChatGPT conversation without asking the owner to repeat decisions or re-auditing completed work.

> This document is a continuity index, not proof that the game is playable. The Git tree is the source of truth for committed work. Generated Unity assets, successful compilation, device behavior, and release readiness must never be inferred from editor scripts or documentation alone.

## 1. Start here when a conversation is new

1. Open this file first, then read:
   - [MVP launch scope](MVP_LAUNCH_SCOPE.md)
   - [First playable APK integration](FIRST_PLAYABLE_APK_INTEGRATION.md)
   - [Audio asset plan](AUDIO_ASSET_PLAN.md)
   - [Audio asset manifest](AUDIO_ASSET_MANIFEST.md)
2. Inspect the latest `chatgpt-edits` branch head and recent commits. Do not assume the checkpoint SHA above is still the latest.
3. Inspect only the files needed for the next implementation task. Do not repeat broad audits or re-check already settled decisions without a concrete reason.
4. Continue implementation in the existing branch. Commit coherent batches and update this handoff in the same batch or immediately after it.
5. In the first reply to the owner, state the actual current checkpoint and continue. Do not ask them to restate project context already recorded here.

## 2. Owner's working rules — must preserve

- Respond in Sudanese Arabic, directly and practically. Code comments must be in English.
- Work autonomously: show a short plan, then execute. Do not ask for permission to continue routine work.
- Ask only for a critical decision, a choice between materially different approaches, or an error that remains unresolved after two attempts.
- Prioritize a small, coherent first playable release. Do not expand scope or replace implementation with repeated audits and reports.
- Do not run Unity, builds, tests, validators, or device checks unless the owner explicitly authorizes them. Static source inspection and GitHub source edits are allowed.
- Do not claim that a scene, prefab, ScriptableObject, imported model, APK, or working gameplay exists unless its presence and state have actually been verified. Editor generator code is not the generated output.
- Do not ask the owner to upload assets as the default workaround. Find, create, or optimize suitable assets independently where possible.
- Warn before implementing a feature that would materially delay the MVP.
- Keep existing approved decisions. Do not silently change project identity, package IDs, scope, vehicle selection, or gameplay rules.
- The owner strongly dislikes redundant audits. Inspect what is needed to implement the next step, then make the change.

## 3. Product vision and approved MVP

**Heavy Haulers** is a Sudan-inspired Android dump-truck simulation built with Unity 6.6. The first release is intentionally narrow but should present a connected, complete player journey.

### MVP must include

1. Main menu, new/continue career, company hub, garage, contract board, workshop entry, settings, and clear back/pause navigation.
2. One drivable dump truck with steering, throttle, service/parking brake, transmission, suspension, wheel visuals, camera, and touch controls.
3. A compact Atbara launch area with a loading point, connected enough driving space, and a delivery destination.
4. The complete first job: accept a construction-material contract, load a valid amount, drive, physically discharge at the assigned site, receive payment, and see completion.
5. Persistent career funds, owned/active truck, contract status and delivery progress across pause/quit/relaunch.
6. A complete driving HUD with speed/RPM/gear/fuel/payload, touch controls, camera, dump-body controls, minimap/navigation, pause and settings.
7. **Audio is MVP, not optional polish:** audible truck engine/road/brake/hydraulic/loading/discharge feedback plus a living daytime world soundscape.
8. Readable touch UX, connected visible actions, and clear loading/empty/error states.

### Explicitly deferred

More cities and truck models; advanced employee/accounting simulation; rescue/winch/recovery; broad customization; cosmetic variety; night/weather cycles; deep ambient simulation. Do not pull these into MVP unless the owner explicitly changes scope.

## 4. Approved gameplay decisions

- Launch area: Atbara. One launch city/area for the first release.
- Starter truck: DAF 1600 F218 prototype only.
- DAF starter profile is provisional gameplay calibration: 4x2 rear drive, 6 m³ body, 5,000 kg payload, 7,500 kg kerb mass, 130 hp / 400 Nm provisional torque curve, 120 L provisional tank. Do not call these exact factory specifications; exact F218 engine/chassis variant remains unresolved.
- Construction materials only: sand, gravel/aggregate, concrete, backfill, mortar and asphalt-related materials. Payload mass/density/centre-of-mass matter; no particle-by-particle simulation requirement.
- First authored contract currently uses 3 m³ sand and a reward of 8,500; the generator's payload is 4,800 kg against the provisional 5,000 kg capacity.
- World should feel Sudanese and construction-oriented: quarries, stockpiles, workshops, active sites, rough roads and shortcuts. Roads should include elevation, crossfall, potholes, ruts and mixed surfaces rather than flat ribbons.
- Navigation should not nag when the driver leaves a route. Keep destination and truck visible; support off-road shortcuts and reconnecting to known roads when available.
- Driving inspiration: SnowRunner terrain/vehicle feel and Truckers of Europe 3 mobile controls/UI.
- Controls: virtual steering wheel, throttle/brake and relevant transmission controls; optional gyro is not a blocker for MVP. Cab/external camera; speed in km/h.
- Daytime only initially. Save on pause/focus loss/quit and preserve career progress.
- Dump-body raised safety rule: only first gear and reverse allowed. Contextual controls should appear only when relevant. AWD/diff-lock controls must reflect the actual truck configuration.

## 5. Repository implementation status at checkpoint

### Authored source committed — not automatically generated or verified

- Unity editor authoring code exists for generating the Atbara MVP scene and its UI set:
  - `Assets/HeavyHaulers/Editor/AtbaraVisualSliceGenerator.cs`
  - `Assets/HeavyHaulers/Editor/AtbaraMvpRuntimeAuthoring.cs`
  - Menu entry: **Heavy Haulers → Release → Generate Atbara MVP Scene**
- The generator is intended to create `Assets/HeavyHaulers/Scenes/Atbara_MVP.unity`, the starter DAF prefab/catalog, material/contract/station assets, and generated UI. These outputs do **not** exist merely because the generator source is committed. Unity has not been run in this work session.
- Career/save, contract acceptance/delivery, stockpile/material loading, garage spawning, workshop, driving HUD, pause flow, camera and navigation source systems are present in the repository. See the MVP scope and first APK integration documents for the detailed handoff.
- The current Atbara route authoring is a destination-anchor/off-road planner, not a fully connected production Atbara road graph.
- World and truck meshes remain blockout/procedural or external modelling inputs until imported and verified in Unity.
- The DAF Meshy FBX previously inspected by the owner is a DAF model, **not** a Shacman F3000. Reported source model size was about 92.8 MB with about 3.15 million triangles; it is not currently a production-ready mobile asset and should not be misidentified.
- GIS source data was prepared on the owner's PC under `Temp/AtbaraGIS`, but those local outputs are not assumed to be present in this Git branch. GIS publisher/converter scripts are committed; do not claim GIS-derived Unity terrain has been imported.

### Audio — committed source assets and wiring, scene still pending

- Runtime audio code includes `TruckAudioController.cs`, `WorldAudioAmbience.cs`, category preferences, and import settings.
- The Atbara authoring code assigns truck engine/start, brakes, horn, road-surface loops, material discharge and world ambience clips. Loading and delivery events have audio hooks.
- Recorded audio assets have been added under `Assets/HeavyHaulers/Audio/Runtime/`; inspect `AUDIO_ASSET_MANIFEST.md` for exact filenames, source attribution and licence notes. Some clips are placeholders (notably previously sourced Delhi traffic/people ambience); replace with appropriate Sudan/Atbara recordings when suitable rights-cleared sources are found.
- Audio source files and editor authoring assignments are committed, but the Unity scene has not been generated and import/playback has not been tested. Do not say audio is heard or fully validated.
- Known remaining audio gaps from the audio plan include a matched gearbox/clutch cue, a verified full hydraulic recording, suspension/underbody impact coverage, more complete gravel/concrete/mortar discharge, shutdown behavior, and final UI/pause/mute acceptance checks. Prioritize only gaps that materially affect the first playable experience.

## 6. First Unity/PC session — do not run without owner authorization

The owner currently cannot use the PC and has explicitly prohibited Unity execution, builds, tests, validators and device checks until permission is given.

When the owner says the PC is available **and authorizes the Unity work**, use the pinned version in `ProjectSettings/ProjectVersion.txt` (Unity 6000.6.0f1). The intended first generation entry point is:

**Heavy Haulers → Release → Generate Atbara MVP Scene**

Do not run separate screen generators; the release generator is intended to create/connect the full UI set. If compilation errors appear, stop and preserve the first complete error list; do not generate a partial scene. After successful generation, inspect the expected scene and generated outputs, then proceed to the explicitly authorized first Android build and one focused end-to-end MVP check. Do not treat generated files alone as proof of playability.

## 7. Immediate work queue while PC is unavailable

Work that can safely proceed through GitHub/mobile workflow:
1. Keep the MVP authoring path internally consistent through targeted source inspection and small fixes.
2. Close essential audio asset gaps with rights-cleared recordings and update the provenance manifest. Do not use unsuitable placeholder recordings as if they were Sudanese-local.
3. Improve the first-run/player-facing flow only where a concrete missing connection is found.
4. Keep the first Unity session short and deterministic; prepare source and handoff, not a pile of optional systems.
5. Update this document with exact commits, changed files, new blockers and the next single action after every meaningful batch.

Do not spend cycles repeatedly re-auditing the whole repository. Do not start advanced deferred features while MVP gaps remain.

## 8. Source-of-truth documents

- [MVP launch scope](MVP_LAUNCH_SCOPE.md) — release boundary and first PC handoff.
- [First playable APK integration](FIRST_PLAYABLE_APK_INTEGRATION.md) — assembly sequence/checklist.
- [Audio asset plan](AUDIO_ASSET_PLAN.md) — audio behavior and acceptance checklist.
- [Audio asset manifest](AUDIO_ASSET_MANIFEST.md) — clip provenance and mapping.
- [Company contracts](COMPANY_CONTRACTS.md) — contract and delivery persistence.
- [Material inventory and loading](MATERIAL_INVENTORY_AND_LOADING.md) — material stockpile/loading flow.
- [World content integration](WORLD_CONTENT_INTEGRATION.md) and GIS/world docs — Atbara source-data and world pipeline.
- [Claude review checkpoint](CLAUDE_REVIEW_CHECKPOINT.md) — deferred focused external review checkpoint.

If a linked path is missing on the current branch, report that precisely and do not invent its contents.

## 9. Required update format for future work

After each meaningful implementation batch, append/update the following facts in this file:
- Date and exact commit SHA/link.
- Files changed and what was actually implemented.
- Whether changes are source-only, generated by Unity, or verified in Play Mode/device.
- Any new limitations or unresolved blockers.
- The next concrete task, keeping MVP priority.

Never record a task as complete merely because a plan, hook, placeholder, or generator exists. Distinguish:
- **Implemented in committed source**
- **Generated by Unity Editor**
- **Verified in Play Mode**
- **Verified on Android device**

## 10. Recovery prompt for a fresh conversation

Paste this into a new conversation if needed:

> We are continuing Heavy Haulers in repository mbr911/Heavy-Haulers, branch chatgpt-edits. Read Assets/HeavyHaulers/Docs/PROJECT_CONTINUITY_HANDOFF.md first and treat it as the primary continuity record. Preserve the owner's Sudanese Arabic and autonomous-work preferences. Do not ask for context already documented. Do not run Unity, builds, tests, validators, or device checks without explicit authorization. Continue the highest-priority unfinished MVP task, make real source/assets changes rather than repeated audits, commit coherent batches, and update the handoff with exact commit evidence. Be honest about source-only versus Unity-generated versus tested work.
