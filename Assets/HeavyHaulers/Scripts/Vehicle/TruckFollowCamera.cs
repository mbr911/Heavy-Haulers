using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// External follow and model-anchored cab camera for the first playable mobile build.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckFollowCamera : MonoBehaviour
    {
        [SerializeField] private TruckGarageSpawnService garage;
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 3.2f, -8f);
        [SerializeField, Min(0.01f)] private float positionSharpness = 5f;
        [SerializeField, Min(0.01f)] private float rotationSharpness = 7f;
        [SerializeField] private Vector3 lookAtOffset = new Vector3(0f, 1.5f, 1.5f);
        [SerializeField] private Vector3 cabViewOffset = new Vector3(0f, 1.25f, 2.35f);
        [SerializeField] private Button cameraToggleButton;
        [SerializeField] private Vector3 cabEyeOffsetFromSteeringWheel = new Vector3(0f, 0.48f, -0.35f);
        [SerializeField, Min(0.45f)] private float minimumZoom = 0.45f;
        [SerializeField] private float maximumZoom = 2.2f;
        [SerializeField, Min(0f)] private float orbitReturnSharpness = 0.8f;
        [SerializeField, Min(0f)] private float reverseCameraSharpness = 1.5f;
        private bool cabView;
        private bool cameraButtonBound;
        private Transform cachedTruckTarget;
        private Transform steeringWheelAnchor;
        private Rigidbody cachedBody;
        private float orbitYawDegrees;
        private float zoomDistance = 1f;
        private float previousTruckYaw;
        private bool hasPreviousYaw;
        private Vector2 lastTouchPosition;
        private float lastPinchDistance;
        private Vector3 lastMousePosition;

        private void LateUpdate()
        {
            if (garage == null)
                garage = FindFirstObjectByType<TruckGarageSpawnService>();
            Transform target = garage != null && garage.ActiveTruckInstance != null
                ? garage.ActiveTruckInstance.transform : null;
            if (target == null)
                return;

            RefreshCabAnchor(target);
            HandleCameraInput();
            Vector3 desiredPosition;
            if (cabView)
            {
                desiredPosition = ResolveCabViewPosition(target);
            }
            else
            {
                float forwardSpeedKph = ResolveForwardSpeedKph(target);
                bool reversing = forwardSpeedKph < -0.5f;
                float targetOrbit = reversing ? 180f : 0f;
                float reverseBlend = 1f - Mathf.Exp(-reverseCameraSharpness * Time.unscaledDeltaTime);
                orbitYawDegrees = Mathf.MoveTowardsAngle(orbitYawDegrees, targetOrbit,
                    180f * reverseBlend);

                float truckYaw = target.eulerAngles.y;
                float yawDelta = hasPreviousYaw
                    ? Mathf.DeltaAngle(previousTruckYaw, truckYaw) : 0f;
                previousTruckYaw = truckYaw;
                hasPreviousYaw = true;
                bool truckMoving = Mathf.Abs(forwardSpeedKph) > 0.5f;
                if (truckMoving && !reversing)
                {
                    float returnBlend = 1f - Mathf.Exp(-orbitReturnSharpness * Time.unscaledDeltaTime);
                    float turnFactor = 0.25f + Mathf.Min(1f, Mathf.Abs(yawDelta) * 4f + 0.25f);
                    orbitYawDegrees = Mathf.MoveTowardsAngle(orbitYawDegrees, 0f,
                        180f * returnBlend * turnFactor);
                }

                Quaternion orbitRotation = Quaternion.Euler(0f, truckYaw + orbitYawDegrees, 0f);
                Vector3 orbitOffset = new Vector3(
                    followOffset.x,
                    followOffset.y * Mathf.Sqrt(zoomDistance),
                    followOffset.z * zoomDistance);
                desiredPosition = target.position + orbitRotation * orbitOffset;
            }
            float positionBlend = 1f - Mathf.Exp(-positionSharpness * Time.unscaledDeltaTime);
            transform.position = Vector3.Lerp(transform.position, desiredPosition, positionBlend);

            Vector3 lookDirection = cabView
                ? target.forward
                : target.TransformPoint(lookAtOffset) - transform.position;
            if (lookDirection.sqrMagnitude > 0.001f)
            {
                Quaternion desiredRotation = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
                float rotationBlend = 1f - Mathf.Exp(-rotationSharpness * Time.unscaledDeltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, rotationBlend);
            }
        }

        private float ResolveForwardSpeedKph(Transform target)
        {
            if (cachedBody == null)
                return 0f;
            return Vector3.Dot(cachedBody.linearVelocity, target.forward) * 3.6f;
        }

        private void HandleCameraInput()
        {
            if (cabView)
            {
                lastMousePosition = Input.mousePosition;
                lastPinchDistance = 0f;
                return;
            }

            if (Input.touchCount == 2)
            {
                Touch first = Input.GetTouch(0);
                Touch second = Input.GetTouch(1);
                float distance = Vector2.Distance(first.position, second.position);
                if (first.phase == TouchPhase.Began || second.phase == TouchPhase.Began)
                    lastPinchDistance = distance;
                else if (distance > 0.01f && lastPinchDistance > 0.01f)
                    ZoomBy(lastPinchDistance / distance);
                lastPinchDistance = distance;
                return;
            }
            lastPinchDistance = 0f;

            if (Input.touchCount == 1)
            {
                Touch touch = Input.GetTouch(0);
                if (EventSystem.current != null &&
                    EventSystem.current.IsPointerOverGameObject(touch.fingerId))
                    return;
                if (touch.phase == TouchPhase.Began)
                {
                    lastTouchPosition = touch.position;
                }
                else if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                {
                    OrbitBy((touch.position.x - lastTouchPosition.x) * 0.25f);
                    lastTouchPosition = touch.position;
                }
                return;
            }

            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f)
                ZoomBy(1f - wheel * 0.1f);

            if (Input.GetMouseButton(0) &&
                (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            {
                Vector3 delta = Input.mousePosition - lastMousePosition;
                OrbitBy(delta.x * 0.25f);
            }
            lastMousePosition = Input.mousePosition;
        }

        public void OrbitBy(float yawDegrees)
        {
            if (cabView)
                return;
            orbitYawDegrees = Mathf.Repeat(orbitYawDegrees + yawDegrees + 180f, 360f) - 180f;
        }

        public void ZoomBy(float factor)
        {
            if (cabView || factor <= 0f)
                return;
            zoomDistance = Mathf.Clamp(zoomDistance * factor, minimumZoom, maximumZoom);
        }

        public void ResetOrbit()
        {
            orbitYawDegrees = 0f;
            zoomDistance = 1f;
        }

        private void RefreshCabAnchor(Transform target)
        {
            if (cachedTruckTarget == target)
                return;

            cachedTruckTarget = target;
            cachedBody = target.GetComponentInChildren<Rigidbody>();
            steeringWheelAnchor = null;
            Transform[] descendants = target.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < descendants.Length; i++)
            {
                if (string.Equals(descendants[i].name, "Steering_Wheel", System.StringComparison.OrdinalIgnoreCase))
                {
                    steeringWheelAnchor = descendants[i];
                    break;
                }
            }
        }

        private Vector3 ResolveCabViewPosition(Transform target)
        {
            if (steeringWheelAnchor == null)
                return target.TransformPoint(cabViewOffset);

            // The source model exposes a separate steering-wheel mesh, giving the cab view a model-relative anchor.
            Vector3 steeringWheelLocalPosition = target.InverseTransformPoint(steeringWheelAnchor.position);
            return target.TransformPoint(steeringWheelLocalPosition + cabEyeOffsetFromSteeringWheel);
        }

        public void Configure(TruckGarageSpawnService service)
        {
            garage = service;
        }

        public void Configure(TruckGarageSpawnService service, Button toggleButton)
        {
            garage = service;
            UnbindCameraButton();
            cameraToggleButton = toggleButton;
            if (cameraToggleButton != null)
                cameraToggleButton.interactable = true;
            BindCameraButton();
            RefreshCameraLabel();
        }

        private void Awake()
        {
            BindCameraButton();
            RefreshCameraLabel();
        }

        private void OnDestroy()
        {
            UnbindCameraButton();
        }

        private void BindCameraButton()
        {
            if (cameraToggleButton == null || cameraButtonBound)
                return;
            cameraToggleButton.onClick.AddListener(ToggleView);
            cameraButtonBound = true;
        }

        private void UnbindCameraButton()
        {
            if (cameraToggleButton == null || !cameraButtonBound)
                return;
            cameraToggleButton.onClick.RemoveListener(ToggleView);
            cameraButtonBound = false;
        }

        public void ToggleView()
        {
            cabView = !cabView;
            RefreshCameraLabel();
        }

        private void RefreshCameraLabel()
        {
            Text label = cameraToggleButton == null
                ? null : cameraToggleButton.GetComponentInChildren<Text>();
            if (label != null)
                label.text = cabView ? "▣" : "◉";
        }
    }
}
