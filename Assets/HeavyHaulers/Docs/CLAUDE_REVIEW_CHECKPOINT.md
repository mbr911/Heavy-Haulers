# Claude Code — Heavy Haulers Read-Only Review Checkpoint

**Repository:** `mbr911/Heavy-Haulers`  
**Branch:** `chatgpt-edits`  
**Engine target:** Unity 6.6, Android

## Mission

Perform a thorough, evidence-based audit of the current Heavy Haulers project. This is the independent read-only audit gate after the source-level gameplay/economy foundation and before production Unity scene integration or the first Unity build.

**READ-ONLY REVIEW. Do not edit files, generate assets, reformat code, change project settings, create commits, or push changes.** Report findings and proposed fixes only. Do not infer that source code is wired into a playable scene.

## Required review areas

1. Read the project README, project roadmap, completion checklist, relevant system documentation, package manifest, assembly definitions and GitHub workflows.
2. Inspect all runtime C# source, Editor tooling and Editor tests. Do not rely on documentation summaries alone.
3. Verify the latest branch head and confirm that the review is actually on `chatgpt-edits`.
4. Audit the recent company/logistics systems in detail:
   - `CompanySaveSystem`: career save schema v5, v1–v4 migration, backup recovery, owned-truck records, embedded vehicle-state JSON, funds, contract state, physical delivery progress and material stockpiles.
   - `CompanyContractBoard`, `DeliveryContractDefinition`, `ContractDeliveryZone`: single active contract, destination matching, physical dump-body discharge events, partial delivery progress, persistence cadence, cancellation, reward completion, shared-save enforcement and deferred unregister retry after failed persistence.
   - `TruckDumpBodyController` and `PayloadMassModel`: material identity preservation, physical discharge accounting, payload mass/centre-of-mass updates and event ordering.
   - `MaterialLoadingStation`: trigger registration, stockpile initialization, material matching, partial loading, payload mass/body-volume checks, inventory rollback and workshop save integration.
   - `TruckFuelStation`: explicit pricing, tank-capacity checks, fund deduction, immediate fuel persistence and rollback paths.
   - `TruckMaintenanceStation` and `TruckPowertrainConditionSystem`: engine/clutch wear, torque degradation, service pricing, repair rollback and persistence.
   - `TruckWorkshopSystem`: version-6 vehicle-state compatibility, legacy PlayerPrefs migration, career-save injection, payload/material persistence, fuel and powertrain condition persistence.
   - `TruckGarageSpawnService`, `TruckPrefabCatalog` and `CompanySaveSystem`: stable ownership ID assignment before the first runtime frame.
   - `TruckGarageOfferCatalog`, `TruckGarageUI`, `CompanyContractBoardUI`, `MaterialLoadingStationUI`, `MaterialRestockStationUI`, `TruckFuelStationUI`, `TruckMaintenanceStationUI`: UI state validation, transaction boundaries, missing-reference behaviour and runtime rebinding.
   - `TruckGameplayHUDBinder`, `TruckTouchDrivingInput`, `TruckPedalInput`, `TruckTelemetryHUD`, `ContextAwareVehicleHUD`, `HudLayoutCustomizer` and `HudLayoutEditorUI`: active-truck rebinding, held-input reset, safety gating, layout persistence and UI setup assumptions.
5. Review all new and existing Editor tests. Check that test fixtures are isolated, clean up temporary files and PlayerPrefs, and do not write to the real career save.
6. Review all Unity asset metadata. Check for duplicate GUIDs, missing `.meta` files, broken references, invalid assembly definitions and package incompatibilities.
7. Audit the world/road/navigation systems and their tests. Confirm which systems are data/code foundations and which require scene wiring.
8. Search the repository for production scenes, truck prefabs, imported truck models, terrain assets, materials, shaders and audio. Report exactly what exists. The DAF 1600 F218 model has been reported as completed outside the repository; do not claim it is imported unless the asset is present.
9. Check for hidden assumptions, placeholder values, unapproved prices, unsupported factory specifications, incomplete equipment and systems that are described as complete but are not actually connected.

