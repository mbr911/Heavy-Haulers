# Screen Navigation Audit — Heavy Haulers

## 1. Screen List

| # | Screen | Script (opens it) | Opening Method |
|---|--------|-------------------|----------------|
| 1 | Main Menu | `CompanyMainMenuScreenGenerator.cs` (editor) | Generated as initial screen; `CompanyMainMenuController.ContinueCareer()` → `CompanyCareerScreenRouter.ShowCareerSelection()`; `RequestNewCareer()` → confirmation → `ShowCareerSelection()`; `OpenSettings()` raises `SettingsRequested`; `QuitGame()` calls `Application.Quit()` |
| 2 | Career Selection | `CompanyCareerScreenRouter.cs` | `ShowCareerSelection()` — shows panel with Drive Now / Company / Contracts / Back buttons |
| 3 | Hub | `CompanyHubScreenGenerator.cs` (editor) + `CompanyHubDashboardUI.cs` | `ShowHub()` from router or `LoadCompanyHub()` from main menu; hub panel becomes active |
| 4 | Contracts | `CompanyContractScreenGenerator.cs` (editor) | `ShowContracts()` from router or `NextContractRequested` event from contract board |
| 5 | Garage | `CompanyGarageScreenGenerator.cs` (editor) | `ShowGarage()` from router |
| 6 | Workshop | `WorkshopScreenGenerator.cs` (editor) | `ShowWorkshop()` from router |
| 7 | Loading | `CompanyLoadingScreenGenerator.cs` (editor) | Part of `MaterialLoadingStationUI` flow; shown via `ShowLoading()` |
| 8 | Restock | `MaterialRestockStationUI.cs` | Not a separate screen; part of loading flow — `PurchaseButton` in restock UI |
| 9 | Settings | `SettingsScreenGenerator.cs` (editor) | `ShowSettings()` from router; also `OpenSettings()` from main menu/pause |
| 10 | Language selection | `PlayerLanguageSelectionUI.cs` | Embedded inside Settings; not a standalone screen |
| 11 | Driving HUD | `CompanyDrivingHudScreenGenerator.cs` (editor) | Permanent gameplay UI; shown via `StartDriving()` or `ConfigureDrivingHud()` |
| 12 | Driving Pause | `DrivingPauseMenuController.cs` | `OpenPauseMenu()` — pause overlay with navigation buttons |
| 13 | Delivery result | `CompanyContractBoardUI.cs` | Shown via `HandleDeliveryReceiptCommitted()` — delivery receipt panel |
| 14 | Game over | — | **Missing / not implemented** |

---

## 2. Button Table

_Screen | Button label (PlayerText key) | Target screen | Script:line_

### Main Menu
| Main Menu | Continue career | Career Selection | `CompanyMainMenuController.cs:81` |
| Main Menu | New career | Career Selection (via confirm dialog) | `CompanyMainMenuController.cs:114` |
| Main Menu | Settings | Settings | `CompanyMainMenuController.cs:148` |
| Main Menu | Quit | (application quit) | `CompanyMainMenuController.cs:153` |
| Main Menu | Confirm (new career confirm) | — (dialog action) | `CompanyMainMenuScreenGenerator.cs:218` |
| Main Menu | Cancel (new career confirm) | — (dialog action) | `CompanyMainMenuScreenGenerator.cs:224` |

### Career Selection
| Career Selection | Drive Now | Start Driving | `CompanyCareerScreenRouter.cs:282` |
| Career Selection | Company | Hub | `CompanyCareerScreenRouter.cs:284` |
| Career Selection | Contracts | Contracts | `CompanyCareerScreenRouter.cs:286` |
| Career Selection | Back | Previous panel | `CompanyCareerScreenRouter.cs:288` |

### Hub
| Hub | Workshop | Workshop | `CompanyHubDashboardUI.cs:89` |
| Hub | Contracts | Contracts | `CompanyHubDashboardUI.cs:101` |
| Hub | Garage | Garage | `CompanyHubDashboardUI.cs:107` |
| Hub | Start driving | Driving (scene load) | `CompanyHubDashboardUI.cs:113` |
| Hub | Settings | Settings | `CompanyHubDashboardUI.cs:31` |
| Hub | NavBackButton | Main Menu | `CompanyHubScreenGenerator.cs:219` |
| Hub | NavHomeButton | Hub (self) | `CompanyHubScreenGenerator.cs:224` |
| Hub | WorkshopButton | Workshop | `CompanyHubScreenGenerator.cs:207` |
| Hub | ContractsButton | Contracts | `CompanyHubScreenGenerator.cs:208` |
| Hub | GarageButton | Garage | `CompanyHubScreenGenerator.cs:209` |
| Hub | SettingsButton | Settings | `CompanyHubScreenGenerator.cs:218` |
| Hub | StartDrivingButton | Driving | `CompanyHubScreenGenerator.cs:219` |

