# Procedural Prototype Terrain

## Generate the first terrain set

1. Open the project in Unity 6.6 and wait for script compilation.
2. Select **Heavy Haulers → World → Generate Prototype Terrain (5x5)**.
3. Confirm. The tool creates or replaces assets only inside `Assets/HeavyHaulers/GeneratedWorld`.
4. Inspect `WorldChunkCatalog.asset`: it contains 25 chunks at coordinates -2..2 on both axes.
5. Add `WorldChunkStreamer` to a world bootstrap object, assign the catalog and active truck transform, and keep chunk size at 256 metres.

The command uses fixed seed 481516 and a shared world-space height function with 129×129 heightmaps. Neighboring chunks sample identical world coordinates along shared edges, giving deterministic matching border heights. Unity creates the TerrainData, prefab, SurfaceGrip profile and catalog assets when the command runs.

## Surface profiles

Each chunk has a `SurfaceGripSurface` on the same root GameObject as its TerrainCollider. The deterministic layout distributes asphalt, compacted dirt, loose sand, gravel and mud by chunk coordinate.

All initial grip, resistance and sink values are **prototype tuning values only**. They are not measured soil coefficients, manufacturer specifications or calibrated tyre/soil test results. The generator creates broad material regions per chunk; it does not paint mixed material patches within each terrain.

## Scope and limitations

This is a generic Sudan-inspired dryland terrain prototype, not a geographically surveyed map of Khartoum, Omdurman, Bahri or Atbara. Roads, settlements, bridges, loading yards, vegetation, terrain textures and a bootstrap scene are not generated. The terrain is open and driveable away from roads; roads will be a separate easier/faster driving surface, not movement boundaries.

Regeneration replaces generated assets inside this dedicated output folder. Do not store hand-authored assets there.
