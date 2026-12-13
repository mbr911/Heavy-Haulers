using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Builds the visible selector from the active truck's installed gearbox data.
    /// Unverified range layouts are never presented as real H/L hardware.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DrivingHudGearGate : MonoBehaviour
    {
        [SerializeField] private TruckTouchDrivingInput touchInput;
        [SerializeField] private GameObject gateRoot;
        [SerializeField] private GameObject selectorPositionsRoot;
        [SerializeField] private Button[] gearButtons;
        [SerializeField] private Button rangeButton;
        [SerializeField] private Button reverseButton;
        [SerializeField] private Button neutralButton;
        [SerializeField] private Text rangeLabel;
        [SerializeField] private Button realisticButton;
        [SerializeField] private Button economyButton;

        private TruckVehicleController cachedVehicle;
        private UnityAction[] gearActions;

        private void Awake()
        {
            if (gearButtons != null)
            {
                gearActions = new UnityAction[gearButtons.Length];
                for (int i = 0; i < gearButtons.Length; i++)
                {
                    int gear = i + 1;
                    if (gearButtons[i] != null)
                    {
                        gearActions[i] = () => SelectGear(gear);
                        gearButtons[i].onClick.AddListener(gearActions[i]);
                    }
                }
            }
            if (rangeButton != null)
                rangeButton.onClick.AddListener(CycleRange);
            if (reverseButton != null)
                reverseButton.onClick.AddListener(SelectReverse);
            if (neutralButton != null)
                neutralButton.onClick.AddListener(SelectNeutral);
            if (realisticButton != null)
                realisticButton.onClick.AddListener(SelectRealistic);
            if (economyButton != null)
                economyButton.onClick.AddListener(SelectEconomy);
            Refresh();
        }

        private void OnDestroy()
        {
            if (gearButtons != null)
            {
                for (int i = 0; i < gearButtons.Length; i++)
                {
                    if (gearButtons[i] != null && gearActions != null && i < gearActions.Length &&
                        gearActions[i] != null)
                        gearButtons[i].onClick.RemoveListener(gearActions[i]);
                }
            }
            if (rangeButton != null) rangeButton.onClick.RemoveListener(CycleRange);
            if (reverseButton != null) reverseButton.onClick.RemoveListener(SelectReverse);
            if (neutralButton != null) neutralButton.onClick.RemoveListener(SelectNeutral);
            if (realisticButton != null) realisticButton.onClick.RemoveListener(SelectRealistic);
            if (economyButton != null) economyButton.onClick.RemoveListener(SelectEconomy);
        }

        private void Update()
        {
            TruckVehicleController current = touchInput == null ? null : touchInput.Vehicle;
            if (current != cachedVehicle || Time.unscaledTime >= nextRefresh)
            {
                cachedVehicle = current;
                nextRefresh = Time.unscaledTime + 0.15f;
                Refresh();
            }
        }

        private float nextRefresh;

        public void Refresh()
        {
            TruckVehicleController vehicle = touchInput == null ? null : touchInput.Vehicle;
            TruckPhysicsProfile profile = vehicle == null ? null : vehicle.Profile;
            bool manual = vehicle != null && !vehicle.IsEasyMode;
            bool hasPattern = vehicle != null && vehicle.HasVerifiedManualOverride;
            TruckGearboxShiftPatternDefinition pattern = hasPattern ? vehicle.ActiveGearboxShiftPattern : null;
            bool hasRanges = pattern != null &&
                pattern.rangeControlMethod != TruckGearboxRangeControlMethod.None &&
                pattern.rangeLabels != null && pattern.rangeLabels.Length > 1;

            if (gateRoot != null)
                gateRoot.SetActive(profile != null);

            bool showSelector = manual && hasPattern;
            if (selectorPositionsRoot != null)
                selectorPositionsRoot.SetActive(showSelector);

            if (rangeButton != null)
            {
                rangeButton.gameObject.SetActive(showSelector && hasRanges);
                rangeButton.interactable = showSelector && hasRanges && vehicle != null && vehicle.SpeedKph < 0.1f;
            }
            if (rangeLabel != null)
            {
                rangeLabel.text = hasRanges
                    ? pattern.rangeLabels[Mathf.Clamp(vehicle.SelectedGearboxRangeIndex, 0, pattern.rangeLabels.Length - 1)]
                    : string.Empty;
                rangeLabel.gameObject.SetActive(showSelector && hasRanges);
            }
            int activeRange = hasRanges && vehicle != null ? vehicle.SelectedGearboxRangeIndex : -1;
            if (reverseButton != null)
            {
                TruckGearboxShiftPosition reverse = FindPosition(pattern, -1, activeRange);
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
                TruckGearboxShiftPosition neutral = FindPosition(pattern, 0, activeRange);
                bool available = showSelector && neutral != null;
                neutralButton.gameObject.SetActive(available);
                neutralButton.interactable = available;
                if (available)
                {
                    PlaceAtDefinition(neutralButton, neutral);
                    SetSelectorLabelColor(neutralButton, vehicle != null && vehicle.CurrentGear == 0);
                }
            }

            int count = profile == null ? 0 : Mathf.Clamp(profile.forwardGears, 0, gearButtons == null ? 0 : gearButtons.Length);
            for (int i = 0; gearButtons != null && i < gearButtons.Length; i++)
            {
                Button button = gearButtons[i];
                if (button == null) continue;
                int gear = i + 1;
                TruckGearboxShiftPosition position = FindPosition(pattern, gear, activeRange);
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

            if (realisticButton != null)
                realisticButton.interactable = vehicle != null && vehicle.IsEasyMode && vehicle.SpeedKph <= 1f;
            if (economyButton != null)
                economyButton.interactable = vehicle != null &&
                    (!vehicle.IsEasyMode || vehicle.CurrentEasyDriveProfile != EasyDriveProfile.Economy) &&
                    vehicle.SpeedKph <= 1f;
        }

        private static readonly Color AccentColor = new Color(0.95f, 0.68f, 0.16f, 1f);

        private static void SetSelectorLabelColor(Button button, bool selected)
        {
            Text label = button == null ? null : button.GetComponentInChildren<Text>();
            if (label != null)
                label.color = selected ? AccentColor : Color.white;
        }

        private static TruckGearboxShiftPosition FindPosition(
            TruckGearboxShiftPatternDefinition pattern, int gear, int range)
        {
            if (pattern == null || pattern.positions == null)
                return null;
            for (int i = 0; i < pattern.positions.Length; i++)
            {
                TruckGearboxShiftPosition position = pattern.positions[i];
                if (position != null && position.gearNumber == gear && position.rangeIndex == range)
                    return position;
            }
            return null;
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

        private void SelectGear(int gear)
        {
            if (touchInput != null)
                touchInput.SelectGear(gear);
            Refresh();
        }

        private void SelectReverse()
        {
            if (touchInput != null)
                touchInput.SelectReverse();
            Refresh();
        }

        private void SelectNeutral()
        {
            if (touchInput != null)
                touchInput.SelectNeutral();
            Refresh();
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