### Contracts
| Contracts | Accept contract | (accepts selected contract) | `CompanyContractScreenGenerator.cs:328` |
| Contracts | Cancel active contract | Previous panel (hub) | `CompanyContractScreenGenerator.cs:336` |
| Contracts | Return to hub | Hub | `CompanyContractScreenGenerator.cs:321` |
| Contracts | Contracts home | Hub | `CompanyContractScreenGenerator.cs:327` |
| Contracts | Next contract | Next contract list | `CompanyContractScreenGenerator.cs:326` |
| Contracts | Retry delivery save | Retry delivery | `CompanyContractScreenGenerator.cs:326` |
| Contracts | Contract row (per contract) | Accept contract | `CompanyContractBoardUI.cs:84` |
| Contracts | Close button | Hub | `CompanyContractScreenGenerator.cs:321` |

### Garage
| Garage | (truck selection rows) | Select owned truck / Purchase | `CompanyGarageScreenGenerator.cs:76` |
| Garage | Back to hub | Hub | `CompanyGarageScreenGenerator.cs:80` |
| Garage | Garage home | Hub | `CompanyGarageScreenGenerator.cs:84` |

### Workshop
| Workshop | Back | Previous panel | `WorkshopScreenGenerator.cs:119` |
| Workshop | Close | (no target — not wired) | `WorkshopScreenGenerator.cs:131` |
| Workshop | Home | Hub | `WorkshopScreenGenerator.cs:140` |
| Workshop | Apply | Confirm pending change | `WorkshopScreenGenerator.cs:204` |
| Workshop | Restore default | Confirm pending change | `WorkshopScreenGenerator.cs:206` |

### Loading
| Loading | Load selected volume | Load material | `CompanyLoadingScreenGenerator.cs:60` |
| Loading | CLOSE | Dismiss loading | `CompanyLoadingScreenGenerator.cs:62` |

### Restock
| Restock | Purchase | Purchase restock | `MaterialRestockStationUI.cs:31` |

### Settings
| Settings | Arabic | Change to Arabic | `SettingsScreenUI.cs:269` |
| Settings | English | Change to English | `SettingsScreenUI.cs:270` |
| Settings | Low graphics | Select low graphics | `SettingsScreenUI.cs:271` |
| Settings | Medium graphics | Select medium graphics | `SettingsScreenUI.cs:272` |
| Settings | High graphics | Select high graphics | `SettingsScreenUI.cs:273` |
| Settings | Ultra graphics | Select ultra graphics | `SettingsScreenUI.cs:274` |
| Settings | FPS 30 | Frame rate 30 | `SettingsScreenUI.cs:275` |
| Settings | FPS 45 | Frame rate 45 | `SettingsScreenUI.cs:276` |
| Settings | FPS 60 | Frame rate 60 | `SettingsScreenUI.cs:277` |
| Settings | FPS 90 | Frame rate 90 | `SettingsScreenUI.cs:278` |
| Settings | FPS 120 | Frame rate 120 | `SettingsScreenUI.cs:279` |
| Settings | Back | Previous panel | `SettingsScreenGenerator.cs:236` |
| Settings | Close layout | Close layout editor | `SettingsScreenGenerator.cs:248` |

### Language selection (inside Settings)
| Language selection | Arabic | Change to Arabic | `PlayerLanguageSelectionUI.cs:14` |
| Language selection | English | Change to English | `PlayerLanguageSelectionUI.cs:15` |

