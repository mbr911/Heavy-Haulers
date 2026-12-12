# Heavy Haulers — Audio Asset Manifest

## Shipping status

Licensed audio files are committed under `Assets/HeavyHaulers/Audio/Runtime/`, and the Atbara editor authoring generator assigns the acquired clips to the starter truck, loading station and world ambience emitters. Unity has not yet run the generator or imported/played the clips in a scene, so runtime playback remains unverified.

Do not mark an audio layer complete merely because its controller exists.

## Acquisition requirements

For every acquired file, add one row containing:
- Exact original filename and SHA-256.
- Creator / recording source.
- Original source page URL and direct download date.
- License name and the exact license page URL.
- Original codec, sample rate, bit depth, channel count and duration.
- Any trim, loop-point, gain, channel or codec changes.
- Runtime filename, codec, target bitrate / quality and Unity import settings.
- Intended use (engine, road, hydraulics, loading, traffic, construction ambience, people, wind, birds, UI).

Prefer genuine field recordings for the truck and environment. AI-generated clips must be explicitly identified and must not be used as the primary heavy-diesel engine bed.

## Imported runtime assets

The following seven OGG files are now committed under `Assets/HeavyHaulers/Audio/Runtime/` on `chatgpt-edits`. They are sourced from the public `Robj1925/free-sfx-library` catalogue. Its `LICENSE-NOTES.md` states that the bundled plinkfx sounds and lavender-cc0-sounds collection are CC0 1.0; source license texts are included in that repository. Catalog metadata was used to retain original durations, sample rates and channel counts.

| Runtime file | Source file / creator | Original format | Intended use and limitation |
|---|---|---:|---|
| `Engine/engine_idle_loop.ogg` | plinkfx / Maximilian Feix | OGG, 3.0 s, 48 kHz, mono | Generic game engine idle loop; **not** a verified heavy-diesel recording. |
| `Engine/engine_start.ogg` | plinkfx / Maximilian Feix | OGG, 1.268 s, 48 kHz, mono | Generic engine-start cue; provisional. |
| `Engine/engine_rev_short.ogg` | plinkfx / Maximilian Feix | OGG, 0.817 s, 48 kHz, mono | Short generic rev cue; provisional. |
| `Effects/horn_short.ogg` | plinkfx / Maximilian Feix | OGG, 0.390 s, 48 kHz, mono | Generic short vehicle horn; not a DAF-specific horn recording. |
| `World/construction_site_loop.ogg` | 100 CC0 SFX #2 / rubberduck | OGG, 14.52 s, 48 kHz, stereo | Construction-site ambience loop. |
| `World/open_air_wind_loop.ogg` | plinkfx / Maximilian Feix | OGG, 3.0 s, 48 kHz, mono | General outdoor wind bed. |
| `Mechanical/machine_loop.ogg` | 100 CC0 SFX #2 / rubberduck | OGG, 7.558 s, 48 kHz, stereo | Generic machine loop assigned to the material-loading station; not a hydraulic cylinder recording. |

Upstream catalogue: https://github.com/Robj1925/free-sfx-library/blob/main/CATALOG.csv  
License notes: https://github.com/Robj1925/free-sfx-library/blob/main/LICENSE-NOTES.md  
License: CC0 1.0 Universal — https://creativecommons.org/publicdomain/zero/1.0/

The initial generic OGG engine and wind clips remain in the repository as unused alternatives. The current authoring mapping instead uses the recorded heavy-diesel idle/load/start clips, pneumatic brake cues, dirt/gravel/mud driving beds, and five world ambience layers. The material-loading station uses the generic machine loop. Unity import metadata is generated when the authoring workflow refreshes the AssetDatabase; the audio import postprocessor applies 32 kHz Vorbis compressed-in-memory settings and mono conversion for spatial vehicle/effect files.

## Remaining production audio gaps

