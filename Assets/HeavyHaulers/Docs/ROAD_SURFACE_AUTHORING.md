# Realistic Road Surface Authoring

Roads are not assumed to be perfectly flat, straight or uniformly paved. The road surface is a separate driveable mesh over the open terrain, and every authored section carries its own physical SurfaceGrip profile.

## Road section workflow

1. Create a GameObject and add RoadSurfaceSection.
2. Set its local control points. Point height controls vertical undulation/grade; point direction controls horizontal bends; point width controls road width; crossfall controls side-to-side camber.
3. Assign a SurfaceGrip profile and optional visual material.
4. Add damage entries at normalized positions along the section: potholes, longitudinal ruts, raised bumps, broken edges or washboard corrugation.
5. Press Generate / Update Road Mesh Asset in the component Inspector. This creates a mesh asset under Assets/HeavyHaulers/GeneratedRoads and assigns the same mesh to the renderer and collider.
6. Build a route from adjoining sections. Change SurfaceGrip profile between sections to represent asphalt, compacted dirt, gravel, sand or mud transitions. Keep end points, widths and edge elevations aligned where sections meet.

A road may therefore alternate between asphalt, dirt and gravel, include damaged patches, and become partially blocked or broken. The road mesh does not create an invisible driving boundary: trucks remain free to leave it and drive over the surrounding terrain.

## Physical meaning

- Control-point elevation and crossfall change the actual collision surface, not just its painted appearance.
- Potholes and broken edges are depressions; ruts form narrow longitudinal depressions; raised bumps and washboard sections create positive/oscillating height changes.
- SurfaceGrip profiles independently change tyre grip and rolling resistance. An asphalt section can still be rough or damaged.
- Use multiple adjoining sections to make a road transition from intact asphalt to patched asphalt, dirt shoulders, gravel, erosion and a fully broken segment.

## Prototype limits

This is a procedural authoring foundation, not a surveyed road network. Damage shapes are mesh deformations, not a live erosion simulation. The current generator uses authored control points and damage entries; it does not yet auto-place defects from real road survey data or deform the underlying terrain beyond the road mesh. Tune geometry and surface profiles in Unity Play Mode on the target truck before treating values as calibrated.
