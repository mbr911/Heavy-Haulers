using UnityEngine;
using UnityEngine.EventSystems;
using HeavyHaulers.Vehicle;

namespace HeavyHaulers.CameraSystem
{
    /// <summary>
    /// Third-person chase camera with touch/mouse orbit and pinch/scroll zoom.
    /// Gestures that begin over gameplay UI are ignored so driving controls remain usable.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PrototypeCameraFollow : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private TruckGarageSpawnService garageSpawnService;
        [SerializeField, Min(0.1f)] private float distance = 9.5f;
        [SerializeField, Min(0.1f)] private float targetHeight = 1.4f;

        [Header("Orbit")]
        [SerializeField, Range(5f, 80f)] private float pitch = 22f;
        [SerializeField] private float yaw;
        [SerializeField, Min(0.01f)] private float orbitDegreesPerPixel = 0.22f;
        [SerializeField, Min(0.01f)] private float pinchZoomScale = 0.025f;
        [SerializeField, Min(0.1f)] private float minimumDistance = 3.5f;
        [SerializeField, Min(0.1f)] private float maximumDistance = 22f;
        [SerializeField, Min(0f)] private float idleReturnDelay = 4f;
        [SerializeField, Min(0.1f)] private float returnToDefaultSharpness = 3.5f;

        [Header("Follow")]
        [SerializeField, Min(0.1f)] private float followSharpness = 7f;
        [SerializeField, Min(0.1f)] private float rotationSharpness = 10f;

        [Header("Collision")]
        [SerializeField, Min(0.01f)] private float collisionRadius = 0.22f;
        [SerializeField, Min(0f)] private float collisionPadding = 0.12f;
        [SerializeField] private LayerMask collisionMask = ~0;

        private const float MinimumPitch = 5f;
        private const float MaximumPitch = 78f;
        private const int MaximumCollisionHits = 24;
        private readonly RaycastHit[] collisionHits = new RaycastHit[MaximumCollisionHits];
        private int activeFingerId = -1;
        private float previousPinchDistance;
        private bool pinchGestureAllowed;
        private bool mouseDragging;
        private float defaultDistance = 9.5f;
        private float defaultPitch = 22f;
        private float defaultYaw;
        private Vector3 lastMousePosition;
        private float lastCameraInteractionTime;
        private TruckVehicleController targetVehicle;
        private float reverseViewBlend;
        [SerializeField, Min(0.1f)] private float reverseViewTransitionSpeed = 3.5f;
        [SerializeField, Range(120f, 180f)] private float reverseViewYaw = 180f;

        public void SetTarget(Transform followTarget)
        {
            if (target == followTarget)
                return;

            target = followTarget;
            targetVehicle = target == null ? null : target.GetComponent<TruckVehicleController>();
            if (targetVehicle == null && target != null)
                targetVehicle = target.GetComponentInParent<TruckVehicleController>();
            reverseViewBlend = 0f;
            SetDefaultViewImmediately();
        }

        public void ConfigureGarageSpawnService(TruckGarageSpawnService service)
        {
            if (garageSpawnService == service)
                return;

            if (garageSpawnService != null)
                garageSpawnService.ActiveTruckChanged -= HandleActiveTruckChanged;

            garageSpawnService = service;
            if (isActiveAndEnabled && garageSpawnService != null)
                garageSpawnService.ActiveTruckChanged += HandleActiveTruckChanged;

            SetTarget(garageSpawnService == null || garageSpawnService.ActiveVehicle == null
                ? null : garageSpawnService.ActiveVehicle.transform);
        }

        private void OnEnable()
        {
            if (garageSpawnService != null)
            {
                garageSpawnService.ActiveTruckChanged += HandleActiveTruckChanged;
                if (garageSpawnService.ActiveVehicle != null)
                    SetTarget(garageSpawnService.ActiveVehicle.transform);
            }
        }

        private void OnDisable()
        {
            if (garageSpawnService != null)
                garageSpawnService.ActiveTruckChanged -= HandleActiveTruckChanged;
        }

        private void HandleActiveTruckChanged(TruckVehicleController vehicle)
        {
            SetTarget(vehicle == null ? null : vehicle.transform);
        }

        private void SetDefaultViewImmediately()
        {
            pitch = defaultPitch;
            yaw = defaultYaw;
            distance = Mathf.Clamp(defaultDistance, minimumDistance, maximumDistance);
            lastCameraInteractionTime = Time.unscaledTime;
            activeFingerId = -1;
            mouseDragging = false;
        }

        private void Awake()
        {
            defaultDistance = distance;
            defaultPitch = pitch;
            defaultYaw = yaw;
            lastCameraInteractionTime = Time.unscaledTime;
            targetVehicle = target == null ? null : target.GetComponent<TruckVehicleController>();
            if (targetVehicle == null && target != null)
                targetVehicle = target.GetComponentInParent<TruckVehicleController>();
        }

        private void Update()
        {
            if (target == null)
                return;

            HandleTouchInput();
            HandleMouseInput();
            UpdateAutomaticReturn();
            UpdateReverseView();
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            Vector3 pivot = target.position + Vector3.up * targetHeight;
            Vector3 flatForward = Vector3.ProjectOnPlane(target.forward, Vector3.up);
            if (flatForward.sqrMagnitude < 0.0001f)
                flatForward = Vector3.forward;

            Quaternion heading = Quaternion.LookRotation(flatForward.normalized, Vector3.up);
            float effectiveYaw = Mathf.LerpAngle(yaw, reverseViewYaw, reverseViewBlend);
            Vector3 direction = heading * (Quaternion.Euler(pitch, effectiveYaw, 0f) * Vector3.back);
            float safeDistance = ResolveCollisionDistance(pivot, direction, distance);
            Vector3 desiredPosition = pivot + direction * safeDistance;
            float positionBlend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            float rotationBlend = 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime);

