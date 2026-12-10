# Company Accounting, Inventory and Staff Development

- `CompanyBusinessRuntimeBootstrap` creates the persistent service before scene load; `CompanyBusinessSystem` rebinds to the active scene's career save and market feed when scenes load.
- `CompanyBusinessSystem` stores employee records, inventory, supplier lead time/reliability, business-day payroll, unpaid wage liabilities, employee experience and an auditable ledger in a separate versioned save with backup recovery.
- Company funds remain authoritative in `CompanySaveSystem`. Payroll debits use its persisted transaction API; if business records cannot be saved, the debit is rolled back.
- Business days advance only when the game-time controller calls `TryAdvanceBusinessDay`; device wall-clock time never charges wages while the player is offline.
- Employees have roles, daily wages and experience. Accountants gain experience from successful reconciliations; procurement officers gain experience from recorded supplier deliveries. Skill level is derived from XP and adjusts stock safety coverage and price-movement thresholds. It improves decision support, not guaranteed profits or magical discounts.
- Inventory stores product ID, quantity, reorder point, target stock, average daily usage, supplier lead time and supplier reliability. Consumption and supplier receipts are validated and persisted.
- Procurement advice requires a current verified market quote. It weighs days of stock, lead time adjusted for supplier reliability, accountant experience and recent price movement. It recommends urgent reorder, buy now, wait or stock adequate; it does not order automatically.
- Payroll pays current wages and arrears when funds permit. Unpaid wages remain liabilities. Actual staff and wages must be authored; no salary is invented.

## Integration boundary

The persistent service auto-discovers `CompanySaveSystem` and the market singleton after each scene loads, but the career save must be initialized before business transactions. The game-day controller must call `TryAdvanceBusinessDay` once per in-game day. Product IDs must match verified quote IDs. A production UI is still needed for staff, stock, accounts, supplier comparisons and reorder approval.

# Unmapped Side Tracks and Informal Roads

- `UnmappedTrackGenerator` creates deterministic but varied unpaved track geometry between authored world anchors. Width, wandering, sample count and surface relief are configurable.
- These tracks have physical mesh geometry and optional collision but do not create road-route definitions, route connections, junction graph nodes or route-planner edges.
- They can branch from a known road shoulder and rejoin the same/another road or a worksite, or terminate at a site. A track can be useful even when invisible to navigation.
- The route planner and minimap continue to show only the authored road network and off-road destination bearing. Existing road proximity tracking can recognize a mapped road when the truck rejoins it.
- Generation is seeded and bounded for mobile. Scene authors position start/end anchors at road shoulders and destinations; randomized control points prevent every track from looking identical.

## Integration boundary

The source component is implemented, but anchors, material, ground mask and production world scene still need authoring and Play Mode checks. Do not claim that the production map already contains generated side tracks until anchors are placed.