## Sixth launch truck — Ural NEXT

The approved launch fleet now contains six vehicles. Ural NEXT 55571-5121-74 is a launch truck, not a research-only vehicle. Review these recent changes as part of the current audit:

- `TruckFleetSpecifications` records ZF 9S1310TO 9-speed as the default launch gearbox and KP-1105 5-speed as a second factory-listed option. Both are selectable as mutually exclusive configurations in the Ural workshop under `gearbox-assembly`; the selected option is persisted with the installed build and changes `TruckPhysicsProfile.forwardGears` to 9 or 5. The two-speed transfer case is separate (High 1.04 / Low 2.15); 7.49 is the drive axle ratio.
- The source-backed Ural record includes 6×6, three driven axles, six wheel-end colliders, two steerable front wheel ends, 10,000 kg current factory payload, YaMZ-53613-10 6.65 L / 310 hp / approximately 1,226 Nm, five selectable body configurations (including 8 m³ bucket without tailgate), pneumatic brakes/ABS and documented inter-axle plus middle/rear inter-wheel locks.
- The 2016 factory supplement RDR No. 1184 documents the gearbox-PTO hydraulic pump architecture, alternative pump models, remote electro-pneumatic cab controls, telescopic lift cylinder and tailgate/no-tailgate body variants. The no-tailgate 8 m³ bucket's lift angle is not stated in the extracted table; its game configuration must use the prefab's game-tuned default rather than borrowing the tailgate variant's 55° value.
- The starter workshop compatibility lists now include Ural for generic prototype parts, turbo/charge-air packages and confirmed pneumatic brake service parts. This is catalogue eligibility only; prototype parts are not proof of measured physical fitment.
- Editor regression tests were added/updated for six launch trucks, both Ural gearbox options sharing one workshop slot, forward gear-count switching and rejection of invalid ratio arrays. These tests are authored, not executed unless Unity test-run evidence is available.
- The fleet baseline, technical catalog and JSON catalog now describe six launch vehicles and include Ural factory/dealer source URLs.
- Do not report the Ural as production-ready: the repository currently contains no imported truck prefabs or model assets for any of the six trucks. Ural body meshes/tare masses, chassis/axle geometry, full engine torque curve, individual forward/reverse ratios for both gearbox options, build-specific gearbox/clutch mounting details, transfer-case control/physics, dedicated differential-lock physics/controls, and Unity prefab/scene wiring remain unimplemented or unverified.
- Keep the 10,000 kg factory payload reference. Some dealer/build pages publish 11,200 kg for variant-dependent configurations; do not silently substitute that value.
- Do not invent a full torque curve from the 1,300–1,600 rpm peak-torque band or infer cab switch layout from the existence of lock hardware. The current 5/9-speed workshop switch changes the real gear count but uses provisional evenly-spread ratios until exact manufacturer ratios are sourced; do not claim gearbox performance is factory-calibrated.

## Player-first identity, delegated operations and workshop asset fidelity

- The owner reaffirmed that Heavy Haulers remains a truck-driving game at every company size. The player always personally drives their own truck and can take/complete jobs; company administration is optional support, not the primary gameplay loop.
- Default intended company operation is delegated/automatic after staff are assigned. Accountants, procurement, stores, mechanics and employee drivers act within player-approved permissions, budgets, cash reserves, supplier rules and job policies. The player can inspect, override, pause or manually do the work. No mandatory daily office-management chores.
- This is a design target, not a completed autonomous simulation. Current purchase orders are initiated by dashboard actions; payroll still needs a game-calendar advancement call; automated staff scheduling, delegation settings and exception notifications remain unimplemented.
- TruckWorkshopPart already has a visualPrefab and visualMountPath; installed visuals are instantiated onto the truck when a build is applied. However, the workshop system skips parts whose visualPrefab is null, and no production part asset catalogue/inspection viewer has been authored yet.
- New TruckPartVisualFidelity metadata distinguishes GameplayPrototype, ReferenceBased and ManufacturerVerified. Production parts can require a visual prefab, and non-prototype fidelity requires a traceable source reference. ValidateBuild now enforces these requirements for installed parts.
- Editor tests were authored for visual-prefab/source requirements. They have not been executed in Unity. Do not claim any part is manufacturer-verified merely because its metadata field exists; evidence and actual model review are still required.
- Production workshop parts must be actual recognizable component meshes with correct truck-specific geometry, dimensions, materials, connectors and mount points; required adapters/brackets/hoses should be visible where relevant. Mobile LOD optimization is allowed but must preserve component identity. Do not substitute primitives or icons for production part models.
- Literal 100% dimensional accuracy can only be claimed when authoritative dimensions and mounting interfaces are verified. Reference-based assets must disclose remaining assumptions; prototype assets must not be presented as exact real components.

