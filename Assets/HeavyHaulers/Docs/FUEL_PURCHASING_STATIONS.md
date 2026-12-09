# Fuel Purchasing Stations

## Source foundation

- `TruckFuelStation` is a trigger-bound fuel purchasing point connected to the company career save.
- The station requires a positive, explicitly configured integer fund-unit price per litre. An unset/zero price blocks dispensing rather than providing free fuel.
- The truck must be inside the station trigger and stopped within the configured speed limit.
- Refuelling is limited by the truck's configured tank capacity and the requested volume.
- Cost is rounded up to the next integer company-fund unit using decimal arithmetic, with overflow checks.
- Company funds are deducted before fuel is dispensed. If the fuel system rejects dispensing, the station attempts to refund the payment.
- The updated fuel level is immediately saved through `TruckWorkshopSystem`. If vehicle-state saving fails, the station restores the previous fuel level and attempts to refund the company payment.
- Trucks without a configured fuel tank cannot purchase fuel.

## Unity setup

1. Add a Collider to the fuel station GameObject and configure its physical bounds around the refuelling position.
2. Add `TruckFuelStation`; its collider is forced to trigger mode at runtime.
3. Assign the initialized `CompanySaveSystem`.
4. Configure a verified game-economy price in integer company-fund units per litre. No default price is assumed.
5. Connect the refuel interaction UI to `TryRefuel(truck, requestedLitres, out refuelledLitres, out totalCostFundUnits, out error)`.

## Remaining work

- Fuel price, station availability, diesel grade/quality and regional price differences require economy design and approved data.
- Fuel-station UI, nozzle/animation, sound, payment feedback and station placement are not wired into a production scene.
- Fuel and company funds are persisted by their respective systems, but the purchase is not a cross-system crash-atomic transaction. A process interruption between the career-fund write and the per-truck workshop write can still produce a mismatch. A unified vehicle/career transaction is still required before release.
- Validate tank mass changes, fuel consumption and refuelling lifecycle in Unity Play Mode.

## Verification

Edit Mode test source covers successful payment, insufficient funds and blocking an unconfigured free-fuel station. Tests have not been run in Unity.
