# Road Network Catalog and Junction Authoring

The road network is authored as data and does not define the size or final geography of the open world.

## Road sections and routes

1. Create road sections with `RoadSurfaceSection` and generate their meshes using the component Inspector.
2. Create a catalog through **Assets → Create → Heavy Haulers → World → Road Network Catalog**.
3. Add route definitions. Give each route a stable unique ID, optionally identify its start/end region IDs, choose whether it is two-way, and assign its road sections in driving order.
4. Keep consecutive section endpoints and widths aligned. The catalog validator checks their world-space endpoint separation and authored width difference.

## Junction geometry

1. Create a GameObject and add `RoadJunction`.
2. Assign a stable junction ID and a SurfaceGrip profile.
3. Add at least three approaches. Each approach defines the local center of its road mouth, its outward horizontal direction, road width and crossfall.
4. Use **Generate / Update Junction Mesh Asset** in the Inspector. The generated mesh is assigned to both MeshFilter and MeshCollider and receives the selected SurfaceGrip profile.
5. Add the RoadJunction component to the catalog's junction list.
6. Add route connections and reference the same junction ID from each connection that meets there.

The current junction generator creates one triangulated convex surface from the outer edges of the approach mouths. It blends approach elevations toward a central height and applies each approach's crossfall at its mouth. This is a practical base for compact junctions, but highly irregular, skewed or non-convex multi-road layouts need a future constrained triangulation/road-edge authoring workflow. Ensure the road section mouths meet the generated junction perimeter in the Unity scene; the generator does not automatically trim road sections or snap their transforms.

## Validation

Select the catalog asset and press **Validate Road Network** in its Inspector. It reports:
- Missing or duplicate route IDs.
- Routes without sections and null section entries.
- Gaps/offsets between consecutive section endpoints beyond the configured tolerance.
- Abrupt road-width changes between consecutive sections.
- Missing/duplicate junction IDs and junctions with fewer than three approaches.
- Missing/duplicate connection IDs, missing junction IDs, and references to unknown routes or junctions.

## Design boundaries

- A route is an optional navigational description, not a collider barrier or a required driving corridor.
- Trucks can leave the road network and travel over open terrain.
- Mixed surfaces and damage remain properties of individual road sections; a route can contain asphalt, dirt, gravel, sand, mud, damaged stretches, or deliberately omitted road sections.
- Region IDs are optional metadata. This catalog does not create regions, select cities, define coordinates, or decide world scale.
- Route connections describe graph connectivity for future navigation; they do not automatically create turn lanes, traffic rules, GPS routing or junction meshes beyond the separately authored RoadJunction component.
- The catalog and junction mesh are authoring foundations. Production routes, traffic, pathfinding and final junction shaping remain separate follow-up work.
