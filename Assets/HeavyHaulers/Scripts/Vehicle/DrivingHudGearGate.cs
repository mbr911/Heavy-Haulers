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
            bool hasPattern = vehicle != null && vehicle.HasVerifiedGearboxShiftPattern;
            TruckGearboxShiftPatternDefinition pattern = hasPattern ? vehicle.ActiveGearboxShiftPattern : null;
            bool hasRanges = pattern != null &&
                pattern.rangeControlMethod != TruckGearboxRangeControlMethod.None &&
                pattern.rangeLabels != null && pattern.rangeLabels.Length > 1;

            if (gateRoot != null)
                gateRoot.SetActive(profile != null);

            if (rangeButton != null)
            {
                rangeButton.gameObject.SetActive(manual && hasRanges);
                rangeButton.interactable = manual && hasRanges && vehicle != null && vehicle.SpeedKph < 0.1f;
            }
            if (rangeLabel != null)
            {
                rangeLabel.text = hasRanges
                    ? pattern.rangeLabels[Mathf.Clamp(vehicle.SelectedGearboxRangeIndex, 0, pattern.rangeLabels.Length - 1)]
                    : string.Empty;
                rangeLabel.gameObject.SetActive(manual && hasRanges);
            }
            if (reverseButton != null)
            {
                reverseButton.gameObject.SetActive(manual && profile != null);
                reverseButton.interactable = manual && vehicle != null && vehicle.SpeedKph <= 1f;
            }
            if (neutralButton != null)
            {
                neutralButton.gameObject.SetActive(manual && profile != null);
                neutralButton.interactable = manual && vehicle != null;
            }

            int count = profile == null ? 0 : Mathf.Clamp(profile.forwardGears, 0, gearButtons == null ? 0 : gearButtons.Length);
            for (int i = 0; gearButtons != null && i < gearButtons.Length; i++)
            {
                Button button = gearButtons[i];
                if (button == null) continue;
                int gear = i + 1;
                bool available = manual && gear <= count;
                if (available && hasRanges)
                    available = IsGearInRange(pattern, gear, vehicle.SelectedGearboxRangeIndex);
                button.gameObject.SetActive(available);
                button.interactable = available;
                Text label = button.GetComponentInChildren<Text>();
                if (label != null)
                    label.text = gear.ToString();
            }

            if (realisticButton != null)
                realisticButton.interactable = vehicle != null && vehicle.IsEasyMode && vehicle.SpeedKph <= 1f;
            if (economyButton != null)
                economyButton.interactable = vehicle != null &&
                    (!vehicle.IsEasyMode || vehicle.CurrentEasyDriveProfile != EasyDriveProfile.Economy) &&
                    vehicle.SpeedKph <= 1f;
        }

        private static bool IsGearInRange(TruckGearboxShiftPatternDefinition pattern, int gear, int range)
        {
            if (pattern == null || pattern.positions == null) return false;
            for (int i = 0; i < pattern.positions.Length; i++)
            {
                TruckGearboxShiftPosition position = pattern.positions[i];
                if (position != null && position.gearNumber == gear && position.rangeIndex == range)
                    return true;
            }
            return false;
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
            if (vehicle == null || !vehicle.HasVerifiedGearboxShiftPattern || pattern == null ||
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