These recordings establish a functioning first audio pass, but do not complete the target soundscape. Continue sourcing and wiring:
- Engine shutdown, more RPM/load bands and a matching DAF-era gearbox/clutch recording.
- Asphalt rolling, suspension/chassis impacts and more accurate pneumatic compressor / parking-brake recordings.
- A dedicated recorded dump-body hydraulic pump/cylinder remains outstanding; a generic CC0 industrial machine loop is assigned as a temporary movement bed. Concrete/mortar discharge and a true full-load gravel tipping recording also remain outstanding.
- Atbara/Sudan-specific traffic and Arabic worker voices. Current distant traffic is a Delhi street recording and the low-level people bed contains Hindi speech; both are temporary ambience placeholders, not local recordings.
- Birds and site-specific quarry / workshop machinery.

Do not describe generic game SFX as recorded DAF / heavy-truck audio.


## Recorded heavy-vehicle and city layers added

A second acquisition pass added genuine field recordings (all CC0 1.0) from Freesound, using the prepared MP3 runtime cuts in the public Heavy-Haul audio bank. Only audio files were reused; the original recordists and exact Freesound source pages are preserved below.

| Runtime file | Recording / creator | Source page | Intended runtime use |
|---|---|---|---|
| `Engine/heavy_diesel_idle.mp3` | Diesel Truck Idling Front.wav — ibirdfilm | https://freesound.org/people/ibirdfilm/sounds/128160/ | Heavy diesel idle loop |
| `Engine/heavy_diesel_load.mp3` | Truck big diesel engine working up a hill — kyles | https://freesound.org/people/kyles/sounds/637914/ | Engine load / sustained rev loop |
| `Engine/heavy_diesel_pullaway.mp3` | Dump trucks passing close and pulling away — kyles | https://freesound.org/people/kyles/sounds/637507/ | Random distant heavy-vehicle pass-by ambience |
| `Engine/heavy_diesel_start.mp3` | Truck big diesel water-tank start and pull-away — kyles | https://freesound.org/people/kyles/sounds/406886/ | Starter / engine-on cue |
| `Effects/air_brake_release.mp3` | Air brakes loud fade out — rabbydaw | https://freesound.org/people/rabbydaw/sounds/504865/ | Pneumatic brake release |
| `Effects/air_brake_burst.mp3` | Bus coach air-brake release — kyles | https://freesound.org/people/kyles/sounds/454420/ | Brake release at low-speed stop |
| `Effects/handbrake_apply.mp3` | Parking brake tighten and loosen — devy32 | https://freesound.org/people/devy32/sounds/439251/ | Handbrake cue (generic vehicle recording) |
| `Road/gravel_rolling.mp3` | Tires on Gravel Road 2 — OBXJohn | https://freesound.org/people/OBXJohn/sounds/251662/ | Gravel tyre / road loop |
| `Road/heavy_truck_dirt_rolling.mp3` | Heavy truck advancing over dirt — jusebago | https://freesound.org/people/jusebago/sounds/515042/ | Dirt and loose-sand driving loop |
| `Road/underbody_rocks.mp3` | Truck on dirt road, small rocks hitting underbody — kyles | https://freesound.org/people/kyles/sounds/637192/ | Intermittent rough-road impact cue on dirt, sand and gravel |
| `Road/mud_cabin_rattle.mp3` | Truck driving through mud puddles, onboard rattle — kyles | https://freesound.org/people/kyles/sounds/637196/ | Mud / rough-road cabin rattle loop |
| `World/desert_wind.mp3` | Wind with night cricket background — felix.blume | https://freesound.org/people/felix.blume/sounds/165526/ | Open-air wind bed |
| `World/day_insects.mp3` | Cicadas — dethrok | https://freesound.org/people/dethrok/sounds/272169/ | Low-level daytime insect ambience |
| `World/distant_urban_traffic.mp3` | Indian Street - Delhi.wav — grololo | https://freesound.org/people/grololo/sounds/34864/ | Distant traffic bed; generic South Asian city recording, not Atbara-specific |
| `World/distant_people_chatter.mp3` | Delhi World Book Fair crowd — Piotrek Zyla / SoundEnsemble | https://freesound.org/people/SoundEnsemble/sounds/516660/ | Very quiet distant human murmur; Hindi speech, not Sudanese Arabic, retained only as a temporary placeholder |

