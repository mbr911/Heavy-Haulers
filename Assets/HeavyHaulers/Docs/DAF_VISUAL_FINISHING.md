# DAF 1600 F218 Visual Finishing

## Current material authoring

The DAF prefab builder creates separate material assets for cab paint, dump-body paint, dark trim, rubber and grey metal. Surface colour variation is generated as a small repeating texture and imported with mipmaps and mobile texture compression.

The builder also generates a subtle tangent-space normal texture for non-glass materials. The texture is imported as a Unity Normal Map and assigned only when the active shader exposes the standard bump-map properties. Rubber receives the strongest surface relief, metal a restrained relief, and painted surfaces a very subtle relief. This is deliberately conservative so the truck does not look heavily pitted or artificially rough.

The generated ground material uses the same pipeline, so the test surface can respond to lighting with a little more depth instead of appearing completely flat.

## Glass limitation

A transparent glass material is available, but it is only assigned when the imported cab model exposes a renderer or material slot whose name identifies glass, a window, a windshield or a related glazing surface.

The current DAF OBJ part pack does not expose separately identifiable glazing geometry in cab part 19. The builder therefore logs a warning rather than applying transparency to the entire cab shell. The correct next asset step is to provide separate window polygons/material slots or a revised cab mesh with glazing separated from painted bodywork. Do not fake glass by making the whole cab transparent.

## Visual checks in Unity

After importing or updating the DAF part pack:

1. Run **Heavy Haulers > Vehicle Tools > Inspect DAF Visual Assets** and review UV, normal, material-slot and glass findings in the Console.
2. Run **Heavy Haulers > Vehicle Tools > Build DAF 1600 F218 Production Truck**.
3. Inspect the cab paint, dump-body paint, rubber and metal under the generated directional light.
4. Confirm the generated `*_Normal.png` textures are imported as **Normal Map** and are assigned to the material bump-map slot.
5. Check the Console for the explicit cab-glass warning. Its absence means the builder found a separately named glazing renderer; it does not replace a visual inspection.
6. Compare the truck against the approved reference from matching camera angles before changing paint colour or model proportions.

## Scope and performance

Normal textures are generated at 256 × 256, use mipmaps and platform texture compression. No additional runtime scripts, lights, reflection probes, wheel physics or steering changes are introduced by this material enhancement. Final appearance and GPU cost still require an in-Unity check on the target Android device.
