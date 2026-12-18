using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// External follow and model-anchored cab camera for the first playable mobile build.
    /// Manual orbit is frozen while the truck is stopped; when the truck starts moving the
    /// camera holds its current position for 2 seconds and then gradually returns to the
    /// default position behind the truck (slow smooth lerp). If the truck stops again the
    /// camera stays in its new position (no auto-return).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckFollowCamera : MonoBehaviour
    {
        [SerializeField] private TruckGarageSpawnService garage;
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 3.2f, -8f);
        [SerializeField, Min(0.01f)] private float positionSharpness = 5f;
        [SerializeField, Min(0.01f)] private float returnSmoothness = 0.5f;
        [SerializeField, Min(0.01f)] private float rotationSharpness = 7f;
        [SerializeField] private Vector3 lookAtOffset = new Vector3(0f, 1.5f, 1.5f);
        [SerializeField] private Vector3 cabViewOffset = new Vector3(0f, 1.25f, 2.35f);
        [SerializeField] private Button cameraToggleButton;
        [SerializeField] private Vector3 cabEyeOffsetFromSteeringWheel = new Vector3(0f, 0.48f, -0.35f);
        [SerializeField, Min(0.45f)] private float minimumZoom = 0.45f;
        [SerializeField] private float maximumZoom = 2.2f;
        private bool cabView;
        private bool cameraButtonBound;
        private Transform cachedTruckTarget;
        private Transform steeringWheelAnchor;
        private Rigidbody cachedBody;
        private float orbitYawDegrees;
        private float orbitPitchDegrees;
        private float zoomDistance = 1f;
        private bool manualOrbit;
        private Vector2 lastTouchPosition;
        private float lastPinchDistance;
        private Vector3 lastMousePosition;
        private bool mouseDownOverUi;

        // Hold / smooth return state.
        private float holdUntilTime = -1f;
        private Vector3 heldPosition;
        private bool hasCompletedMovePhase;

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
            bool useReturnSmoothness = false;
            if (cabView)
            {
                desiredPosition = ResolveCabViewPosition(target);
            }
            else
            {
                float forwardSpeedKph = ResolveForwardSpeedKph(target);
                bool truckMoving = Mathf.Abs(forwardSpeedKph) > 0.5f;
                if (truckMoving && holdUntilTime < 0f)
                {
                    holdUntilTime = Time.time + 2f;
                    heldPosition = transform.position;
                    hasCompletedMovePhase = true;
                }
                bool inHoldPhase = truckMoving && Time.time < holdUntilTime && !manualOrbit;
                if (inHoldPhase)
                {
                    desiredPosition = heldPosition;
                }
                else if (truckMoving && !manualOrbit)
                {
                    // After the 2 second hold, gradually return to the default position
                    // behind the truck (slow smooth lerp, not an instant snap).
                    orbitYawDegrees = 0f;
                    desiredPosition = DefaultFollowPosition(target);
                    useReturnSmoothness = true;
                }
                else if (truckMoving)
                {
                    // Truck moving but the player is manually orbiting: keep the orbit.
                    desiredPosition = DefaultFollowPosition(target);
                }
                else
                {
                    // Truck stopped: keep orbit relative to truck (no auto-return).
                    desiredPosition = DefaultFollowPosition(target);
                }
            }

            if (cabView)
            {
                // Cab view must stay locked to the cab anchor; lerp causes visible drift.
                transform.position = desiredPosition;
            }
            else if (useReturnSmoothness)
            {
                float positionBlend = 1f - Mathf.Exp(-returnSmoothness * Time.unscaledDeltaTime);
                transform.position = Vector3.Lerp(transform.position, desiredPosition, positionBlend);
            }
            else
            {
                // Follow the moving truck without steady-state lag.
                transform.position = desiredPosition;
            }

            Vector3 lookDirection;
            if (cabView)
            {
                // In cab view the mouse orbit (OrbitBy) rotates the look direction,
                // so dragging looks around inside the cabin (yaw + pitch).
                Quaternion orbitRotation = Quaternion.Euler(orbitPitchDegrees, orbitYawDegrees, 0f);
                lookDirection = orbitRotation * target.forward;
            }
            else
            {
                lookDirection = target.TransformPoint(lookAtOffset) - transform.position;
            }
            if (lookDirection.sqrMagnitude > 0.001f)
            {
                Quaternion desiredRotation = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
                float rotationBlend = 1f - Mathf.Exp(-rotationSharpness * Time.unscaledDeltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, rotationBlend);
            }
        }

        private Vector3 DefaultFollowPosition(Transform target)
        {
            float truckYaw = target.eulerAngles.y;
            Quaternion orbitRotation = Quaternion.Euler(0f, truckYaw + orbitYawDegrees, 0f);
            Vector3 orbitOffset = new Vector3(
                followOffset.x,
                followOffset.y * Mathf.Sqrt(zoomDistance),
                followOffset.z * zoomDistance);
            return target.position + orbitRotation * orbitOffset;
        }

        private float ResolveForwardSpeedKph(Transform target)
        {
            if (cachedBody == null)
                return 0f;
            return Vector3.Dot(cachedBody.linearVelocity, target.forward) * 3.6f;
        }

        private void HandleCameraInput()
        {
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
                    Vector2 delta = touch.position - lastTouchPosition;
                    OrbitBy(delta.x * 0.25f, delta.y * 0.25f);
                    lastTouchPosition = touch.position;
                }
                return;
            }

            bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (Input.GetMouseButtonDown(0))
                mouseDownOverUi = pointerOverUi;
            if (Input.GetMouseButtonUp(0))
                mouseDownOverUi = false;

            if (pointerOverUi || mouseDownOverUi)
            {
                lastMousePosition = Input.mousePosition;
                return;
            }

            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f)
                ZoomBy(1f - wheel * 0.1f);

            if (Input.GetMouseButton(0))
            {
                Vector3 delta = Input.mousePosition - lastMousePosition;
                OrbitBy(delta.x * 0.25f, delta.y * 0.25f);
            }
            lastMousePosition = Input.mousePosition;
        }

        public void OrbitBy(float yawDegrees, float pitchDegrees = 0f)
        {
            orbitYawDegrees = Mathf.Repeat(orbitYawDegrees + yawDegrees + 180f, 360f) - 180f;
            if (cabView)
                orbitPitchDegrees = Mathf.Clamp(orbitPitchDegrees - pitchDegrees, -45f, 60f);
            manualOrbit = true;
        }

        public void ZoomBy(float factor)
        {
            if (factor <= 0f)
                return;
            if (cabView)
            {
                Camera cam = GetComponent<Camera>();
                if (cam != null)
                    cam.fieldOfView = Mathf.Clamp(cam.fieldOfView * factor, 30f, 80f);
                return;
            }
            zoomDistance = Mathf.Clamp(zoomDistance * factor, minimumZoom, maximumZoom);
        }

        public void ResetOrbit()
        {
            orbitYawDegrees = 0f;
            orbitPitchDegrees = 0f;
            zoomDistance = 1f;
            manualOrbit = false;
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
            // Only rebind when a new toggle button is supplied; a null must not
            // strip an existing binding (the scene may pass null after the HUD
            // generator ran, which previously removed the toggle listener).
            if (toggleButton != null)
            {
                UnbindCameraButton();
                cameraToggleButton = toggleButton;
                if (cameraToggleButton != null)
                    cameraToggleButton.interactable = true;
                BindCameraButton();
            }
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
            orbitYawDegrees = 0f;
            orbitPitchDegrees = 0f;
            manualOrbit = false;
            // Reset cab FOV when leaving cab view.
            if (!cabView)
            {
                Camera cam = GetComponent<Camera>();
                if (cam != null)
                    cam.fieldOfView = 60f;
            }
            RefreshCameraLabel();
        }

        private void RefreshCameraLabel()
        {
            Text label = cameraToggleButton == null
                ? null : cameraToggleButton.GetComponentInChildren<Text>();
            if (label != null)
                label.text = cabView ? "â–£" : "â—‰";
        }
    }
}














