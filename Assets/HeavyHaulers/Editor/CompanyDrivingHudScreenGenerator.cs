using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using HeavyHaulers.Vehicle;
using HeavyHaulers.World;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Generates the landscape driving HUD and binds it to the existing vehicle input and telemetry systems.
    /// </summary>
    public static class CompanyDrivingHudScreenGenerator
    {
        private const string Folder = "Assets/HeavyHaulers/Generated/UI";
        private const string PrefabPath = Folder + "/DrivingHUDScreen.prefab";
        private static readonly Color Panel = new Color(0.035f, 0.045f, 0.055f, 0.72f);
        private static readonly Color Accent = new Color(0.941f, 0.659f, 0.180f, 1f);
        private static readonly Color TextColor = new Color(0.96f, 0.96f, 0.93f, 1f);
        private static Sprite hudSprite;

        [MenuItem("Heavy Haulers/UI/Generate Driving HUD")]
        public static void Generate()
        {
            EnsureFolder(Folder);
            GameObject root = new GameObject("DrivingHUDScreen",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            Button cameraButton = CreateRoundButton(root.transform, "CameraToggleButton", "◉",
                new Vector2(0.660f, 0.925f));
            Button interfaceButton = CreateRoundButton(root.transform, "InterfaceToggleButton", "◫",
                new Vector2(0.710f, 0.925f));
            Button pauseButton = CreateRoundButton(root.transform, "PauseButton", "Ⅱ",
                new Vector2(0.759f, 0.925f));

            RectTransform pausePanel = CreateRect("PausePanel", root.transform,
                new Vector2(0.25f, 0.12f), new Vector2(0.75f, 0.88f),
                Vector2.zero, Vector2.zero);
            Image pauseBackdrop = pausePanel.gameObject.AddComponent<Image>();
            pauseBackdrop.color = new Color(0.055f, 0.06f, 0.065f, 0.97f);
            Text pauseTitle = CreateText(pausePanel, "PauseTitle", "PAUSED", 34,
                TextAnchor.MiddleCenter, Accent, new Vector2(0.5f, 0.92f), new Vector2(560f, 64f));
            PlayerTextLocalization.Set(pauseTitle, "PAUSED");
            Button resumeButton = CreateButton(pausePanel, "ResumeButton", "RESUME",
                new Vector2(0.5f, 0.80f), new Vector2(534f, 78f));
            Button settingsButton = CreateButton(pausePanel, "PauseSettingsButton", "SETTINGS",
                new Vector2(0.5f, 0.68f), new Vector2(534f, 78f));
            Button layoutButton = CreateButton(pausePanel, "PauseLayoutButton", "BUTTON LAYOUT",
                new Vector2(0.5f, 0.56f), new Vector2(534f, 78f));
            Button contractDetailsButton = CreateButton(pausePanel, "PauseContractDetailsButton", "CONTRACT DETAILS",
                new Vector2(0.5f, 0.44f), new Vector2(534f, 78f));
            Button hubButton = CreateButton(pausePanel, "PauseHubButton", "BACK TO HUB",
                new Vector2(0.5f, 0.32f), new Vector2(534f, 78f));
            Button mainMenuButton = CreateButton(pausePanel, "PauseMainMenuButton", "MAIN MENU · SAVE",
                new Vector2(0.5f, 0.20f), new Vector2(534f, 78f));
            Button exitButton = CreateButton(pausePanel, "PauseExitButton", "QUIT",
                new Vector2(0.5f, 0.08f), new Vector2(534f, 78f));
            SetButtonLabel(resumeButton, "Resume");
            SetButtonLabel(settingsButton, "Settings");
            SetButtonLabel(layoutButton, "Button Layout");
            SetButtonLabel(contractDetailsButton, "Contract Details");
            SetButtonLabel(hubButton, "Back to hub");
            SetButtonLabel(mainMenuButton, "Main Menu · Save");
            SetButtonLabel(exitButton, "Quit");
            Text pauseSaveStatus = CreateText(pausePanel, "SaveStatus", "", 15,
                TextAnchor.MiddleCenter, TextColor, new Vector2(0.5f, 0.045f), new Vector2(520f, 28f));
            pausePanel.gameObject.SetActive(false);
            DrivingPauseMenuController pauseController = root.AddComponent<DrivingPauseMenuController>();
            SetObject(pauseController, "pausePanel", pausePanel.gameObject);
            SetObject(pauseController, "pauseTitleText", pauseTitle);
            SetObject(pauseController, "pauseButton", pauseButton);
            SetObject(pauseController, "resumeButton", resumeButton);
            SetObject(pauseController, "settingsButton", settingsButton);
            SetObject(pauseController, "layoutButton", layoutButton);
            SetObject(pauseController, "contractDetailsButton", contractDetailsButton);
            SetObject(pauseController, "hubButton", hubButton);
            SetObject(pauseController, "mainMenuButton", mainMenuButton);
            SetObject(pauseController, "exitButton", exitButton);
            SetObject(pauseController, "saveStatusText", pauseSaveStatus);
            SetObject(pauseController, "layoutEditor",
                Object.FindAnyObjectByType<HudLayoutEditorUI>(FindObjectsInactive.Include));
            SetObject(pauseController, "settingsUI",
                Object.FindAnyObjectByType<SettingsScreenUI>(FindObjectsInactive.Include));

            RectTransform dialRoot = CreateRect("SpeedDial", root.transform,
                new Vector2(0.5f, 0.305f), new Vector2(0.5f, 0.305f),
                new Vector2(-312f, -312f), new Vector2(312f, 312f));
            CreateArcGraphic(dialRoot, "SpeedArcBackground",
                new Color(1f, 1f, 1f, 0.35f), 14f, 62f, 1f);
            CreateArcGraphic(dialRoot, "RpmArcBackground",
                new Color(0.941f, 0.659f, 0.18f, 0.35f), 11f, 100f, 1f);
            DrivingHudArcGraphic speedArc = CreateArcGraphic(dialRoot, "SpeedArc",
                new Color(1f, 1f, 1f, 0.96f), 14f, 62f, 0f);
            DrivingHudArcGraphic rpmArc = CreateArcGraphic(dialRoot, "RpmArc",
                new Color(0.941f, 0.659f, 0.18f, 0.98f), 11f, 100f, 0f);
            Text speed = CreateText(dialRoot, "Speed", "—", 84,
                TextAnchor.MiddleCenter, TextColor, new Vector2(0.5f, 0.57f), new Vector2(310f, 96f));
            speed.fontStyle = FontStyle.Bold;
            Text rpm = CreateText(dialRoot, "RPM", "— rpm", 30,
                TextAnchor.MiddleCenter, TextColor, new Vector2(0.5f, 0.73f), new Vector2(250f, 42f));
            rpm.fontStyle = FontStyle.Bold;
            Text speedUnit = CreateText(dialRoot, "SpeedUnit", "km/h", 22,
                TextAnchor.MiddleCenter, TextColor, new Vector2(0.5f, 0.45f), new Vector2(140f, 30f));
            Text missionText = CreateText(root.transform, "MissionTitle", "—", 32,
                TextAnchor.MiddleCenter, TextColor, new Vector2(0.5f, 0.955f), new Vector2(560f, 44f));
            missionText.fontStyle = FontStyle.Bold;
            Text missionProgressText = CreateText(root.transform, "MissionProgress", "—", 22,
                TextAnchor.MiddleCenter, TextColor, new Vector2(0.5f, 0.918f), new Vector2(280f, 32f));
            Image missionProgressFill = CreateImage(root.transform, "MissionProgressFill",
                new Vector2(0.5f, 0.895f), new Vector2(180f, 6f), Accent);
            missionProgressFill.type = Image.Type.Filled;
            missionProgressFill.fillMethod = Image.FillMethod.Horizontal;
            DrivingMissionHUD missionHUD = root.AddComponent<DrivingMissionHUD>();
            SetObject(missionHUD, "missionText", missionText);
            SetObject(missionHUD, "progressText", missionProgressText);
            SetObject(missionHUD, "progressFill", missionProgressFill);
            SetObject(missionHUD, "contractBoard", Object.FindAnyObjectByType<CompanyContractBoard>());
            SetObject(missionHUD, "saveSystem", Object.FindAnyObjectByType<CompanySaveSystem>());
            Text fuel = CreateText(root.transform, "Fuel", "HUD fuel unavailable", 20,
                TextAnchor.MiddleCenter, TextColor, new Vector2(0.409f, 0.166f), new Vector2(200f, 36f));
            Image fuelFill = CreateImage(root.transform, "FuelLevelFill", new Vector2(0.409f, 0.135f),
                new Vector2(150f, 10f), Accent);
            fuelFill.type = Image.Type.Filled;
            fuelFill.fillMethod = Image.FillMethod.Horizontal;
            Text payload = CreateText(root.transform, "Payload", "HUD payload unavailable", 24,
                TextAnchor.MiddleLeft, TextColor, new Vector2(0.10f, 0.87f), new Vector2(380f, 40f));
            Text engineTemp = CreateText(root.transform, "EngineTemperature", "", 22,
                TextAnchor.MiddleLeft, TextColor, new Vector2(0.10f, 0.835f), new Vector2(320f, 36f));
            Text clutchTemp = CreateText(root.transform, "ClutchTemperature", "", 22,
                TextAnchor.MiddleLeft, TextColor, new Vector2(0.10f, 0.80f), new Vector2(320f, 36f));
            Text air = CreateText(root.transform, "AirPressure", "", 20,
                TextAnchor.MiddleCenter, TextColor, new Vector2(0.591f, 0.166f), new Vector2(200f, 36f));
            Text warnings = CreateText(root.transform, "Warnings", "", 26,
                TextAnchor.MiddleCenter, new Color(1f, 0.35f, 0.24f, 1f),
                new Vector2(0.5f, 0.69f), new Vector2(760f, 46f));

            TruckTelemetryHUD telemetry = root.AddComponent<TruckTelemetryHUD>();
            SetObject(telemetry, "speedText", speed);
            SetObject(telemetry, "speedUnitText", speedUnit);
            SetObject(telemetry, "engineRpmText", rpm);
            
            SetObject(telemetry, "fuelText", fuel);
            SetObject(telemetry, "fuelLevelFill", fuelFill);
            SetObject(telemetry, "payloadText", payload);
            SetObject(telemetry, "engineTemperatureText", engineTemp);
            SetObject(telemetry, "clutchTemperatureText", clutchTemp);
            SetObject(telemetry, "airPressureText", air);
            SetObject(telemetry, "warningsText", warnings);

            RectTransform steeringArea = CreateRect("SteeringWheelTouchArea", root.transform,
                new Vector2(0.098f, 0.168f), new Vector2(0.098f, 0.168f),
                new Vector2(-140f, -140f), new Vector2(140f, 140f));
            Image steeringAreaImage = steeringArea.gameObject.AddComponent<Image>();
            steeringAreaImage.color = new Color(0.04f, 0.05f, 0.06f, 0f);
            steeringAreaImage.raycastTarget = true;

            RectTransform wheelVisual = CreateRect("WheelVisual", steeringArea,
                Vector2.zero, Vector2.one, new Vector2(12f, 12f), new Vector2(-12f, -12f));
            AddArcDisc(wheelVisual.gameObject, new Color(1f, 1f, 1f, 0.55f), 16f, false);
            RectTransform spokeHorizontal = CreateRect("SpokeHorizontal", wheelVisual,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(20f, -7f), new Vector2(-20f, 7f));
            Image spokeHorizontalImage = spokeHorizontal.gameObject.AddComponent<Image>();
            spokeHorizontalImage.color = new Color(1f, 1f, 1f, 0.5f);
            spokeHorizontalImage.raycastTarget = false;
            RectTransform spokeVertical = CreateRect("SpokeVertical", wheelVisual,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(-7f, 20f), new Vector2(7f, -20f));
            Image spokeVerticalImage = spokeVertical.gameObject.AddComponent<Image>();
            spokeVerticalImage.color = new Color(1f, 1f, 1f, 0.5f);
            spokeVerticalImage.raycastTarget = false;

            RectTransform wheelHub = CreateRect("WheelHub", wheelVisual,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-25f, -25f), new Vector2(25f, 25f));
            AddArcDisc(wheelHub.gameObject, Accent, 25f, false);

            TruckSteeringWheelTouchInput steeringWheel = steeringArea.gameObject
                .AddComponent<TruckSteeringWheelTouchInput>();
            steeringWheel.Configure(null, steeringArea, wheelVisual);
            RectTransform gateRoot = CreateRect("GearGate", root.transform,
                new Vector2(0.230f, 0.442f), new Vector2(0.230f, 0.442f),
                new Vector2(-178f, -178f), new Vector2(178f, 178f));
            RectTransform selectorPositionsRoot = CreateRect("SelectorPositions", gateRoot,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform gateTracksRect = CreateRect("GateTracks", selectorPositionsRoot,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            DrivingHudGateTrackGraphic gateTracks = gateTracksRect.gameObject.AddComponent<DrivingHudGateTrackGraphic>();
            gateTracks.color = new Color(1f, 1f, 1f, 0.48f);
            gateTracks.raycastTarget = false;
            Button[] gearButtons = new Button[16];
            for (int i = 0; i < gearButtons.Length; i++)
            {
                gearButtons[i] = CreateSelectorButton(selectorPositionsRoot, "Gear_" + (i + 1),
                    (i + 1).ToString(), new Vector2(0.5f, 0.5f), new Vector2(58f, 44f));
            }
            Button reverseSelector = CreateSelectorButton(selectorPositionsRoot, "ReverseSelector", "R",
                new Vector2(0.5f, 0.5f), new Vector2(54f, 44f));
            Button neutralSelector = CreateSelectorButton(selectorPositionsRoot, "NeutralSelector", "N",
                new Vector2(0.5f, 0.5f), new Vector2(54f, 44f));
            RectTransform selectorDot = CreateRect("SelectorDot", selectorPositionsRoot,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-11f, -11f), new Vector2(11f, 11f));
            Image selectorDotImage = selectorDot.gameObject.AddComponent<Image>();
            selectorDotImage.sprite = GetHudSprite();
            selectorDotImage.color = Accent;
            selectorDotImage.raycastTarget = false;
            Button rangeButton = CreateSelectorButton(gateRoot, "RangeSwitch", "H/L",
                new Vector2(0.5f, -0.095f), new Vector2(93f, 40f));
            Button splitterButton = CreateSelectorButton(gateRoot, "SplitterSwitch", "SPLIT",
                new Vector2(0.78f, -0.095f), new Vector2(86f, 40f));
            Button tipMaticUpshift = CreateSelectorButton(gateRoot, "TipMaticUpshift", "+",
                new Vector2(0.5f, 0.68f), new Vector2(62f, 46f));
            Button tipMaticDownshift = CreateSelectorButton(gateRoot, "TipMaticDownshift", "−",
                new Vector2(0.5f, 0.32f), new Vector2(62f, 46f));
            Text rangeLabel = CreateText(gateRoot, "RangeLabel", "", 13,
                TextAnchor.MiddleCenter, Accent, new Vector2(0.5f, -0.17f), new Vector2(160f, 24f));
            Text splitterLabel = CreateText(gateRoot, "SplitterLabel", "", 13,
                TextAnchor.MiddleCenter, Accent, new Vector2(0.78f, -0.17f), new Vector2(120f, 24f));
            Button realisticButton = CreateSelectorButton(gateRoot, "RealisticMode", "REAL",
                new Vector2(0.42f, 0.04f), new Vector2(91f, 44f));
            Button economyButton = CreateSelectorButton(gateRoot, "EconomyMode", "ECO",
                new Vector2(0.60f, 0.04f), new Vector2(81f, 44f));
            RectTransform gearKnob = CreateRect("GearKnob", root.transform,
                new Vector2(0.230f, 0.133f), new Vector2(0.230f, 0.133f),
                new Vector2(-83f, -83f), new Vector2(83f, 83f));
            RectTransform stickShaft = CreateRect("GearStickShaft", gearKnob,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-9f, -54f), new Vector2(9f, 8f));
            Image shaftImage = stickShaft.gameObject.AddComponent<Image>();
            shaftImage.color = new Color(0.22f, 0.23f, 0.24f, 1f);
            shaftImage.raycastTarget = false;
            DrivingHudArcGraphic knobFace = gearKnob.gameObject.AddComponent<DrivingHudArcGraphic>();
            knobFace.color = new Color(0.10f, 0.11f, 0.12f, 0.94f);
            knobFace.raycastTarget = true;
            SerializedObject knobFaceData = new SerializedObject(knobFace);
            knobFaceData.FindProperty("thickness").floatValue = 83f;
            knobFaceData.FindProperty("radiusInset").floatValue = 0f;
            knobFaceData.FindProperty("fillAmount").floatValue = 1f;
            knobFaceData.FindProperty("startAngleDegrees").floatValue = 0f;
            knobFaceData.FindProperty("sweepAngleDegrees").floatValue = 360f;
            knobFaceData.FindProperty("segments").intValue = 72;
            knobFaceData.ApplyModifiedPropertiesWithoutUndo();
            Button gearKnobButton = gearKnob.gameObject.AddComponent<Button>();
            gearKnobButton.targetGraphic = knobFace;
            Text gearStatus = CreateText(gearKnob, "GearStatus", "N", 44,
                TextAnchor.MiddleCenter, Accent, new Vector2(0.5f, 0.55f), new Vector2(160f, 90f));
            CreateText(gearKnob, "GearCaption", "GEAR", 18,
                TextAnchor.MiddleCenter, new Color(0.75f, 0.72f, 0.66f, 1f),
                new Vector2(0.5f, 0.22f), new Vector2(160f, 30f));

            TruckTouchDrivingInput touch = root.AddComponent<TruckTouchDrivingInput>();
            SetObject(touch, "gearStatusText", gearStatus);
            DrivingHudGearGate gearGate = root.AddComponent<DrivingHudGearGate>();
            SetObject(gearGate, "touchInput", touch);
            SetObject(gearGate, "gateRoot", gateRoot.gameObject);
            SetObject(gearGate, "selectorPositionsRoot", selectorPositionsRoot.gameObject);
            SetObject(gearGate, "rangeButton", rangeButton);
            SetObject(gearGate, "splitterButton", splitterButton);
            SetObject(gearGate, "splitterLabel", splitterLabel);
            SetObject(gearGate, "tipMaticUpshiftButton", tipMaticUpshift);
            SetObject(gearGate, "tipMaticDownshiftButton", tipMaticDownshift);
            SetObject(gearGate, "selectorDot", selectorDotImage);
            SetObject(gearGate, "gateTracksGraphic", gateTracks);
            SetObject(gearGate, "reverseButton", reverseSelector);
            SetObject(gearGate, "neutralButton", neutralSelector);
            SetObject(gearGate, "rangeLabel", rangeLabel);
            SetObject(gearGate, "realisticButton", realisticButton);
            SetObject(gearGate, "economyButton", economyButton);
            DrivingHudSelectorHandle selectorHandle = gearKnob.gameObject.AddComponent<DrivingHudSelectorHandle>();
            SetObject(selectorHandle, "gearGate", gearGate);
            SerializedObject gateData = new SerializedObject(gearGate);
            SerializedProperty gearArray = gateData.FindProperty("gearButtons");
            gearArray.arraySize = gearButtons.Length;
            for (int i = 0; i < gearButtons.Length; i++)
                gearArray.GetArrayElementAtIndex(i).objectReferenceValue = gearButtons[i];
            gateData.ApplyModifiedPropertiesWithoutUndo();

            Slider throttle = CreateSlider(root.transform, "Throttle", new Vector2(0.938f, 0.243f),
                new Vector2(167f, 253f), Slider.Direction.BottomToTop,
                new Color(0.941f, 0.659f, 0.18f, 0.85f));
            Slider brake = CreateSlider(root.transform, "ServiceBrake", new Vector2(0.833f, 0.119f),
                new Vector2(185f, 173f), Slider.Direction.BottomToTop,
                new Color(0.85f, 0.34f, 0.24f, 0.85f));
            Slider clutch = CreateSlider(root.transform, "Clutch", new Vector2(0.938f, 0.076f),
                new Vector2(167f, 77f), Slider.Direction.BottomToTop,
                new Color(0.47f, 0.67f, 1f, 0.75f));
            CreateText(throttle.GetComponent<RectTransform>(), "ThrottleLabel", "Throttle", 20,
                TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.9f),
                new Vector2(0.5f, 0.5f), new Vector2(160f, 36f));
            CreateText(clutch.GetComponent<RectTransform>(), "ClutchLabel", "Clutch", 18,
                TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.9f),
                new Vector2(0.5f, 0.5f), new Vector2(160f, 32f));
            CreateText(brake.GetComponent<RectTransform>(), "BrakeLabel", "Brake", 20,
                TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.9f),
                new Vector2(0.5f, 0.5f), new Vector2(160f, 36f));

            TruckPedalInput pedals = root.AddComponent<TruckPedalInput>();
            SerializedObject pedalData = new SerializedObject(pedals);
            SerializedProperty pedalArray = pedalData.FindProperty("pedals");
            pedalArray.arraySize = 3;
            SetPedal(pedalArray.GetArrayElementAtIndex(0), TruckPedalKind.Throttle, throttle);
            SetPedal(pedalArray.GetArrayElementAtIndex(1), TruckPedalKind.ServiceBrake, brake);
            SetPedal(pedalArray.GetArrayElementAtIndex(2), TruckPedalKind.Clutch, clutch);
            pedalData.ApplyModifiedPropertiesWithoutUndo();

            Button dumpToggle = CreateDumpIconButton(root.transform, new Vector2(0.833f, 0.256f));
            Button parking = CreateButton(root.transform, "ParkingBrake", "Handbrake", new Vector2(0.469f, 0.032f), new Vector2(127f, 38f));
            Text dumpState = CreateText(root.transform, "DumpBodyAvailability", "", 15,
                TextAnchor.MiddleCenter, TextColor, new Vector2(0.833f, 0.325f), new Vector2(300f, 34f));
            Text parkAvailability = CreateText(root.transform, "ParkingBrakeAvailability", "", 14,
                TextAnchor.MiddleCenter, TextColor, new Vector2(0.469f, 0.095f), new Vector2(300f, 30f));
            Text parkState = CreateText(root.transform, "ParkingBrakeState", "", 14,
                TextAnchor.MiddleCenter, Accent, new Vector2(0.469f, 0.068f), new Vector2(300f, 30f));
            ContextAwareVehicleHUD contextual = root.AddComponent<ContextAwareVehicleHUD>();
            SetObject(contextual, "dumpBodyToggleButton", dumpToggle);
            SetObject(contextual, "parkingBrakeButton", parking);
            SetObject(contextual, "dumpBodyAvailabilityText", dumpState);
            SetObject(contextual, "parkingBrakeAvailabilityText", parkAvailability);
            SetObject(contextual, "parkingBrakeStateText", parkState);

            RectTransform mapAnchor = CreateRect("NavigationMinimap", root.transform,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-394f, -394f), new Vector2(-37f, -37f));
            NavigationMinimapHUD minimap = mapAnchor.gameObject.AddComponent<NavigationMinimapHUD>();
            SerializedObject minimapData = new SerializedObject(minimap);
            minimapData.FindProperty("mapSize").vector2Value = new Vector2(357f, 357f);
            minimapData.FindProperty("screenOffset").vector2Value = new Vector2(37f, 37f);
            minimapData.ApplyModifiedPropertiesWithoutUndo();

            TruckGameplayHUDBinder binder = root.AddComponent<TruckGameplayHUDBinder>();
            SetObject(binder, "telemetryHUD", telemetry);
            SetObject(binder, "navigationMinimapHUD", minimap);
            SetObject(binder, "contextualHUD", contextual);
            SetObject(binder, "touchDrivingInput", touch);
            SetObject(binder, "steeringWheelTouchInput", steeringWheel);
            SetObject(binder, "pedalInput", pedals);
            DrivingHudTelemetryArcs dialTelemetry = root.AddComponent<DrivingHudTelemetryArcs>();
            SetObject(dialTelemetry, "hudBinder", binder);
            SetObject(dialTelemetry, "speedArc", speedArc);
            SetObject(dialTelemetry, "rpmArc", rpmArc);

            DrivingHudLayoutModeController layoutMode = root.AddComponent<DrivingHudLayoutModeController>();
            SetObject(layoutMode, "dialRoot", dialRoot);
            SetObject(layoutMode, "toggleButton", interfaceButton);
            SetObject(layoutMode, "speedText", speed);
            SetObject(layoutMode, "rpmText", rpm);
            SetObject(layoutMode, "speedUnitText", speedUnit);

            HudLayoutCustomizer layoutCustomizer = root.AddComponent<HudLayoutCustomizer>();
            SerializedObject layoutData = new SerializedObject(layoutCustomizer);
            SerializedProperty layoutControls = layoutData.FindProperty("controls");
            RectTransform throttleRect = throttle.GetComponent<RectTransform>();
            RectTransform brakeRect = brake.GetComponent<RectTransform>();
            RectTransform clutchRect = clutch.GetComponent<RectTransform>();
            layoutControls.arraySize = 12;
            SetLayoutControl(layoutControls.GetArrayElementAtIndex(0), "steering_wheel",
                steeringArea, steeringAreaImage, new Vector2(180f, 180f), new Vector2(420f, 420f));
            SetLayoutControl(layoutControls.GetArrayElementAtIndex(1), "throttle",
                throttleRect, throttle.GetComponent<Image>(), new Vector2(48f, 100f), new Vector2(180f, 420f));
            SetLayoutControl(layoutControls.GetArrayElementAtIndex(2), "service_brake",
                brakeRect, brake.GetComponent<Image>(), new Vector2(48f, 60f), new Vector2(220f, 420f));
            SetLayoutControl(layoutControls.GetArrayElementAtIndex(3), "clutch",
                clutchRect, clutch.GetComponent<Image>(), new Vector2(48f, 60f), new Vector2(220f, 420f));
            SetLayoutControl(layoutControls.GetArrayElementAtIndex(4), "gear_gate",
                gateRoot, null, new Vector2(240f, 180f), new Vector2(520f, 360f));
            SetLayoutControl(layoutControls.GetArrayElementAtIndex(5), "dump_toggle",
                dumpToggle.GetComponent<RectTransform>(), dumpToggle.GetComponent<Image>());
            SetLayoutControl(layoutControls.GetArrayElementAtIndex(6), "parking_brake",
                parking.GetComponent<RectTransform>(), parking.GetComponent<Image>());
            SetLayoutControl(layoutControls.GetArrayElementAtIndex(7), "camera_toggle",
                cameraButton.GetComponent<RectTransform>(), cameraButton.GetComponent<Image>());
            SetLayoutControl(layoutControls.GetArrayElementAtIndex(8), "pause",
                pauseButton.GetComponent<RectTransform>(), pauseButton.GetComponent<Image>());
            SetLayoutControl(layoutControls.GetArrayElementAtIndex(9), "navigation_minimap",
                mapAnchor, null, new Vector2(120f, 120f), new Vector2(500f, 500f));
            SetLayoutControl(layoutControls.GetArrayElementAtIndex(10), "interface_toggle",
                interfaceButton.GetComponent<RectTransform>(), interfaceButton.GetComponent<Image>());
            SetLayoutControl(layoutControls.GetArrayElementAtIndex(11), "speed_dial",
                dialRoot, speedArc, new Vector2(180f, 120f), new Vector2(700f, 700f));
            layoutData.ApplyModifiedPropertiesWithoutUndo();

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                Undo.RegisterCreatedObjectUndo(eventSystem, "Create Driving HUD Event System");
            }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            foreach (Transform existing in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (existing != null && existing.parent == null && existing.gameObject.name == "DrivingHUDScreen")
                    Undo.DestroyObjectImmediate(existing.gameObject);
            }
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Generate Heavy Haulers Driving HUD");

            TruckGarageSpawnService garage = Object.FindAnyObjectByType<TruckGarageSpawnService>();
            RoadNavigationTracker tracker = Object.FindAnyObjectByType<RoadNavigationTracker>();
            RoadNetworkCatalog catalog = FindRoadNetworkCatalog(tracker);
            OffRoadTerrainRoutePlanner offRoad = Object.FindAnyObjectByType<OffRoadTerrainRoutePlanner>();
            SetObject(instance.GetComponent<TruckGameplayHUDBinder>(), "garageSpawnService", garage);
            CompanyCareerScreenRouter router = Object.FindAnyObjectByType<CompanyCareerScreenRouter>();
            if (router != null)
            {
                router.ConfigureDrivingHud(instance);
                SetObject(instance.GetComponent<DrivingPauseMenuController>(), "screenRouter", router);
            }
            DrivingMissionHUD generatedMissionHUD = instance.GetComponent<DrivingMissionHUD>();
            if (generatedMissionHUD != null)
                generatedMissionHUD.Configure(Object.FindAnyObjectByType<CompanyContractBoard>(),
                    Object.FindAnyObjectByType<CompanySaveSystem>());
            TruckFollowCamera followCamera = Object.FindAnyObjectByType<TruckFollowCamera>();
            Button generatedCameraButton = instance.transform.Find("CameraToggleButton") != null
                ? instance.transform.Find("CameraToggleButton").GetComponent<Button>() : null;
            if (followCamera != null)
                followCamera.Configure(garage, generatedCameraButton);
            else if (generatedCameraButton != null)
                generatedCameraButton.interactable = false;
            NavigationMinimapHUD generatedMinimap = instance.GetComponent<NavigationMinimapHUD>();
            SetObject(generatedMinimap, "tracker", tracker);
            SetObject(generatedMinimap, "catalog", catalog);
            SetObject(generatedMinimap, "offRoadPlanner", offRoad);
            if (generatedMinimap != null)
                generatedMinimap.Configure(tracker, catalog, garage != null && garage.ActiveVehicle != null
                    ? garage.ActiveVehicle.transform : null);

            TruckGameplayHUDBinder generatedBinder = instance.GetComponent<TruckGameplayHUDBinder>();
            if (generatedBinder != null)
                generatedBinder.RefreshBinding();

            Selection.activeGameObject = instance;
            Debug.Log("[Heavy Haulers] Screen 8 driving HUD generated. Assign missing scene navigation services if this scene does not contain them.");
        }

        private static RoadNetworkCatalog FindRoadNetworkCatalog(RoadNavigationTracker tracker)
        {
            if (tracker != null)
            {
                SerializedObject trackerData = new SerializedObject(tracker);
                SerializedProperty catalogProperty = trackerData.FindProperty("catalog");
                if (catalogProperty != null &&
                    catalogProperty.objectReferenceValue is RoadNetworkCatalog assignedCatalog)
                    return assignedCatalog;
            }

            string[] matches = AssetDatabase.FindAssets("t:RoadNetworkCatalog");
            return matches.Length == 0
                ? null
                : AssetDatabase.LoadAssetAtPath<RoadNetworkCatalog>(
                    AssetDatabase.GUIDToAssetPath(matches[0]));
        }

        private static void SetLayoutControl(SerializedProperty item, string id,
            RectTransform target, Graphic graphic, Vector2 minimumSize = default, Vector2 maximumSize = default)
        {
            item.FindPropertyRelative("id").stringValue = id;
            item.FindPropertyRelative("target").objectReferenceValue = target;
            item.FindPropertyRelative("graphic").objectReferenceValue = graphic;
            item.FindPropertyRelative("canvasGroup").objectReferenceValue = null;
            item.FindPropertyRelative("minimumSize").vector2Value = minimumSize == default
                ? new Vector2(48f, 48f) : minimumSize;
            item.FindPropertyRelative("maximumSize").vector2Value = maximumSize == default
                ? new Vector2(320f, 320f) : maximumSize;
        }

        private static void SetPedal(SerializedProperty item, TruckPedalKind kind, Slider slider)
        {
            item.FindPropertyRelative("pedal").enumValueIndex = (int)kind;
            item.FindPropertyRelative("mode").enumValueIndex = 0;
            item.FindPropertyRelative("slider").objectReferenceValue = slider;
            item.FindPropertyRelative("sensitivity").floatValue = 1f;
            item.FindPropertyRelative("riseRate").floatValue = 4f;
            item.FindPropertyRelative("releaseRate").floatValue = 8f;
        }

        private static Slider CreateSlider(Transform parent, string name, Vector2 anchor,
            Vector2 size, Slider.Direction direction, Color fillColor)
        {
            RectTransform rect = CreateRect(name, parent, anchor, anchor, Vector2.zero, Vector2.zero);
            rect.sizeDelta = size;
            Image background = rect.gameObject.AddComponent<Image>();
            background.sprite = GetHudSprite();
            background.color = new Color(0.85f, 0.88f, 0.92f, 0.20f);
            RectTransform fillRect = CreateRect("Fill", rect, Vector2.zero, Vector2.one,
                new Vector2(3f, 3f), new Vector2(-3f, -3f));
            Image fill = fillRect.gameObject.AddComponent<Image>();
            fill.color = fillColor;
            RectTransform handleRect = CreateRect("Handle", rect,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            handleRect.sizeDelta = direction == Slider.Direction.BottomToTop
                ? new Vector2(size.x - 8f, 34f) : new Vector2(34f, size.y - 8f);
            Image handle = handleRect.gameObject.AddComponent<Image>();
            handle.color = new Color(1f, 1f, 1f, 0f);
            Slider slider = rect.gameObject.AddComponent<Slider>();
            slider.direction = direction;
            slider.minValue = direction == Slider.Direction.LeftToRight ? -1f : 0f;
            slider.maxValue = 1f;
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handle;
            slider.value = 0f;
            return slider;
        }

        private static void SetButtonLabel(Button button, string key)
        {
            if (button != null)
                PlayerTextLocalization.Set(button.GetComponentInChildren<Text>(), key);
        }

        private static DrivingHudArcGraphic CreateArcGraphic(Transform parent, string name,
            Color color, float thickness, float radiusInset, float fillAmount)
        {
            RectTransform rect = CreateRect(name, parent, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            DrivingHudArcGraphic arc = rect.gameObject.AddComponent<DrivingHudArcGraphic>();
            arc.color = color;
            arc.raycastTarget = false;
            SerializedObject data = new SerializedObject(arc);
            data.FindProperty("thickness").floatValue = thickness;
            data.FindProperty("radiusInset").floatValue = radiusInset;
            data.FindProperty("fillAmount").floatValue = fillAmount;
            data.FindProperty("startAngleDegrees").floatValue = 225f;
            data.FindProperty("sweepAngleDegrees").floatValue = 270f;
            data.ApplyModifiedPropertiesWithoutUndo();
            return arc;
        }

        private static DrivingHudArcGraphic AddArcDisc(GameObject target, Color color,
            float thickness, bool raycastTarget)
        {
            DrivingHudArcGraphic arc = target.AddComponent<DrivingHudArcGraphic>();
            arc.color = color;
            arc.raycastTarget = raycastTarget;
            SerializedObject data = new SerializedObject(arc);
            data.FindProperty("thickness").floatValue = thickness;
            data.FindProperty("radiusInset").floatValue = 0f;
            data.FindProperty("fillAmount").floatValue = 1f;
            data.FindProperty("startAngleDegrees").floatValue = 0f;
            data.FindProperty("sweepAngleDegrees").floatValue = 360f;
            data.FindProperty("segments").intValue = 72;
            data.ApplyModifiedPropertiesWithoutUndo();
            return arc;
        }

        private static Sprite GetHudSprite()
        {
            if (hudSprite != null)
            {
                return hudSprite;
            }

            hudSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            if (hudSprite == null)
            {
                hudSprite = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
            }

            return hudSprite;
        }

        private static Button CreateRoundButton(Transform parent, string name, string glyph, Vector2 anchor)
        {
            RectTransform rect = CreateRect(name, parent, anchor, anchor,
                new Vector2(-38.5f, -38.5f), new Vector2(38.5f, 38.5f));
            DrivingHudArcGraphic image = AddArcDisc(rect.gameObject,
                new Color(0.9f, 0.92f, 0.95f, 0.30f), 38.5f, true);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text iconText = CreateText(rect, "Icon", glyph, 36, TextAnchor.MiddleCenter, Accent,
                Vector2.one * 0.5f, new Vector2(64f, 64f));
            iconText.fontStyle = FontStyle.Bold;
            return button;
        }

        private static Button CreateSelectorButton(Transform parent, string name, string label,
            Vector2 anchor, Vector2 size)
        {
            RectTransform rect = CreateRect(name, parent, anchor, anchor, Vector2.zero, Vector2.zero);
            rect.sizeDelta = size;
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0f);
            image.raycastTarget = true;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text selectorLabel = CreateText(rect, "Label", label, 24, TextAnchor.MiddleCenter, TextColor,
                Vector2.one * 0.5f, size);
            selectorLabel.fontStyle = FontStyle.Bold;
            return button;
        }

        private static Button CreateDumpIconButton(Transform parent, Vector2 anchor)
        {
            RectTransform rect = CreateRect("DumpBodyToggle", parent, anchor, anchor,
                new Vector2(-92f, -32f), new Vector2(92f, 32f));
            Image background = rect.gameObject.AddComponent<Image>();
            background.sprite = GetHudSprite();
            background.color = new Color(0.08f, 0.09f, 0.1f, 0.58f);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;

            RectTransform body = CreateRect("TipperBox", rect, new Vector2(0.18f, 0.43f),
                new Vector2(0.76f, 0.78f), Vector2.zero, Vector2.zero);
            body.localRotation = Quaternion.Euler(0f, 0f, -12f);
            Image bodyImage = body.gameObject.AddComponent<Image>();
            bodyImage.color = TextColor;
            bodyImage.raycastTarget = false;
            RectTransform cab = CreateRect("Cab", rect, new Vector2(0.68f, 0.22f),
                new Vector2(0.88f, 0.58f), Vector2.zero, Vector2.zero);
            Image cabImage = cab.gameObject.AddComponent<Image>();
            cabImage.color = TextColor;
            cabImage.raycastTarget = false;
            for (int i = 0; i < 2; i++)
            {
                RectTransform wheel = CreateRect("Wheel_" + i, rect,
                    new Vector2(i == 0 ? 0.28f : 0.72f, 0.08f),
                    new Vector2(i == 0 ? 0.28f : 0.72f, 0.08f),
                    new Vector2(-7f, -7f), new Vector2(7f, 7f));
                Image wheelImage = wheel.gameObject.AddComponent<Image>();
                wheelImage.sprite = GetHudSprite();
                wheelImage.color = Accent;
                wheelImage.raycastTarget = false;
            }
            return button;
        }

        private static Button CreateButton(Transform parent, string name, string label,
            Vector2 anchor, Vector2 size)
        {
            RectTransform rect = CreateRect(name, parent, anchor, anchor, Vector2.zero, Vector2.zero);
            rect.sizeDelta = size;
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = Panel;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            CreateText(rect, "Label", label, 18, TextAnchor.MiddleCenter, TextColor, Vector2.one * 0.5f, size);
            return button;
        }

        private static Text CreateText(Transform parent, string name, string value, int fontSize,
            TextAnchor alignment, Color color, Vector2 anchor, Vector2 size)
        {
            RectTransform rect = CreateRect(name, parent, anchor, anchor, Vector2.zero, Vector2.zero);
            rect.sizeDelta = size;
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.text = value;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private static Image CreateImage(Transform parent, string name, Vector2 anchor, Vector2 size, Color color)
        {
            RectTransform rect = CreateRect(name, parent, anchor, anchor, Vector2.zero, Vector2.zero);
            rect.sizeDelta = size;
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform CreateRect(string name, Transform parent,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return rect;
        }

        private static void SetObject(Object target, string propertyName, Object value)
        {
            if (target == null) return;
            SerializedObject data = new SerializedObject(target);
            SerializedProperty property = data.FindProperty(propertyName);
            if (property == null) return;
            property.objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            string folder = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}