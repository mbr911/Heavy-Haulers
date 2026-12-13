using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Shows only the equipment controls relevant to the current truck state.
    /// Assign buttons in the gameplay Canvas; layout remains fully designer-controlled.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ContextAwareVehicleHUD : MonoBehaviour
    {
        [Header("Vehicle")]
        [SerializeField] private TruckVehicleController vehicle;
        [SerializeField] private TruckDumpBodyController dumpBody;

        [Header("Contextual controls")]
        [SerializeField] private Button raiseDumpBodyButton;
        [SerializeField] private Button lowerDumpBodyButton;
        [SerializeField] private Button dumpBodyToggleButton;
        [SerializeField] private Button parkingBrakeButton;

        [Header("Availability feedback")]
        [SerializeField] private Text dumpBodyAvailabilityText;
        [SerializeField] private Text parkingBrakeAvailabilityText;
        [SerializeField] private Text parkingBrakeStateText;
        [SerializeField, Min(0f)] private float stationarySpeedKph = 0.5f;
        [SerializeField, Min(0.02f)] private float refreshIntervalSeconds = 0.1f;

        private float nextRefreshTime;

        private void Awake()
        {
            if (vehicle == null)
                vehicle = GetComponentInParent<TruckVehicleController>();
            if (dumpBody == null && vehicle != null)
                dumpBody = vehicle.GetComponent<TruckDumpBodyController>();

            if (raiseDumpBodyButton != null)
                raiseDumpBodyButton.onClick.AddListener(RaiseDumpBody);
            if (lowerDumpBodyButton != null)
                lowerDumpBodyButton.onClick.AddListener(LowerDumpBody);
            if (dumpBodyToggleButton != null)
                dumpBodyToggleButton.onClick.AddListener(ToggleDumpBody);
            if (parkingBrakeButton != null)
                parkingBrakeButton.onClick.AddListener(ToggleParkingBrake);

            RefreshControls();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefreshTime)
                return;

            nextRefreshTime = Time.unscaledTime + Mathf.Max(0.02f, refreshIntervalSeconds);
            RefreshControls();
        }

        private void OnDestroy()
        {
            if (raiseDumpBodyButton != null)
                raiseDumpBodyButton.onClick.RemoveListener(RaiseDumpBody);
            if (lowerDumpBodyButton != null)
                lowerDumpBodyButton.onClick.RemoveListener(LowerDumpBody);
            if (dumpBodyToggleButton != null)
                dumpBodyToggleButton.onClick.RemoveListener(ToggleDumpBody);
            if (parkingBrakeButton != null)
                parkingBrakeButton.onClick.RemoveListener(ToggleParkingBrake);
        }

        public void Configure(TruckVehicleController target)
        {
            vehicle = target;
            dumpBody = vehicle == null ? null : vehicle.GetComponent<TruckDumpBodyController>();
            RefreshControls();
        }

        public void RefreshControls()
        {
            if (vehicle == null)
            {
                SetButton(raiseDumpBodyButton, false, false);
                SetButton(lowerDumpBodyButton, false, false);
                SetButton(dumpBodyToggleButton, false, false);
                SetButton(parkingBrakeButton, false, false);
                SetText(dumpBodyAvailabilityText, "Vehicle controller is unavailable.");
                SetText(parkingBrakeAvailabilityText, string.Empty);
                return;
            }

            RefreshDumpBodyControls();
            RefreshParkingBrakeControl();
        }

        private void RefreshDumpBodyControls()
        {
            bool configured = dumpBody != null && dumpBody.HasConfiguredPivot;
            bool relevant = configured &&
                (dumpBody.IsRaisedOrRaising || dumpBody.RemainingPayloadVolumeCubicMetres > 0.001f);

            bool stopped = vehicle.SpeedKph <= Mathf.Max(0f, stationarySpeedKph);
            bool showRaise = relevant && dumpBody.IsLowered;
            bool showLower = relevant && !dumpBody.IsLowered;
            string reason = string.Empty;
            string lowerReason = string.Empty;
            bool canRaise = showRaise && stopped && dumpBody.CanBeginRaise(out reason);
            bool canLower = showLower && stopped && dumpBody.CanBeginLower(out lowerReason);

            SetButton(raiseDumpBodyButton, showRaise, canRaise);
            SetButton(lowerDumpBodyButton, showLower, canLower);
            SetButton(dumpBodyToggleButton, showRaise || showLower,
                stopped && (showRaise ? canRaise : canLower));

            if (!showRaise && !showLower)
                SetText(dumpBodyAvailabilityText, string.Empty);
            else if (!stopped)
                SetText(dumpBodyAvailabilityText, "Stop the truck before operating the dump body.");
            else if (showRaise && !canRaise)
                SetText(dumpBodyAvailabilityText, reason);
            else if (showLower && !canLower)
                SetText(dumpBodyAvailabilityText, lowerReason);
            else
                SetText(dumpBodyAvailabilityText, string.Empty);
        }

        private void RefreshParkingBrakeControl()
        {
            bool stopped = vehicle.SpeedKph <= Mathf.Max(0f, stationarySpeedKph);
            bool applied = vehicle.IsHandbrakeApplied;
            bool visible = stopped || applied;
            bool canToggle = stopped;

            SetButton(parkingBrakeButton, visible, canToggle);
            SetText(parkingBrakeAvailabilityText,
                visible && !canToggle ? "Stop before releasing the parking brake." : string.Empty);
            SetText(parkingBrakeStateText, applied ? "Parking brake applied" : string.Empty);
        }

        private void RaiseDumpBody()
        {
            if (dumpBody != null && dumpBody.CanBeginRaise(out _))
                dumpBody.SetRaiseCommand(true);
            RefreshControls();
        }

        private void LowerDumpBody()
        {
            if (dumpBody != null && dumpBody.CanBeginLower(out _))
                dumpBody.SetRaiseCommand(false);
            RefreshControls();
        }

        private void ToggleDumpBody()
        {
            if (dumpBody == null || vehicle == null ||
                vehicle.SpeedKph > Mathf.Max(0f, stationarySpeedKph))
                return;

            if (dumpBody.IsLowered)
            {
                if (dumpBody.CanBeginRaise(out _))
                    dumpBody.SetRaiseCommand(true);
            }
            else if (dumpBody.CanBeginLower(out _))
            {
                dumpBody.SetRaiseCommand(false);
            }
            RefreshControls();
        }

        private void ToggleParkingBrake()
        {
            if (vehicle == null || vehicle.SpeedKph > Mathf.Max(0f, stationarySpeedKph))
                return;

            vehicle.SetHandbrake(!vehicle.IsHandbrakeApplied);
            RefreshControls();
        }

        private static void SetButton(Button button, bool visible, bool interactable)
        {
            if (button == null)
                return;

            if (button.gameObject.activeSelf != visible)
                button.gameObject.SetActive(visible);
            button.interactable = visible && interactable;
        }

        private static void SetText(Text target, string value)
        {
            if (target != null && target.text != value)
                PlayerTextLocalization.Set(target, value);
        }
    }
}
