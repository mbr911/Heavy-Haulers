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

## Graph route planning

Use `RoadRoutePlanner` with a `RoadNetworkCatalog` to request a plan between a start route ID and a destination route ID. The returned `RoadRoutePlan` contains the ordered route IDs and the connection IDs used to move between them.

- Connections are traversable from `fromRouteId` to `toRouteId`; a connection marked bidirectional can also be traversed in reverse.
- The planner uses breadth-first search, so it finds a path with the fewest authored route connections.
- Every connection currently has equal provisional cost. This is a topology-only baseline, not a real distance, travel-time, fuel, terrain or vehicle-capability estimate.
- The plan reports explicit statuses for missing catalogs/routes and disconnected destinations.
- A route plan is advisory data. It does not constrain truck movement or create road barriers.

## Runtime navigation tracking

Add `RoadNavigationTracker` to a scene object, assign the active truck Transform and the road catalog, then set a destination route ID with `SetDestination` or the Inspector field. Read its `Snapshot` or subscribe to `NavigationUpdated`.

- The tracker compares the truck position with the nearest authored route centerline and exposes the nearest route, distance to the road, approximate direction to the destination route and a movement trend.
- If the truck leaves the configured road-capture distance, the tracker reports whether its straight-line distance to the destination route is decreasing or stable/increasing. This is only a directional hint, not proof that the terrain between the truck and destination is passable.
- When the truck comes within the capture distance of a known route, the tracker reports a one-update `RejoinedRoadNetwork` state and produces a new graph plan from that route to the destination. It does not force the truck back to the previous route.
- Centerline proximity in `RoadNavigationTracker` still uses straight segments between authored control points. The separate `RoadNavigationRouteView` samples curved Catmull-Rom centerlines for its rendered route line; this does not change tracking accuracy. Actual off-road terrain traversal, obstacle/slope checks and a complete map UI are not implemented.
- Configure the capture distance to suit the authored road width and desired snap tolerance. Avoid treating nearby parallel roads as a confirmed junction; the road graph still controls which route transitions are valid.

## Route visualization prototype

Add `RoadNavigationRouteView` to a scene object and assign the active `RoadNavigationTracker`, the same `RoadNetworkCatalog`, and two configured `LineRenderer` components. Assign the truck Transform as `truckMarker`.

- The route line displays the latest successful graph plan. It remains visible while the truck is off-road and updates when the tracker publishes a new successful plan after rejoining a known route.
- Road sections are sampled along their curved Catmull-Rom centerlines for a smoother visual line. This sampling is visual only; it does not claim that the line is a drivable corridor.
- The second line is a short destination-bearing cue from the truck while off-road. It deliberately does not extend all the way to the destination, so it is not mistaken for a traversable shortcut.
- `CurrentState` exposes the latest navigation state for a future HUD. The assigned truck Transform is the position marker; the component does not create a minimap, labels, camera or UI Canvas.
- Configure the two LineRenderers' materials, widths and colors in Unity. The route view is a scene component prototype and has not been wired into a production scene.


## Borderless navigation minimap HUD

Add `NavigationMinimapHUD` to a `RectTransform` child under the active screen-space Canvas. Assign the active `RoadNavigationTracker`, `RoadNetworkCatalog` and truck Transform. The component creates its own square minimap view at the lower-left of its parent Canvas, without a visible frame or panel.\n\n- A runtime top-down orthographic camera follows the truck and rotates with its heading. Its RenderTexture is displayed through the `HeavyHaulers/Navigation/Soft Fade Map` shader, which fades the map edges into the gameplay image.
- The truck remains centered and points toward the top of the map. The blue route uses the latest successful graph plan; a short amber bearing cue appears while off-road, and the destination marker is positioned toward the destination route.
- Map range, screen size/offset, render resolution, culling mask, route tint and marker tint are Inspector settings. The default map range is 180 metres and the default display size is 270 by 270 Canvas units.
- Put world geometry on layers included by the minimap camera culling mask. The UI layer is excluded automatically. The minimap camera renders only to its private RenderTexture.
- The component must be placed under a Canvas and assigned its references in a scene. This repository change provides the reusable HUD implementation, not a finished scene prefab or production scene wiring.
- Off-road bearing remains directional guidance only; it does not imply that the terrain between the truck and destination is traversable.


### Editor setup wizard

Open **Heavy Haulers → Navigation → Minimap Setup**. Choose an existing gameplay Canvas (or leave it empty to create a screen-space overlay Canvas), then assign the active `RoadNavigationTracker`, `RoadNetworkCatalog` and truck Transform. Press **Create Minimap HUD**.

The wizard creates the minimap as a child of the Canvas before adding the HUD component, so its runtime UI hierarchy initializes under the correct Canvas. If references are not ready yet, create the HUD with empty fields and assign them later through the Inspector or `NavigationMinimapHUD.Configure(tracker, catalog, truck)`. Select the HUD object to review its setup warnings with `GetSetupWarnings()`.

The wizard creates scene objects and does not overwrite an existing Canvas or HUD. Review Canvas sorting order and the map camera culling mask against the actual gameplay scene before release.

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
- Route connections describe graph connectivity; they do not automatically create turn lanes, traffic rules, GPS routing or junction meshes beyond the separately authored RoadJunction component.
- Live vehicle positioning, off-road terrain traversal checks, shortcut evaluation, route deviation handling, map rendering and dynamic rerouting are follow-up navigation/runtime systems. Straight-line reachability must not be assumed.
- The catalog, junction mesh and graph planner are authoring foundations. Production routes, traffic, terrain-aware navigation and final junction shaping remain separate work.
