# Screen 8 — Driving HUD Design Amendment

Status: Approved design requirement. Apply when implementing screen 8, in the established screen order. This document supplements the approved `Docs/HeavyHaulers_UI_Design_Book.html`; it does not replace it.

## Approved behavior

1. Keep the driving HUD contextual and visually clean.
2. A vehicle-control button is visible only when the active truck is actually equipped with the corresponding system and the action is currently usable. Do not show generic controls for equipment the truck does not have.
3. The dump-body raise/lower controls must be hidden while the truck is moving. Do not merely leave them visible but disabled. When stationary, show only the direction/action that is relevant to the dump-body state and equipment.
4. The minimap has no visible frame or panel border. Its outer edge fades smoothly into the gameplay view.
5. Keep the driving screen landscape and LTR in both Arabic and English. Do not mirror driving controls for RTL.
6. Preserve the existing `HudLayoutEditorUI` behavior and reconcile all final positions with `Assets/HeavyHaulers/Docs/MOBILE_DRIVING_HUD_LAYOUT.md`.
7. Do not create a second contextual-HUD system. Extend and integrate with the existing `ContextAwareVehicleHUD`.
8. The stationary-speed threshold must remain a single fixed, inspector/configuration-adjustable value. Do not invent or silently choose a new threshold value. Preserve the existing configured value until a deliberate tuning decision is made.
9. Remove the language-selection button from the main menu. Language selection is available only from the Settings screen (screen 9), through the existing `PlayerLanguageSelectionUI` integration.

## Existing implementation findings (reviewed on branch `chatgpt-edits`)

- `Assets/HeavyHaulers/Scripts/Vehicle/ContextAwareVehicleHUD.cs` already exists and owns contextual dump-body and parking-brake controls.
- It already exposes `stationarySpeedKph` as a serialized field, currently initialized to `0.5f`. Do not change that value as part of this design amendment without an explicit tuning decision.
- Current dump-body visibility is based on equipment/configuration and dump-body state, but the raise/lower visibility logic does not explicitly hide both controls whenever the vehicle is moving. Screen 8 implementation must add that behavior to this existing component.
- `Assets/HeavyHaulers/Scripts/Vehicle/PlayerLanguageSelectionUI.cs` already exists and binds Arabic/English selection buttons. Use it in Settings; do not add a language toggle to the main menu.

## Implementation and verification checklist

- [ ] Bind contextual controls to actual installed equipment/capabilities on the active truck.
- [ ] Hide dump-body controls during movement; verify both directions and transitions at the configured stationary threshold.
- [ ] Verify unavailable equipment never creates a visible control.
- [ ] Style minimap without a frame and with a soft fading perimeter.
- [ ] Keep all driving controls LTR in Arabic and English.
- [ ] Verify `HudLayoutEditorUI` can still move/save/restore the driving layout.
- [ ] Keep language selection only in Settings; confirm no language button remains on the main menu.
- [ ] Test in Unity before marking screen 8 complete.

Do not mark screen 8 complete until the owner has tested it in Unity.
