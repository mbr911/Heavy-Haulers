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

## Implemented runtime audio wiring (source files and authoring code committed; Unity scene generation pending)

- Recorded heavy-diesel idle and loaded-engine loops crossfade using live RPM, throttle and road-speed telemetry; a recorded truck-diesel start cue plays when the truck instance starts.
- Rolling loop selection from the dominant contacted wheel surface: asphalt, compacted dirt, loose sand, gravel and mud (with dirt fallback clips).
- Pneumatic air-brake release / stop burst, handbrake and horn one-shot hooks. A matching recorded gearbox/clutch cue is still missing.
- Dump-body hydraulic loop follows actual pivot movement while raising or lowering.
- Material-discharge one-shots are selected by sand, aggregate, concrete or mortar and rate-limited so the fixed-step payload event cannot spam dozens of sounds per second.
- Material-loading machine loop and completion cue, recorded sand-pour and aggregate-movement one-shots on discharge events, plus a delivery-complete confirmation cue. Concrete/mortar unloading and a full-load gravel tipping recording still need suitable recordings.
- Persistent independent engine, effects and ambience volume preferences; settings generator creates separate sliders.
- World ambience layers can now be placed at local world emitters rather than all originating at the service object's origin.
- `HeavyHaulersAudioImportSettings` applies 32 kHz Vorbis compressed-in-memory import defaults to curated files under `Audio/Runtime`, with mono conversion for `Spatial` and `OneShots` folders; source recordings remain untouched.

Recorded MP3/OGG files are committed and the Atbara authoring generator assigns them to the starter truck, loading station and six world ambience emitters. The former Delhi traffic and Hindi crowd placeholders are no longer assigned by the MVP generator: African street traffic, people ambience and market activity clips are used instead. Their exact source-page, recordist and licence metadata still need to be added to the manifest before distribution; they are not verified as Sudanese/Atbara recordings. The Unity scene has not been generated and no build, audio import validation or device playback test has been run yet.

## Atbara world ambience

- Town bed: the MVP authoring now uses African street-traffic and people-ambience clips, plus a separate low-volume market-activity emitter. These are regional texture placeholders, not verified Sudanese/Atbara field recordings; retain diffuse levels and verify each file's commercial-use rights and provenance before shipping.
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

## Candidate sound sources reviewed (12 Dec 2026)

These are candidate source recordings, not yet imported into the Unity project. Confirm the individual file page and licence again at acquisition time, then record the exact downloaded filename and checksum in the asset manifest.

| Intended use | Candidate | Rights / limitations |
|---|---|---|
| Truck diesel running / road depot | [Truck Diesel Engine 17 — SFXMint](https://sfxmint.com/sounds/car-engine-start-17) | Page states CC0 1.0, commercial use, no attribution; short 8-second AI-generated effect, not a complete RPM-layered engine recording. |
| Engine start | [Engine Start Truck 08 — SFXMint](https://sfxmint.com/sounds/truck-08) | Page states CC0 1.0 and commercial use; 3.9-second AI-generated starter effect. |
| Idle loop candidate | [Diesel Truck Idling — Soundza](https://soundza.com/sound/diesel-truck-idling) | Page states CC0 and commercial use; 34-second WAV. Verify the original file metadata and licence page before bundling. |
| Construction ambience | [Busy Construction Site 04 — SFXMint](https://sfxmint.com/sounds/construction-site-04) | Page states CC0 1.0 and commercial use; 7.4-second AI-generated ambience. |
| Construction / city ambience texture | [Selekt Industrial Sound Lab](https://selektaudio.com/sound-lab/textures/industrial) | Catalogue labels samples CC0; select and verify each individual item before use. |

The short SFXMint clips can provide initial feedback layers, but they are not a substitute for a convincing heavy-truck engine recording with independent idle, acceleration, deceleration and load layers. Do not loop a one-shot starter or a non-looping construction effect as if it were a continuous authentic recording.
