# Dynamic Market and Pricing System

## Product decision

The launch economy uses the Sudanese pound (SDG) as its local display and transaction currency. For market-priced transactions, one company-fund unit is defined as one SDG. Source prices remain in their supplier currency and are converted only after a valid exchange rate is available.

The market is offline-first. The game can be played without an internet connection. It loads the last valid cached market snapshot and attempts a refresh when a configured HTTPS feed is available.

## Runtime implementation

- `MarketPriceSystem.cs` contains the quote model, price calculation engine and `MarketPriceFeedClient`.
- `RateSudanCsvAdapter.cs` downloads and normalizes Rate Sudan parallel-market and bank CSV rates into separate rate lanes.
- `MarketPriceRuntimeBootstrap.cs` creates a persistent market service before scene load and attaches the Rate Sudan adapter automatically. Fuel, maintenance, material supplier, garage and workshop components auto-connect to the singleton if no explicit reference is assigned.
- `Assets/Plugins/Android/AndroidManifest.xml` explicitly declares Android `INTERNET` and `ACCESS_NETWORK_STATE` permissions. The Unity Player Settings / merged Android manifest still need verification in a Unity Android build.
- Refresh cadence defaults to 24 hours.
- New live snapshots and exchange-rate observations must be no older than 72 hours; supplier product quotes may be up to 30 days old.
- A structurally valid cached snapshot remains usable offline for up to 180 days. After 72 hours the UI labels it stale, but offline gameplay and purchases can continue at the last cached price.
- Feed requests require HTTPS, have a 12-second default timeout and are limited to 512 KiB.
- Product prices are bounded to a maximum 20% daily move after an initial valid baseline.
- Invalid, stale, future-dated, duplicate or incomplete data is rejected. Failed refreshes preserve the previous cached snapshot.
- The price engine keeps source currency, source minor units, exchange rate, shipping, customs, local fees, availability and retail margin as separate inputs.
- `MarketPriceStatusUI` displays the latest/cache state, last snapshot time, current price and latest recorded movement for a selected product.
- Workshop replacement parts now require a market product ID and a current verified quote; the resolved price is charged atomically with the saved installed build. Configuration-only factory selections do not charge for a physical part.
- Fuel stations can resolve a per-litre quote by product ID; maintenance stations can resolve engine and clutch service quotes by product ID. Their existing serialized prices remain fallback values only when no market product ID is assigned. Once an ID is configured, a missing quote disables that purchase rather than silently using a stale static value. Garage truck offers follow the same fail-closed rule.
- Workshop fitment and market price are independent: a price quote never makes an incompatible or unverified part installable.

## Feed contract

The machine-readable contract is `Assets/HeavyHaulers/Data/MarketPriceFeedContract.json`. The endpoint must return a JSON object matching the `MarketPriceSnapshot` model:

- `schemaVersion`: currently 1.
- `capturedAtUnixSeconds`: UTC Unix timestamp.
- `localCurrencyCode`: SDG for the launch economy.
- `currencyRates[]`: source currency, explicit rate lane (for example `parallel-market-sell` or `bank-sell`), SDG per one major unit, source identity/URL and observation timestamp. Multiple rate lanes for the same currency are allowed and must remain distinct.
- `productQuotes[]`: stable product ID, source currency, required exchange-rate lane for imported items, supplier identity/URL/location, item condition, price unit, observation timestamp, supplier price in minor units, freight/customs/local cost uplifts, availability factor and retail margin.

The feed is deliberately not pointed at a raw provider endpoint because providers do not return this game's normalized snapshot schema. Candidate exchange-rate sources have now been identified:
- Rate Sudan publishes daily indicative parallel-market and Sudanese bank rates, exposes read-only JSON endpoints and CSV downloads, and makes its open daily data available under CC BY 4.0. Its methodology says parallel rates are reviewed before publication and aims for daily updates; it also warns that rates are indicative, may vary by office and may lag. It is the candidate for a distinct parallel-market lane, not a guaranteed transaction price.
- `RateSudanCsvAdapter.cs` now downloads `https://www.ratesudan.com/data/parallel.csv` and `https://www.ratesudan.com/data/banks.csv`, parses date/currency/buy/sell columns, and publishes separate `parallel-market-buy/sell` and `bank-buy/sell` rate lanes into the local market snapshot. It accepts only HTTPS, positive values and observations within 72 hours.
- The Central Bank of Sudan publishes official bank/exchange reference information and statistical bulletins. It is a separate official-reference lane and must not be blended with the parallel-market lane.
- Product-level tyre, truck, fuel, parts and labour prices still require timestamped supplier/retailer listings or quotes. FX data alone cannot establish a real retail price.

Rate Sudan exchange rates are now normalized directly by the in-game CSV adapter. A separate normalized HTTPS product-quote feed is still required for real supplier prices. No provider is activated until the raw response schema, rate definition, timestamps, reliability, Sudan market coverage, license/attribution and product quote provenance are verified. The client has no embedded API key or secret.

## Exchange-rate source candidates

