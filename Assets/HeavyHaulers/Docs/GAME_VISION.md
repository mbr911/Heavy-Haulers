# Heavy Haulers — Game Vision and Scope

**Project:** Heavy Haulers  
**Target:** Unity 6.6, Android  
**Working branch:** `chatgpt-edits`  
**Document purpose:** Product vision and scope reference. This document records the agreed direction; it does not claim that the described features are implemented or approved for immediate production.

## 1. Core identity

**Owner decision (2026-12-10):** The first-release interface supports Arabic and English with in-game switching. Both translations are required for every player-text key; English is the fallback when Arabic is missing. The initial language, digit style and interface direction remain open. See [`Docs/OWNER_DECISIONS.md`](../../../Docs/OWNER_DECISIONS.md).


Heavy Haulers is a heavy dump-truck driving and construction-material transport simulation with company-management elements. The player's core activity is operating tipper/dump trucks to move bulk construction, earthworks, quarry and road-building materials between active work sites.

This is not a general cargo or parcel-delivery game. Loads must be suitable for dump trucks and their bodies, and their physical properties must matter.

**Player identity rule:** the player remains the primary truck driver throughout the entire progression, regardless of company size. Company growth adds supporting employees, vehicles and background operations; it never turns the core game into an office-management simulator or removes the player's own driving work. The player always retains a personally driven truck and can choose to take and complete their own dump-truck jobs at every company tier.

The experience combines:
- Truck-driving and interface inspiration from Truckers of Europe 3.
- Terrain, traction, vehicle-weight and difficult-recovery inspiration from SnowRunner.
- A construction-focused world with meaningful industrial and building sites rather than a city made mostly of decorative buildings.

## 2. Core gameplay loop

The intended main loop is:

1. Find available work through the in-game contract system and/or by visiting work sites. The exact first-release contract-entry interface is deliberately undecided.
   **Owner decision (2026-12-10; supersedes the undecided wording above):** first-release contracts are accessed through the existing in-game `CompanyContractBoardUI` list only; no physical company office. See [`Docs/OWNER_DECISIONS.md`](../../../Docs/OWNER_DECISIONS.md).
2. Select a job that matches the truck, body, material, capacity and route.
3. Travel to the supplier, quarry, stockpile, demolition site or other loading point.
4. Position the truck and load the correct material using the site's loading process.
5. Transport the load over roads or across suitable off-road terrain.
6. Reach the receiving site and physically discharge the material.
7. Record delivered quantity, expenses, contract progress and reward.
8. Maintain the truck and continue working.

Loading and unloading should be gameplay actions in the world, not merely menu commands that teleport cargo.

## 3. Materials and vehicle specialization

The game's freight scope is intentionally narrow: bulk materials appropriate for dump trucks. Examples include:
- Sand.
- Gravel and crushed aggregate / road stone.
- Road-base and sub-base materials.
- Fill and earthmoving soil.
- Excavated soil and suitable demolition rubble.
- Asphalt and road-surfacing materials where the truck/body and material handling are appropriate.
- Stone and other suitable quarry products.

Do not add ordinary boxed retail goods, parcels, furniture or unrelated cargo categories to the core freight loop.

Material density, volume, total mass, payload limits, axle loading, load distribution and centre of gravity should influence vehicle behaviour. Do not invent production densities or truck payload ratings where approved evidence is missing.

## 4. First-release world direction

The first release is planned around **one city / one primary urban-development area**, not a chain of cities that must be completed in sequence.

The city should be substantially under development. Its identity should come from active construction and infrastructure work:
- New residential districts at different construction stages.
- Excavation, foundations, unfinished structures and building sites.
- Earthworks, grading, fill operations and road preparation.
- Dirt, gravel, damaged and paved roads at different stages.
- Road construction and resurfacing sites.
- Quarries, crushers, aggregate yards, material stockpiles and industrial suppliers.
- Open outskirts, plains, sandy areas and undeveloped land that can be crossed where physically feasible.

The world must not be mostly finished buildings with only one or two useful work locations. A large and meaningful share of its industrial, construction and infrastructure locations should have a gameplay function. Not every building needs to be enterable, but the world should offer many relevant places to load, deliver, inspect, service or obtain work.

A site should have a believable purpose, material requirements and a suitable source or destination. Prefer fewer functional, interconnected sites over many empty decorative locations.

## 5. Work discovery and construction sites

Two complementary job-discovery ideas are part of the intended direction:
- A direct contract interface for browsing available jobs.
- Discovering work naturally while driving: entering a quarry, supplier yard, demolition site, construction project or other facility and interacting with its work point.

