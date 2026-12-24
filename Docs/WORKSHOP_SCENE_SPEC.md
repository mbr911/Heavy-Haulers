# Workshop Scene Specification: Truck Repair Bay

Purpose: a real heavy-vehicle workshop where the truck is displayed, inspected, and upgraded. The truck shown here is the same truck the player drives. Upgrades installed here apply to driving immediately.

---

## 1. Layout (top view)

- **Main bay:** one large bay sized for an 8×4 tipper (about 10 m long, 4 m wide, 5 m high). The truck sits centered.
- **Two hydraulic lifts:** one front-center, one rear-center. The truck is raised for underbody work (engine, gearbox, axles, tyres).
- **Parts wall:** along the back wall, racks with shelves labeled by shelf (Engine, Gearbox, Axles, Suspension, Brakes, Fuel and Body). Each rack holds the parts in the catalog.
- **Tool bench:** along the left wall. Tool chests, a bench with a vice, a compressor.
- **Office:** small glass-fronted room at the right corner (the Hub entrance is here, not in the bay).
- **Entrance:** large roll-up door at the front, light coming from outside.
- **Floor:** concrete with oil stains, tyre marks, and a drain grate near the lifts.

---

## 2. Props (real workshop items)

| Group | Items | Purpose in game |
|---|---|---|
| Lifts | Two-post hydraulic lift (truck-rated) | Underbody access, upgrade install |
| Tyres | Stack of spare 315/80R22.5 tyres, one tyre on a stand | Shows tyre upgrade options |
| Engine | Engine block on a stand (D26), hoist with chain | Engine upgrade preview |
| Parts | Brake drums, air tanks, leaf springs, fuel tank, filters | Shows parts for each shelf |
| Tools | Impact wrench, socket set, torque wrench, jack | Atmosphere, no gameplay effect |
| Fluids | Oil drums, barrels, oil stains on floor, grease marks | Atmosphere |
| Racks | Metal shelving with boxed parts | Parts wall |
| Lighting | Overhead industrial lights, one lamp over each lift | Makes the bay feel real |

**Rule:** every prop is decorative unless it is linked to a catalog item. Only catalog parts change truck performance.

---

## 3. Truck interaction

- **Rotate:** one-finger drag rotates the truck around its center.
- **Zoom:** two-finger pinch.
- **Pan:** two-finger drag (only when zoomed in).
- **Inspect:** tap a part on the truck to open its details (current state, catalog values).
- **Install:** choosing an upgrade plays a short mechanic animation (lift, swap, lower), then the new part appears on the truck.

---

## 4. Upgrade flow in the bay

1. Player taps a shelf (for example Engine) on the wall or on the truck.
2. Player picks a tier (for example D26 353 kW).
3. The game checks funds and shows the cost.
4. On confirm, the current part is removed, the new part is installed, and the catalog values update.
5. The truck returns to the driving state with the new performance.

Errors to handle: not enough funds, part not in stock, truck currently has an active contract (installing is locked during a contract).

---

## 5. Asset sourcing (must be checked before use)

- **Allowed:** CC0 models (no attribution), or CC-BY with attribution recorded in a credits file.
- **Source for each prop:** record the URL and license in a catalog file (for example `Docs/WORKSHOP_ASSET_SOURCES.md`).
- **Truck models:** the MAN TGS 8×4 model must have a license that allows its use. Do not use an unlicensed model.
- **Do not** use textures or models taken from other commercial games.

---

## 6. Implementation phases

**Phase A: Blockout (no art)**
- Build the bay dimensions with simple boxes.
- Place the truck on the lift position.
- Verify the camera rotation and zoom work.

**Phase B: Lifts and truck**
- Add the two lifts with animation (raise and lower).
- Verify the truck sits correctly on the lift.

**Phase C: Parts and props**
- Add the parts wall with labels.
- Add the decorative props (tools, drums, barrels, oil stains).
- Add lighting.

**Phase D: Upgrade loop**
- Connect the parts wall and the truck to the catalog.
- Test install, removal, and driving after install.

**Phase E: Polish**
- Sound (air tools, lift motor), dust, minor details.

---

## 7. Test checklist

- The truck rotates without clipping through lifts or walls.
- Each lift raises and lowers the truck smoothly.
- Installing an engine upgrade changes driving power in the next drive.
- Opening the workshop during a contract does not break the contract.
- The scene loads on Redmi Note 13 Pro+ without drops below 30 fps.
