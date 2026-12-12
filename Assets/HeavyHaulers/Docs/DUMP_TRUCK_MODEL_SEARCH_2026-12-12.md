# Heavy Haulers — Dump Truck 3D Model Search (2026-12-12)

**Repository:** `mbr911/Heavy-Haulers`  
**Branch:** `chatgpt-edits`  
**Purpose:** Find a legally usable, mobile-suitable dump-truck model that genuinely fits the approved Heavy Haulers fleet and first-release gameplay. This is a research and selection record, not proof of purchase, download, import, rigging or Unity validation.

## Decision summary

**No publicly listed ready-made model found in this search is an acceptable direct replacement for the approved DAF 1600 F218 MVP truck.** Exact searches for DAF 1600 / F218 / tipper, Toyota DA116 1976, Hino ZS 4041, Renault Kerax, Shacman F3000 and Ural NEXT 5557 did not reveal a verified, game-ready exact model for the starter DAF. A DAF A1600 STL printable model exists, but it is a print-oriented STL rather than a complete, game-ready FBX vehicle.

Do not silently replace the DAF MVP identity with a different axle layout or cab style just because an asset is available.

## Best candidates found

### A. Classic Dump Truck — MSWoodvine (CGTrader / RenderHub / Fab)

- Listing: https://www.cgtrader.com/3d-models/vehicle/truck/classic-dump-truck
- Alternate listing/details: https://www.renderhub.com/mswoodvine/classic-dump-truck
- Preview: https://sketchfab.com/3d-models/classic-dump-truck-low-poly-c705d7ab5c254c4fb5216a4c34e4e396
- Listed price on CGTrader: approximately US$34.99 at search time (discounted from US$49.99); RenderHub showed US$49.99. Confirm current price and terms before any purchase.
- 20,220 polygons / 39,233 triangles; 23,782 vertices.
- FBX, Blender, MAX and OBJ; PBR maps; separate doors, wheels, steering wheel, dump box, soil, cover and interior; three variants (empty/full/covered).
- Game-ready listing; not pre-rigged or animated. The truck body, wheels and steering would still need Unity-side rigging/physics setup.
- Textures include 4K body/chassis/interior/dump maps and 2K wheel/glass maps; downscale/atlas for Android.
- Visual identity: long-bonnet classic heavy dump truck. This silhouette is closer to the project's older-truck/Sudanese construction-world direction and could be a useful future generic/Toyota-era visual basis.
- **Mismatch:** generic American-style branded classic truck, not DAF 1600 F218; preview appears to show a multi-axle heavy chassis, not the approved provisional DAF 4x2. It must not be relabelled as a real Toyota or DAF.
- Licence: seller listing describes royalty-free/commercial use, but exact marketplace licence and restrictions must be saved and reviewed before purchase. No resale/redistribution of the source asset.

**Assessment:** Best visual/parts-separated candidate for a future classic long-bonnet truck, but not a drop-in DAF MVP vehicle.

### B. Tipper Dump Truck 6x4 — ZarrarAbbas (itch.io)

- Listing: https://zarrarabbas.itch.io/tipper-dump-truck-6x4-3d-model
- Price shown: US$4.99 minimum.
- FBX, GLB, Blender, OBJ and PBR textures; 74 MB ZIP.
- 128,390 triangles LOD0, 70,466 LOD1, 16,502 LOD2.
- Animated clips included; advertised as tested in Unity and Unreal by the seller.
- Explicit 6x4 configuration; good fit for a future medium/heavy construction truck, not the provisional DAF 4x2 starter.
- **Unknowns:** cab interior detail, exact mesh separation, hydraulic/tailgate rig behavior and exact commercial licence terms need package inspection.
  
**Assessment:** Strong practical future-fleet candidate, but not a starter DAF replacement.

### C. 8x4 Tipper Dump Truck Rigged Animated — TurboSquid

- Listing: https://www.turbosquid.com/3d-models/3d-8x4-tipper-dump-truck-rigged-animated-2654115
- Price shown: US$38; FBX 2020 and Blender 5.2.
- 92,820 triangles LOD0, 46,406 LOD1, 23,206 LOD2; 21 PBR materials.
- 25-bone mechanical rig; wheel spin, steering, body tilt, tailgate lock and doors; 10 animation clips including live-control parameter clips.
- Explicit generic European 8x4 truck; 8.90 × 3.32 × 3.78 m.
- **Mismatch:** four axles / 8x4; significantly heavier class and not DAF 1600 F218. LOD0 and 21 materials need mobile budget review.
  
**Assessment:** Best advertised ready-rigging feature set for a future heavy fleet truck, not the MVP starter.

### D. Dump Truck — Poly Molly (free commercial-use model)

