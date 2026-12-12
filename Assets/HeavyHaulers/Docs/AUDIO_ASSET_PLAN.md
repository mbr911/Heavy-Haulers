# Heavy Haulers — MVP Audio Plan

## Goal

The Atbara opening release must not ship as a silent driving simulator. Audio is part of the playable loop and must be budgeted alongside the truck, world and UI. The first release uses one starter DAF prototype, one launch city and daytime ambience.

## Vehicle sound layers

| Layer | Required recording / source | Runtime behavior |
|---|---|---|
| Diesel engine | Licensed heavy diesel engine recording with idle, low/mid/high RPM and load variation | Continuous RPM-driven loop; pitch and gain follow live telemetry |
| Starter and shutdown | Separate starter crank and engine stop recordings | One-shot at engine state transitions |
| Gearbox | Gear engagement and shift/clutch recordings | One-shot on gear change |
| Pneumatic brakes | Air release / brake hiss, compressor cycling and parking brake | Triggered from brake-system state |
| Tyres and road | Separate asphalt, compacted dirt, loose sand and gravel rolling recordings | Speed and surface-dependent loops |
| Suspension | Chassis rattle, bumps and suspension travel | Triggered by wheel impact / chassis movement |
| Dump body | Hydraulic pump, cylinder movement, tailgate and body settling | Plays only while the body mechanism operates |
| Material handling | Sand loading, aggregate loading and granular unloading | Triggered by station and discharge events |
| Horn | Heavy truck horn | Driver input |

## Atbara world ambience

- Town bed: distant Sudanese town traffic, diffuse human activity and occasional distant horns.
- Road traffic: individual vehicles passing with spatial movement, not a constant loud loop.
- Construction site: workers at a distance, tools, metal impacts, reversing warning beeps and machinery.
- Quarry / stockpile: loader or conveyor motor, aggregate movement and falling sand/gravel.
- Workshop: metal tools, air tools and occasional compressor activity.
- Natural bed: dry wind, birds and subtle environmental details.
- Avoid intelligible dialogue loops and repetitive close-up voices; keep people diffuse and spatially placed.

## UI and feedback

- Distinct, short UI confirmation, navigation, warning, contract accepted, loading started/completed and delivery reward sounds.
- Audio settings must expose master, engine, effects, ambience and UI levels, plus mute.
- Use audio ducking for warnings and important feedback. Pause menu must pause gameplay layers without leaving loops stuck.

## Mobile performance and mix

- Use compressed Vorbis/ADPCM assets as appropriate; mono for spatial one-shots and stereo only for non-spatial beds.
- Keep loops short and seamless; avoid dozens of simultaneous sources. Pool one-shots and cap ambient emitters.
- Use distance attenuation and priority limits. The engine remains foreground; ambience must not mask gear, brake or warning cues.
- The city ambience should fade by location; construction and quarry beds should be audible only near their sites.
- No audio should be represented as present until its licensed source file is imported and assigned.

## Rights and provenance

Use original recordings or assets with explicit commercial-use permission. Preserve source URL, creator, licence, download date, attribution text and any modification notes in an asset manifest. Do not assume that an asset marked “free” permits commercial game distribution.

## MVP acceptance checklist

- [ ] Engine starts, idles, revs under throttle/load, and shuts down distinctly.
- [ ] Gear changes and clutch engagement are audible without excessive repetition.
- [ ] Air brake and parking brake cues match the truck's configured brake architecture.
- [ ] Tyre sound changes across asphalt, dirt, sand and gravel.
- [ ] Dump hydraulics, loading and unloading are audible only during the relevant action.
- [ ] Town, traffic, construction, quarry, workshop, wind and birds establish a living Atbara soundscape.
- [ ] Audio categories, mute, pause/resume and distance attenuation work on Android.
- [ ] Every shipped clip has verified commercial-use rights and a provenance entry.
