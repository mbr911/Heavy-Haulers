using System;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [Serializable]
    public sealed class TruckCandidateAxleGroup
    {
        public string axleId;
        public string roleHint;
        public bool steeringCandidate;
        public bool driveCandidate;
        public Transform[] wheelMeshes = Array.Empty<Transform>();
        public WheelCollider[] wheelColliders = Array.Empty<WheelCollider>();
    }

    /// <summary>
    /// Geometry-derived rig references for a truck candidate awaiting factory specification approval.
    /// WheelColliders are authored disabled until Unity-side scale and suspension calibration is completed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckCandidateRigDescriptor : MonoBehaviour
    {
        [SerializeField] private string candidateId;
        [SerializeField] private string geometryLayoutHint;
        [SerializeField] private bool isArticulated;
        [SerializeField] private Transform articulationPivot;
        [SerializeField] private TruckCandidateAxleGroup[] axleGroups = Array.Empty<TruckCandidateAxleGroup>();
        [SerializeField] private Transform dumpBodyPivot;
        [SerializeField] private Transform[] hydraulicActuators = Array.Empty<Transform>();
        [SerializeField] private Transform[] steeringActuators = Array.Empty<Transform>();
        [SerializeField, Min(0f)] private float estimatedWheelRadiusMetres;
        [SerializeField, Min(0)] private int estimatedAxleCount;
        [SerializeField, TextArea(2, 6)] private string calibrationStatus;

        public string CandidateId => candidateId;
        public TruckCandidateAxleGroup[] AxleGroups => axleGroups;
        public bool IsArticulated => isArticulated;
        public Transform ArticulationPivot => articulationPivot;
        public Transform DumpBodyPivot => dumpBodyPivot;
        public float EstimatedWheelRadiusMetres => estimatedWheelRadiusMetres;
        public int EstimatedAxleCount => estimatedAxleCount;
        public Transform[] HydraulicActuators => hydraulicActuators;
        public Transform[] SteeringActuators => steeringActuators;
        public string CalibrationStatus => calibrationStatus;
    }
}
