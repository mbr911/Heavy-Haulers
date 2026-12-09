# Context-Aware Vehicle HUD

## Implemented source foundation

`ContextAwareVehicleHUD` provides a reusable, layout-independent controller for contextual equipment buttons. It does not create a Canvas or invent hardware capabilities; the gameplay scene supplies and positions the UI references.

### Dump-body controls

- The raise button is shown only when a dump-body pivot is configured and the body is lowered with a relevant payload state.
- Raising is enabled only when the truck is stopped within the dump body's configured operating-speed limit and neutral is selected.
- Lowering is also blocked above that configured operating-speed limit; the lower button stays visible but disabled with an explanation while the truck is moving.
- The dump-body controller exposes the same safety check used by the HUD, so UI state and the actual command cannot disagree.
- The lower button remains available while the body is raised or raising. The raise control is not substituted until the body has left the lowered state.

### Parking brake

- The parking-brake button appears while stationary or whenever the parking brake is already applied.
- Applying or releasing it is allowed only below the HUD's stationary-speed threshold.
- If the vehicle begins moving while the brake is applied, the control remains visible but is disabled with an explanation.

### Unity setup

1. Add `ContextAwareVehicleHUD` to a gameplay HUD controller object.
2. Assign the active `TruckVehicleController` and optional `TruckDumpBodyController`.
3. Assign separate Unity UI Buttons for raise body, lower body and parking brake.
4. Assign optional legacy UI Text fields for availability explanations.
5. Position and size the buttons in the gameplay Canvas. The component does not overwrite layout.
6. Keep the EventSystem and an active input module in the scene for touch and pointer clicks.

The persistent gameplay Canvas can use `TruckGameplayHUDBinder` to rebind this controller to the active garage truck after vehicle replacement. The binder is source-complete; it still requires scene references.\n\n## Explicit limits

This source foundation intentionally does not expose differential locks, transfer-case/4WD, low range, winch or other equipment controls. Those controls must be connected only after the exact truck's selectable hardware and a real runtime control/physics implementation are both confirmed. A sourced driveline feature alone does not prove that the cab has a selectable control.

The HUD has not yet been wired into a production scene or tested in Unity/Android. The repository currently contains no production gameplay scene.

## HUD layout customization

`HudLayoutCustomizer` adds a reusable runtime layout profile for touch controls. Register each control in the Inspector with a unique stable ID, its `RectTransform`, and either a `CanvasGroup` or `Graphic` for opacity.

- Enable customization with `SetCustomizationEnabled(true)`, then select a control by ID.
- Drive `SetSelectedPosition`, `NudgeSelected`, `SetSelectedSize` and `SetSelectedOpacity` from the game's layout editor UI.
- Size changes are clamped to each control's configured minimum and maximum.
- `SaveLayout` persists positions, sizes and opacity in a versioned PlayerPrefs profile; `LoadLayout` restores matching IDs only.
- `ResetLayout` removes the saved profile. Set a distinct `profileId` if separate HUD layouts are needed.
- Disable customization when the player exits layout mode. Normal control visibility and safety gates remain owned by `ContextAwareVehicleHUD` and the vehicle controllers.

`HudLayoutEditorUI` now provides the in-game screen controller for the layout profile. Assign a legacy UI Dropdown for control selection, Sliders for width/height/opacity, Buttons for edit mode, four-way nudging, save and reset, plus optional feedback Text fields. The dropdown is populated from the unique registered control IDs. The customizer captures the authored scene layout on Awake, so Reset restores the original positions, sizes and opacity instead of merely deleting the saved profile.

This completes the reusable UI controller source, but not the production Canvas itself: the scene must still supply and wire the actual controls/prefabs, and the sliders should be configured with ranges appropriate for the chosen Canvas scale. `HudLayoutCustomizerTests` covers clamped sizing, finite-value rejection, persistence, opacity restoration and reset-to-authored-default behaviour. These tests have been added but not executed here. No production scene or device validation is present yet.
