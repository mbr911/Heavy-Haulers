using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Editor-authored metadata for externally sourced truck candidates.
    /// This component does not make a candidate a drivable or approved fleet vehicle.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckCandidateModelMarker : MonoBehaviour
    {
        [SerializeField] private string candidateId;
        [SerializeField] private string displayName;
        [SerializeField] private string factoryReferenceId;
        [SerializeField, TextArea(2, 5)] private string readinessNote;
        [SerializeField] private Transform[] wheelMeshes = new Transform[0];
        [SerializeField] private Transform[] dumpBodyMeshes = new Transform[0];
        [SerializeField] private Transform[] hydraulicMeshes = new Transform[0];
        [SerializeField] private Transform[] steeringMeshes = new Transform[0];

        public string CandidateId => candidateId;
        public string DisplayName => displayName;
        public string FactoryReferenceId => factoryReferenceId;
        public Transform[] WheelMeshes => wheelMeshes;
        public Transform[] DumpBodyMeshes => dumpBodyMeshes;
        public Transform[] HydraulicMeshes => hydraulicMeshes;
        public Transform[] SteeringMeshes => steeringMeshes;
    }
}
