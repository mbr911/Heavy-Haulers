using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Lightweight external follow camera for the first playable mobile build.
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
        private bool cabView;

        private void LateUpdate()
        {
            if (garage == null)
                garage = FindFirstObjectByType<TruckGarageSpawnService>();
            Transform target = garage != null && garage.ActiveTruckInstance != null
                ? garage.ActiveTruckInstance.transform : null;
            if (target == null)
                return;

            Vector3 desiredPosition = target.TransformPoint(cabView ? cabViewOffset : followOffset);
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

        public void Configure(TruckGarageSpawnService service)
        {
            garage = service;
        }

        public void Configure(TruckGarageSpawnService service, Button toggleButton)
        {
            garage = service;
            if (cameraToggleButton != null)
                cameraToggleButton.onClick.RemoveListener(ToggleView);
            cameraToggleButton = toggleButton;
            if (cameraToggleButton != null)
            {
                cameraToggleButton.onClick.AddListener(ToggleView);
                cameraToggleButton.interactable = true;
            }
            RefreshCameraLabel();
        }

        private void Awake()
        {
            if (cameraToggleButton != null)
                cameraToggleButton.onClick.AddListener(ToggleView);
            RefreshCameraLabel();
        }

        private void OnDestroy()
        {
            if (cameraToggleButton != null)
                cameraToggleButton.onClick.RemoveListener(ToggleView);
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