## Recent implementation additions to include in this audit

- Company/garage/contract UI source controllers, fuel/loading/restock/maintenance UI controllers, and active-truck gameplay HUD rebinding have been added. Their production Canvas wiring remains pending.
- Touch steering/transmission controls, pedal rebinding, driver telemetry, contextual dump-body/parking-brake controls and HUD layout editing/persistence have been added at source level. Android interaction has not been validated.
- Material restock purchasing commits company funds and stockpile inventory together using explicitly configured prices; no production prices are supplied by default.
- Contract discharge now requires the exact shared career-save instance and atomically persists reduced truck cargo with delivery progress. Final completion atomically persists truck state, reward and completion history.
- A failed contract progress flush on trigger exit/component disable now detaches further discharge events but retains the session and pending progress for retry. `CompanyContractBoardTests.UnregisterRetainsPendingDeliveryUntilSharedCareerSaveCanCommit` covers the deferred retry path; verify fixture ownership/save setup and execute it in Unity.
- Destination stockpile capacity/replenishment, supplier sourcing rules, production prices, production scene wiring and imported truck prefabs remain unimplemented/unapproved. Do not treat these as defects if they require an owner-approved gameplay/economy decision.

## Verification instructions

- If a compatible Unity 6.6 Editor and Android build tools are available, first open the project without modifying assets, capture all import/compiler errors, then run the complete Edit Mode test suite.
- Run Play Mode tests only after compilation succeeds.
- Do not generate production scenes or prefabs as part of this audit.
- Do not build an APK unless the project compiles and the owner explicitly starts the build/test phase.
- If Unity is unavailable, state that compilation and Unity tests could not be executed. Do not substitute a source-text scan and call it a successful build.
- Never modify the working tree. If Unity import creates untracked metadata or generated files, report them and leave them untouched.

## Required report format

1. **Executive status:** one short paragraph describing the real project state.
2. **Verification matrix:** for each major system, report:
   - source implementation: complete / partial / absent
   - tests authored: yes / no
   - Unity compilation verified: yes / no
   - Edit Mode tests executed: pass / fail / not run
   - Play Mode verified: yes / no
   - production scene/prefab wired: yes / no
   - Android device verified: yes / no
3. **P0 blockers:** issues that can corrupt saves, duplicate money/material, lose cargo, crash the game or prevent project import/build.
4. **P1 gameplay gaps:** incomplete or incorrectly connected gameplay systems.
5. **P2 polish/performance gaps:** UI, audio, visuals, optimization and Android-specific issues.
6. **Exact source evidence:** file paths and line numbers for every important finding.
7. **Unity test sequence:** the safest ordered set of steps to execute when the Editor/PC is available.
8. **APK readiness verdict:** choose exactly one:
   - Not ready to open in Unity
   - Ready for Unity import and compilation only
   - Ready for Edit Mode tests
   - Ready for Play Mode integration
   - Ready for first development APK
   Explain the evidence for the verdict.

## Accuracy rules

