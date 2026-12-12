using System;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Drives a dump-body pivot and unloads aggregate payload as the body reaches its configured discharge angle.
    /// Visual pivot and all rates/angles must be calibrated on the production prefab.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckDumpBodyController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TruckVehicleController truck;
        [SerializeField] private Transform dumpBodyPivot;

        [Header("Hydraulic movement")]
        [SerializeField] private Vector3 localRotationAxis = Vector3.right;
        [SerializeField, Min(0f)] private float raiseDegreesPerSecond = 8f;
        [SerializeField, Min(0f)] private float lowerDegreesPerSecond = 12f;
        [SerializeField, Range(1f, 85f)] private float maximumDumpAngleDegrees = 48f;
        [SerializeField, Range(0f, 85f)] private float dischargeStartAngleDegrees = 22f;
        [Tooltip("Maximum speed for beginning a lift. Select neutral before raising; while the body is raised, neutral, first gear, and reverse are available until fully lowered.")]
        [SerializeField, Min(0f)] private float maximumDumpOperatingSpeedKph = 2f;

        [Header("Material discharge")]
        [SerializeField, Min(0f)] private float dischargeRateCubicMetresPerSecond = 0.35f;
        [SerializeField] private float dischargeCenterLongitudinalMetres = -0.5f;
        [SerializeField] private float dischargeCenterVerticalMetres = 0.35f;

        private Quaternion loweredLocalRotation;
        private float prefabDefaultMaximumDumpAngleDegrees;
        private bool hasCapturedPrefabDefaultMaximumDumpAngle;
        private float currentAngleDegrees;
        private bool raiseCommand;
        private PayloadMassModel activePayload;

        public float CurrentDumpAngleDegrees => currentAngleDegrees;
        public bool IsRaising => raiseCommand && currentAngleDegrees < maximumDumpAngleDegrees;
        public bool IsLowered => currentAngleDegrees <= 0.01f;
        public bool IsRaisedOrRaising => raiseCommand || !IsLowered;
        public bool HasConfiguredPivot => dumpBodyPivot != null;
        public float MaximumDumpAngleDegrees => maximumDumpAngleDegrees;
        public float MaximumDumpOperatingSpeedKph => maximumDumpOperatingSpeedKph;
        public Vector3 LocalRotationAxis => localRotationAxis;
        public Transform DumpBodyPivot => dumpBodyPivot;
        public float RemainingPayloadVolumeCubicMetres => activePayload == null ? 0f : activePayload.volumeCubicMetres;
        public event Action<PayloadMaterialType, float> MaterialDischarged;

        private void Awake()
        {
            if (truck == null)
                truck = GetComponent<TruckVehicleController>();
            raiseDegreesPerSecond = IsFinite(raiseDegreesPerSecond) ? Mathf.Max(0f, raiseDegreesPerSecond) : 0f;
            lowerDegreesPerSecond = IsFinite(lowerDegreesPerSecond) ? Mathf.Max(0f, lowerDegreesPerSecond) : 0f;
            maximumDumpAngleDegrees = IsFinite(maximumDumpAngleDegrees)
                ? Mathf.Clamp(maximumDumpAngleDegrees, 1f, 85f)
                : 48f;
            prefabDefaultMaximumDumpAngleDegrees = maximumDumpAngleDegrees;
            hasCapturedPrefabDefaultMaximumDumpAngle = true;
            dischargeStartAngleDegrees = IsFinite(dischargeStartAngleDegrees)
                ? Mathf.Clamp(dischargeStartAngleDegrees, 0f, maximumDumpAngleDegrees - 0.1f)
                : maximumDumpAngleDegrees * 0.5f;
            dischargeRateCubicMetresPerSecond = IsFinite(dischargeRateCubicMetresPerSecond)
                ? Mathf.Max(0f, dischargeRateCubicMetresPerSecond)
                : 0f;
            maximumDumpOperatingSpeedKph = IsFinite(maximumDumpOperatingSpeedKph)
                ? Mathf.Max(0f, maximumDumpOperatingSpeedKph)
                : 0f;
            if (dumpBodyPivot != null)
                loweredLocalRotation = dumpBodyPivot.localRotation;
            if (truck != null && truck.CurrentPayload != null)
                SetLoad(truck.CurrentPayload);
        }

        private void FixedUpdate()
        {
            if (truck == null)
                truck = GetComponent<TruckVehicleController>();
            if (dumpBodyPivot == null || truck == null)
                return;

            float movementRate = raiseCommand ? raiseDegreesPerSecond : lowerDegreesPerSecond;
            float targetAngle = raiseCommand ? maximumDumpAngleDegrees : 0f;
            currentAngleDegrees = Mathf.MoveTowards(
                currentAngleDegrees, targetAngle, movementRate * Time.fixedDeltaTime);

            Vector3 axis = localRotationAxis.sqrMagnitude > 0.0001f
                ? localRotationAxis.normalized
                : Vector3.right;
            dumpBodyPivot.localRotation = loweredLocalRotation *
                Quaternion.AngleAxis(currentAngleDegrees, axis);

            if (currentAngleDegrees > dischargeStartAngleDegrees && activePayload != null)
                DischargeMaterial(Time.fixedDeltaTime);
        }

        public bool CanBeginRaise(out string reason)
        {
            if (truck == null)
            {
                reason = "Truck controller is unavailable.";
                return false;
            }
            if (dumpBodyPivot == null)
            {
                reason = "Dump body pivot is not configured.";
                return false;
            }
            if (truck.SpeedKph > maximumDumpOperatingSpeedKph)
            {
                reason = $"Stop the truck (maximum {maximumDumpOperatingSpeedKph:0.0} km/h).";
                return false;
            }
            if (truck.CurrentGear != 0)
            {
                reason = "Select neutral before raising the body.";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public bool CanBeginLower(out string reason)
        {
            if (truck == null)
            {
                reason = "Truck controller is unavailable.";
                return false;
            }
            if (truck.SpeedKph > maximumDumpOperatingSpeedKph)
            {
                reason = $"Stop the truck (maximum {maximumDumpOperatingSpeedKph:0.0} km/h) before lowering the body.";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public void SetRaiseCommand(bool raise)
        {
            if (raise ? !CanBeginRaise(out _) : !CanBeginLower(out _))
                return;

            raiseCommand = raise;
        }

        public bool SetLoad(PayloadMassModel payload)
        {
            if (truck == null)
                return false;

            if (payload == null)
            {
                if (!truck.SetPayload(null))
                    return false;
                activePayload = null;
                return true;
            }

            if (!TruckVehicleController.TryValidatePayload(truck.Profile, payload, out _))
                return false;

            if (payload.volumeCubicMetres <= 0.0001f)
            {
                if (!truck.SetPayload(null))
                    return false;
                activePayload = null;
                return true;
            }

            PayloadMassModel copy = CopyPayload(payload);
            if (!truck.SetPayload(copy))
                return false;

            activePayload = copy;
            return true;
        }

        public bool ConfigureMaximumDumpAngle(float angleDegrees)
        {
            if (!IsFinite(angleDegrees) || angleDegrees < 1f || angleDegrees > 85f)
                return false;

            maximumDumpAngleDegrees = angleDegrees;
            dischargeStartAngleDegrees = Mathf.Clamp(
                dischargeStartAngleDegrees, 0f, maximumDumpAngleDegrees - 0.1f);
            raiseCommand = false;
            return true;
        }

        public void ResetMaximumDumpAngleToPrefabDefault()
        {
            if (!hasCapturedPrefabDefaultMaximumDumpAngle)
            {
                prefabDefaultMaximumDumpAngleDegrees = maximumDumpAngleDegrees;
                hasCapturedPrefabDefaultMaximumDumpAngle = true;
            }
            maximumDumpAngleDegrees = prefabDefaultMaximumDumpAngleDegrees;
            dischargeStartAngleDegrees = Mathf.Clamp(
                dischargeStartAngleDegrees, 0f, maximumDumpAngleDegrees - 0.1f);
            raiseCommand = false;
        }

        public void StopHydraulics()
        {
            raiseCommand = false;
        }

        private void DischargeMaterial(float deltaTime)
        {
            if (activePayload == null || activePayload.volumeCubicMetres <= 0f)
                return;

            float dischargeFactor = Mathf.InverseLerp(
                dischargeStartAngleDegrees, maximumDumpAngleDegrees, currentAngleDegrees);
            float dischargedVolume = dischargeRateCubicMetresPerSecond *
                                     Mathf.Clamp01(dischargeFactor) * deltaTime;
            float remainingVolume = Mathf.Max(0f, activePayload.volumeCubicMetres - dischargedVolume);

            PayloadMaterialType dischargedMaterial = activePayload.materialType;
            bool hasMaterialIdentity = activePayload.hasMaterialType;
            float actualDischargedVolume = Mathf.Min(
                activePayload.volumeCubicMetres, dischargedVolume);

            if (remainingVolume <= 0.0001f)
            {
                if (truck.SetPayload(null))
                {
                    activePayload = null;
                    if (hasMaterialIdentity && actualDischargedVolume > 0f)
                        MaterialDischarged?.Invoke(dischargedMaterial, actualDischargedVolume);
                }
                else
                {
                    raiseCommand = false;
                }
                return;
            }

            float remainingFraction = remainingVolume /
                                      Mathf.Max(0.0001f, activePayload.volumeCubicMetres);
            PayloadMassModel remaining = new PayloadMassModel
            {
                volumeCubicMetres = remainingVolume,
                densityKgPerCubicMetre = activePayload.densityKgPerCubicMetre,
                longitudinalCenterMetres = Mathf.Lerp(
                    dischargeCenterLongitudinalMetres,
                    activePayload.longitudinalCenterMetres,
                    remainingFraction),
                verticalCenterMetres = Mathf.Lerp(
                    dischargeCenterVerticalMetres,
                    activePayload.verticalCenterMetres,
                    remainingFraction),
                materialType = activePayload.materialType,
                hasMaterialType = activePayload.hasMaterialType
            };

            if (truck.SetPayload(remaining))
            {
                activePayload = remaining;
                if (hasMaterialIdentity && actualDischargedVolume > 0f)
                    MaterialDischarged?.Invoke(dischargedMaterial, actualDischargedVolume);
            }
            else
            {
                raiseCommand = false;
            }
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static PayloadMassModel CopyPayload(PayloadMassModel source)
        {
            return new PayloadMassModel
            {
                volumeCubicMetres = source.volumeCubicMetres,
                densityKgPerCubicMetre = source.densityKgPerCubicMetre,
                longitudinalCenterMetres = source.longitudinalCenterMetres,
                verticalCenterMetres = source.verticalCenterMetres,
                materialType = source.materialType,
                hasMaterialType = source.hasMaterialType
            };
        }
    }
}