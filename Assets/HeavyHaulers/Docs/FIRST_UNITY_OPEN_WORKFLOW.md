# First Unity Open — Preparation and Generation Workflow

Target editor: Unity 6000.6.0f1 (Unity 6.6).

## What happens automatically

On the first editor load in a session, `HeavyHaulersFirstOpenSetup` creates a non-destructive workspace layout and, only when the world catalog is absent, generates the deterministic 5×5 prototype terrain (25 terrain chunks, provisional surface profiles and chunk catalog). It also creates a workspace layout for:
- original model intake, working copies, references and source documents;
- the six approved truck identities;
- shared visual resources and truck-specific workshop definitions;
- generated reports, prototypes, LODs and prefabs;
- canonical world-authoring folders for work sites, regions, roads and contracts.

It writes `Assets/HeavyHaulers/Generated/Setup/UNITY_FIRST_OPEN_REPORT.md` with the Unity version, imported model inventory, generated-world catalog checks, terrain prefab component checks, road-to-region references, shared work-site identity links, supplier material coverage, delivery-trigger presence, contract-board assignments and the remaining first-session gates. The setup is idempotent: it creates missing folders and does not delete, rename, overwrite or reimport existing source assets.

## Unity menu actions

- **Heavy Haulers → Project → Prepare First Unity Session** — prepares folders, generates the 5×5 world only if its catalog is missing, and refreshes the report.
- **Heavy Haulers → Project → Run Project Readiness Check** — refreshes the report and selects it. The report validates chunk entries/prefab references and checks terrain components, region/road catalogs and endpoints, shared work-site identities, supplier materials/stockpile IDs, contract-board assignments, physical delivery triggers and the physics test-scene asset. It scans only the dedicated WorkSites, Regions, Roads and Contracts folders, not every vehicle/terrain prefab in the project.
- **Heavy Haulers → Project → Generate Approved Prototype World** — manually regenerates the deterministic 5×5 terrain after confirmation. First-open setup creates it automatically only when the chunk catalog is missing.
- **Heavy Haulers → World → Generate Integrated Prototype Region** — creates/updates one prototype region catalog, a three-section connected road route (asphalt, compacted dirt, asphalt), and a terrain-streaming preview scene using the generated terrain surface profiles. It is deliberately separate from first-open automation, refuses to overwrite non-prototype region/road entries, and does not create the final city, work-site economy data, career bootstrap or a playable truck.

## First-session sequence

1. Open the project with Unity 6000.6.0f1 and allow the initial import/compile to finish.
2. Resolve compile errors before running Editor tests.
3. Copy the original DAF FBX into `AssetIntake/OriginalModels`; never overwrite the original.
4. Select the imported FBX and run **Heavy Haulers → Assets → Analyze Selected Model**.
5. Review the generated report. Confirm real dimensions against a trusted measurement before changing import scale.
6. Create a separate working copy for mesh cleanup, separation, material consolidation and LOD authoring.
7. Confirm the automatically generated 5×5 prototype world exists, then inspect terrain seams, colliders and surface assignments. Use the menu only if you intentionally need to regenerate it.
8. Run **Heavy Haulers → World → Generate Integrated Prototype Region** to author the technical region, connected mixed-surface road route and terrain-streaming preview scene; inspect joins, terrain clearance, mesh collision, road damage and chunk streaming in Unity. The preview uses a fixed focus marker and contains no truck or career services.
9. Build the first playable test scene only after a production-intent truck prefab and input bindings are validated.

## What is intentionally not automatic

No external model, texture, plugin, package or manufacturer document is fetched on project open. The repository does not yet contain a verified source manifest with licences, immutable URLs, checksums and truck/part identity mapping. Downloading arbitrary model search results would risk wrong truck variants, incompatible geometry and unclear usage rights.

No FBX is silently modified, decimated, rescaled or assigned guessed mount points. Automated LOD creation is not enabled until a real model has been inspected and its mesh/material structure is understood. This avoids destroying important truck silhouette, wheel/axle details or mechanical interfaces.

## Expected result

The first Unity open prepares the workspace and produces a readiness report without requiring manual folder creation. The owner then performs only the import/visual approval steps that require the actual model and desktop editor. The project already contains the terrain generator, truck/part authoring tools, model analyzer and cross-system world/gameplay link audit; this setup connects them into a discoverable first-session workflow. At runtime, the career bootstrap publishes one authoritative save and contract board so later streamed suppliers and delivery triggers join the same service graph.

## Validation status

The setup script, terrain generator and integrated region authoring tool are source changes only until opened in Unity. The generated region/road catalogs and meshes do not exist until the dedicated Unity menu action runs. Compilation, automatic first-open execution, terrain generation, Editor tests, Play Mode and Android performance are not claimed before they are run in Unity.