**Open first-release decision (historical wording; superseded):** the exact way the player opens or receives the contract list (HUD/menu, physical company office, or both) has not been decided. Do not choose on the owner's behalf.

**Owner decision (2026-12-10):** The first-release contract-entry method is resolved: use the existing in-game `CompanyContractBoardUI` list; there is no physical company office in the first release. See [`Docs/OWNER_DECISIONS.md`](../../../Docs/OWNER_DECISIONS.md). This owner decision supersedes the open wording above; the original text is retained for history.


The world should support work that fits dump trucks: delivering sand or aggregate to a site, moving fill, transporting excavated earth, clearing demolition rubble, and supplying road-building materials.

## 6. Changing construction world — future expansion

The long-term vision is a living urban-development environment with demolition, site clearance, rubble transport, recycling, earthworks, building and expansion.

Potential future project lifecycle:
1. An existing or obsolete structure/site is selected for a demolition or redevelopment project.
2. Demolition crews and machinery produce rubble.
3. Dump trucks transport rubble to an approved disposal or recycling destination.
4. Recyclable concrete/aggregate may be processed into suitable secondary material.
5. The cleared site is excavated, graded or filled.
6. Construction materials are delivered as the project advances.
7. Buildings, roads or infrastructure visibly change as work stages are completed.

Not every building should disappear automatically. Changes should be driven by authored projects and their progress, not arbitrary world resets.

For the first playable release, a smaller set of authored construction sites and fixed stages is acceptable. A fully dynamic city simulation is a future ambition, not a prerequisite for the first playable build.

## 7. Roads, terrain and navigation

The world is not restricted to paved roads. Trucks may travel over suitable open terrain, with real physical consequences.

Roads should not all be perfectly smooth. The intended environment includes potholes, ruts, raised and sunken sections, broken edges, crossfall, slopes and transitions among asphalt, compacted dirt, loose sand, gravel and mud.

Navigation should assist rather than constrain the driver:
- The original route remains visible when the truck leaves the road.
- The destination direction remains clear.
- No irritating off-route alarm and no forced return to the road.
- If the driver makes progress toward the destination off-road, the system should support recalculation.
- When the truck rejoins a known road, navigation should reconnect to the road network.

The truck must be free to attempt a shortcut when terrain and vehicle capability allow it. Route guidance must not become an invisible movement barrier.

## 8. Driving physics, stability and recovery

Vehicle behaviour should respond to speed, steering, suspension, terrain slope, traction, load mass, load distribution and centre of gravity.

A truck rollover is a valid physical outcome, not merely a visual animation. Its likelihood and severity should emerge from the vehicle's physical state and driving conditions.

The agreed recovery philosophy is strictly non-magical:
- No instant flip/reset button.
- No teleporting a disabled truck to safety as a normal recovery method.
- Recovery uses physically plausible equipment and services, such as a suitable winch, one or more winches, another capable recovery truck, a heavy recovery vehicle or a specialized crane, depending on truck mass, rollover angle, terrain, access and damage.
- Recovery can be difficult, require additional equipment or be unsafe/impossible from a particular anchor point.
- Recovery operations may cause additional damage if performed incorrectly.
- A service may need to travel to the incident; distance, equipment and site access should matter.

The first release need not contain every advanced recovery tool, but any implemented recovery must avoid magical shortcuts.

## 9. Vehicle condition, visible wear and ownership history — future expansion

The long-term direction is for each owned truck to have a persistent life and condition, not to remain visually identical from purchase to retirement.

Intended concepts:
- A new truck starts clean and in near-new mechanical condition.
- Used trucks may be purchased with visible wear and differing mechanical condition.
- Work gradually affects paint, dirt, scratches, rust, tires, lights, body panels and other visible components where supported.
- Accidents cause localized, severity-dependent visible damage: dents, bent panels, broken mirrors/lights/glass, cab/body damage and other plausible effects.
- Mechanical wear should have real gameplay effects and separate service needs; it must not be only a generic hidden condition number.
- Repairs should restore only the relevant parts/condition and should be recorded.

Potential vehicle history records include acquisition details, new/used status, mileage and operating hours, maintenance dates, work performed, replaced parts, faults, accidents, recovery, repair costs and estimated current value. Historical records should remain available even after repairs or sale, subject to the final ownership/history design.

These are future design goals. Do not report them as currently implemented unless the code and assets demonstrate that they are.

## 10. Company operations, accounting and records — future expansion

