# UI fidelity report

Generated from a real 1920x1080 capture of `Atbara_Main` and `Docs/UI_Reference/ui_layout_1920x1080.json`. Tolerance: 2 px.

## 05_contracts

| status | element | reference x,y,w,h | measured x,y,w,h | dx,dy,dw,dh |
| --- | --- | --- | --- | --- |
| [MATCH] | ContractsListPanel | 886.0,43.0,992.0,995.0 | 886.0,43.0,992.0,995.0 | 0.0,0.0,0.0,0.0 |
| [MATCH] | ContractsTitle | 910.0,67.0,942.0,48.0 | 910.0,67.0,942.0,48.0 | 0.0,0.0,0.0,0.0 |
| [MATCH] | SandContractButton | 910.0,135.0,942.0,112.0 | 910.0,135.0,942.0,112.0 | 0.0,0.0,0.0,0.0 |
| [MATCH] | SandContractRow | 938.0,154.0,887.0,40.0 | 938.0,154.0,887.0,40.0 | 0.0,0.0,0.0,0.0 |
| [MATCH] | SandContractTag | 938.0,154.0,145.0,40.0 | 938.0,154.0,145.0,40.0 | 0.0,0.0,0.0,0.0 |
| [MATCH] | SandContractNote | 938.0,194.0,887.0,34.0 | 938.0,194.0,887.0,34.0 | 0.0,0.0,0.0,0.0 |
| [MATCH] | CrushedContractButton | 910.0,265.0,942.0,78.0 | 910.0,265.0,942.0,78.0 | 0.0,0.0,0.0,0.0 |
| [MATCH] | CrushedContractRow | 938.0,284.0,887.0,40.0 | 938.0,284.0,887.0,40.0 | 0.0,0.0,0.0,0.0 |
| [MATCH] | CrushedContractTag | 938.0,284.0,145.0,40.0 | 938.0,284.0,145.0,40.0 | 0.0,0.0,0.0,0.0 |
| [MATCH] | ConcreteContractButton | 910.0,361.0,942.0,78.0 | 910.0,361.0,942.0,78.0 | 0.0,0.0,0.0,0.0 |
| [MATCH] | ConcreteContractRow | 938.0,380.0,887.0,40.0 | 938.0,380.0,887.0,40.0 | 0.0,0.0,0.0,0.0 |
| [MATCH] | ConcreteContractTag | 938.0,380.0,145.0,40.0 | 938.0,380.0,145.0,40.0 | 0.0,0.0,0.0,0.0 |
| [MATCH] | ContractDetailsPanel | 43.0,43.0,807.0,995.0 | 43.0,43.0,807.0,995.0 | 0.0,0.0,0.0,0.0 |
| [MATCH] | ContractDetailsTitle | 67.0,67.0,758.0,48.0 | 67.0,67.0,758.0,48.0 | 0.0,0.0,0.0,0.0 |
| [MATCH] | MaterialRow | 67.0,126.0,758.0,34.0 | 67.0,126.0,758.0,34.0 | 0.0,0.0,0.0,0.0 |
| [MATCH] | RequiredRow | 67.0,161.0,758.0,34.0 | 67.0,161.0,758.0,34.0 | 0.0,0.0,0.0,0.0 |
| [MATCH] | RewardRow | 67.0,195.0,758.0,34.0 | 67.0,195.0,758.0,34.0 | 0.0,0.0,0.0,0.0 |
| [MATCH] | ContractNote | 67.0,241.0,758.0,68.0 | 67.0,241.0,758.0,68.0 | 0.0,0.0,0.0,0.0 |
| [MATCH] | AcceptContractButton | 67.0,839.0,758.0,78.0 | 67.0,839.0,758.0,78.0 | 0.0,0.0,0.0,0.0 |
| [MATCH] | CancelActiveContractButton | 67.0,926.0,758.0,78.0 | 67.0,926.0,758.0,78.0 | 0.0,0.0,0.0,0.0 |

## Measurements

- Elements measured: 20.
- Fixed elements measured: 20.
- Largest deviation: 0.00 px at JSON index 0.
- Whole-image mean pixel difference vs `05_contracts.png`: 5.34 %. No acceptance threshold is applied to this number; it is recorded, not gated.

## Arabic

- Font used: `Tahoma`.
- Base Arabic letters present in the font: 36/36.
- Arabic Presentation Forms-B glyphs used by the shaper: 14/14.
- Shaped with `ArabicTextShaper`: letters take isolated/final/initial/medial forms, lam-alef becomes one ligature, runs are ordered right to left and Latin digits stay left to right.
- Verification: every checked glyph exists in the font.

## Known differences from the reference image

- Cairo is replaced by the bundled font; letter shapes differ.
- The 4 px backdrop blur is not reproduced; panels keep the reference 88% alpha.
- Text anti-aliasing is produced by Unity's rasterizer, not by the browser.
- The `StatusText` error line is not in the JSON and is not measured.
- Part rows and comparison rows are live data; the reference shows two and four.

Result: all fixed elements are within 2 px.
