using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Applies steering input to an articulated front frame. Maximum angle is a provisional visual/handling calibration.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckArticulatedSteeringController : MonoBehaviour
    {
        [SerializeField] private Transform articulationPivot;
        [SerializeField] private Vector3 localSteeringAxis = Vector3.up;
        [SerializeField, Range(1f, 45f)] private float maximumArticulationAngleDegrees = 30f;
        [SerializeField, Min(1f)] private float responseDegreesPerSecond = 45f;

        private Quaternion initialLocalRotation;
        private float steeringInput;
        private float currentAngle;

        public Transform ArticulationPivot => articulationPivot;
        public float CurrentArticulationAngleDegrees => currentAngle;

        private void Awake()
        {
            if (articulationPivot != null)
                initialLocalRotation = articulationPivot.localRotation;
        }

        public void SetSteeringInput(float input)
        {
            steeringInput = Mathf.Clamp(input, -1f, 1f);
        }

        private void FixedUpdate()
        {
            if (articulationPivot == null)
                return;

            float targetAngle = steeringInput * maximumArticulationAngleDegrees;
            currentAngle = Mathf.MoveTowards(
                currentAngle, targetAngle,
                Mathf.Max(1f, responseDegreesPerSecond) * Time.fixedDeltaTime);

            Vector3 axis = localSteeringAxis.sqrMagnitude > 0.0001f
                ? localSteeringAxis.normalized
                : Vector3.up;
            articulationPivot.localRotation = initialLocalRotation *
                Quaternion.AngleAxis(currentAngle, axis);
        }
    }
}
