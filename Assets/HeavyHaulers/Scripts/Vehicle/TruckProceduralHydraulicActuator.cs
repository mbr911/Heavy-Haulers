using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Builds the visual extension of a tipper ram between chassis and body anchors.
    /// Dimensions are a model-fit approximation and must be visually calibrated in Unity.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckProceduralHydraulicActuator : MonoBehaviour
    {
        [SerializeField] private Transform baseAnchor;
        [SerializeField] private Transform rodAnchor;
        [SerializeField] private Transform barrelVisual;
        [SerializeField] private Transform rodVisual;
        [SerializeField, Min(0.01f)] private float barrelRadius = 0.12f;
        [SerializeField, Min(0.01f)] private float rodRadius = 0.06f;
        [SerializeField, Min(0.1f)] private float minimumBarrelLength = 0.85f;
        [SerializeField, Min(0.1f)] private float maximumBarrelLength = 1.2f;
        [SerializeField, Min(0.05f)] private float minimumRodLength = 0.25f;
        [SerializeField, Min(0.1f)] private float maximumRodLength = 4.5f;
        [SerializeField, Min(0f)] private float overlap = 0.2f;

        public Transform BaseAnchor => baseAnchor;
        public Transform RodAnchor => rodAnchor;
        public Transform BarrelVisual => barrelVisual;
        public Transform RodVisual => rodVisual;

        private void LateUpdate()
        {
            if (baseAnchor == null || rodAnchor == null ||
                barrelVisual == null || rodVisual == null)
                return;

            Vector3 separation = rodAnchor.position - baseAnchor.position;
            float distance = separation.magnitude;
            if (distance < 0.1f)
                return;

            Vector3 direction = separation / distance;
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, direction);
            float barrelLength = Mathf.Clamp(
                distance * 0.45f, minimumBarrelLength, maximumBarrelLength);
            float rodLength = Mathf.Clamp(
                distance - barrelLength + overlap, minimumRodLength, maximumRodLength);

            barrelVisual.SetPositionAndRotation(
                baseAnchor.position + direction * (barrelLength * 0.5f), rotation);
            barrelVisual.localScale = new Vector3(barrelRadius, barrelLength * 0.5f, barrelRadius);

            rodVisual.SetPositionAndRotation(
                baseAnchor.position + direction * (barrelLength + rodLength * 0.5f - overlap), rotation);
            rodVisual.localScale = new Vector3(rodRadius, rodLength * 0.5f, rodRadius);
        }
    }
}