- Separate code written, tests authored, tests actually executed, scene wiring and device validation.
- Do not invent truck specifications, material densities, prices, fuel costs, repair costs, stock volumes, world dimensions or factory options.
- Treat configured values as provisional unless the project contains an approved source/reference.
- Identify transaction boundaries between career JSON and per-truck PlayerPrefs, especially around delivery, loading, refuelling and maintenance.
- Do not make code changes. Return the report so the owner can decide the next implementation batch.


## Product vision and scope reference

Read `Assets/HeavyHaulers/Docs/GAME_VISION.md` before evaluating gameplay completeness. It records the owner's agreed product direction and explicitly separates first-release focus from future expansion.

Use it as a scope/intent reference, not as evidence that features exist. In particular:

- The product is a dump-truck construction-material transport simulation, not general cargo delivery. Evaluate cargo/site systems against suitable bulk construction, quarry, earthworks and road-building materials.
- First release targets one primary city/development area with meaningful construction, supplier, quarry, roadwork and delivery locations. Do not assume a multi-city world is required for the first playable release.
- A large functional share of relevant industrial/construction sites is the desired world identity, but the current repository may contain only code foundations and no production world scene. Report that distinction precisely.
- Dynamic demolition, rubble hauling/recycling, evolving construction stages, multiple concurrently available cities, hired employees/drivers with hybrid nearby/background simulation, expanded accounting, used-truck condition/visible ageing, localized accident damage and advanced physical recovery are future expansion concepts unless actual implementation proves otherwise. Do not raise their absence as a first-release P1 blocker.
- The owner explicitly rejects magical/instant rollover recovery. Any existing or proposed recovery flow must use physically plausible equipment/services; do not invent a teleport/reset rescue feature.
- The exact first-release contract-entry interaction (HUD/menu, physical company office, or both) is intentionally undecided. Flag assumptions; do not select one.
- The first release should prioritize proving the core loop: suitable dump truck, bulk material, loading, transport, physical discharge, contract progress/reward, road/off-road driving, navigation and reliable saves.

The audit must add a short **Product-scope alignment** section to its report:
1. Which first-release goals already have source-level foundations?
2. Which have tests authored, and which tests were actually executed?
3. Which still lack scene/prefab/asset wiring?
4. Which gaps are genuine first-release blockers versus deliberately deferred future concepts?
5. Any current architecture that would make the agreed future direction unnecessarily difficult (report only; do not refactor).


## Company identity and persistence additions

Also inspect the company identity implementation:

- `Assets/HeavyHaulers/Scripts/Vehicle/CompanyBrandingProfile.cs`
- `Assets/HeavyHaulers/Tests/Editor/CompanyBrandingProfileTests.cs`
- `Assets/HeavyHaulers/Docs/COMPANY_BRANDING_PROFILE.md`

Verify validation of company name, local logo key and hexadecimal brand colors; JSON save/load; temporary-file handling; backup recovery; and test cleanup. This profile is currently a separate local profile file, not yet embedded in the career save and not yet connected to a company-creation UI or live truck/site/document branding. Treat those as integration gaps, not as evidence of a completed identity feature.

## Review package and branch baseline

- Review branch: `chatgpt-edits`.
- The package must contain the complete repository source at the exact reviewed branch head, including `Assets`, `Packages`, `ProjectSettings`, documentation, Editor tooling, tests and all committed `.meta` files.
- Record the exact commit SHA and archive SHA-256 in the package manifest.
- Exclude Git internals and generated local caches/build outputs.
- Do not include credentials, local user data, Unity Library/Temp/Obj folders, or machine-specific settings.
- The owner will upload the ZIP to Claude. This checkpoint file is included inside the ZIP, so no separate checkpoint upload or repository URL is required.
- The reviewer must report the exact commit SHA found in the package before starting. If it differs from the manifest, stop and report the mismatch.

## Dynamic market pricing additions

