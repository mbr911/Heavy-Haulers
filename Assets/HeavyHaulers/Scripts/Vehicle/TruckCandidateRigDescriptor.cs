using System;
using System.Collections.Generic;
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
        public bool hasExplicitBrakeCircuit;
        public bool usesFrontBrakeCircuit;
        public Transform[] wheelMeshes = Array.Empty<Transform>();
        public WheelCollider[] wheelColliders = Array.Empty<WheelCollider>();
        [Min(0.01f)] public float targetStaticDeflectionMetres = 0.12f;
        [Min(0.1f)] public float springRateMultiplier = 1f;
        [Range(0.1f, 2f)] public float dampingRatio = 0.75f;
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

        public void ConfigureVehicleController(TruckVehicleController controller)
        {
            if (controller == null)
                return;

            List<WheelCollider> allWheels = new List<WheelCollider>();
            List<WheelCollider> drivenWheels = new List<WheelCollider>();
            List<WheelCollider> steerableWheels = new List<WheelCollider>();
            TruckAxlePhysicsGroup[] physicsGroups = new TruckAxlePhysicsGroup[axleGroups == null ? 0 : axleGroups.Length];

            for (int i = 0; i < physicsGroups.Length; i++)
            {
                TruckCandidateAxleGroup candidateAxle = axleGroups[i];
                if (candidateAxle == null)
                    continue;

                TruckAxleRole role = candidateAxle.steeringCandidate
                    ? (candidateAxle.driveCandidate ? TruckAxleRole.SteeringAndDriven : TruckAxleRole.Steering)
                    : (candidateAxle.driveCandidate ? TruckAxleRole.Driven : TruckAxleRole.FreeRolling);
                WheelCollider[] wheels = candidateAxle.wheelColliders ?? Array.Empty<WheelCollider>();
                physicsGroups[i] = new TruckAxlePhysicsGroup
                {
                    axleId = candidateAxle.axleId,
                    role = role,
                    wheelColliders = wheels,
                    hasExplicitBrakeCircuit = candidateAxle.hasExplicitBrakeCircuit,
                    usesFrontBrakeCircuit = candidateAxle.usesFrontBrakeCircuit,
                    targetStaticDeflectionMetres = Mathf.Max(0.01f, candidateAxle.targetStaticDeflectionMetres),
                    springRateMultiplier = Mathf.Max(0.1f, candidateAxle.springRateMultiplier),
                    dampingRatio = Mathf.Clamp(candidateAxle.dampingRatio, 0.1f, 2f)
                };

                foreach (WheelCollider wheel in wheels)
                {
                    if (wheel == null)
                        continue;
                    allWheels.Add(wheel);
                    if (candidateAxle.driveCandidate)
                        drivenWheels.Add(wheel);
                    if (candidateAxle.steeringCandidate)
                        steerableWheels.Add(wheel);
                }
            }

            controller.ConfigureWheelRig(
                allWheels.ToArray(), drivenWheels.ToArray(), steerableWheels.ToArray(), physicsGroups);
        }
    }
}
