# Heavy Haulers — UI visual reference (ground truth)

Source of truth: `HeavyHaulers_UI_Design_Book.html`. Reference canvas: **1920 x 1080** (16:9, landscape). In the HTML, `1em = 1.55% of frame width = 29.76 px` at 1920 wide.
The PNGs in this folder are renders of the HTML at exactly 1920x1080. `ui_layout_1920x1080.json` lists every visible element (x, y, w, h in px, relative to the frame) per screen/state.
NOTE: the PNGs were rendered with a fallback font (the design font Cairo could not be downloaded in the render environment). Text metrics may differ slightly; positions in the JSON are authoritative for layout.

## Colours (exact)
bg #1f1c19 | panel rgba(40,35,30,.88) | line #5b5144 | text #f2ebdc | muted #aa9e88 | amber (accent) #f0a82e | ok #8ab870 | bad #d9573f | warning text #ff8a70 | range switch #ff6a50
Scene gradient (HUD mock only, not part of the UI): replace with the real camera.

## Glass surface (pedals, knob, round buttons, pills, pause card)
background: linear-gradient(135deg, rgba(255,255,255,.26), rgba(255,255,255,.07)); backdrop blur 10px + saturate 1.3; border 1px rgba(255,255,255,.32); shadow 0 .5em 1.4em rgba(0,0,0,.28) + inset 0 1px 0 rgba(255,255,255,.4).
Gear gate pop-up: NO glass, NO border, NO background: rails (stroke rgba(255,255,255,.5), width 2.6/100 of the panel) + nodes only, drop shadow 0 1px 3px rgba(0,0,0,.6).

## Key sizes at 1920x1080 (em -> px)
Steering wheel 280 px | gear knob 167 px | gear gate panel 357 px square, centred on the knob's vertical axis | dial (speed/RPM) 625 px square | minimap 357 px (no frame, radial feather 48%->70%) | round buttons 77 px | brake 185x173 | throttle stack width 167 (throttle height 253, clutch collapsed 77 / expanded 193) | corner radius panels 15; pills fully round.
Pedal behaviour: tilt = perspective(26em) rotateX(p * 24deg), origin bottom; fill height = p * 100%; brightness 1 - p*.22.

## Fidelity rules
1. Match the PNG for each state. Positions/sizes from the JSON within +-2 px at 1920x1080; colours exactly as above.
2. Where Unity cannot match (backdrop blur needs a renderer feature or baked blur; font rendering; HTML anti-aliasing), list the exact deviation in `Docs/UI_FIDELITY_REPORT.md`.
3. Real data (prices, specs, gate patterns) comes from the project systems; the numbers in the PNGs are placeholders.