The player manages a transport company, not only an individual truck. The longer-term company layer may include:
- Company income and expenditure.
- Fuel, repair, parts, material procurement and operating costs.
- Truck assets and their current estimated values.
- Profit/loss and financial reports.
- A complete maintenance and incident history for each owned truck.
- Employees, drivers, salaries and operating expenses.
- Inventory and supplier records.

The accounting layer should reconcile with actual gameplay transactions. For example, a repair should update the company's accounts and the relevant truck's service history. A delivery should update contract progress and company revenue only when the delivery rules say it is complete.

No currency name, production prices, salary scale, tax rules, financing or accounting detail is approved merely by this vision document.

## 11. Drivers and employees — future expansion

The longer-term vision includes hired drivers and specialized company employees. Drivers may have profiles, licence classes, experience, skills, salary and work history. Skills may influence driving style and efficiency but must not override physics or make an expert driver immune to accidents.

The owner selected a **hybrid driver-operation concept for future discussion**:
- Nearby/relevant employee-driven trucks may be represented by actual vehicles moving in the world.
- Distant trips may be simulated through a background/logical trip model to control performance.
- Switching between representations must preserve position, cargo, fuel, condition, trip progress and other state consistently.
- Drivers may have bounded autonomy according to experience, vehicle capability and job instructions.

This is a future expansion, not a first-release requirement. The detailed simulation radius, autonomous behaviours, employee roles and management UI remain undecided.

## Player-first identity and delegated company operations

The company layer must never turn the main experience into an office-management game. The player's default day-to-day activity is to choose work, drive their own truck, load, haul, unload and maintain it. Company operations continue in the background within policies the player has approved.

**Default operating mode: automatic.** Routine administration is handled by the company's background operating system from the start; the player is not required to hire an accountant just to keep books, trigger every payroll run, or manually watch every stock item. Qualified staff improve capacity, expertise, efficiency and the range of work the company can safely delegate, but they do not turn basic administration into a mandatory player chore. When staff are hired and assigned, their specialist roles take over the relevant work without requiring the player to open management screens every session:
- The accountant records transactions, tracks cash flow, wages, liabilities and reports.
- Procurement staff monitor stock cover and supplier lead times, prepare and place permitted replenishment orders within approved budgets and supplier rules, and track deliveries.
- Store staff record receipts and issues; mechanics handle only maintenance tasks and budget/parts permissions assigned to them.
- Employee drivers may handle company-assigned jobs under the approved driver-operation model, while the player remains free to take and personally complete jobs at all company sizes.

Automation must be bounded by explicit player-configurable policies: spending limits, minimum cash reserve, approved suppliers, stock thresholds, truck/job eligibility, maintenance priorities and whether a category is delegated at all. Staff must not invent prices, order unavailable or unmapped parts, exceed funds/credit limits, or silently make irreversible high-impact decisions. When authority or reliable data is missing, pause that action, preserve normal company records, and present a concise notification rather than demanding constant menu management.

The player may inspect, override, pause, reassign or manually perform any delegated task. Manual management is optional, not a mandatory daily chore. If the player ignores the office/dashboard, routine delegated work should still proceed according to saved policies; the player should return to driving, not a queue of compulsory administrative chores.

Company growth adds capacity and background activity, not a change in the player's identity. The player always has a personally controlled truck and access to suitable driving jobs.

## Workshop parts must be real 3D components

A workshop part is a physical vehicle component, not merely a label, icon or abstract performance modifier. Production workshop entries must use a dedicated 3D model of the actual component or a clearly documented compatible equivalent, with recognizable geometry, proportions, connectors, brackets, fasteners, material appearance and relevant subcomponents represented at the appropriate detail level.

The workshop presentation should let the player inspect the part as a real object, rotate/zoom it, understand its dimensions and connection points, and see where/how it mounts on the selected truck. Installing or removing a part should update the truck's visible assembly using the same approved asset, not swap only a text label or hidden multiplier. Where feasible, show required adapters, hoses, wiring, brackets and mounting hardware as separate visible components.

Visual and mechanical truth must agree: the model shown must be the component represented by the fitment record, part ID, stock item and installed configuration. Truck-specific geometry matters; do not reuse one generic turbo, axle, gearbox, tyre, brake assembly or dump body as if it were identical across all vehicles.

Each production asset must have traceable references and a declared fidelity state:
- **Prototype:** temporary gameplay representation only; never presented as an exact real-world part.
- **Reference-based:** modelled from identified photographs, drawings, dimensions or catalog references; remaining assumptions are documented.
- **Manufacturer-verified:** geometry and fitment checked against suitable manufacturer drawings/specifications or verified physical references.

