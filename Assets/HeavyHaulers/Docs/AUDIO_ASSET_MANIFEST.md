# Heavy Haulers — Audio Asset Manifest

## Shipping status

No external audio recordings have been imported into this repository yet. Runtime audio controllers and event hooks are committed, but all clip references remain unassigned until licensed source files are acquired and imported through Unity.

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
