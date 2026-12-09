# World Regions and Geographic Scale

## Current decision boundary

The project has not committed to a full-Sudan map, a fixed city list, or a final real-world travel scale. The current 5×5 terrain prototype is only a technical test area, not the size of the finished game world.

## Data-driven regions

A region can represent wilderness, rural land, an urban area, an industrial zone, a route corridor or a loading area. It owns an explicit list of chunk coordinates rather than a rectangular boundary, so its shape can follow a river, settlement, road network or irregular terrain. A chunk can belong to at most one region. Connected regions are declared by stable ID and validated.

This allows the world to begin with one playable district and grow into connected districts, cities and long-distance corridors without changing chunk streaming. The world remains continuous while chunks load internally.

Create a catalog through Assets → Create → Heavy Haulers → World → Region Catalog. Give each region a unique ID, display name, kind, chunk list and connected region IDs. Assign it to the optional Region Catalog field on WorldChunkStreamer. Subscribe to RegionChanged for district names, map labels, ambient audio or mission context. A null event value means the truck entered an unassigned chunk.

The catalog labels and connects authored chunks; it does not create terrain, roads or city assets, and it does not impose invisible movement barriers.

## Geographic content policy

The prototype is not a scaled copy of all Sudan. A later plan may combine selected real places with compressed travel distances and fictional connecting countryside. Exact city coverage, country-wide extent, route lengths and scale remain undecided until explicitly approved. Procedural terrain noise is not geographic survey data.
