using UnityEngine;
using UnityEngine.EventSystems;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Converts finger rotation around the on-screen steering wheel into vehicle steering.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckSteeringWheelTouchInput : MonoBehaviour,
        IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private TruckVehicleController vehicle;
        [SerializeField] private RectTransform touchArea;
        [SerializeField] private RectTransform wheelVisual;
        [SerializeField, Range(90f, 360f)] private float maximumWheelRotationDegrees = 220f;
        [SerializeField, Min(0.1f)] private float steeringReturnAtSpeed = 3.5f;
        [SerializeField, Range(0f, 1f)] private float loadedSteeringReturnReduction = 0.25f;

        private int activePointerId = int.MinValue;
        private float previousFingerAngle;
        private float accumulatedWheelAngle;
        private float steeringValue;

        public float SteeringValue => steeringValue;

        public void Configure(TruckVehicleController target, RectTransform area, RectTransform visual)
        {
            if (vehicle != null && vehicle != target)
                vehicle.SetSteering(0f);

            activePointerId = int.MinValue;
            vehicle = target;
            touchArea = area;
            wheelVisual = visual;
            steeringValue = 0f;
            accumulatedWheelAngle = 0f;

            if (vehicle != null)
                vehicle.SetSteering(0f);
            RefreshWheelVisual();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (vehicle == null || touchArea == null || activePointerId != int.MinValue)
                return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                touchArea, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
                return;

            activePointerId = eventData.pointerId;
            localPoint -= touchArea.rect.center;
            previousFingerAngle = Mathf.Atan2(localPoint.y, localPoint.x) * Mathf.Rad2Deg;
            accumulatedWheelAngle = steeringValue * maximumWheelRotationDegrees;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId || touchArea == null || vehicle == null)
                return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                touchArea, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
                return;

            localPoint -= touchArea.rect.center;
            float angle = Mathf.Atan2(localPoint.y, localPoint.x) * Mathf.Rad2Deg;
            accumulatedWheelAngle = Mathf.Clamp(
                accumulatedWheelAngle - Mathf.DeltaAngle(previousFingerAngle, angle),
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
            if (activePointerId == int.MinValue && vehicle != null && vehicle.SteeringAxleGrounded)
            {
                float deltaTime = Time.unscaledDeltaTime;
                if (deltaTime > 0f)
                {
                    float speedFactor = Mathf.Clamp01(vehicle.SpeedKph / 45f);
                    float payloadCapacity = vehicle.Profile == null
                        ? 0f : Mathf.Max(1f, vehicle.Profile.maxPayloadMassKg);
                    float loadFactor = Mathf.Clamp01(vehicle.PayloadMassKg / payloadCapacity);
                    float lateralMotionFactor = 1f / (1f + vehicle.LateralSpeedKph / 12f);
                    float speedReturn = steeringReturnAtSpeed * speedFactor * lateralMotionFactor;
                    float loadMultiplier = 1f - Mathf.Clamp01(loadedSteeringReturnReduction) * loadFactor;
                    float next = Mathf.MoveTowards(
                        steeringValue, 0f, speedReturn * loadMultiplier * deltaTime);
                    if (!Mathf.Approximately(steeringValue, next))
                    {
                        steeringValue = next;
                        accumulatedWheelAngle = next * maximumWheelRotationDegrees;
                        vehicle.SetSteering(next);
                    }
                }
            }

            RefreshWheelVisual();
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
            steeringValue = 0f;
            accumulatedWheelAngle = 0f;
            if (vehicle != null)
                vehicle.SetSteering(0f);
            RefreshWheelVisual();
        }

        private void ApplySteering()
        {
            steeringValue = maximumWheelRotationDegrees <= 0f
                ? 0f : Mathf.Clamp(accumulatedWheelAngle / maximumWheelRotationDegrees, -1f, 1f);
            if (vehicle != null)
                vehicle.SetSteering(steeringValue);
            RefreshWheelVisual();
        }

        private void RefreshWheelVisual()
        {
            if (wheelVisual != null)
                wheelVisual.localRotation = Quaternion.Euler(
                    0f, 0f, -steeringValue * maximumWheelRotationDegrees);
        }
    }
}
