using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Converts finger rotation around the on-screen wheel into steering input.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckSteeringWheelTouchInput : MonoBehaviour,
        IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private TruckVehicleController vehicle;
        [SerializeField] private Slider steeringValue;
        [SerializeField] private RectTransform touchArea;
        [SerializeField, Range(90f, 360f)] private float maximumWheelRotationDegrees = 220f;
        [SerializeField, Min(0.1f)] private float steeringReturnAtSpeed = 3.5f;
        [SerializeField, Range(0f, 1f)] private float loadedSteeringReturnReduction = 0.25f;

        private int activePointerId = int.MinValue;
        private float previousFingerAngle;
        private float accumulatedWheelAngle;

        public void Configure(TruckVehicleController target, Slider value, RectTransform area)
        {
            vehicle = target;
            steeringValue = value;
            touchArea = area;
            accumulatedWheelAngle = steeringValue == null ? 0f :
                Mathf.Clamp(steeringValue.value, -1f, 1f) * maximumWheelRotationDegrees;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (vehicle == null || steeringValue == null || touchArea == null ||
                activePointerId != int.MinValue)
                return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                touchArea, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
                return;

            activePointerId = eventData.pointerId;
            previousFingerAngle = Mathf.Atan2(localPoint.y, localPoint.x) * Mathf.Rad2Deg;
            accumulatedWheelAngle = Mathf.Clamp(steeringValue.value, -1f, 1f) *
                maximumWheelRotationDegrees;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId || steeringValue == null ||
                touchArea == null || vehicle == null)
                return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                touchArea, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
                return;

            float angle = Mathf.Atan2(localPoint.y, localPoint.x) * Mathf.Rad2Deg;
            accumulatedWheelAngle = Mathf.Clamp(
                accumulatedWheelAngle + Mathf.DeltaAngle(previousFingerAngle, angle),
                -maximumWheelRotationDegrees, maximumWheelRotationDegrees);
            previousFingerAngle = angle;
            ApplySteering();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == activePointerId)
                activePointerId = int.MinValue;
        }

        private void Update()
        {
            if (activePointerId != int.MinValue || vehicle == null ||
                steeringValue == null || !vehicle.SteeringAxleGrounded)
                return;

            float deltaTime = Time.unscaledDeltaTime;
            if (deltaTime <= 0f)
                return;

            float speedFactor = Mathf.Clamp01(vehicle.SpeedKph / 45f);
            float payloadCapacity = vehicle.Profile == null
                ? 0f : Mathf.Max(1f, vehicle.Profile.maxPayloadMassKg);
            float loadFactor = Mathf.Clamp01(vehicle.PayloadMassKg / payloadCapacity);
            float lateralMotionFactor = 1f / (1f + vehicle.LateralSpeedKph / 12f);
            float speedReturn = steeringReturnAtSpeed * speedFactor * lateralMotionFactor;
            float loadMultiplier = 1f - Mathf.Clamp01(loadedSteeringReturnReduction) * loadFactor;
            float current = steeringValue.value;
            float next = Mathf.MoveTowards(current, 0f, speedReturn * loadMultiplier * deltaTime);
            if (!Mathf.Approximately(current, next))
            {
                steeringValue.SetValueWithoutNotify(next);
                accumulatedWheelAngle = next * maximumWheelRotationDegrees;
                vehicle.SetSteering(next);
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                ResetInput();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                ResetInput();
        }

        private void OnDisable() => ResetInput();

        private void ResetInput()
        {
            activePointerId = int.MinValue;
            accumulatedWheelAngle = 0f;
            if (steeringValue != null)
                steeringValue.SetValueWithoutNotify(0f);
            if (vehicle != null)
                vehicle.SetSteering(0f);
        }

        private void ApplySteering()
        {
            float value = maximumWheelRotationDegrees <= 0f
                ? 0f : Mathf.Clamp(accumulatedWheelAngle / maximumWheelRotationDegrees, -1f, 1f);
            steeringValue.SetValueWithoutNotify(value);
            vehicle.SetSteering(value);
        }
    }
}