The target is manufacturer-faithful, recognizable geometry and correct fitment, not a primitive placeholder. Do not claim literal 100% dimensional accuracy unless authoritative dimensions and all relevant mounting interfaces have actually been verified. If a genuine source/model is unavailable, mark the asset as prototype/reference-based and keep it out of any view that promises exact manufacturer geometry. The production workshop must not silently substitute a cube, cylinder or generic icon for a real component.

Mobile performance may use optimized meshes and levels of detail, but optimization must preserve the component's identity and visible silhouette. Detailed close-up inspection can use higher LOD assets while installed trucks use lighter versions of the same model.

## 12. Multiple cities — future expansion

The first release has one primary city/development area. Later expansions may add multiple cities or project regions connected by longer-distance routes.

Multiple cities must be concurrently available, not sequential levels. The player should be free to work in City A or City B, switch between them, and return to older locations. Earlier cities and projects should not become permanently completed or inaccessible simply because a new city was added. Each location may continue to receive new construction, demolition, roadwork, maintenance and material-supply projects.

The exact geography, number of cities, distances and world scale are not yet approved.

## 13. Controls, interface and platform

Target platform is Android with Unity 6.6.

Intended driving options include:
- Virtual steering wheel.
- Direction buttons.
- Gyroscope steering.
- Automatic or manual transmission, including clutch support where applicable.
- Customizable control layout.

The driving interface should communicate useful vehicle telemetry and navigation without overwhelming the screen. The minimap direction is a borderless, softly faded map near the lower-left, with the truck centred, map movement/rotation, route and destination guidance.

## 14. First release versus future vision

### First-release focus
The first playable version should prove the core dump-truck experience:
- One coherent development city / work region.
- A usable truck and driving loop.
- Suitable bulk construction materials.
- Functional loading and physical unloading.
- A small but meaningful network of suppliers and construction/delivery sites.
- Contracts and saved delivery progress.
- Roads and off-road terrain that affect vehicle handling.
- Navigation that supports road and off-road travel.
- Essential truck condition and operating costs that are actually implemented and testable.
- A reliable company/truck save foundation.

The exact first-release job-discovery interface remains undecided.

### Future expansions, not blockers for the first playable version
- A fully dynamic city that evolves through demolition, rubble clearance, recycling, building and expansion.
- Large-scale construction-worker and machinery simulation.
- Multi-city world and long-distance inter-city operations.
- Hired drivers, hybrid nearby/far simulation and full employee management.
- Expanded company accounting and detailed employee administration.
- Used-truck market and deep visual/mechanical ageing.
- Detailed localized accident damage and advanced multi-equipment recovery.
- Insurance, financing, taxes or other financial systems unless separately approved.

## 15. Non-negotiable accuracy and design rules

1. Distinguish approved product direction from implemented code, tests authored, tests executed, Unity scene wiring and Android device validation.
2. Do not represent a future concept as a completed feature.
3. Do not invent truck factory specifications, payload ratings, material densities, prices, costs, dimensions or world scale.
4. Treat the approved Gemini truck references as the visual authority when supplied by the owner; generic web images are not substitutes for those references.
5. Do not make unapproved gameplay/economy decisions on the owner's behalf.
6. Keep the first release focused. Future systems should be architected for extension where sensible, but should not delay proving the core playable loop.
7. No magical vehicle recovery or teleport-based rescue.
8. The freight identity remains dump-truck construction-material transport.



**Owner decision (2026-12-10):** The first region uses Khartoum as a design reference only. This does not define a world boundary, geographic scale, travel distance or fixed city list. All remaining geographic decisions stay open as specified in [`WORLD_REGIONS_AND_SCALE.md`](WORLD_REGIONS_AND_SCALE.md) and [`Docs/OWNER_DECISIONS.md`](../../../Docs/OWNER_DECISIONS.md).

## 16. Deferred owner decisions

The following decisions must be brought back to the owner rather than silently assumed:
- Contract access in the first release is resolved by the owner: the existing in-game `CompanyContractBoardUI` list only; no physical company office. See [`Docs/OWNER_DECISIONS.md`](../../../Docs/OWNER_DECISIONS.md).
- Exact first-city geography, footprint and world scale.
- Exact first-release job/site roster and material catalogue.
- Which advanced future systems should be promoted into a later milestone and when.
- Detailed multi-city geography and travel distances.
