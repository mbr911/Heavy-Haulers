using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Keeps a split barrel/rod visual aligned between two articulated mounting transforms.
    /// Rod extension is geometry-driven and must be calibrated against the imported model.
    /// Multiple instances are required because a truck rig can contain several hydraulic actuators.
    /// </summary>
    public sealed class TruckHydraulicActuatorVisual : MonoBehaviour
    {
        [SerializeField] private Transform barrelAnchor;
        [SerializeField] private Transform rodAnchor;
        [SerializeField] private Vector3 localCylinderAxis = Vector3.up;
        [SerializeField, Min(0.1f)] private float minimumRodScale = 0.75f;
        [SerializeField, Min(0.1f)] private float maximumRodScale = 2.5f;

        private Quaternion barrelInitialLocalRotation;
        private Quaternion rodInitialLocalRotation;
        private Vector3 rodInitialLocalScale;
        private float initialAnchorDistance;
        private bool initialized;

        public Transform BarrelAnchor => barrelAnchor;
        public Transform RodAnchor => rodAnchor;

        private void Awake()
        {
            if (barrelAnchor == null || rodAnchor == null)
                return;

            barrelInitialLocalRotation = barrelAnchor.localRotation;
            rodInitialLocalRotation = rodAnchor.localRotation;
            rodInitialLocalScale = rodAnchor.localScale;
            initialAnchorDistance = Vector3.Distance(barrelAnchor.position, rodAnchor.position);
            initialized = initialAnchorDistance > 0.01f;
        }

        private void LateUpdate()
        {
            if (!initialized || barrelAnchor == null || rodAnchor == null)
                return;

            Vector3 separation = rodAnchor.position - barrelAnchor.position;
            float distance = separation.magnitude;
            if (distance < 0.01f)
                return;

            Vector3 direction = separation / distance;
            Vector3 axis = localCylinderAxis.sqrMagnitude > 0.0001f
                ? localCylinderAxis.normalized
                : Vector3.up;

            Quaternion barrelBase = barrelAnchor.parent == null
                ? barrelInitialLocalRotation
                : barrelAnchor.parent.rotation * barrelInitialLocalRotation;
            Quaternion rodBase = rodAnchor.parent == null
                ? rodInitialLocalRotation
                : rodAnchor.parent.rotation * rodInitialLocalRotation;

            Vector3 barrelAxisWorld = barrelBase * axis;
            Vector3 rodAxisWorld = rodBase * axis;
            barrelAnchor.rotation = Quaternion.FromToRotation(barrelAxisWorld, direction) * barrelBase;
            rodAnchor.rotation = Quaternion.FromToRotation(rodAxisWorld, direction) * rodBase;

            float extensionRatio = Mathf.Clamp(
                distance / initialAnchorDistance,
                minimumRodScale,
                maximumRodScale);
            rodAnchor.localScale = new Vector3(
                rodInitialLocalScale.x,
                rodInitialLocalScale.y * extensionRatio,
                rodInitialLocalScale.z);
        }
    }
}