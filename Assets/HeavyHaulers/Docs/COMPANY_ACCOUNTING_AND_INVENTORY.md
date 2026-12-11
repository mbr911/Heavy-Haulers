# Company Accounting, Inventory and Staff Development

- `CompanyBusinessRuntimeBootstrap` creates the persistent service before scene load; `CompanyCareerBootstrap` connects it to the loaded career save before spawning the active truck.
- The business service stores employee records, roles, wages, wage arrears, stock records, supplier lead time/reliability, experience and a bounded accounting ledger in a separate versioned save with backup recovery.
- `CompanySaveSystem.FundsTransactionCommitted` publishes successful cash movements from truck purchases/sales, fuel/maintenance/workshop charges, material restocking, contract rewards and direct fund adjustments. The business service records these movements with the committed balance. Its own payroll and inventory purchases suppress this callback and write their own detailed entries to prevent duplicates.
- Inventory ledger entries also track quantities, not just money: opening stock, purchases and stock issues are distinct movements. Each item can be mapped to a verified market quote ID.
- Inventory purchases and procurement advice require the exact market quote ID mapped to that stock item; callers cannot accidentally price one spare part using another product's quote. Stock additions are rejected if the resulting float quantity would overflow.
- Dashboard `DataChanged` listener exceptions are isolated after the business file is durably committed; a UI refresh failure cannot turn a successful save into a reported failed transaction.
- Procurement advice requires a recent product quote (maximum 30 days) and, for imported goods, a recent matching exchange-rate observation (maximum 72 hours). It considers stock cover, supplier lead time adjusted by reliability, accountant skill and recent price movement. It never places orders automatically.
- Accountants gain experience from successful reconciliations; procurement officers gain experience from recorded purchases. Skill level is derived from XP and adjusts safety-stock planning and decision thresholds; it does not guarantee profits or discounts.
- Payroll is based on business days, not device wall-clock time. A dismissed employee stops accruing new daily wages but any outstanding wage liability remains payable on subsequent business-day payroll runs.
- If funds are insufficient, the system pays what it can and carries the remaining wages as liabilities. Company funds remain authoritative in `CompanySaveSystem`.

## Player-first operating rule

The player remains the primary active truck driver regardless of company size. Delegated employees support the player's transport work; the company dashboard is optional and must not become a mandatory daily task list. The long-term default is automatic execution within player-approved policies, with player override/pause/manual controls. The automation is not yet implemented end-to-end: purchase-order placement remains a dashboard action. Daily payroll is now advanced automatically by the gameplay-driven company calendar while the game is running.

## Delegated company operations

Routine administration is intended to run automatically by default; the player does not need to hire an accountant just to keep books or manually trigger every routine process. Specialist employees improve capacity and expertise and can own delegated tasks, but the player remains the active primary truck driver. Opening the dashboard or manually placing every order is optional. Automation must respect configured cash reserves, spending limits, approved suppliers, stock thresholds and role permissions. It must pause an action when the required quote, supplier, part mapping, funds or authorization is missing instead of inventing data or silently exceeding policy. The player can inspect, override, pause or manually perform delegated work.

The current implementation is not yet an autonomous staff simulation: purchase orders are currently initiated through dashboard controller actions. Career startup now discovers all scene supplier stations and configures them against one central career save; each supplier and delivery trigger uses a shared `WorldWorkSiteIdentity` tied to a region. Automatic procurement, staff task scheduling, policy settings and unobtrusive exception notifications remain roadmap work. Payroll no longer depends on the dashboard or a manual day-advance call.

## Supplier purchase orders and receipts

- Business save schema 2 adds a purchase-order collection and upgrades schema-1 saves in memory without discarding employees, inventory, or ledger history.
- A procurement officer can place an order against the stock item's configured supplier and its exact mapped, fresh market quote. Payment is reserved/deducted when the order is placed; the expected delivery business day is derived from that item's configured lead time.
- Receipts support partial quantities and require a globally unique delivery reference. Each receipt increases physical stock and creates a quantity-aware ledger entry without charging the company a second time.
- An order can be fully refunded and cancelled only before any quantity has been received. Partially received orders remain open for their outstanding balance; cancellation/refund of only the unreceived portion is not implemented yet.
- The current supplier model stores one configured supplier name, lead time and reliability per inventory item. A dashboard controller now exposes order placement, order listing, partial receipt and cancellation controls, but its production Canvas wiring is still pending. A multi-supplier directory, supplier-specific quote comparison, dispatch simulation and automatic arrival remain future integration work. No supplier prices or delivery performance are fabricated.

## Workshop spare-parts stock integration

- A workshop catalogue part may optionally declare a company inventory product ID and required quantity. Unconfigured parts retain their existing purchase/install flow and do not invent stock requirements.
- For configured parts, installation is blocked unless the company inventory item exists and has sufficient quantity. After the vehicle build/funds save succeeds, the required quantity is issued through `CompanyBusinessSystem.TryConsumeStock` and recorded as an inventory-usage ledger movement.
- If the stock issue cannot be saved, the workshop restores the previous installed-part list and attempts to restore the corresponding career-save build/funds state. Because the career save and business inventory are separate files, a process crash between the two commits is still a cross-save consistency risk; a durable transaction journal is a later hardening task.
- Production part-to-stock mappings and quantities must be authored from an approved parts catalogue. No default spare-part stock, unit quantity, or supplier price is invented.

