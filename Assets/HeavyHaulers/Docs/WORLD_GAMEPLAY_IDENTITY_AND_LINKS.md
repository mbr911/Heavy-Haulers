# World and Gameplay Identity Contract

## Why this exists

World geometry, supplier inventory, delivery triggers, contracts and navigation must refer to the same authored places. A string typed independently into every component is not a reliable integration boundary.

## Canonical work-site identity

Every physical work site has one `WorldWorkSiteIdentity` component on its root (or a parent shared by its child trigger/station objects).

- `siteId`: stable, unique ID used by delivery contracts and gameplay events.
- `regionId`: stable ID from `WorldRegionCatalog`.
- `kind`: supplier, quarry, construction site, asphalt plant, workshop, maintenance yard or demolition site.
- `acceptsContractDeliveries`: explicit capability; destination contracts cannot target a site unless this is enabled.

Do not derive IDs from GameObject names, hierarchy paths, scene indices or transform coordinates. Those can change during art and layout work.

## Physical component links

- `MaterialLoadingStation` resolves the shared identity from its own object or parent. It can initialize inventory only when the identity is valid and its kind is `Supplier` or `Quarry`. Streamed stations receive the active career save through `CompanyCareerRuntimeServices` when they are enabled, then initialize their persistent stockpile.
- `ContractDeliveryZone` resolves the same identity. It registers a truck only when the identity explicitly accepts contract deliveries. Its canonical destination ID comes from the identity, not a separately maintained zone string. Streamed delivery zones receive the single active contract board through the same runtime service registry.
- `stockpileId` remains a separate persistent inventory key. One work site may contain multiple stockpiles, but every stockpile ID must be unique within the career save.

## Contract and world relationship

A delivery contract's `deliverySiteId` must resolve to a work-site identity that:
1. exists;
2. references a region in `WorldRegionCatalog`;
3. explicitly accepts contract deliveries;
4. has a physical `ContractDeliveryZone` in the authored world;
5. is reachable through the authored road/terrain world before the contract is considered production-ready.

Its required material must be offered by at least one linked supplier station. Supplier inventory, truck payload, truck ownership state, delivery progress and contract reward continue to use the existing central career save and atomic workshop/save transactions.

## Road and region relationship

Every road route has explicit start and end region IDs. The cross-system validator verifies that both IDs exist in the same `WorldRegionCatalog`. Region membership remains chunk-based; road routes do not create or rename regions.

## Automated audit

Canonical authoring locations are `Assets/HeavyHaulers/World/WorkSites`, `World/Regions`, `World/Roads` and `World/Contracts`. Keep world content in these folders so the audit can inspect it without loading unrelated truck and terrain prefabs.

The first-Unity-open readiness report scans:
- the chunk, region and road catalogs;
- road route endpoint references;
- work-site IDs and region references;
- supplier station identity, kind, material and stockpile IDs;
- physical delivery-zone identity and contract-board references;
- contract destination identity, delivery-zone presence and supplier material availability.

The audit inspects Heavy Haulers prefab assets and the currently open scene. It does not claim that a site is physically placed in a streamed chunk, that a road is drivable, or that a trigger works at runtime. Those remain Unity integration-test gates.

## Change-control rules

- Add or rename a work site by changing its canonical identity first, then update the referencing contracts and scene/prefab placement in the same change.
- Do not duplicate a site ID to represent multiple physical locations.
- Do not add a contract before its destination identity, delivery zone, supplier material and region/road references exist.
- Keep persistent stockpile IDs stable across scene and prefab reorganizations.
- Treat a failing cross-system audit as an integration blocker, not as a warning to ignore.