- Rate Sudan open daily data: https://ratesudan.com/data — daily parallel-market and bank rates, read-only JSON endpoints, CC BY 4.0 attribution required. The published methodology says parallel rates are reviewed before publication and aims for daily updates, while warning that values are indicative and may vary by office.
- Rate Sudan methodology: https://www.ratesudan.com/en/methodology — describes collection/review and update practices.
- Central Bank of Sudan: https://cbos.gov.sd/en — official exchange-rate information and statistical bulletins. Keep this official reference separate from the parallel-market series.
- Example Central Bank statistical bulletin (October 2026): https://cbos.gov.sd/sites/default/files/Ocb26_EN_261202_110825.pdf — publishes bank and exchange-bureau average buy/sell rates as a dated official statistical observation.

The current public Rate Sudan page displays parallel-market and bank rates as different lanes. Never average them together or silently use the official bank rate as the parallel-market replacement-cost rate. The raw Rate Sudan JSON response must still be mapped and schema-verified by a normalized adapter before the game consumes it.

See `Assets/HeavyHaulers/Docs/MARKET_PRICE_SOURCE_RESEARCH.md` for the current sourced fleet and tyre benchmark log. It records public listing observations but deliberately does not seed them as Sudan retail prices until configuration, condition and landed-cost evidence match.

## Pricing provenance and category coverage

The planned catalogue covers:
- New and used trucks, with condition and model-year bands.
- Tyres, tubes, rims and wheel assemblies.
- Engines, gearboxes, clutches, axles, differentials and drivetrain parts.
- Brakes, suspension, steering, electrical parts and batteries.
- Dump bodies, PTOs, hydraulic pumps, cylinders, hoses and valves.
- Fuel, lubricants, filters and other consumables.
- Workshop labour, maintenance, repairs and towing/recovery services.
- Construction materials and supplier-yard prices.
- Freight, customs, handling and local distribution.

A product record must identify its source, location/market, condition (new/used/remanufactured), observation date, currency, unit, supplier and confidence. Used trucks and parts additionally require condition/age/usage attributes. Factory list prices, retail listings, dealer quotes and actual transaction prices must not be mixed as if they were the same type of observation.

## Economic rules

1. Use separate exchange-rate observations for official bank, customs/reference and market cash/parallel rates. The selected rate type must match the transaction being modelled and be disclosed in the quote record. The runtime model now supports multiple rate lanes for the same currency and requires each imported quote to name its lane.
2. Imported goods are priced from supplier currency plus documented freight, customs, local fees and shop margin.
3. Locally sourced goods and services may be quoted directly in SDG and must not automatically inherit the full FX movement.
4. Supplier availability and scarcity may affect retail price independently from FX.
5. Existing company transactions and purchase history are immutable. A new market snapshot affects future purchases only.
6. A failed feed refresh never resets a valid cached price or blocks driving, contracts, saves or offline play. Cached prices remain available for the 180-day offline retention window and are clearly marked stale after 72 hours.
7. Initial market baselines must be source-backed. Daily change caps prevent sudden swings after a baseline exists; they are not a substitute for credible source data.
8. Market price changes never bypass truck/part compatibility, rated payload, axle, tyre, brake or fitment checks.

## Historical price behaviour

Every accepted snapshot contributes a timestamped price observation per product. The runtime exposes per-product history and the latest percentage movement. History is local to the device and is not uploaded. A first observation establishes the baseline; later snapshots are limited to a 20% maximum daily move by default. Historical purchases and invoices are not repriced.

## Current activation boundary

The runtime feed client and calculation contract are implemented, but the online source is intentionally unconfigured. The repository does not yet contain a configured normalized feed adapter or a complete reliable supplier-price feed for Sudanese truck parts, fuel, labour and used vehicles. Rate Sudan and CBOS are documented as separate exchange-rate source candidates, not as an activated game feed. No production truck/part/fuel prices are seeded from guesses. Existing inspector-configured station prices remain the fallback only on stations with no market product ID assigned. A configured but unavailable market quote disables the affected purchase. The garage, fuel, maintenance, material-restock and contract UI now labels company-money values as SDG; no historical transaction is recalculated.

The garage now supports quote-based purchase prices for configured truck offers, but its offer catalogue still needs sourced product IDs and market observations for each new/used vehicle. Workshop part installation now charges a verified quote atomically with the career save. Per-purchase invoice/receipt history and complete market product IDs for every physical part remain outstanding. Unity Editor tests are authored but must be executed in a Unity 6.6 Editor before claiming runtime/build verification.

## Verification status

- Source implementation: market quote model with explicit FX lanes and source provenance, conversion/landed-cost engine, stale-snapshot checks, HTTPS refresh, recoverable offline cache, bounded product price movement, fuel and maintenance station quote hooks, garage truck-offer quote resolution, and atomic quote-based workshop part purchases.
- Tests authored: currency conversion, landed-cost arithmetic, missing-rate rejection, invalid-factor rejection, daily movement bounds and snapshot freshness.
- Unity compilation and Edit Mode execution: not run in this environment.
- Rate Sudan FX: source adapter and public CSV URLs configured; live response parsing and Android network execution remain unverified until Unity testing.
- Product quotes: normalized supplier-price feed not configured; no real tyre/truck/part/fuel/labour prices are seeded.
- Android permissions: explicit manifest declarations added; merged manifest and Player Settings not verified because Unity Editor/build tooling is not available in this session.
- Runtime service wiring: automatic persistent bootstrap and gameplay component references are implemented. `MarketPriceStatusUI` still needs to be placed in the production Canvas for the dedicated status/history panel.
