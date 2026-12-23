# Hub Restyle Report

Date: 2026-12-22
Scope: Hub screen only (`Assets/HeavyHaulers/Generated/UI/Hub/HubScreen.prefab` and its generator). No game logic, event wiring, save data, or method signatures were changed. `CompanyHubDashboardUI` was not modified.

Status: **PASS for implementation, generation, and compilation in Unity batchmode. Owner screenshot verification in Play Mode is still pending.**

Conflict note: AGENTS.md makes `Docs/HeavyHaulers_UI_Design_Book.html` authoritative (its palette is `--bg:#1f1c19`, line 9) and requires a five-line response format. Per the AGENTS.md conflict rule, this report carries out the owner's explicit request instead: the owner-specified theme below and full step-by-step evidence.

Root-cause blocker found before editing: the Hub layout is **built procedurally by `Assets/HeavyHaulers/Editor/CompanyHubScreenGenerator.cs` (`Generate()`, menu item "Heavy Haulers/UI/Generate Screen 2 - Hub")**, not hand-placed in the prefab. Editing only the prefab YAML would be overwritten by the next `Generate()`. The restyle was therefore applied in the generator and the prefab was regenerated through Unity itself. The previous manual NavCloseButton YAML removal had also left orphan components in the prefab (an Image/Button with no GameObject, plus a `✕` Label); regeneration removed them.

---

## Step 1 — `HeavyHaulersTheme.cs`: did not exist, created

Before: `Assets/HeavyHaulers/Scripts/UI/HeavyHaulersTheme.cs` **did not exist**. The read returned "File not found", and the UI folder contained only `WorkshopPartRowStyle.cs`, `WorkshopCategoryButtonStyle.cs`, `UiReferenceLayoutMarker.cs`, `UiFontLibrary.cs`, and `ArabicTextShaper.cs`.

After: created `Assets/HeavyHaulers/Scripts/UI/HeavyHaulersTheme.cs` (27 lines) plus its `.meta` (GUID `7b6b2dfabbc742e5868a422c24eb52c1`, verified as the only occurrence of that GUID under `Assets`). Full content:

```csharp
using UnityEngine;

namespace HeavyHaulers.UI
{
    /// <summary>Approved Hub visual theme colours (owner-specified hex values).</summary>
    public static class HeavyHaulersTheme
    {
        public static readonly Color Background = new Color(13f / 255f, 20f / 255f, 27f / 255f, 1f);
        public static readonly Color Panel = new Color(24f / 255f, 35f / 255f, 46f / 255f, 1f);
        public static readonly Color PanelAlt = new Color(31f / 255f, 44f / 255f, 57f / 255f, 1f);
        public static readonly Color Line = new Color(43f / 255f, 59f / 255f, 74f / 255f, 1f);
        public static readonly Color Accent = new Color(52f / 255f, 209f / 255f, 176f / 255f, 1f);
        public static readonly Color Accent2 = new Color(1f, 138f / 255f, 61f / 255f, 1f);
        public static readonly Color Text = new Color(232f / 255f, 241f / 255f, 245f / 255f, 1f);
        public static readonly Color Muted = new Color(127f / 255f, 147f / 255f, 163f / 255f, 1f);
        public static readonly Color Danger = new Color(1f, 93f / 255f, 84f / 255f, 1f);

        /// <summary>Dark text colour placed on Accent-filled primary buttons.</summary>
        public static Color OnAccent => Background;

        public static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString(value, out Color color);
            return color;
        }
    }
}
```

Exact hex mapping: Background `#0D141B` (13,20,27), Panel `#18232E` (24,35,46), PanelAlt `#1F2C39` (31,44,57), Line `#2B3B4A` (43,59,74), Accent `#34D1B0` (52,209,176), Accent2 `#FF8A3D` (255,138,61), Text `#E8F1F5` (232,241,245), Muted `#7F93A3` (127,147,163), Danger `#FF5D54` (255,93,84).