Also inspect the offline-first market pricing implementation:
- `Assets/HeavyHaulers/Scripts/Vehicle/MarketPriceSystem.cs`: currency conversion, landed-cost calculation, explicit exchange-rate lanes, timestamped quote provenance, HTTPS feed refresh, snapshot freshness/validation, daily product price movement cap, offline cache recovery and local price history.
- `Assets/HeavyHaulers/Scripts/Vehicle/RateSudanCsvAdapter.cs`: public Rate Sudan parallel-market and bank CSV adapter; inspect CSV header parsing, timestamps, rate-lane separation and stale-row handling.
- `MarketPriceRuntimeBootstrap.cs` creates a persistent service before scene load. Fuel, maintenance, material restock, garage and workshop systems auto-connect to it; verify singleton/scene lifecycle.
- `Assets/HeavyHaulers/Scripts/Vehicle/MarketPriceStatusUI.cs`: cached/online status, snapshot timestamp, current price and latest price movement display.
- `Assets/HeavyHaulers/Data/MarketPriceFeedContract.json` and `Assets/HeavyHaulers/Docs/DYNAMIC_MARKET_PRICING.md`: feed payload contract, currency/fund denomination and activation boundary.
- `Assets/HeavyHaulers/Docs/MARKET_PRICE_SOURCE_RESEARCH.md`: benchmark listings for launch trucks and tyres; verify that no unmatched listing is treated as a production Sudan price.
- `TruckFuelStation`, `TruckMaintenanceStation` and `MaterialLoadingStation` can resolve product IDs from a market feed, retaining serialized configured values as fallback.
- `TruckWorkshopSystem` requires a current market quote for every physical replacement part and atomically commits the price with the installed build; configuration-only selectors do not charge. Review rollback and persistence boundaries. `TruckGarageUI` revalidates the same resolved market quote immediately before purchase.
- `TruckGarageOffer` can specify a `marketProductId`; a configured but missing quote blocks the offer purchase. Verify that the resolved price is the same price revalidated at purchase time.
- `Assets/Plugins/Android/AndroidManifest.xml` explicitly requests INTERNET and ACCESS_NETWORK_STATE. Verify the merged manifest and Player Settings in Unity; `ProjectSettings/ProjectSettings.asset` was not present at the expected path in this branch snapshot.
- Rate Sudan public CSV URLs are configured in source for exchange-rate observations, but parsing and Android execution are not yet verified in Unity. Product-level supplier-price feed remains unconfigured. Do not claim real product prices are live or invent supplier quotes. Market feed and status UI components still need production scene/Canvas wiring.
- Workshop per-part purchase transactions and invoice/history wiring remain incomplete. A market quote never overrides mechanical fitment validation.
- Editor tests for pricing arithmetic and snapshot freshness are authored, not executed unless Unity test-run evidence is available.

## Accounting integration follow-up

- `CompanySaveSystem.FundsTransactionCommitted` now emits successful committed cash movements for truck purchases/sales, workshop/service changes, material restocks, contract rewards and direct balance changes. Event listeners are isolated so their exceptions cannot make a completed career-save transaction appear to fail.
- `CompanyBusinessSystem` subscribes to the active career save and records those transactions; its own payroll and inventory-purchase operations suppress the generic callback and create detailed ledger rows to avoid duplicates.
- Business save schema 2 adds supplier purchase orders with an additive schema-1 migration. Orders lock the mapped current quote and deduct funds at placement; expected delivery day uses the configured stock-item lead time. Receipts support partial quantities and globally unique delivery references. Orders can be fully cancelled/refunded only before the first receipt; partial-order cancellation/refund is not implemented.
- `CompanyManagementDashboardUI` now exposes inspector-wirable order placement, order listing/status, partial receipt and pre-delivery cancellation controls. Production Canvas wiring remains outstanding.
- `TruckWorkshopPart` may declare an optional company inventory product ID and quantity. Installation checks availability and issues stock to the business ledger after the build/funds save; failed stock issue triggers a compensating build/funds rollback. Cross-file crash consistency remains a known risk.
- Supplier data is currently one configured supplier/lead-time/reliability per inventory item; there is no multi-supplier directory, dispatch simulation or automatic arrival. Actual part-to-stock mappings and quantities remain unconfigured pending verified catalog data.
- Inventory ledger rows include quantity deltas for opening stock, purchases and stock issues. Inventory records may be mapped to market quote IDs; procurement advice rejects product quotes older than 30 days and imported FX observations older than 72 hours.
- Dismissed employees stop accruing new wages, but remaining arrears continue to be paid on subsequent business days.
- `CompanyManagementDashboardUI.cs` provides inspector-wirable hiring, inventory registration, quote mapping, purchase and reconciliation controls plus live summary/list panels. Actual Canvas construction and scene wiring remain outstanding.
- Inspect cross-save failure handling carefully: career funds are committed before the business ledger callback saves its entry. The callback logs a hard error if the secondary accounting save fails; consider a durable outbox/transaction journal if this risk needs stronger crash consistency.
- No game-time/calendar source or Unity scenes/prefabs currently exist in the repository. Payroll day advancement and world anchor placement remain unimplemented scene/game-time integration, not completed gameplay behavior.

