# External Chase Camera Controls

## Player interaction

The external third-person camera is a permanent gameplay camera feature, not an editor-only inspection tool.

- Drag one finger across an unoccupied area of the screen to orbit around the active truck.
- Drag vertically to raise or lower the viewing angle.
- Pinch two fingers together or apart to zoom out or in.
- After camera input stops, the view automatically eases back to its default rear chase position after a configurable idle delay (4 seconds by default).
- In the Unity Editor, left-drag in an unoccupied area to orbit and use the mouse wheel to zoom.

Touch gestures that begin over a HUD control are ignored. This prevents camera movement from stealing steering, pedals, gearbox, dump-body or other UI input.

## Camera behaviour

- The camera follows the active truck and keeps its orbit relative to the truck's forward heading.
- The saved **Front view while reversing** preference can smoothly move the external camera to the truck's front when reverse gear is selected, showing the truck facing the camera. It smoothly restores the previous orbit when a forward/neutral gear is selected. The option is off by default to preserve the existing camera behaviour.
- Orbit pitch and zoom distance are clamped to safe ranges.
- A sphere cast shortens the camera distance when world geometry blocks the view.
- The optional `TruckGarageSpawnService` binding automatically retargets the camera when the active owned truck changes.
- The camera does not write to vehicle input, Rigidbody state, steering, drivetrain or suspension.

## Scene integration

The DAF mobile test-drive scene builder adds `PrototypeCameraFollow` to its external chase camera. In a production gameplay scene, add the same component to the external camera and assign its truck target (or configure its `TruckGarageSpawnService`). Adjust `idleReturnDelay` in the component to change the automatic return delay. The in-game settings screen can bind its `Front view while reversing` Toggle to `CameraReverseViewSettingsToggle`; the preference is saved with PlayerPrefs and shared by the active gameplay camera.

## Verification

The code and generated scene setup are committed, but Unity Play Mode and Android touch behaviour have not been run from this environment. Verify one-finger orbit, vertical pitch limits, pinch zoom, automatic return, UI gesture exclusion, obstacle avoidance, and camera retargeting after changing the active truck in Unity.