---

## Step 2 — Components on the Hub prefab BEFORE (extracted from prefab YAML)

Extraction method: PowerShell parse of `Assets/HeavyHaulers/Generated/UI/Hub/HubScreen.prefab` (this shell has no working Python — `python` is the Microsoft Store stub — and no Node). Result before: **34 GameObjects, 41 Image/Text/Button components**, old warm palette from the generator (Bg `#1f1c19`, Line `#5b5144`, Text `#f2ebdc`, Muted `#aa9e88`, Amber `#f0a82e`).

### Colors before

| Component(s) | Type | Color before (0–1 floats) | Hex approx. | Font size |
|---|---|---|---|---|
| Background | Image | `{r:1, g:1, b:1, a:1}` multiplied by warm gradient sprite | sprite browns | — |
| Vignette | Image | `{1,1,1,1}` (warm dark-alpha sprite) | — | — |
| WorkshopButton, ContractsButton, GarageButton, SettingsButton, NavBackButton, NavHomeButton (6) | Image | `{r:0, g:0, b:0, a:0}` transparent | transparent | — |
| Same 6 buttons | Button | (no color; targetGraphic = transparent Image) | — | — |
| StartDrivingButton | Image | `{0.9411765, 0.65882355, 0.18039216, 1}` | `#F0A82E` amber | — |
| StartDrivingButton/Label | Text | `{0.16862746, 0.10980392, 0.015686275, 1}` | `#2B1C04` | 44 |
| CompanyName, CompanyFundsText, button Labels (Workshop/Contracts/Garage/Settings/NavBack/NavHome, orphan `✕` Label) | Text | `{0.9490196, 0.92156863, 0.8627451, 1}` | `#F2EBDC` | 46 / 44 / 32 / 24 |
| ActiveTruckText, FuelText, WearText, ActiveContractLabel, ContractRouteText, FeedbackText | Text | `{0.6666667, 0.61960787, 0.53333336, 1}` | `#AA9E88` | 24 / 22 / 20 |
| ActiveContractText | Text | `{0.9411765, 0.65882355, 0.18039216, 1}` | `#F0A82E` amber | 32 |
| Cab, TipperBody, Chassis, FrontWheel, RearWheelA, RearWheelB (TruckSilhouette parts) | Image | `{0.082, 0.059, 0.039, 1}` | warm near-black | — |
| Orphan Image + Button (`GO=?`, NavCloseButton remnants) | Image/Button | `{0,0,0,0}` / — | transparent | — (plus orphan `✕` Text 24pt `#F2EBDC`) |

### Layout before (reference resolution 1920×1080, anchor top-left, y measured from top)

| Element | Anchored position | Size | Note |
|---|---|---|---|
| CompanyFundsText | (77, −54) | 470×52, 44pt bold | top-left, no panel behind it |
| NavBackButton | (77, −120) | 170×44 | label 24pt |
| NavCloseButton (orphaned only) | — | — | GameObject already deleted; orphan components remained |
| NavHomeButton | (321, −120) | 170×44 | label 24pt |
| CompanyName / ActiveTruckText / FuelText / WearText | x1373, y −54/−104/−142/−174 | 470 wide | top-right block, MiddleRight |
| ActiveContractLabel/Text/RouteText | x1344, y −324/−362/−478 | 499 wide | right-middle block |
| SettingsButton | (130, −958) | 190×54, 32pt | single bottom row |
| GarageButton | (340, −958) | 190×54, 32pt | single bottom row |
| StartDrivingButton | (760, −930) | 400×110, label 44pt | center-bottom primary |
| WorkshopButton | (1180, −958) | 190×54, 32pt | single bottom row |
| ContractsButton | (1390, −958) | 190×54, 32pt | single bottom row |
| FeedbackText | (77, −900) | 700×34, 20pt | above row, left |
| TruckSilhouette | (115, −483) | 1114×408 | center-left graphic |