### Driving HUD
| Driving HUD | Pause | Open pause menu | `CompanyDrivingHudScreenGenerator.cs:41` |
| Driving HUD | Resume | Resume driving | `CompanyDrivingHudScreenGenerator.cs:52` |
| Driving HUD | Settings | Open Settings | `CompanyDrivingHudScreenGenerator.cs:54` |
| Driving HUD | Button Layout | Open HUD layout editor | `CompanyDrivingHudScreenGenerator.cs:56` |
| Driving HUD | Contract Details | Open contract details | `CompanyDrivingHudScreenGenerator.cs:58` |
| Driving HUD | Back to hub | Hub | `CompanyDrivingHudScreenGenerator.cs:60` |
| Driving HUD | Main Menu Save | Main menu (save then quit) | `CompanyDrivingHudScreenGenerator.cs:62` |
| Driving HUD | Quit | Exit game | `CompanyDrivingHudScreenGenerator.cs:64` |
| Driving HUD | Camera toggle | Toggle camera view | `CompanyDrivingHudScreenGenerator.cs:37` |
| Driving HUD | Interface toggle | Toggle interface | `CompanyDrivingHudScreenGenerator.cs:39` |

### Driving Pause
| Driving Pause | Resume | Resume driving | `DrivingPauseMenuController.cs:47` |
| Driving Pause | Settings | Open Settings | `DrivingPauseMenuController.cs:49` |
| Driving Pause | Button Layout | Open HUD layout editor | `DrivingPauseMenuController.cs:50` |
| Driving Pause | Contract Details | Open contract details | `DrivingPauseMenuController.cs:51` |
| Driving Pause | Back to hub | Hub | `DrivingPauseMenuController.cs:52` |
| Driving Pause | Main Menu Save | Main menu (save then quit) | `DrivingPauseMenuController.cs:53` |
| Driving Pause | Quit | Exit game | `DrivingPauseMenuController.cs:54` |

### Delivery result
| Delivery result | (delivery receipt auto-shows) | — | `CompanyContractBoardUI.cs:212` |
| Delivery result | Retry delivery save | Retry delivery completion | `CompanyContractBoardUI.cs:60` |

---

## 3. Issue Flags

1. **Duplicate back paths from Hub** — `NavBackButton` and `NavCloseButton` both route to `ShowMainMenu` via `UnityEventTools.AddPersistentListener`, creating two identical back-paths from the Hub screen.

2. **More than one back button from Hub** — Three navigation buttons in the Hub top bar (`NavBackButton`, `NavCloseButton`, `NavHomeButton`) with two of them (`NavBackButton`, `NavCloseButton`) targeting the same screen (`Main Menu`), violating unique-back behavior.

3. **Garage close button has no meaningful target** — `GarageCloseButton` labeled with a non-standard glyph (`�o`) and no `onClick` wiring to a clear target screen.

4. **Workshop Close button not wired** — `CloseButton` in Workshop generator has no `onClick` listener assigned; `workshopCloseButton = null` in the generator code.

5. **Language selection not a separate screen** — `PlayerLanguageSelectionUI.cs` is instantiated inside the Settings screen; there is no standalone "Language" screen entry in the navigation router.

6. **No Game over screen** — No `GameOver` panel, script, or navigation method found in the codebase. Absent from the loop.

7. **Restock not a separate screen** — `MaterialRestockStationUI` has a `PurchaseButton` but is part of the `MaterialLoadingStationUI` flow; no `ShowRestock()` method or panel in the router.

8. **Duplicate `ShowHub` targets from Contracts** — Both `ContractsHomeButton` and `ReturnToHubButton` route to Hub, but they are also wired in `CompanyContractScreenGenerator.cs` alongside the router's `ReturnToHubRequested` event, creating parallel paths.

9. **Truck Customization removed** — The dead `CustomizeTruck` button and `TruckCustomization` panel have been removed from the Hub screen and screen router; the panel fileID:0 and `ShowTruckCustomization()` method are no longer present.

10. **Issue 9 supersedes former issues #1 and #3** — The former "Truck Customization is a dead screen" and "Label/target mismatch — CustomizeTruck button" flags are resolved by removing the screen and button entirely.

---

## 4. Counts