## Dashboard

`CompanyManagementDashboardUI` displays company funds, active staff, daily payroll, unpaid wage liabilities, stock cover, reorder alerts, supplier lead times, recent market-aware procurement advice and recent ledger movements. It exposes inspector-wirable controls for hiring employees, assigning roles and daily wages, registering inventory with stock thresholds and supplier lead times, mapping market quote IDs, purchasing stock through a procurement officer, and reconciling books. Wire the matching Unity UI InputFields, Dropdown and Buttons. Configure the employee-role Dropdown in enum order (Accountant, ProcurementOfficer, Storekeeper, Mechanic, Driver); numeric fields use invariant decimal notation (for example 0.75 for supplier reliability). The script is ready, but the actual Canvas/panel still needs to be placed and wired in a production scene.

## Integration boundary

`CompanyBusinessCalendar` is now created by the persistent company runtime bootstrap. Its provisional default is one business day per 3,600 seconds of scaled gameplay time; it pauses with `Time.timeScale` and advances `CompanyBusinessSystem.TryAdvanceBusinessDay` sequentially, which processes payroll and wage arrears. The duration is an early balancing value, not a final game-time decision. The elapsed fraction of the current day is session-only at this stage: it is not persisted across a full app restart, and there is no offline business simulation. The calendar is not yet connected to a day/night lighting cycle. The underlying day-advance API still requires positive one-based sequential IDs and rejects skipped days. Actual employees, wages, supplier records, market quote IDs and inventory quantities must be authored; no salaries or supplier prices are invented.

# Unmapped Side Tracks and Informal Roads

- `UnmappedTrackGenerator` creates deterministic but varied unpaved track geometry between authored world anchors. Width, wandering, sample count and surface relief are configurable. The mesh uses a five-point cross section with two shallow tyre ruts and a slightly raised centre ridge, while keeping the geometry bounded for mobile.
- Tracks have physical mesh geometry and optional collision but do not create road-route definitions, route connections, junction graph nodes or route-planner edges. They remain invisible to the navigation road graph and map.
- They can branch from a known road shoulder and rejoin the same/another road or a worksite, or terminate at a site. Multiple definitions can share anchors to create informal alternatives and branch networks.
- Generation is seeded and bounded for mobile. Scene authors position start/end anchors at road shoulders, informal path entrances and destinations; randomized control points create non-identical paths.
- The route planner and minimap continue to show only the authored road network and off-road destination bearing. Existing road proximity tracking can recognize a mapped road when the truck rejoins it.

## Integration boundary

The repository currently has no authored Unity scenes or prefabs, so no production-world anchors or Canvas objects could be placed in this source-only pass. The generator and dashboard scripts are implemented; scene placement, material assignment, ground mask, UI wiring, terrain clearance and Play Mode validation remain Unity-editor tasks.


## Shared supplier, truck and contract persistence

- A material loading station requires a valid `WorldWorkSiteIdentity` of kind `Supplier` or `Quarry` before it can initialize its stockpile.
- A persistent `CompanyCareerRuntimeServices` registry publishes the authoritative career save and contract board. Supplier stations and delivery triggers created later by chunk streaming subscribe to it and bind themselves when enabled. The scene career bootstrap clears stale references before new scene objects can bind, preventing a streamed site from attaching to the previous career.
- A truck must be owned by the active career and its workshop persistence component must use the same `CompanySaveSystem` as the supplier. Loading updates the stockpile and owned-truck payload in one career-save transaction; the previous split-save fallback has been removed.
- Contract delivery triggers resolve their canonical destination ID from the shared work-site identity and only register at sites explicitly marked to accept contract deliveries. The first-open audit checks destination trigger presence, supplier material availability, contract-board assignments and region/road references.

## Gameplay-driven company calendar

- `CompanyBusinessCalendar` is attached automatically to the persistent company service; it does not require the management dashboard or a scene-specific object.
- It accumulates scaled gameplay time and advances business days sequentially. Each successful transition runs the existing payroll transaction, pays what the company can afford and carries the unpaid remainder as wage liability.
- Prototype default: 3,600 gameplay seconds per business day. This is configurable in the component and must be balanced after the final game clock is designed.
- The partial day timer is not yet saved between app processes. No offline payroll or procurement is simulated. The game clock's visual time-of-day and lighting remain separate future integration work.
- Editor tests cover elapsed-time accumulation, multiple-day catch-up calculations and invalid time values. They are source tests until executed in Unity.

## Business-save durability

- Company business records are written to a temporary file and flushed before replacing the primary save.
- A validated primary save is copied to a temporary backup and validated before it becomes the recovery backup.
- The previous primary is retained during replacement until the new file has been read back and validated. If promotion or verification fails, the previous primary is restored.
- An invalid primary is never promoted over the last known-good backup.
- Focused Edit Mode tests cover backup rotation, rejection of invalid data without overwriting the primary, and preservation of a known-good backup when the primary is corrupt. These tests remain pending execution in Unity.