            transform.position = Vector3.Lerp(transform.position, desiredPosition, positionBlend);
            Quaternion desiredRotation = Quaternion.LookRotation(pivot - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, rotationBlend);
        }

        private void HandleTouchInput()
        {
            if (Input.touchCount >= 2)
            {
                Touch first = Input.GetTouch(0);
                Touch second = Input.GetTouch(1);
                bool overUi = IsTouchOverUi(first.fingerId) || IsTouchOverUi(second.fingerId);
                if (first.phase == TouchPhase.Began || second.phase == TouchPhase.Began)
                    pinchGestureAllowed = !overUi;

                if (pinchGestureAllowed && !overUi)
                {
                    float currentDistance = Vector2.Distance(first.position, second.position);
                    if (first.phase == TouchPhase.Began || second.phase == TouchPhase.Began ||
                        previousPinchDistance <= 0f)
                    {
                        previousPinchDistance = currentDistance;
                    }
                    else
                    {
                        float spread = currentDistance - previousPinchDistance;
                        distance = Mathf.Clamp(distance - spread * pinchZoomScale,
                            minimumDistance, maximumDistance);
                        if (Mathf.Abs(spread) > 0.05f)
                            RegisterCameraInteraction();
                        previousPinchDistance = currentDistance;
                    }
                }
                else
                {
                    previousPinchDistance = 0f;
                }

                activeFingerId = -1;
                return;
            }

            previousPinchDistance = 0f;
            pinchGestureAllowed = false;
            if (Input.touchCount == 0)
            {
                activeFingerId = -1;
                return;
            }

            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                activeFingerId = IsTouchOverUi(touch.fingerId) ? -1 : touch.fingerId;
                return;
            }

            if (touch.fingerId != activeFingerId)
                return;

            if (touch.phase == TouchPhase.Moved)
                ApplyOrbitDelta(touch.deltaPosition);
            else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                activeFingerId = -1;
        }

        private void HandleMouseInput()
        {
            if (Input.GetMouseButtonDown(0))
            {
                mouseDragging = !IsScreenPositionOverUi();
                lastMousePosition = Input.mousePosition;
            }

            if (mouseDragging && Input.GetMouseButton(0))
            {
                Vector3 currentMousePosition = Input.mousePosition;
                ApplyOrbitDelta((Vector2)(currentMousePosition - lastMousePosition));
                lastMousePosition = currentMousePosition;
            }

            if (Input.GetMouseButtonUp(0))
                mouseDragging = false;

            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.001f && !IsScreenPositionOverUi())
            {
                distance = Mathf.Clamp(distance - scroll * 0.8f, minimumDistance, maximumDistance);
                RegisterCameraInteraction();
            }
        }

        private void ApplyOrbitDelta(Vector2 delta)
        {
            if (delta.sqrMagnitude <= 0.0001f)
                return;

            yaw += delta.x * orbitDegreesPerPixel;
            pitch = Mathf.Clamp(pitch - delta.y * orbitDegreesPerPixel,
                MinimumPitch, MaximumPitch);
            RegisterCameraInteraction();
        }

        private void RegisterCameraInteraction()
        {
            lastCameraInteractionTime = Time.unscaledTime;
        }

        private void UpdateReverseView()
        {
            bool shouldUseFrontView = CameraReverseViewSettings.ReverseViewOnReverse &&
                                      targetVehicle != null && targetVehicle.CurrentGear == -1;
            float targetBlend = shouldUseFrontView ? 1f : 0f;
            reverseViewBlend = Mathf.MoveTowards(
                reverseViewBlend,
                targetBlend,
                reverseViewTransitionSpeed * Time.unscaledDeltaTime);
        }

        private void UpdateAutomaticReturn()
        {
            if (Time.unscaledTime - lastCameraInteractionTime < idleReturnDelay)
                return;

            float blend = 1f - Mathf.Exp(-returnToDefaultSharpness * Time.unscaledDeltaTime);
            pitch = Mathf.Lerp(pitch, defaultPitch, blend);
            yaw = Mathf.LerpAngle(yaw, defaultYaw, blend);
            distance = Mathf.Lerp(distance, defaultDistance, blend);
        }

        private float ResolveCollisionDistance(Vector3 pivot, Vector3 direction, float requestedDistance)
        {
            int hitCount = Physics.SphereCastNonAlloc(
                pivot, collisionRadius, direction, collisionHits, requestedDistance,
                collisionMask, QueryTriggerInteraction.Ignore);

            float nearest = requestedDistance;
            for (int i = 0; i < hitCount; i++)
            {
                Transform hitTransform = collisionHits[i].transform;
                if (hitTransform == null || hitTransform == target || hitTransform.IsChildOf(target))
                    continue;

                nearest = Mathf.Min(nearest, Mathf.Max(0.2f, collisionHits[i].distance - collisionPadding));
            }

            return nearest;
        }

        private static bool IsTouchOverUi(int fingerId)
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(fingerId);
        }

        private static bool IsScreenPositionOverUi()
        {
            if (EventSystem.current == null)
                return false;

            return EventSystem.current.IsPointerOverGameObject();
        }
    }
}
