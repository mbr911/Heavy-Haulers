using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Displays only verified selector positions and supports a press-and-drag gear change.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DrivingHudGearGate : MonoBehaviour
    {
        [SerializeField] private TruckTouchDrivingInput touchInput;
        [SerializeField] private GameObject gateRoot;
        [SerializeField] private GameObject selectorPositionsRoot;
        [SerializeField] private Button[] gearButtons;
        [SerializeField] private Button rangeButton;
        [SerializeField] private Button splitterButton;
        [SerializeField] private Text splitterLabel;
        [SerializeField] private Button tipMaticUpshiftButton;
        [SerializeField] private Button tipMaticDownshiftButton;
        [SerializeField] private Button reverseButton;
        [SerializeField] private Button neutralButton;
        [SerializeField] private Text rangeLabel;
        [SerializeField] private Button realisticButton;
        [SerializeField] private Button economyButton;
        [SerializeField] private Image selectorDot;
        [SerializeField] private DrivingHudGateTrackGraphic gateTracksGraphic;
        [SerializeField, Min(20f)] private float maximumSelectionDistance = 90f;

        private TruckVehicleController cachedVehicle;
        private TruckGearboxShiftPatternDefinition cachedTrackPattern;
        private bool cachedTracksVisible;
        private bool isShifting;
        private float nextRefresh;

        private static readonly Color AccentColor = new Color(0.95f, 0.68f, 0.16f, 1f);

        private void Awake()
        {
            if (rangeButton != null)
                rangeButton.onClick.AddListener(CycleRange);
            if (splitterButton != null)
                splitterButton.onClick.AddListener(CycleSplitter);
            if (tipMaticUpshiftButton != null)
                tipMaticUpshiftButton.onClick.AddListener(ShiftTipMaticUp);
            if (tipMaticDownshiftButton != null)
                tipMaticDownshiftButton.onClick.AddListener(ShiftTipMaticDown);
            if (realisticButton != null)
                realisticButton.onClick.AddListener(SelectRealistic);
            if (economyButton != null)
                economyButton.onClick.AddListener(SelectEconomy);
            Refresh();
        }

        private void OnDestroy()
        {
            if (rangeButton != null) rangeButton.onClick.RemoveListener(CycleRange);
            if (splitterButton != null) splitterButton.onClick.RemoveListener(CycleSplitter);
            if (tipMaticUpshiftButton != null) tipMaticUpshiftButton.onClick.RemoveListener(ShiftTipMaticUp);
            if (tipMaticDownshiftButton != null) tipMaticDownshiftButton.onClick.RemoveListener(ShiftTipMaticDown);
            if (realisticButton != null) realisticButton.onClick.RemoveListener(SelectRealistic);
            if (economyButton != null) economyButton.onClick.RemoveListener(SelectEconomy);
        }

        private void Update()
        {
            TruckVehicleController current = touchInput == null ? null : touchInput.Vehicle;
            if (current != cachedVehicle)
            {
                cachedVehicle = current;
                isShifting = false;
                Refresh();
            }
            else if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + 0.15f;
                Refresh();
            }
        }

        public void Refresh()
        {
            TruckVehicleController vehicle = touchInput == null ? null : touchInput.Vehicle;
            TruckPhysicsProfile profile = vehicle == null ? null : vehicle.Profile;
            bool manual = vehicle != null && !vehicle.IsEasyMode;
            bool hasPattern = vehicle != null && vehicle.HasVerifiedManualOverride;
            bool tipMatic = IsTipMaticSelected(vehicle);
            bool showTipMaticControls = manual && tipMatic;
            TruckGearboxShiftPatternDefinition pattern = hasPattern ? vehicle.ActiveGearboxShiftPattern : null;
            bool hasRanges = pattern != null &&
                pattern.rangeControlMethod != TruckGearboxRangeControlMethod.None &&
                pattern.rangeLabels != null && pattern.rangeLabels.Length > 1;
            bool hasSplitters = pattern != null && pattern.splitterLabels != null && pattern.splitterLabels.Length > 1;

            if (gateRoot != null)
                gateRoot.SetActive(profile != null);

            bool showSelector = manual && hasPattern;
            if (gateTracksGraphic != null &&
                (pattern != cachedTrackPattern || showSelector != cachedTracksVisible))
            {
                cachedTrackPattern = pattern;
                cachedTracksVisible = showSelector;
                gateTracksGraphic.SetTracks(showSelector && pattern != null ? pattern.gateTracks : null);
            }
            if (selectorPositionsRoot != null)
                selectorPositionsRoot.SetActive((showSelector ||
                    (vehicle != null && vehicle.IsEasyMode)) && isShifting);

            if (rangeButton != null)
            {
                rangeButton.gameObject.SetActive(showSelector && hasRanges);
                rangeButton.interactable = showSelector && hasRanges && vehicle != null && vehicle.SpeedKph < 0.1f && vehicle.CurrentGear == 0;
                Text rangeButtonText = rangeButton.GetComponentInChildren<Text>();
                if (rangeButtonText != null)
                    rangeButtonText.text = pattern != null && pattern.rangeLabels != null && pattern.rangeLabels.Length > 2 ? "R/S" : "H/L";
            }
            if (splitterButton != null)
            {
                splitterButton.gameObject.SetActive(showSelector && hasSplitters);
                splitterButton.interactable = showSelector && hasSplitters && vehicle != null &&
                    (vehicle.CurrentGear <= 0 || !vehicle.RequiresClutchInput || vehicle.ClutchInput >= 0.5f);
            }
            if (splitterLabel != null)
            {
                splitterLabel.text = hasSplitters
                    ? pattern.splitterLabels[Mathf.Clamp(vehicle.SelectedGearboxSplitterIndex, 0, pattern.splitterLabels.Length - 1)]
                    : string.Empty;
                splitterLabel.gameObject.SetActive(showSelector && hasSplitters);
            }
            if (tipMaticUpshiftButton != null)
            {
                tipMaticUpshiftButton.gameObject.SetActive(showTipMaticControls);
                tipMaticUpshiftButton.interactable = showTipMaticControls && vehicle != null && vehicle.CurrentGear < profile.forwardGears;
            }
            if (tipMaticDownshiftButton != null)
            {
                tipMaticDownshiftButton.gameObject.SetActive(showTipMaticControls);
                tipMaticDownshiftButton.interactable = showTipMaticControls && vehicle != null && vehicle.CurrentGear > 0;
            }
            if (rangeLabel != null)
            {
                rangeLabel.text = showTipMaticControls ? "TIPMATIC · MANUAL OVERRIDE" : hasRanges
                    ? pattern.rangeLabels[Mathf.Clamp(vehicle.SelectedGearboxRangeIndex, 0, pattern.rangeLabels.Length - 1)]
                    : string.Empty;
                rangeLabel.gameObject.SetActive((showSelector && hasRanges) || showTipMaticControls);
            }

            int activeRange = hasRanges && vehicle != null ? vehicle.SelectedGearboxRangeIndex : -1;
            if (reverseButton != null)
            {
                TruckGearboxShiftPosition reverse = FindPosition(pattern, -1, activeRange, vehicle == null ? -1 : vehicle.SelectedGearboxSplitterIndex);
                bool available = showSelector && reverse != null;
                reverseButton.gameObject.SetActive(available);
                reverseButton.interactable = available && vehicle != null && vehicle.SpeedKph <= 1f;
                if (available)
                {
                    PlaceAtDefinition(reverseButton, reverse);
                    SetSelectorLabelColor(reverseButton, vehicle != null && vehicle.CurrentGear == -1);
                }
            }

            if (neutralButton != null)
            {
                TruckGearboxShiftPosition neutral = FindPosition(pattern, 0, activeRange, vehicle == null ? -1 : vehicle.SelectedGearboxSplitterIndex);
                bool available = showSelector && neutral != null;
                neutralButton.gameObject.SetActive(available);
                neutralButton.interactable = available;
                if (available)
                {
                    PlaceAtDefinition(neutralButton, neutral);
                    SetSelectorLabelColor(neutralButton, vehicle != null && vehicle.CurrentGear == 0);
                }
            }

            int count = profile == null ? 0 :
                Mathf.Clamp(profile.forwardGears, 0, gearButtons == null ? 0 : gearButtons.Length);
            for (int i = 0; gearButtons != null && i < gearButtons.Length; i++)
            {
                Button button = gearButtons[i];
                if (button == null) continue;
                int gear = i + 1;
                TruckGearboxShiftPosition position = FindPosition(pattern, gear, activeRange, vehicle == null ? -1 : vehicle.SelectedGearboxSplitterIndex);
                bool available = showSelector && gear <= count && position != null;
                button.gameObject.SetActive(available);
                button.interactable = available;
                if (available)
                    PlaceAtDefinition(button, position);

                Text label = button.GetComponentInChildren<Text>();
                if (label != null)
                {
                    label.text = gear.ToString();
                    label.color = vehicle != null && vehicle.CurrentGear == gear ? AccentColor : Color.white;
                }
            }

            if (selectorDot != null)
                selectorDot.gameObject.SetActive((showSelector ||
                    (vehicle != null && vehicle.IsEasyMode)) && isShifting);

            if (vehicle != null && vehicle.IsEasyMode)
            {
                if (reverseButton != null)
                {
                    reverseButton.gameObject.SetActive(isShifting);
                    reverseButton.interactable = isShifting;
                    PlaceEasyButton(reverseButton, new Vector2(0.5f, 0.82f));
                    SetSelectorLabelColor(reverseButton, vehicle.CurrentGear == -1);
                }
                if (neutralButton != null)
                {
                    neutralButton.gameObject.SetActive(isShifting);
                    neutralButton.interactable = isShifting;
                    PlaceEasyButton(neutralButton, new Vector2(0.5f, 0.5f));
                    SetSelectorLabelColor(neutralButton, vehicle.CurrentGear == 0);
                }
                if (gearButtons != null && gearButtons.Length > 0 && gearButtons[0] != null)
                {
                    Button driveButton = gearButtons[0];
                    driveButton.gameObject.SetActive(isShifting);
                    driveButton.interactable = isShifting;
                    PlaceEasyButton(driveButton, new Vector2(0.5f, 0.18f));
                    Text driveLabel = driveButton.GetComponentInChildren<Text>();
                    if (driveLabel != null)
                    {
                        driveLabel.text = "D";
                        driveLabel.color = vehicle.CurrentGear > 0 ? AccentColor : Color.white;
                    }
                }
            }

            if (realisticButton != null)
                realisticButton.interactable = vehicle != null && vehicle.IsEasyMode && vehicle.SpeedKph <= 1f;
            if (economyButton != null)
                economyButton.interactable = vehicle != null &&
                    (!vehicle.IsEasyMode || vehicle.CurrentEasyDriveProfile != EasyDriveProfile.Economy) &&
                    vehicle.SpeedKph <= 1f;
        }

        public void BeginShift()
        {
            TruckVehicleController vehicle = touchInput == null ? null : touchInput.Vehicle;
            if (vehicle == null || (!vehicle.IsEasyMode && !vehicle.HasVerifiedManualOverride))
                return;

            if (isShifting)
            {
                isShifting = false;
                Refresh();
                return;
            }

            isShifting = true;
            Refresh();
            Button current = vehicle.IsEasyMode
                ? (vehicle.CurrentGear < 0 ? reverseButton
                    : vehicle.CurrentGear == 0 ? neutralButton
                    : gearButtons != null && gearButtons.Length > 0 ? gearButtons[0] : null)
                : FindButtonForGear(vehicle.CurrentGear);
            if (selectorDot != null && current != null)
                selectorDot.rectTransform.anchoredPosition =
                    GetButtonLocalPosition(current);
        }

        public void DragShift(Vector2 screenPosition, Camera eventCamera)
        {
            if (!isShifting || selectorPositionsRoot == null || selectorDot == null)
                return;

            RectTransform rootRect = selectorPositionsRoot.transform as RectTransform;
            if (rootRect != null &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    rootRect, screenPosition, eventCamera, out Vector2 localPoint))
                selectorDot.rectTransform.anchoredPosition = localPoint;
        }

        public void EndShift(Vector2 screenPosition, Camera eventCamera)
        {
            if (!isShifting)
                return;

            DragShift(screenPosition, eventCamera);

            TruckVehicleController vehicle = touchInput == null ? null : touchInput.Vehicle;
            if (vehicle != null && vehicle.IsEasyMode)
            {
                Button nearestEasy = FindNearestPosition(out int easyGear, out float easyDistance);
                if (nearestEasy == null || easyDistance > maximumSelectionDistance)
                    return;

                bool alreadySelected =
                    nearestEasy == reverseButton && vehicle.CurrentGear == -1 ||
                    nearestEasy == neutralButton && vehicle.CurrentGear == 0 ||
                    gearButtons != null && gearButtons.Length > 0 &&
                    nearestEasy == gearButtons[0] && vehicle.CurrentGear > 0;
                if (alreadySelected)
                    return;

                if (nearestEasy == reverseButton)
                    touchInput.SelectReverse();
                else if (nearestEasy == neutralButton)
                    touchInput.SelectNeutral();
                else if (gearButtons != null && gearButtons.Length > 0 &&
                         nearestEasy == gearButtons[0])
                    touchInput.SelectForward();

                isShifting = false;
                Refresh();
                return;
            }

            Button nearest = FindNearestPosition(out int gear, out float distance);
            if (nearest == null || distance > maximumSelectionDistance)
                return;

            if (vehicle != null && gear == vehicle.CurrentGear)
                return;

            if (gear > 0)
                touchInput.SelectGear(gear);
            else if (gear == -1)
                touchInput.SelectReverse();
            else if (gear == 0)
                touchInput.SelectNeutral();

            isShifting = false;
            Refresh();
        }

        private Button FindButtonForGear(int gear)
        {
            if (gear == -1) return reverseButton;
            if (gear == 0) return neutralButton;
            if (gear > 0 && gearButtons != null && gear <= gearButtons.Length)
                return gearButtons[gear - 1];
            return null;
        }

        private Button FindNearestPosition(out int gear, out float distance)
        {
            gear = int.MinValue;
            distance = float.MaxValue;
            if (selectorDot == null)
                return null;

            Vector2 point = selectorDot.rectTransform.anchoredPosition;
            Button nearest = null;
            ConsiderPosition(reverseButton, -1, point, ref nearest, ref gear, ref distance);
            ConsiderPosition(neutralButton, 0, point, ref nearest, ref gear, ref distance);

            for (int i = 0; gearButtons != null && i < gearButtons.Length; i++)
                ConsiderPosition(gearButtons[i], i + 1, point, ref nearest, ref gear, ref distance);
            return nearest;
        }

        private Vector2 GetButtonLocalPosition(Button button)
        {
            RectTransform parent = selectorPositionsRoot == null
                ? null : selectorPositionsRoot.transform as RectTransform;
            RectTransform rect = button == null ? null : button.GetComponent<RectTransform>();
            if (parent == null || rect == null)
                return Vector2.zero;

            Rect parentBounds = parent.rect;
            Vector2 anchor = rect.anchorMin;
            Vector2 anchorPosition = new Vector2(
                parentBounds.xMin + parentBounds.width * anchor.x,
                parentBounds.yMin + parentBounds.height * anchor.y);
            return anchorPosition + rect.anchoredPosition;
        }

        private void ConsiderPosition(Button button, int gear, Vector2 point,
            ref Button nearest, ref int nearestGear, ref float nearestDistance)
        {
            if (button == null || !button.gameObject.activeSelf || !button.interactable)
                return;

            RectTransform rect = button.GetComponent<RectTransform>();
            if (rect == null) return;
            float candidate = Vector2.Distance(point, GetButtonLocalPosition(button));
            if (candidate < nearestDistance)
            {
                nearestDistance = candidate;
                nearest = button;
                nearestGear = gear;
            }
        }

        private static TruckGearboxShiftPosition FindPosition(
            TruckGearboxShiftPatternDefinition pattern, int gear, int range, int splitter)
        {
            if (pattern == null || pattern.positions == null)
                return null;
            for (int i = 0; i < pattern.positions.Length; i++)
            {
                TruckGearboxShiftPosition position = pattern.positions[i];
                if (position != null && position.gearNumber == gear && position.rangeIndex == range &&
                    (position.splitterIndex < 0 || position.splitterIndex == splitter))
                    return position;
            }
            return null;
        }

        private static void PlaceEasyButton(Button button, Vector2 normalizedPosition)
        {
            RectTransform rect = button == null ? null : button.GetComponent<RectTransform>();
            if (rect == null)
                return;
            rect.anchorMin = rect.anchorMax = normalizedPosition;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
        }

        private static void PlaceAtDefinition(Button button, TruckGearboxShiftPosition position)
        {
            RectTransform rect = button == null ? null : button.GetComponent<RectTransform>();
            if (rect == null || position == null)
                return;
            rect.anchorMin = rect.anchorMax = position.normalizedPosition;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
        }

        private static void SetSelectorLabelColor(Button button, bool selected)
        {
            Text label = button == null ? null : button.GetComponentInChildren<Text>();
            if (label != null)
                label.color = selected ? AccentColor : Color.white;
        }

        private void CycleRange()
        {
            TruckVehicleController vehicle = touchInput == null ? null : touchInput.Vehicle;
            TruckGearboxShiftPatternDefinition pattern = vehicle == null ? null : vehicle.ActiveGearboxShiftPattern;
            if (vehicle == null || !vehicle.HasVerifiedManualOverride || pattern == null ||
                pattern.rangeLabels == null || pattern.rangeLabels.Length < 2)
                return;

            int next = (vehicle.SelectedGearboxRangeIndex + 1) % pattern.rangeLabels.Length;
            vehicle.TrySetGearboxRange(next);
            Refresh();
        }

        private bool IsTipMaticSelected(TruckVehicleController vehicle)
        {
            if (vehicle == null) return false;
            TruckWorkshopSystem workshop = vehicle.GetComponent<TruckWorkshopSystem>();
            return workshop != null && string.Equals(
                workshop.GetSelectedGearboxOptionId(), "man-gearbox-tipmatic-12",
                System.StringComparison.OrdinalIgnoreCase);
        }

        private void ShiftTipMaticUp()
        {
            TruckVehicleController vehicle = touchInput == null ? null : touchInput.Vehicle;
            if (vehicle == null || vehicle.IsEasyMode || !IsTipMaticSelected(vehicle)) return;
            int nextGear = vehicle.CurrentGear <= 0 ? 1 : Mathf.Min(vehicle.Profile.forwardGears, vehicle.CurrentGear + 1);
            touchInput.SelectGear(nextGear);
            Refresh();
        }

        private void ShiftTipMaticDown()
        {
            TruckVehicleController vehicle = touchInput == null ? null : touchInput.Vehicle;
            if (vehicle == null || vehicle.IsEasyMode || !IsTipMaticSelected(vehicle)) return;
            if (vehicle.CurrentGear > 1)
                touchInput.SelectGear(vehicle.CurrentGear - 1);
            else if (vehicle.CurrentGear == 1)
                touchInput.SelectNeutral();
            Refresh();
        }

        private void CycleSplitter()
        {
            TruckVehicleController vehicle = touchInput == null ? null : touchInput.Vehicle;
            TruckGearboxShiftPatternDefinition pattern = vehicle == null ? null : vehicle.ActiveGearboxShiftPattern;
            if (vehicle == null || !vehicle.HasVerifiedManualOverride || pattern == null ||
                pattern.splitterLabels == null || pattern.splitterLabels.Length < 2)
                return;

            int next = (vehicle.SelectedGearboxSplitterIndex + 1) % pattern.splitterLabels.Length;
            vehicle.TrySetGearboxSplitter(next);
            Refresh();
        }

        private void SelectRealistic()
        {
            TruckVehicleController vehicle = touchInput == null ? null : touchInput.Vehicle;
            if (vehicle != null && vehicle.SpeedKph <= 1f)
                vehicle.SetDrivingMode(TruckDrivingMode.Realistic);
            Refresh();
        }

        private void SelectEconomy()
        {
            TruckVehicleController vehicle = touchInput == null ? null : touchInput.Vehicle;
            if (vehicle != null && vehicle.SpeedKph <= 1f)
            {
                vehicle.SetDrivingMode(TruckDrivingMode.Easy);
                vehicle.SetEasyDriveProfile(EasyDriveProfile.Economy);
            }
            Refresh();
        }
    }
}