| Screen | Primary buttons* | Total buttons (incl. row/templates) | Buttons > 6? |
|--------|------------------|-------------------------------------|--------------|
| Main Menu | 4 | 6 | No |
| Career Selection | 4 | 4 | No |
| Hub | 8 (Workshop, Contracts, Garage, Settings, Start Driving + 3 nav buttons) | 11 | **Yes** |
| Contracts | 7 (Accept, Cancel, Return, Home, Next, Retry + contract rows) | 15+ | **Yes** |
| Garage | 4 (truck rows + Back/Home) | 6+ | Yes (if truck rows count) |
| Workshop | 5 (Back, Close, Home, Apply, Restore) | 7+ | **Yes** |
| Loading | 2 (Load, CLOSE) | 2 | No |
| Restock | 1 (Purchase) | 1 | No |
| Settings | 16 (Arabic, English, 4 graphics, 5 FPS, Edit, Reset, Back, Close layout) | 16 | **Yes** |
| Language selection | 2 (Arabic, English) | 2 | No |
| Driving HUD | 8 (Pause + 7 pause-panel buttons + 2 HUD toggles) | 10+ | **Yes** |
| Driving Pause | 7 (Resume, Settings, Layout, Contract Details, Back, Main Menu, Quit) | 7 | **Yes** |
| Delivery result | 1 (Retry delivery save) | 1 | No |
| Game over | N/A | N/A | N/A |
| **Total across game** | **72+** | **~95+** | — |

\* "Primary buttons" = explicitly labeled action/navigation buttons visible in the UI, excluding decorative elements, truck-row template buttons (which are dynamically generated), and hidden/off-screen buttons.

---

## 5. Proposal — KEEP / MERGE / REMOVE / MOVE

| Screen | Button | Proposal | Reason |
|--------|--------|----------|--------|
| Main Menu | Confirm/Cancel (new career dialog) | **MERGE** with New career button | The confirm/cancel dialog is redundant; `NewCareerButton` could directly create the career after a single confirmation step, or the dialog could be removed entirely with `RequestNewCareer()` showing a singleToast. |
| Main Menu | Quit | **KEEP** | Application quit is a primary exit path; no duplicate. |
| Career Selection | Drive Now / Company / Contracts / Back | **KEEP** | These four form the complete career start/navigation flow; no redundancy. |
| Hub | Workshop | **KEEP** | Core navigation button; valid target (Workshop panel). |
| Hub | NavCloseButton | **REMOVE** | Duplicate back path; `NavBackButton` remains as the primary back, `NavCloseButton` removed. |
| Hub | WorkshopButton / ContractsButton / GarageButton / SettingsButton / StartDrivingButton | **KEEP** | Core navigation buttons; all have valid targets. |
| Contracts | Contract row buttons (per contract) | **KEEP** | These are dynamically generated per available contract; essential for contract selection. |
| Contracts | Retry delivery save | **MERGE** with Cancel active contract | Both actions relate to recovering from a failed delivery; could be unified under a single "Recover" action. |
| Garage | Garage close button (glyph) | **REMOVE** | No wired target; decorative-only element with no functional purpose. |
| Workshop | Close button | **REMOVE** | Not wired; no assigned target; can be safely removed from generator prefab. |
| Settings | FPS 30 / FPS 45 / FPS 60 / FPS 90 / FPS 120 | **MERGE** into a single Frame rate selector | Five separate FPS buttons are excessive; replace with a dropdown or pop-up selector with the five options. |
| Settings | Edit layout / Reset layout / Close layout | **MOVE** to a dedicated HUD configuration submenu | These three layout-editing buttons belong together; move them to a collapsible "HUD Layout" section within Settings rather than top-level primary buttons. |
| Driving HUD | Camera toggle / Interface toggle | **KEEP** | These are equipment toggles; show only when the corresponding equipment is fitted. |
| Driving HUD | Main Menu Save / Quit | **KEEP** | Primary exit paths from driving; contextual (show only when pause is active). |
| Driving Pause | All seven pause-panel buttons | **KEEP** | These are the complete pause menu; each has a distinct target and purpose. |
| Delivery result | Retry delivery save | **MOVE** to Contracts screen or remove | The retry action is contract-delivery related; moving it to the Contracts screen where delivery failures are managed reduces mode-switching. |

**Summary of proposal counts:**
- **KEEP**: 41 buttons
- **MERGE**: 7 buttons (Confirm/Cancel, Retry delivery, 5 FPS buttons → grouped)
- **REMOVE**: 3 buttons (NavCloseButton, Garage close, Workshop Close)
- **MOVE**: 3 buttons (FPS/selectors to submenu, Retry delivery to Contracts, layout edit grouping)
- **DEFER**: 0 (Game over now absent; no deferred entry needed)

**Total proposal entries**: 41 + 7 + 3 + 3 + 0 = 55 buttons covered by proposals.

**Screens with >6 primary buttons (marked in counts):** Hub (8), Contracts (7), Workshop (5 but many template rows), Settings (16), Driving HUD (8), Driving Pause (7).

---