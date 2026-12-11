using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    public enum TruckPedalKind { Throttle, ServiceBrake, Clutch }
    public enum TruckPedalInputMode { Slider, PressButton }

    /// <summary>One pedal's independently configurable touch binding.</summary>
    [Serializable]
    public sealed class TruckPedalBinding
    {
        public TruckPedalKind pedal;
        public TruckPedalInputMode mode = TruckPedalInputMode.Slider;
        public Slider slider;
        public TruckPedalButton button;
        [Range(0.1f, 3f)] public float sensitivity = 1f;
        [Min(0.01f)] public float riseRate = 4f;
        [Min(0.01f)] public float releaseRate = 8f;
        [Range(0f, 1f)] public float clutchBitePoint = 0.45f;
        [Range(0.01f, 0.5f)] public float clutchBiteWidth = 0.12f;
        [NonSerialized] internal float rawValue;
        [NonSerialized] internal float smoothedValue;
    }

    /// <summary>
    /// Binds three independent pedals to vertical sliders or momentary touch buttons.
    /// RectTransform layout is intentionally left to the user's HUD layout/persistence layer.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckPedalInput : MonoBehaviour
    {
        [SerializeField] private TruckVehicleController vehicle;
        [SerializeField] private TruckPedalBinding[] pedals = Array.Empty<TruckPedalBinding>();

        private void Awake()
        {
            if (pedals == null) pedals = Array.Empty<TruckPedalBinding>();
            if (vehicle == null) vehicle = GetComponentInParent<TruckVehicleController>();
            foreach (TruckPedalBinding binding in pedals)
            {
                if (binding == null) continue;
                if (binding.slider != null)
                {
                    EnsureSliderHandle(binding.slider);
                    TruckSliderReleaseHandler releaseHandler = binding.slider.GetComponent<TruckSliderReleaseHandler>();
                    if (releaseHandler == null)
                        releaseHandler = binding.slider.gameObject.AddComponent<TruckSliderReleaseHandler>();
                    releaseHandler.Configure(() => SetRawValue(binding, 0f));
                    binding.slider.direction = Slider.Direction.BottomToTop;
                    binding.slider.minValue = 0f;
                    binding.slider.maxValue = 1f;
                    binding.slider.onValueChanged.AddListener(value => SetRawValue(binding, value));
                }
                if (binding.button != null)
                    binding.button.Configure(this, binding);
                ApplyMode(binding);
            }
        }

        // Unity UI Sliders need a handle RectTransform to calculate pointer drag values.
        // Some generated prototype sliders only had a fill rect, so they rendered but never changed value.
        private static void EnsureSliderHandle(Slider slider)
        {
            if (slider == null || slider.handleRect != null)
                return;

            RectTransform sliderRect = slider.GetComponent<RectTransform>();
            if (sliderRect == null)
                return;

            GameObject handleObject = new GameObject(
                "RuntimeHandle",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            handleObject.transform.SetParent(slider.transform, false);

            RectTransform handleRect = handleObject.GetComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0.5f, 0.5f);
            handleRect.anchorMax = new Vector2(0.5f, 0.5f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.sizeDelta = new Vector2(
                Mathf.Max(24f, sliderRect.rect.width - 12f),
                Mathf.Clamp(sliderRect.rect.height * 0.07f, 18f, 30f));

            Image handleImage = handleObject.GetComponent<Image>();
            handleImage.color = new Color(0.95f, 0.95f, 0.95f, 0.96f);
            handleImage.raycastTarget = true;

            slider.handleRect = handleRect;
            slider.targetGraphic = handleImage;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                ResetPedalInputs();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                ResetPedalInputs();
        }

        private void OnDisable()
        {
            ResetPedalInputs();
        }

        private void ResetPedalInputs()
        {
            if (pedals != null)
            {
                foreach (TruckPedalBinding binding in pedals)
                {
                    if (binding == null)
                        continue;

                    binding.rawValue = 0f;
                    binding.smoothedValue = 0f;
                    if (binding.slider != null)
                    {
                        TruckSliderReleaseHandler releaseHandler = binding.slider.GetComponent<TruckSliderReleaseHandler>();
                        if (releaseHandler != null)
                            releaseHandler.ResetPointers();
                        binding.slider.SetValueWithoutNotify(0f);
                    }
                    if (binding.button != null)
                        binding.button.Release();
                }
            }

            if (vehicle != null)
            {
                vehicle.SetControls(0f, 0f);
                vehicle.SetClutch(0f);
            }
        }

        private void Update()
        {
            if (vehicle == null || pedals == null) return;
            float dt = Time.unscaledDeltaTime;
            foreach (TruckPedalBinding binding in pedals)
            {
                if (binding == null) continue;
                if (binding.pedal == TruckPedalKind.Clutch)
                {
                    bool clutchAvailable = !vehicle.IsAutomaticTransmission;
                    if (!clutchAvailable)
                    {
                        binding.rawValue = 0f;
                        binding.smoothedValue = 0f;
                        vehicle.SetClutch(0f);
                    }

                    // Keep the HUD contextual: show the clutch only in manual mode.
                    if (binding.slider != null)
                    {
                        binding.slider.interactable = clutchAvailable;
                        if (!clutchAvailable)
                            binding.slider.SetValueWithoutNotify(0f);
                        if (binding.slider.gameObject.activeSelf != clutchAvailable)
                            binding.slider.gameObject.SetActive(clutchAvailable);
                    }

                    if (binding.button != null && binding.mode == TruckPedalInputMode.PressButton &&
                        binding.button.gameObject.activeSelf != clutchAvailable)
                        binding.button.gameObject.SetActive(clutchAvailable);

                    if (!clutchAvailable)
                        continue;
                }
                float target = Mathf.Clamp01(binding.rawValue * Mathf.Max(0.1f, binding.sensitivity));
                float rate = target > binding.smoothedValue ? binding.riseRate : binding.releaseRate;
                binding.smoothedValue = Mathf.MoveTowards(binding.smoothedValue, target, Mathf.Max(0.01f, rate) * dt);
                float value = binding.smoothedValue;
                if (binding.pedal == TruckPedalKind.Clutch && !vehicle.IsAutomaticTransmission)
                    value = EvaluateClutchEngagement(binding, value);
                ApplyPedal(binding.pedal, value);

                if (binding.slider != null)
                {
                    TruckSliderReleaseHandler releaseHandler = binding.slider.GetComponent<TruckSliderReleaseHandler>();
                    if (releaseHandler == null || !releaseHandler.IsPointerHeld)
                        binding.slider.SetValueWithoutNotify(binding.smoothedValue);
                }
            }
        }

        public void Configure(TruckVehicleController target)
        {
            if (vehicle != null && vehicle != target)
            {
                vehicle.SetControls(0f, 0f);
                vehicle.SetClutch(0f);
            }

            vehicle = target;
            if (pedals == null)
                return;

            foreach (TruckPedalBinding binding in pedals)
            {
                if (binding == null)
                    continue;

                binding.rawValue = 0f;
                binding.smoothedValue = 0f;
                if (binding.slider != null)
                    binding.slider.SetValueWithoutNotify(0f);
            }

            if (vehicle != null)
            {
                vehicle.SetControls(0f, 0f);
                vehicle.SetClutch(0f);
            }
        }

        public void SetMode(TruckPedalKind pedal, TruckPedalInputMode mode)
        {
            TruckPedalBinding binding = Find(pedal);
            if (binding == null) return;
            if (binding.button != null)
                binding.button.Release();

            binding.mode = mode;
            binding.rawValue = 0f;
            binding.smoothedValue = 0f;
            ApplyMode(binding);
        }

        public void SetSensitivity(TruckPedalKind pedal, float sensitivity)
        {
            TruckPedalBinding binding = Find(pedal);
            if (binding != null && IsFinite(sensitivity))
                binding.sensitivity = Mathf.Clamp(sensitivity, 0.1f, 3f);
        }

        public void SetPedalLayout(TruckPedalKind pedal, Vector2 anchoredPosition, Vector2 size)
        {
            TruckPedalBinding binding = Find(pedal);
            if (binding == null) return;
            RectTransform rect = binding.mode == TruckPedalInputMode.Slider && binding.slider != null
                ? binding.slider.GetComponent<RectTransform>()
                : binding.button != null ? binding.button.GetComponent<RectTransform>() : null;
            if (rect == null) return;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = new Vector2(Mathf.Max(24f, size.x), Mathf.Max(80f, size.y));
        }

        public void SetSliderLayout(TruckPedalKind pedal, Vector2 anchoredPosition, Vector2 size) =>
            SetPedalLayout(pedal, anchoredPosition, size);

        internal void SetButtonValue(TruckPedalBinding binding, bool pressed)
        {
            if (binding != null && binding.mode == TruckPedalInputMode.PressButton)
                SetRawValue(binding, pressed ? 1f : 0f);
        }

        private void SetRawValue(TruckPedalBinding binding, float value)
        {
            if (binding == null) return;
            binding.rawValue = Mathf.Clamp01(IsFinite(value) ? value : 0f);
        }

        private void ApplyMode(TruckPedalBinding binding)
        {
            if (binding.slider != null) binding.slider.gameObject.SetActive(binding.mode == TruckPedalInputMode.Slider);
            if (binding.button != null) binding.button.gameObject.SetActive(binding.mode == TruckPedalInputMode.PressButton);
            if (binding.mode == TruckPedalInputMode.PressButton && binding.slider != null)
                binding.slider.SetValueWithoutNotify(0f);
            binding.rawValue = 0f;
            binding.smoothedValue = 0f;
        }

        private void ApplyPedal(TruckPedalKind pedal, float value)
        {
            switch (pedal)
            {
                case TruckPedalKind.Throttle:
                    vehicle.SetControls(value, GetCurrentBrake());
                    break;
                case TruckPedalKind.ServiceBrake:
                    vehicle.SetControls(GetCurrentThrottle(), value);
                    break;
                case TruckPedalKind.Clutch:
                    vehicle.SetClutch(value);
                    break;
            }
        }

        private float GetCurrentThrottle()
        {
            TruckPedalBinding throttle = Find(TruckPedalKind.Throttle);
            return throttle == null ? 0f : throttle.smoothedValue;
        }

        private float GetCurrentBrake()
        {
            TruckPedalBinding brake = Find(TruckPedalKind.ServiceBrake);
            return brake == null ? 0f : brake.smoothedValue;
        }

        private static float EvaluateClutchEngagement(TruckPedalBinding binding, float pedalDown)
        {
            float biteStart = Mathf.Clamp01(binding.clutchBitePoint - binding.clutchBiteWidth * 0.5f);
            float biteEnd = Mathf.Clamp01(binding.clutchBitePoint + binding.clutchBiteWidth * 0.5f);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(biteStart, biteEnd, pedalDown));
        }

        private TruckPedalBinding Find(TruckPedalKind pedal)
        {
            if (pedals == null) return null;
            foreach (TruckPedalBinding binding in pedals)
                if (binding != null && binding.pedal == pedal) return binding;
            return null;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }

}