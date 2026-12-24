# Truck Upgrade Catalog v2: MAN TGS 8×4 Tipper

Scope: performance parts only. No cosmetic items.

Status legend: **OFFICIAL** = MAN published spec. **LISTING** = dealer listing, verify before shipping.

Implementation rule: the game reads every value from this catalog (ScriptableObject or data file). No numbers hard-coded in scripts.

---

## Stock configuration (what the player gets on first launch)

| Shelf | Stock choice | Why | Status |
|---|---|---|---|
| Engine | D26, 324 kW | Lowest D26 tier, gives room to upgrade | OFFICIAL |
| Gearbox | Manual 12-speed OD | Official base, simplest for players to learn | OFFICIAL |
| Rear axle ratio | 3.36 | Middle of the official range (3.08 / 3.36 / 3.70), balanced for a loaded tipper | OFFICIAL |
| Rear axle type | Hypoid | Official base option | OFFICIAL |
| Front axle | 9,200 kg, non-driven, straight | Consistent across listings | LISTING |
| Rear axle | 13,000 kg, through-drive | Consistent across listings | LISTING |
| Tyres | 315/80R22.5 | Most common size in listings | LISTING |
| Suspension | Leaf / leaf (parabolic multi-leaf with stabilizer) | Official base, lowest cost | OFFICIAL |
| Brakes | Drum front and rear, ABS and EBS | Standard in listings; disc is an upgrade | LISTING |
| Fuel | One 400 L tank | Most common single-tank option | LISTING |
| Body | Hardox tipper, 20 m³ (5.3 × 2.29 × 1.45 m) | Standard tipper body in listings | LISTING |
| Differential lock | Not installed (upgrade) | Keeps stock cost low; lock is a real upgrade | Decision |
| Engine brake | Not installed (upgrade) | Shown as a D26 option in MAN material | Decision |

---

## Upgrade tiers by shelf

### Shelf 1: Engine (one stock, four upgrades)
| Tier | Item | Value | Status |
|---|---|---|---|
| 0 (stock) | D26 | 324 kW | OFFICIAL |
| 1 | D26 | 353 kW | OFFICIAL |
| 2 | D26 | 382 kW | OFFICIAL |
| 3 | D26 | 397 kW | OFFICIAL |
| Alt line | D2676 12.4 L, 440 hp | 324 kW, 2,250 N·m | OFFICIAL |
| Alt line | D2676 12.4 L, 480 hp | 353 kW, 2,450 N·m | OFFICIAL |
| Alt line | D15 9.0 L, 330 hp | 243 kW, 1,600 N·m | OFFICIAL |
| Alt line | D15 9.0 L, 360 hp | 265 kW, 1,700 N·m | OFFICIAL |
| Alt line | D15 9.0 L, 400 hp | 294 kW, 1,800 N·m | OFFICIAL |
| Add-on | Engine brake | Available on D26 | OFFICIAL |

Decision: D26 is the main upgrade path. D2676 and D15 are separate engine swaps, added in a later phase.

### Shelf 2: Gearbox and final drive
| Tier | Item | Value | Status |
|---|---|---|---|
| 0 (stock) | Manual 12-speed OD | 12 speeds | OFFICIAL |
| 1 | TipMatic 12-speed OD | Semi-automatic | OFFICIAL |
| Ratio, stock | 3.36 | | OFFICIAL |
| Ratio, option | 3.08 | Higher top speed | OFFICIAL |
| Ratio, option | 3.70 | Stronger pull | OFFICIAL |
| Add-on | Differential lock, driven rear axles | | LISTING |
| Reference only | Manual 16-speed | Not used: conflicts with MAN 12-speed data | LISTING |

### Shelf 3: Axles and tyres
| Tier | Item | Value | Status |
|---|---|---|---|
| Stock | Rear axle: Hypoid, 13,000 kg | | OFFICIAL / LISTING |
| Upgrade | Rear axle: Planetary | | OFFICIAL |
| Stock | Tyres 315/80R22.5 | | LISTING |
| Option | Tyres 315/70R22.5 | | LISTING |
| Option | Front tyres 385/65R22.5 | | LISTING |

### Shelf 4: Suspension
| Tier | Item | Status |
|---|---|---|
| Stock | Leaf / leaf (parabolic multi-leaf with stabilizer bar) | OFFICIAL |
| Upgrade | Rear air suspension, ECAS (electronically controlled) | OFFICIAL |

### Shelf 5: Brakes and safety
| Tier | Item | Status |
|---|---|---|
| Stock | Drum brakes, ABS, EBS | LISTING |
| Add-on | Brake booster | LISTING |
| Upgrade | Disc brakes | OFFICIAL |
| Add-on | Engine brake (D26) | OFFICIAL |

### Shelf 6: Fuel and tipper body
| Tier | Item | Value | Status |
|---|---|---|---|
| Stock | Fuel, one tank | 400 L | LISTING |
| Upgrade | Fuel, two tanks | 2 × 400 L | LISTING |
| Stock | Body, Hardox tipper | 20 m³ | LISTING |
| Upgrade | Body, mining tipper | 23 m³ | LISTING |
| Reference | Mixer-style body | 10 m³ and 12 m³ | LISTING |

---

## Decision log (assistant decisions, reversible)

| # | Decision | Reason | Reversible |
|---|---|---|---|
| D1 | Stock engine = D26 324 kW | Lowest official D26 tier, room to upgrade | Yes |
| D2 | Stock gearbox = manual 12-speed | Official base | Yes |
| D3 | Stock rear ratio = 3.36 | Middle of official range | Yes |
| D4 | Stock suspension = leaf | Lowest cost, official base | Yes |
| D5 | Stock brakes = drum | Listing standard; disc is upgrade | Yes |
| D6 | 16-speed gearbox excluded | Conflicts with official data | Yes, once verified |
| D7 | Diff lock and engine brake are upgrades | Keep stock cost low | Yes |
| D8 | Crane excluded from phase 1 | Adds a separate system (hydraulics, outriggers) | Yes |

---

## Verification plan
- Every LISTING item is checked against MAN's configurator or a second independent source before it ships.
- Any item that fails verification is removed from the catalog.
