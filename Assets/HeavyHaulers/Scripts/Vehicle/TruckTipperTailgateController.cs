using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Opens a top-hinged tailgate in proportion to dump-body angle.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckTipperTailgateController : MonoBehaviour
    {
        [SerializeField] private TruckDumpBodyController dumpBody;
        [SerializeField] private Transform tailgatePivot;
        [SerializeField] private Vector3 localRotationAxis = Vector3.right;
        [SerializeField, Range(0f, 85f)] private float maximumOpenAngleDegrees = 40f;

        private Quaternion closedLocalRotation;

        public TruckDumpBodyController DumpBody => dumpBody;
        public Transform TailgatePivot => tailgatePivot;

        private void Awake()
        {
            if (dumpBody == null)
                dumpBody = GetComponent<TruckDumpBodyController>();
            if (tailgatePivot != null)
                closedLocalRotation = tailgatePivot.localRotation;
        }

        private void LateUpdate()
        {
            if (dumpBody == null || tailgatePivot == null)
                return;

            float normalizedDumpAngle = Mathf.InverseLerp(
                0f, Mathf.Max(1f, dumpBody.MaximumDumpAngleDegrees),
                dumpBody.CurrentDumpAngleDegrees);
            Vector3 axis = localRotationAxis.sqrMagnitude > 0.0001f
                ? localRotationAxis.normalized
                : Vector3.right;
            tailgatePivot.localRotation = closedLocalRotation *
                Quaternion.AngleAxis(maximumOpenAngleDegrees * normalizedDumpAngle, axis);
        }
    }
}
