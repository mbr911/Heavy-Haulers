# Road Network Catalog

The road network is authored as data and does not define the size or final geography of the open world.

## Authoring workflow

1. Create road sections with `RoadSurfaceSection` and generate their meshes using the component Inspector.
2. Create a catalog through **Assets → Create → Heavy Haulers → World → Road Network Catalog**.
3. Add route definitions. Give each route a stable unique ID, optionally identify its start/end region IDs, choose whether it is two-way, and assign its road sections in driving order.
4. Add route connections to describe junctions between route IDs. Each connection has a unique ID and a junction ID so later routing and map authoring can refer to the same junction.
5. Select the catalog asset and press **Validate Road Network** in its Inspector before using the catalog.

## Validation

The catalog reports:
- Missing or duplicate route IDs.
- Routes without sections and null section entries.
- Gaps/offsets between consecutive section endpoints beyond the configured tolerance.
- Abrupt road-width changes between consecutive sections.
- Missing/duplicate connection IDs, missing junction IDs, and connections that reference unknown routes or connect a route to itself.

The endpoint join check compares world-space positions, so adjoining sections may use different local transforms. Width is compared in metres as authored by each section.

## Design boundaries

- A route is an optional navigational description, not a collider barrier or a required driving corridor.
- Trucks can leave the road network and travel over open terrain.
- Mixed surfaces and damage remain properties of individual road sections; a route can contain asphalt, dirt, gravel, sand, mud, damaged stretches, or deliberately omitted road sections.
- Region IDs are optional metadata. This catalog does not create regions, select cities, define coordinates, or decide world scale.
- Route connections describe graph connectivity for future navigation; they do not automatically snap geometry together or generate junction meshes.
- The catalog is a data/validation foundation. Runtime GPS, pathfinding, traffic, road authoring scenes and production routes remain separate follow-up work.