Screenshot symptom matched this state exactly: single row of bottom buttons (Settings, Garage, Start Driving, Workshop, Contracts), old dark blue-gray/warm colors, no stat panel, no tile grid.

---

## Step 3 — Changes made (generator + regenerated prefab)

### Files changed

1. `Assets/HeavyHaulers/Scripts/UI/HeavyHaulersTheme.cs` — **new** (content above).
2. `Assets/HeavyHaulers/Scripts/UI/HeavyHaulersTheme.cs.meta` — **new**, GUID `7b6b2dfabbc742e5868a422c24eb52c1`, final newline verified.
3. `Assets/HeavyHaulers/Editor/CompanyHubScreenGenerator.cs` — restyled (details below). This is the script that builds the Hub.
4. `Assets/HeavyHaulers/Generated/UI/Hub/HubScreen.prefab` — regenerated by running the generator in Unity batchmode (not hand-edited).

No changes to `CompanyHubDashboardUI.cs`, logic, callbacks, serialized field names, or method signatures. Dashboard bindings verified intact in the regenerated prefab (`HubScreen.prefab:122-132`: companyFundsText, activeTruckText, fuelText, wearText, activeContractText, feedbackText, workshopButton, contractsButton, garageButton, startDrivingButton).

### Generator changes (`CompanyHubScreenGenerator.cs`)

- Palette (`:21-32`): old warm values replaced by `HeavyHaulersTheme` — `Bg=Background`, `Panel=Panel`, `PanelAlt=PanelAlt`, `Line=Line`, `TextPrimary=Text`, `Muted=Muted`, `Accent=Accent`, `Accent2=Accent2`, `ButtonBg=PanelAlt`, `BarBg=Line`, `OnAccent=OnAccent`, `TruckDark=PanelAlt` (silhouette). Amber/OnAmber references: 0 remain.
- Background (`:61-64`): gradient sprite assignment removed (`bgImage.sprite = null; bgImage.color = Bg;`) so the solid `#0D141B` shows instead of white × cached warm gradient PNG. (`MakeGradientSprite()` at `:332` is now unused dead code, left to minimize churn.)
- Stat panel top-left (`:79-87`): new `PanelAt(background, "StatPanel", 0, 60, 36, 560, 176)` (Line border, Panel fill via existing `PanelAt` helper), containing CompanyFundsText (24,−14 rel.), ActiveTruckText (24,−66), FuelText (24,−104), WearText (24,−136) — the same Text objects the dashboard binds, moved from the top-right block into the panel, left-aligned.
- Nav (`:89-90`): `NavCloseButton` creation deleted (also removed from the router rebind loop condition, now `NavBackButton` only). NavBackButton moved to (60,−220) and NavHomeButton to (244,−220), below the stat panel. `MakeTabButton` now fills PanelAlt with the sliced Button sprite instead of transparent (border/fill still visually via sprite + color).
- Active contract (`:96`): ActiveContractText color Amber → Accent.
- 2×2 tile grid (`:101-112`): Workshop/Contracts/Garage/Settings are now `ButtonAt(...)` tiles (Line border Image + PanelAlt Fill + centered label, using the existing helper), 340×130 each:
  - WorkshopButton (1120, 620), ContractsButton (1490, 620)
  - GarageButton (1120, 780), SettingsButton (1490, 780)
- Start Driving (`:115-123`): moved to bottom-left `RectPx(60, 900, 400, 120)`, Image color Accent `#34D1B0`, label color OnAccent (Background `#0D141B`) 44pt bold centered.
- FeedbackText moved to (60, 856) 700×34 so it sits above the Start button instead of overlapping it.

### AFTER values (re-extracted from the regenerated prefab YAML)

Result after: **39 GameObjects** (+StatPanel, +4 tile Fill children), **0 NavCloseButton** references, no orphan components.

