# Heavy Haulers Market Price Source Research

Research log for the launch fleet and common tyre market. These are observed public listings and supplier references, not approved Sudan retail prices. None of the figures below are seeded into gameplay prices without matching condition, configuration, shipping and local-market evidence.

## Exchange-rate sources

- **Rate Sudan open data** — daily indicative parallel-market and Sudanese bank rates, separate buy/sell observations, CSV downloads and read-only JSON endpoints. The open data is CC BY 4.0 and requires attribution. Its methodology describes review of parallel-market updates and warns that values are indicative and can vary by office.
  - Data: https://ratesudan.com/data
  - Methodology: https://www.ratesudan.com/en/methodology
  - Parallel CSV: https://www.ratesudan.com/data/parallel.csv
  - Bank CSV: https://www.ratesudan.com/data/banks.csv
- **Central Bank of Sudan** — official bank/exchange reference rates and dated statistical bulletins; keep separate from parallel-market cash rates.
  - https://cbos.gov.sd/en
  - October 2026 statistical bulletin: https://cbos.gov.sd/sites/default/files/Ocb26_EN_261202_110825.pdf

## Fleet price observations

| Launch vehicle | Public observation | Why it is not yet a Sudan game price |
|---|---|---|
| DAF 1600 / F218 family | TrucksNL shows a 1975 DAF 1600 dropside at €7,200 (388,159 km); a 1972 DAF 1600 tipper is price-on-request. | Different body/configuration and market; no confirmed exact F218 match or Sudan landed cost. |
| Toyota 1976 long-bonnet / DA family | CarFromJapan lists 1976 Toyota Dyna 2WD 3.0L examples at US$9,765 and US$13,432. | Model code and dump-body configuration are not confirmed as the exact DA116 reference. |
| Renault Kerax 380 | Planet-Trucks lists a 2013 Kerax 380 DXI 6x4 at €49,900 ex VAT, 270,000 km, with a crane; older Kerax 370 examples are listed around €21,900. | Crane, year, mileage, gearbox and body configuration materially change value. Not a clean base-truck comparison. |
| Hino 700 ZS 4041 | Al Marwan lists a 2018 6x4 18 m³ unit as recently sold; page shows 160,590 km and 8,797 operating hours but no public sale price. | No usable price; listing is sold and the page's engine-power descriptions are not fully consistent. |
| Shacman F3000 | Autoline lists a 2021 F3000 6x4 at US$18,000 (375 hp, 6,835 miles). Wanchi lists a 2020 6x4 380 hp unit at US$14,000 FOB Qingdao. | Different years, engines, conditions and seller terms. FOB price excludes freight and destination charges. |
| Ural NEXT 55571-5121-74 | KM124 dealer listing shows 9,604,000 RUB for the exact 55571-5121-74 model. | Russian dealer retail quote, not an export or Sudan delivered quote; VAT, delivery, export terms and current RUB/SDG conversion need confirmation. |

## Tyre and consumable observations

- Dunlop's Sudan truck/bus range lists the ST506 in 12.00R20 and 12.00R24, plus other commercial sizes. The public page does not publish prices.
- The Ural's 425/85 R21 tyre size still needs a dated supplier quote for that exact size/load index.
- A Chinese supplier listing shows 12.00R20 22PR TBR truck tyres at US$97.50–98.00 each, MOQ 240, FOB supplier context. This is a wholesale benchmark only: brand/specification and freight to Sudan must be matched before use.
- A YaMZ dealer listing for a new YaMZ-53613-10 engine shows 1,076,584 RUB for factory code 53613.1000186-10, while the official shop listing for that same code says out of stock and shows an alternative package at 1,453,996 RUB. Treat these as dealer reference observations, not a guaranteed in-stock price or the exact engine assembly until the build code is confirmed.
- No reliable public Sudan retail prices were found for the exact tyre sizes, tubes, rims, batteries, filters, brake linings or clutch parts in the launch fleet.

## Sources

- DAF 1600 listings: https://www.trucksnl.com/trucks/daf/1600
- Toyota 1976 Dyna listings: https://carfromjapan.com/cheap-used-toyota-dyna-truck-for-sale
- Renault Kerax listings: https://www.planet-trucks.com/renault-kerax-tipper-truck/6x4-euro-5/~a1b32c74e645f823i5l4/used.html
- Hino 700 ZS 4041 listing: https://almarwan.com/ar/p/TK-0394/hino-700-series-zs-4041-6x4-tipper-truck-2018.html
- Shacman F3000 listing: https://autoline.com/-/sale/dump-trucks/Shacman/F3000-6X4--24072510120103532800
- Shacman F3000 FOB listing: https://www.wanchigroup.com/inventory/shacman-delong-f3000-6x4-dump
- Ural NEXT dealer listing: https://ulan-ude.km124.ru/catalog/_samosvaly/samosval_ural_next_55571_5121_74/
- Dunlop Sudan truck/bus tyre range: https://sudan.dunloptyresafrica.com/pages/Tyre-Range/Truck-Bus.html
- 12.00R20 wholesale tyre benchmark: https://www.made-in-china.com/products-search/hot-china-products/Tyre_12_00r20.html
- YaMZ-53613-10 dealer listing: https://yarmotor.com/engines-yamz/536/53613-10/
- YaMZ official shop stock/alternative listing: https://ymzmarket.ru/catalog/dvigateli-yamz-530/53613-1000186-10-dvigatel-s-oborudovaniem-komplekt-dlya-zapasnykh-chastey/

## Pricing decision

Use these as comparison evidence only. Before seeding a gameplay quote, require:
1. Exact model/configuration, year, condition, mileage or operating hours.
2. Original currency, quote date, source identity and a durable HTTPS source URL.
3. Whether price is retail, wholesale, auction, FOB, CIF, ex-VAT or VAT-inclusive.
4. Freight, insurance, customs/clearance and local handling evidence for Sudan.
5. A local supplier/market observation where the product is claimed to be locally available.

If those fields are missing, keep the item marked **price pending** rather than inventing a number. The exchange-rate engine can revalue a verified source-currency quote daily; it cannot turn an unmatched listing into a reliable price.