- Listing: https://polymolly.dev/model/dump-truck
- 4,416 triangles LOD0; 2,552 LOD1; 1,646 LOD2.
- Nine meshes, three colliders and six named sockets; wheel nodes are separate; adjustable 0–50° tipping, front ram and swinging tailgate.
- FBX export is available with a free account; GLB is direct. The site states commercial use is included under its Free License with no attribution required.
- Flat-front cab, generic construction-site styling; real-world size 2.54 × 8.66 × 3.32 m.
- **Mismatch:** simplified low-poly presentation and generic flat-front cab; not a recognizable DAF F218 or one of the approved trucks. No detailed player-cab interior is promised in the listing.
  
**Assessment:** Excellent lightweight construction-site prop / traffic prototype and useful mechanics reference, but not the hero player truck for the intended higher-realism launch.

### E. URAL 5557 — Free3D / TurboSquid

- Free3D listing: https://free3d.com/3d-model/ural-5557-3250.html
- TurboSquid listing: https://www.turbosquid.com/3d-models/obj-soviet-truck-ural-5557/836989
- Exact Ural 5557 family match; FBX available.
- About 101,067 polygons / 120,744 vertices; no textures and not game-ready according to the listing.
- TurboSquid page marks editorial-use restrictions for depicted intellectual property; do not assume commercial game use is permitted.
  
**Assessment:** Correct family, poor mobile/readiness/licensing candidate until proven otherwise.

### F. Renault Kerax 8x4 450 DXi — 3D Baza

- Listing: https://3d-baza.com/tipper-renault-dump-truck-350784
- FBX listed; archive 28.38 MB; 258,142 polygons / 247,231 vertices.
- Four-axle 8x4, not the approved 6x4 Renault Kerax 380.34 configuration; rigging/animation not declared.
  
**Assessment:** Not suitable as-is; expensive optimization and axle/configuration correction risk.

### G. Shacman F3000

- Search surfaced a Shacman F3000 2026 model at https://3dmodels.org/3d-models/shacman-f3000-2026/
- FBX and many source formats advertised; parts separated and materials editable.
- Base listing around €225, with additional costs for low-poly optimization, UVs, PBR texturing, detailed interior and Unity package. The advertised model is the 2026 F3000, not necessarily the older Sudan-style F3000 reference approved for our fleet.
  
**Assessment:** Exact name family but version/visual match and final mobile-ready cost are unresolved. Do not purchase before confirming reference match and total deliverables.

## Search coverage and fleet result

| Approved fleet member | Search outcome |
|---|---|
| DAF 1600 F218 (MVP) | No verified game-ready exact model found. A printable DAF A1600 STL exists, but it is not a suitable complete game vehicle. |
| Toyota DA116 (1976, long bonnet) | No exact DA116 game-ready model found. The generic Classic Dump Truck has a potentially useful long-bonnet silhouette but is not a Toyota. |
| Shacman F3000 6x4 | F3000-labelled 2026 asset exists; exact era/visual reference and total mobile-prep cost unresolved. |
| Renault Kerax 380.34 6x4 | A Kerax 8x4 model exists, but axle/build mismatch; no exact 6x4 380.34 model confirmed. |
| Hino 700 ZS 4041 6x4 | No exact game-ready model found. Hino 700-series printable parts are not a complete game asset. |
| Ural NEXT 55571-5121-74 6x6 | Ural 5557 model exists, but old variant, untextured, ~101k polygons and licensing uncertainty. |

## Technical selection

1. **Do not replace the DAF 1600 F218 MVP with any candidate above yet.** The current candidates either mismatch the approved starter's cab/axles or need significant custom modelling. Switching the first truck now would change the product decision and invalidate existing DAF-specific work.
2. Keep the existing DAF identity and its already supplied high-poly Meshy model as the reference source, but do not use that 3.15M-triangle FBX directly on Android. A retopology/optimization pass is still needed.
3. Keep the **Classic Dump Truck** as the best visual/parts-separated candidate for a later generic classic long-bonnet truck, subject to licence and axle verification.
4. Keep the **ZarrarAbbas 6x4** and **TurboSquid 8x4** models as future heavy-fleet candidates only after package/rig inspection and mobile optimization.
5. Use the **Poly Molly** model only for lightweight construction-site traffic/props or a mechanics prototype, not as the hero truck.
6. No asset has been purchased, downloaded, added to Git, imported into Unity, rigged, or device-tested during this search. No purchase was made on the owner's behalf.

## Next actionable gate

The next meaningful step is to obtain a true DAF 1600 F218-compatible source mesh (or an authorized conversion/commission based on the approved reference) and run a mesh/rig/texture inspection outside Unity before import. If no such source can be obtained, present a clear decision to the owner before changing the approved starter truck identity.