All listed Freesound recordings are marked CC0 1.0 in their source metadata. The source license is https://creativecommons.org/publicdomain/zero/1.0/. Runtime MP3s are pre-trimmed/normalized cuts from the source project's audio bank; this repository stores only the audio and the provenance needed to identify the original recordings.

The authoring now wires the genuine heavy-diesel idle/load/start, pneumatic brake cues, gravel/dirt/mud road beds, construction ambience, desert wind, insects, distant traffic and a low-volume people bed. The DAF runtime uses two engine sources so the idle and loaded engine recordings crossfade with throttle and road speed.


## Material discharge recordings added

| `Mechanical/hydraulic_machine_loop.ogg` | 100 CC0 SFX #2 — `sfx100v2_loop_machine_02.ogg` | CC0 1.0 | Generic industrial machine loop assigned to dump-body movement as a temporary pump-bed proxy; it is not a recorded dump-body hydraulic cylinder. |


| Runtime file | Recording / creator | Source page | License | Use |
|---|---|---|---|---|
| `Materials/flowing_sand_discharge.ogg` | Flowing Sand — SteveMeli | https://freesound.org/people/SteveMeli/sounds/215006/ | CC BY 3.0 | Recorded sand pouring; attribution retained. |
| `Materials/gravel_shovel_discharge.ogg` | Shovel stones — monotraum | https://freesound.org/people/monotraum/sounds/212039/ | CC0 1.0 | Stone / aggregate movement cue; a shovel-scale recording, not a full dump-body load. |

The DAF authoring maps these to sand and crushed-aggregate discharge events. The event rate limiter now waits for most of the clip duration before replaying, preventing the fixed-step material event from stacking many overlapping copies. Concrete and mortar discharge clips remain unassigned rather than playing a mismatched sand sound.


## UI confirmation recordings added

| Runtime file | Source pack / file | License | Runtime use |
|---|---|---|---|
| `UI/loading_complete.wav` | Wyzowl sfx-kit — `notification-success-soft.wav` | CC0 1.0 | Loading completion cue |
| `UI/delivery_complete.wav` | Wyzowl sfx-kit — `notification-success-ding-ding.wav` | CC0 1.0 | Contract delivery completion cue |

Upstream collection: https://github.com/Robj1925/free-sfx-library  
License notes identify the sfx-kit pack by Wyzowl as CC0 1.0: https://creativecommons.org/publicdomain/zero/1.0/

## Reviewed candidates (not downloaded / not bundled)

