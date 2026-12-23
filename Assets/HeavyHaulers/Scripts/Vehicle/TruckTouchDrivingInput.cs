using UnityEngine;
using UnityEngine.UI;
using HeavyHaulers.Audio;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Touch-first steering and transmission bindings for the gameplay Canvas.
    /// Pedal values remain owned by TruckPedalInput to support independent pedal layouts.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckTouchDrivingInput : MonoBehaviour
    {
        [Header("Vehicle")]
        [SerializeField] private TruckVehicleController vehicle;

        [Header("Steering")]
        [SerializeField] private Slider steeringSlider;
        [SerializeField, Min(0.1f)] private float steeringReturnAtSpeed = 3.5f;
        [SerializeField, Min(0f)] private float loadedSteeringReturnReduction = 0.25f;
        private TruckSliderReleaseHandler steeringReleaseHandler;

        [Header("Transmission")]
        [SerializeField] private Button gearUpButton;
        [SerializeField] private Button gearDownButton;
        [SerializeField] private Button reverseButton;
        [SerializeField] private Button neutralButton;
        [SerializeField] private Button transmissionModeButton;
        [SerializeField] private Button hornButton;
        private TruckAudioController audioController;

        public bool HasVerifiedRealisticSelector => vehicle != null && vehicle.HasVerifiedGearboxShiftPattern;
        public TruckVehicleController Vehicle => vehicle;

        [Header("Feedback")]
        [SerializeField] private Text gearStatusText;
        [SerializeField] private Text transmissionModeText;

        private void Awake()
        {
            if (vehicle == null)
                vehicle = GetComponentInParent<TruckVehicleController>();

            if (steeringSlider != null)
            {
                EnsureSteeringHandle(steeringSlider);
                steeringSlider.minValue = -1f;
                steeringSlider.maxValue = 1f;
                steeringSlider.wholeNumbers = false;
                steeringSlider.SetValueWithoutNotify(0f);
                steeringSlider.interactable = true;
                steeringSlider.onValueChanged.AddListener(ApplySteering);
                steeringReleaseHandler = steeringSlider.GetComponent<TruckSliderReleaseHandler>();
                if (steeringReleaseHandler == null)
                    steeringReleaseHandler = steeringSlider.gameObject.AddComponent<TruckSliderReleaseHandler>();
                steeringReleaseHandler.Configure(BeginSteeringReturn);
            }

            if (gearUpButton != null) gearUpButton.onClick.AddListener(HandleShiftUp);
            if (gearDownButton != null) gearDownButton.onClick.AddListener(HandleShiftDown);
            if (reverseButton != null) reverseButton.onClick.AddListener(HandleSelectReverse);
            if (neutralButton != null) neutralButton.onClick.AddListener(HandleSelectNeutral);
            if (transmissionModeButton != null) transmissionModeButton.onClick.AddListener(HandleToggleTransmissionMode);
            if (hornButton != null) hornButton.onClick.AddListener(HandleHorn);

            RefreshFeedback();
        }

        // Match the runtime safety check used by TruckPedalInput for generated pedal sliders.
        private static void EnsureSteeringHandle(Slider slider)
        {
            if (slider == null || slider.handleRect != null)
                return;

            RectTransform sliderRect = slider.GetComponent<RectTransform>();
            if (sliderRect == null)
                return;

            GameObject handleObject = new GameObject(
                "RuntimeSteeringHandle",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            handleObject.transform.SetParent(slider.transform, false);

            RectTransform handleRect = handleObject.GetComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0.5f, 0.5f);
            handleRect.anchorMax = new Vector2(0.5f, 0.5f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.sizeDelta = new Vector2(42f, 42f);

            Image handleImage = handleObject.GetComponent<Image>();
            handleImage.sprite = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
            handleImage.color = Color.white;
            handleImage.raycastTarget = true;

            slider.handleRect = handleRect;
            slider.targetGraphic = handleImage;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                ResetTouchInputs();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                ResetTouchInputs();
        }

        private void OnDisable()
        {
            ResetTouchInputs();
        }

        private void ResetTouchInputs()
        {
            if (steeringSlider != null)
            {
                if (steeringReleaseHandler != null)
                    steeringReleaseHandler.ResetPointers();
                steeringSlider.SetValueWithoutNotify(0f);
            }
            if (vehicle != null)
                vehicle.SetSteering(0f);
        }

        private void OnDestroy()
        {
            if (steeringSlider != null) steeringSlider.onValueChanged.RemoveListener(ApplySteering);
            if (gearUpButton != null) gearUpButton.onClick.RemoveListener(HandleShiftUp);
            if (gearDownButton != null) gearDownButton.onClick.RemoveListener(HandleShiftDown);
            if (reverseButton != null) reverseButton.onClick.RemoveListener(HandleSelectReverse);
            if (neutralButton != null) neutralButton.onClick.RemoveListener(HandleSelectNeutral);
            if (transmissionModeButton != null) transmissionModeButton.onClick.RemoveListener(HandleToggleTransmissionMode);
            if (hornButton != null) hornButton.onClick.RemoveListener(HandleHorn);
        }

        private void Update()
        {
            if (vehicle == null)
                return;

            UpdateSteeringReturn(Time.unscaledDeltaTime);

            if (gearStatusText != null)
                gearStatusText.text = FormatGear(vehicle.CurrentGear);
            if (transmissionModeText != null)
                PlayerTextLocalization.Set(transmissionModeText, vehicle.IsEasyMode ? "EASY" : "REALISTIC");
            if (transmissionModeButton != null)
                transmissionModeButton.interactable = vehicle.SpeedKph <= 1f;
            if (gearUpButton != null)
                gearUpButton.interactable = !vehicle.IsEasyMode && vehicle.HasVerifiedManualOverride;
            if (gearDownButton != null)
                gearDownButton.interactable = !vehicle.IsEasyMode && vehicle.HasVerifiedManualOverride;
        }

        public void ApplySteering(float value)
        {
            if (vehicle != null)
                vehicle.SetSteering(value);
        }

        private void BeginSteeringReturn()
        {
            // Steering return is updated continuously from vehicle speed and payload.
        }

        private void UpdateSteeringReturn(float deltaTime)
        {
            if (vehicle == null || steeringSlider == null || steeringReleaseHandler == null ||
                steeringReleaseHandler.IsPointerHeld || deltaTime <= 0f || !vehicle.SteeringAxleGrounded)
                return;

            float speedFactor = Mathf.Clamp01(vehicle.SpeedKph / 45f);
            float payloadCapacity = vehicle.Profile == null ? 0f : Mathf.Max(1f, vehicle.Profile.maxPayloadMassKg);
            float loadFactor = Mathf.Clamp01(vehicle.PayloadMassKg / payloadCapacity);
            float lateralMotionFactor = 1f / (1f + vehicle.LateralSpeedKph / 12f);
            float speedReturn = steeringReturnAtSpeed * speedFactor * lateralMotionFactor;
            float loadMultiplier = 1f - Mathf.Clamp01(loadedSteeringReturnReduction) * loadFactor;
            float next = Mathf.MoveTowards(steeringSlider.value, 0f, speedReturn * loadMultiplier * deltaTime);

            steeringSlider.SetValueWithoutNotify(next);
            vehicle.SetSteering(next);
        }

        public void Configure(TruckVehicleController target)
        {
            if (vehicle != null && vehicle != target)
                vehicle.SetSteering(0f);

            vehicle = target;
            audioController = vehicle == null ? null : vehicle.GetComponent<TruckAudioController>();
            if (steeringSlider != null)
                steeringSlider.SetValueWithoutNotify(0f);
            if (vehicle != null)
                vehicle.SetSteering(0f);
            RefreshFeedback();
        }

        private void HandleToggleTransmissionMode() => ToggleTransmissionMode();
        private void HandleHorn()
        {
            if (audioController == null && vehicle != null)
                audioController = vehicle.GetComponent<TruckAudioController>();
            if (audioController != null)
                audioController.PlayHorn();
        }
        private void HandleShiftUp() => ShiftUp();
        private void HandleShiftDown() => ShiftDown();
        private void HandleSelectReverse() => SelectReverse();
        private void HandleSelectNeutral() => SelectNeutral();

        public bool SelectGear(int gear)
        {
            bool selected = vehicle != null && !vehicle.IsEasyMode && vehicle.TrySetGear(gear);
            RefreshFeedback();
            return selected;
        }

        public bool ShiftUp()
        {
            if (vehicle == null || vehicle.Profile == null || vehicle.IsEasyMode || !vehicle.HasVerifiedManualOverride)
                return false;

            int target = vehicle.CurrentGear < 1
                ? 1
                : Mathf.Min(vehicle.Profile.forwardGears, vehicle.CurrentGear + 1);
            bool shifted = vehicle.TrySetGear(target);
            RefreshFeedback();
            return shifted;
        }

        public bool ShiftDown()
        {
            if (vehicle == null || vehicle.IsEasyMode || !vehicle.HasVerifiedManualOverride)
                return false;

            int target = vehicle.CurrentGear > 1 ? vehicle.CurrentGear - 1 : 0;
            bool shifted = vehicle.TrySetGear(target);
            RefreshFeedback();
            return shifted;
        }

        public bool SelectForward()
        {
            if (vehicle == null)
                return false;
            bool selected = vehicle.CurrentGear > 0 || vehicle.TrySetGear(1);
            RefreshFeedback();
            return selected;
        }

        public bool SelectEconomyProfile()
        {
            bool selected = vehicle != null && vehicle.SetEasyDriveProfile(EasyDriveProfile.Economy);
            RefreshFeedback();
            return selected;
        }

        public bool SelectHighPerformanceProfile()
        {
            bool selected = vehicle != null && vehicle.SetEasyDriveProfile(EasyDriveProfile.HighPerformance);
            RefreshFeedback();
            return selected;
        }

        public bool SelectReverse()
        {
            bool shifted = vehicle != null && vehicle.TrySetGear(-1);
            RefreshFeedback();
            return shifted;
        }

        public bool SelectNeutral()
        {
            bool shifted = vehicle != null && vehicle.TrySetGear(0);
            RefreshFeedback();
            return shifted;
        }

        public bool ToggleTransmissionMode()
        {
            if (vehicle == null || vehicle.SpeedKph > 1f)
                return false;

            vehicle.SetDrivingMode(vehicle.IsEasyMode ? TruckDrivingMode.Realistic : TruckDrivingMode.Easy);
            RefreshFeedback();
            return true;
        }

        private void RefreshFeedback()
        {
            if (vehicle == null)
            {
                if (gearStatusText != null) PlayerTextLocalization.Set(gearStatusText, "--");
                PlayerTextLocalization.Set(transmissionModeText, "--");
                return;
            }

            if (gearStatusText != null)
                gearStatusText.text = FormatGear(vehicle.CurrentGear);
            if (transmissionModeText != null)
                PlayerTextLocalization.Set(transmissionModeText, vehicle.IsEasyMode ? "EASY" : "REALISTIC");
        }

        private static string FormatGear(int gear)
        {
            if (gear < 0) return "R";
            if (gear == 0) return "N";
            return gear.ToString();
        }
    }
}