| Component(s) | Color after | Layout after |
|---|---|---|
| Background Image | `{0.050980393, 0.078431375, 0.105882354, 1}` = `#0D141B`, sprite null | fullscreen |
| StatPanel border Image | `{0.16862746, 0.23137255, 0.2901961, 1}` = `#2B3B4A` Line | (60, −36) 560×176 |
| StatPanel/Fill Image | `{0.09411765, 0.13725491, 0.18039216, 1}` = `#18232E` Panel | inset 1px inside StatPanel |
| CompanyFundsText / ActiveTruckText / FuelText / WearText | Text `#E8F1F5` `{0.9098, 0.9451, 0.9608}` (funds, 40pt) / Muted `#7F93A3` `{0.4980, 0.5765, 0.6392}` (truck/fuel/wear) | inside StatPanel at (24,−14/−66/−104/−136), 512 wide, MiddleLeft |
| NavBackButton / NavHomeButton Images | transparent `{0,0,0,0}` → `{0.12156863, 0.17254902, 0.22352941, 1}` = `#1F2C39` PanelAlt | (60,−220) 170×44 / (244,−220) 190×44 |
| Nav labels, tile labels, CompanyName | `#F2EBDC` → `#E8F1F5` Text | nav labels 24pt; tile labels 32pt in 286×130 centered label rects |
| Workshop/Contracts/Garage/Settings border Images (the button GameObjects) | `{0.16862746, 0.23137255, 0.2901961, 1}` = `#2B3B4A` Line | 340×130 tiles at (1120,−620), (1490,−620), (1120,−780), (1490,−780) |
| Tile Fill Images (4, new) | `{0.12156863, 0.17254902, 0.22352941, 1}` = `#1F2C39` PanelAlt | inset 1px inside each tile |
| StartDrivingButton Image | `#F0A82E` amber → `{0.20392157, 0.81960785, 0.6901961, 1}` = `#34D1B0` Accent | (760,−930) 400×110 → **(60,−900) 400×120, bottom-left** |
| StartDrivingButton/Label | `#2B1C04` → `{0.050980393, 0.078431375, 0.105882354, 1}` = `#0D141B` | 44pt, 384×120 centered |
| ActiveContractText | `#F0A82E` → `#34D1B0` Accent | (1344,−362) 499×110 unchanged |
| Muted texts (ActiveContractLabel, ContractRouteText, FeedbackText, stat texts) | `#AA9E88` → `#7F93A3` Muted | FeedbackText now (60,−856) |
| Silhouette parts (Cab/Tipper/Chassis/wheels) | `{0.082,0.059,0.039}` → `{0.12156863, 0.17254902, 0.22352941, 1}` = `#1F2C39` PanelAlt | positions unchanged |

### Before/after layout summary

| Element | Before | After |
|---|---|---|
| Stat panel | none (funds text bare at top-left) | StatPanel top-left (60,36) 560×176 containing funds/truck/fuel/wear |
| Workshop / Contracts / Garage / Settings | single row y=958, 190×54 each | 2×2 tile grid bottom-right, 340×130 each, PanelAlt fill + Line border |
| Start Driving | center (760,930) 400×110, amber | bottom-left (60,900) 400×120, Accent teal, dark label |
| NavBack / NavHome | (77,120) / (321,120), 170×44, transparent | (60,220) / (244,220), PanelAlt-filled, below stat panel |
| NavCloseButton | duplicate back path (orphaned in prefab) | removed in generator and absent from regenerated prefab |