| Candidate | Intended use | Rights stated by source | Limitations |
|---|---|---|---|
| [Diesel Truck Idling Front.wav — ibirdfilm / Freesound 128160](https://freesound.org/people/ibirdfilm/sounds/128160/) | Heavy truck exterior idle | CC0 1.0 | 34.381 s, stereo 48 kHz / 24-bit; idle only, not an RPM/load loop. Freesound page currently requires login to download. |
| [trucksequence — beroland1 / Freesound](https://soundspool.com/sounds/trucksequence) | Start, idle, driving, air brakes, reverse beeps, horn, shutdown | CC0 1.0 | 3:11 stereo WAV, 44.1 kHz / 16-bit; single bucket-truck sequence, not clean isolated loops. Also indexed as a Pixabay MP3 under Pixabay Content License. |
| [Construction work — hardwareshaba / Freesound](https://soundspool.com/sounds/construction-work) | Distant construction activity, birds, animals and passing cars | CC0 1.0 | 2:43 stereo WAV, 96 kHz / 24-bit; strong rural field-recording candidate. |
| [Building site exterior ambience 1 — peridactyloptrix / Freesound](https://freesound.org/people/peridactyloptrix/sounds/221923/) | Construction tools, metal, scaffolding and worker voices | CC0 1.0 | 54.2 s stereo WAV, 48 kHz / 24-bit; suitable for a site emitter. |
| [Building site exterior ambience 2 — peridactyloptrix / Freesound](https://freesound.org/people/peridactyloptrix/sounds/221924/) | Longer construction-site ambience with workers | CC0 1.0 | 1:28.9 stereo WAV, 48 kHz / 24-bit; useful alternate layer. |
| [Traffic in West Africa — babybus / Freesound](https://soundspool.com/sounds/traffic-in-west-africa) | African urban traffic, birds and traffic direction | CC0 1.0 | 1:00 mono M4A, 44.1 kHz; regional ambience candidate, not specifically Sudan. |
| [Outdoor moving machinery / beeps / wind — JW_Audio / Freesound 829018](https://freesound.org/people/JW_Audio/sounds/829018/) | Construction vehicle activity and site atmosphere | CC0 1.0 | 2:05 stereo WAV, 96 kHz / 24-bit; 69.1 MB source should be trimmed and downsampled for Android. |
| [Diesel-drive — fastson / Freesound](https://soundspool.com/sounds/diesel-drive) | Diesel idle and acceleration texture | CC0 1.0 | 4:00 stereo WAV, 48 kHz / 16-bit; recording is a TDI car engine, not a heavy truck. |
| [Diesel Truck Idling — Soundza](https://soundza.com/sound/diesel-truck-idling) | Heavy truck exterior idle | CC0 / commercial use stated | 34 s, 48 kHz / 24-bit; Soundza download API requires an account key for non-sample downloads. |
| [Truck Engine Start 08 — SFXMint](https://sfxmint.com/sounds/truck-08) | Temporary starter one-shot only | CC0 1.0 stated | AI-generated; not suitable as the main engine recording. |

## Current acquisition blocker

The accessible source pages provide metadata and preview players, but this execution environment has no outbound file-download access and no authenticated Soundza download key. No preview-only file has been substituted for a licensed production asset. Continue acquisition when a direct downloadable file or an approved source connection is available.

## Runtime import targets

- `Assets/HeavyHaulers/Audio/Source/` — originals retained for provenance.
- `Assets/HeavyHaulers/Audio/Runtime/` — Android-ready compressed clips.
- `Assets/HeavyHaulers/Audio/Previews/` — short review samples for the project owner.

Recommended runtime defaults: mono for spatial one-shots, short seamless mono loops for spatial emitters, stereo only for broad non-spatial ambience, Vorbis compression for longer ambience and ADPCM / Vorbis for short effects as appropriate. Final import quality and memory use must be checked on the target Android device.


## African street and market ambience assets — 2026-12-12

Three additional runtime recordings are present in the repository:

| Runtime file | Authored use | Provenance status |
|---|---|---|
| `World/african_street_traffic.mp3` | Spatial street-traffic ambience in the Atbara MVP authoring | Source page, recordist and exact licence metadata are not recorded in the current Git commit; verify before distribution. |
| `World/african_people_ambience.mp3` | Low-level nearby people ambience | Source page, recordist and exact licence metadata are not recorded in the current Git commit; verify before distribution. |
| `World/african_market_hawkers.mp3` | Separate low-volume market-activity emitter | Source page, recordist and exact licence metadata are not recorded in the current Git commit; verify before distribution. |

The Atbara MVP scene authoring now uses these files instead of the earlier Delhi traffic and Hindi crowd placeholders, and adds a separate market-activity layer. These recordings are described only as African ambience: they are not verified as Sudanese or Atbara field recordings. The generator source change does not mean the Unity scene has been regenerated or playback tested.