## Company accounting, inventory and unmapped side tracks

Also inspect:
- `Assets/HeavyHaulers/Scripts/Vehicle/CompanyBusinessRuntimeBootstrap.cs` and `CompanyBusinessSystem.cs`: persistent runtime bootstrap and scene-aware dependency binding; inspect duplicate-instance handling and scene lifecycle.
- `Assets/HeavyHaulers/Scripts/Vehicle/CompanyBusinessSystem.cs`: separate versioned business save, employee/role/wage records, wage arrears, payroll transaction rollback, inventory validation, verified-quote purchasing, supplier receipts, ledger bounds, accountant/procurement XP and procurement advice. Verify save recovery and all cross-file funds rollback paths.
- `Assets/HeavyHaulers/Tests/Editor/CompanyBusinessAndUnmappedRoadTests.cs`: business save validation and deterministic track-curve tests. These are authored source tests, not executed unless Unity test-run evidence exists.
- `Assets/HeavyHaulers/Scripts/World/UnmappedTrackGenerator.cs`: deterministic curved dirt-track meshes between authored anchors, terrain raycasts, collision and mesh cleanup. Confirm that it does not register paths in `RoadNetworkCatalog` or navigation graph.
- `Assets/HeavyHaulers/Docs/COMPANY_ACCOUNTING_AND_INVENTORY.md`: business-day integration, staff progression, inventory and scene-authoring boundaries.
- The game-day system must explicitly call `TryAdvanceBusinessDay`; no wall-clock payroll should run while the app is offline. Production staff/stock data and accounting UI remain scene/content integration tasks.
- Side-track start/end anchors, material, ground mask and world-scene placement remain unconfigured. Do not claim the production world already contains these paths.

## Review boundary

This checkpoint requests findings only. Claude must not edit the project, create commits, alter game-design decisions, invent prices/specifications, or mark unexecuted Unity/device tests as passed. The owner will decide which findings become the next implementation batch.

The packaged ZIP is also committed under `ReviewPackages/` with a matching SHA-256 sidecar and a manifest naming the exact source commit included in the archive.

## 3D asset production tooling — 2026-12-10

- Added `TruckPartAssetDefinition` ScriptableObject as a truck-specific authoring record for workshop part prefabs, provenance, measured envelope, mounting interface, dependencies, fitment evidence and Android LOD/material targets.
- Added Unity Editor commands to create/validate part definitions and to analyze selected FBX/OBJ/prefab assets into a Markdown report (mesh/triangle/material/texture/bounds/LOD inventory).
- Added editor tests for missing production visuals, missing source provenance and unverified fitment.
- Added the mobile-first production workflow guide at `3D_ASSET_PRODUCTION_PIPELINE.md`.
- This is tooling and data-structure progress only. It does not create truck or part geometry, convert the supplied DAF FBX, generate LODs, or prove Android performance. Unity compilation and Editor tests remain unexecuted in this environment.