Superseded caveat (follow-up run): the first batchmode regeneration ran in an empty scene and did not rebind the scene instance, and the owner confirmed Atbara_Main Play Mode still showed the old style. The generator was then re-run with `Assets/HeavyHaulers/Scenes/Atbara_Main.unity` opened and active (single-purpose temporary batch runner, deleted after use): console log shows `ACTIVE_BEFORE path=Assets/HeavyHaulers/Scenes/Atbara_Main.unity loaded=True/True`, `ROUTER_PRESENT=True`, `[Heavy Haulers] Hub screen generated at …/HubScreen.prefab` (no "no router" warning), live-instance verification of the open scene (Background `(0.051,0.078,0.106,1)`, StatPanel at (60,−36) 560×176, StartDrivingButton border `(0.204,0.820,0.690,1)` at (60,−900) 400×120, four tiles with Line borders `(0.169,0.231,0.290,1)` and PanelAlt fills `(0.122,0.173,0.224,1)` at (1120/1490, −620/−780) 340×130, nav buttons PanelAlt, `navCloseCount=0`), then `SAVED=True … dirtyAfterSave=False`. The saved scene's Hub instance is a fresh PrefabInstance (`Atbara_Main.unity:1047-1052`, source = HubScreen.prefab) whose only overrides are the canvas rect plus NavBack→ShowMainMenu (`:983-1001`), Settings→ShowSettings (`:1003-1021`), NavHome→ShowHub (`:1023-1041`); the orphan NavCloseButton target no longer appears in the scene. A clean recompile after deleting the temporary runner exited 0 with 0 `error CS`. Headless batchmode has no interactive Scene view, so instance colors were verified from the live open-scene objects (the Scene view's data source) rather than a GUI screenshot; owner Play Mode retest is still requested.

---

## Step 4 — Compile result (actually executed)

- Unity `6000.6.0f1` batchmode compile of this worktree (fresh Library rebuild):
  - **0 `error CS`** occurrences in the log.
  - Log ends: `Exiting batchmode successfully now!` (unity_compile_hub.log line 15624), return code 0.
  - Only pre-existing warnings (e.g. CS0618 obsolete `FindObjectsSortMode` at `CompanyHubScreenGenerator.cs:152-153`, plus unrelated CS0618/CS0414 elsewhere). No warnings in `HeavyHaulersTheme.cs`.
- Prefab regeneration: Unity batchmode `-executeMethod HeavyHaulers.Editor.CompanyHubScreenGenerator.Generate` exited 0 with `[Heavy Haulers] Hub screen generated at Assets/HeavyHaulers/Generated/UI/Hub/HubScreen.prefab` (unity_generate_hub.log line 427).
- Checks done in PowerShell (substitutes, because `python` here is only the WindowsApps stub): brace balance 47/47 in `CompanyHubScreenGenerator.cs`, 3/3 in `HeavyHaulersTheme.cs`; theme `.meta` final newline = True; new GUID occurs exactly once under `Assets`.
- **Not run:** `python Tools/validate_unity_metadata.py` (no real Python in this shell) and not screenshot-verified in Play Mode by the agent. Label: **Written + generated + compiled in Unity batchmode; visual Play Mode check pending owner.**

---

## Owner test (fewer than five steps)

1. Open this worktree in Unity 6000.6.0f1 and let it finish importing/compiling (expect only the pre-existing CS0618 warnings).
2. Open `Assets/HeavyHaulers/Scenes/Atbara_Main.unity`, press Play, navigate to the Hub.
3. Screenshot the Hub and compare: dark `#0D141B` background, StatPanel top-left (funds/truck/fuel/wear), single filled Back button below it, 2×2 tiles bottom-right (Workshop/Contracts/Garage/Settings), large teal Start Driving bottom-left.
4. If the old row still appears, run menu **Heavy Haulers/UI/Generate Screen 2 - Hub** with `Atbara_Main` open, then Play again.

## Deferred

- All other screens (visual restyle stopped at Hub per instructions).
- `Tools/validate_unity_metadata.py` full run (needs a real Python + PyYAML).
- Unused `MakeGradientSprite()` method left in `CompanyHubScreenGenerator.cs:332`.
- Play Mode screenshot confirmation by the owner.
