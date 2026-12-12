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
| Diesel Truck Idling Front.wav — ibirdfilm / Freesound 128160 | Heavy truck exterior idle | CC0 1.0 | 34.381 s, stereo 48 kHz / 24-bit; idle only, not an RPM/load loop. Freesound page currently requires login to download. |
| trucksequence — beroland1 / Freesound | Start, idle, driving, air brakes, reverse beeps, horn, shutdown | CC0 1.0 | 3:11 stereo WAV, 44.1 kHz / 16-bit; single bucket-truck sequence, not clean isolated loops. |
| Diesel-drive — fastson / Freesound | Diesel idle and acceleration texture | CC0 1.0 | 4:00 stereo WAV, 48 kHz / 16-bit; recording is a TDI car engine, not a heavy truck. |
| Diesel Truck Idling — Soundza | Heavy truck exterior idle | CC0 / commercial use stated | 34 s, 48 kHz / 24-bit; Soundza download API requires an account key for non-sample downloads. |
| Truck Engine Start 08 — SFXMint | Temporary starter one-shot only | CC0 1.0 stated | AI-generated; not suitable as the main engine recording. |

## Current acquisition blocker

The accessible source pages provide metadata and preview players, but this execution environment has no outbound file-download access and no authenticated Soundza download key. No preview-only file has been substituted for a licensed production asset. Continue acquisition when a direct downloadable file or an approved source connection is available.

## Runtime import targets

- `Assets/HeavyHaulers/Audio/Source/` — originals retained for provenance.
- `Assets/HeavyHaulers/Audio/Runtime/` — Android-ready compressed clips.
- `Assets/HeavyHaulers/Audio/Previews/` — short review samples for the project owner.

Recommended runtime defaults: mono for spatial one-shots, short seamless mono loops for spatial emitters, stereo only for broad non-spatial ambience, Vorbis compression for longer ambience and ADPCM / Vorbis for short effects as appropriate. Final import quality and memory use must be checked on the target Android device.
