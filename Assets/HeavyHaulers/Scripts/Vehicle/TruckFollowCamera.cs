using UnityEngine;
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
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 5.5f, -10f);
        [SerializeField, Min(0.01f)] private float positionSharpness = 5f;
        [SerializeField, Min(0.01f)] private float rotationSharpness = 7f;
        [SerializeField] private Vector3 lookAtOffset = new Vector3(0f, 1.5f, 1.5f);
        [SerializeField] private Vector3 cabViewOffset = new Vector3(0f, 1.25f, 2.35f);
        [SerializeField] private Button cameraToggleButton;
        [SerializeField] private Vector3 cabEyeOffsetFromSteeringWheel = new Vector3(0f, 0.48f, -0.35f);
        private bool cabView;
        private bool cameraButtonBound;
        private Transform cachedTruckTarget;
        private Transform steeringWheelAnchor;

        private void LateUpdate()
        {
            if (garage == null)
                garage = FindFirstObjectByType<TruckGarageSpawnService>();
            Transform target = garage != null && garage.ActiveTruckInstance != null
                ? garage.ActiveTruckInstance.transform : null;
            if (target == null)
                return;

            RefreshCabAnchor(target);
            Vector3 desiredPosition = cabView
                ? ResolveCabViewPosition(target)
                : target.TransformPoint(followOffset);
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

        private void RefreshCabAnchor(Transform target)
        {
            if (cachedTruckTarget == target)
                return;

            cachedTruckTarget = target;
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
                label.text = cabView ? "CAM: CAB" : "CAM: EXTERNAL";
        }
    }
}
