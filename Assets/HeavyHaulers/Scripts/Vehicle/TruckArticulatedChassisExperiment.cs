using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Opt-in validation and safety gate for an experimental two-section truck chassis.
    /// The production single-Rigidbody controller remains the fallback.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TruckVehicleController))]
    public sealed class TruckArticulatedChassisExperiment : MonoBehaviour
    {
        [Header("Safety")]
        [SerializeField] private bool experimentEnabled;

        [Header("Chassis Sections")]
        [SerializeField] private Rigidbody frontSection;
        [SerializeField] private Rigidbody rearSection;
        [SerializeField] private ConfigurableJoint articulationJoint;

        [Header("Wheel Ownership")]
        [SerializeField] private WheelCollider[] frontSectionWheels = new WheelCollider[0];
        [SerializeField] private WheelCollider[] rearSectionWheels = new WheelCollider[0];

        public bool ExperimentEnabled => experimentEnabled;
        public bool IsReady { get; private set; }
        public string ValidationMessage { get; private set; } = "Not validated.";

        private void Awake()
        {
            ApplySafetyGate();
        }

        private void OnEnable()
        {
            ApplySafetyGate();
        }

        private void OnDisable()
        {
            if (articulationJoint != null)
                articulationJoint.enabled = false;
        }

        /// <summary>
        /// Allows a controlled runtime rollback without changing the production controller.
        /// </summary>
        public bool SetExperimentEnabled(bool enabled)
        {
            experimentEnabled = enabled;
            ApplySafetyGate();
            return !enabled || IsReady;
        }

        [ContextMenu("Validate Articulated Chassis Setup")]
        public void ValidateSetup()
        {
            IsReady = TryValidate(out string message);
            ValidationMessage = message;
        }

        private void ApplySafetyGate()
        {
            ValidateSetup();

            if (articulationJoint == null)
                return;

            articulationJoint.enabled = experimentEnabled && IsReady;
            if (experimentEnabled && !IsReady)
                Debug.LogError($"[ArticulatedChassis] {name}: experiment was requested but remains disabled. {ValidationMessage}", this);
        }

        private bool TryValidate(out string message)
        {
            TruckVehicleController productionController = GetComponent<TruckVehicleController>();
            if (productionController != null && productionController.enabled)
            {
                message = "Disable the production single-Rigidbody TruckVehicleController on this dedicated experiment prefab before enabling articulation. Its drivetrain, brakes, anti-roll forces, payload mass, and centre of mass still target the root Rigidbody.";
                return false;
            }

            if (frontSection == null || rearSection == null)
            {
                message = "Assign both front and rear chassis Rigidbody references.";
                return false;
            }

            if (frontSection == rearSection)
            {
                message = "Front and rear sections must use different Rigidbody components.";
                return false;
            }

            if (articulationJoint == null)
            {
                message = "Assign a ConfigurableJoint mounted on the front section.";
                return false;
            }

            if (articulationJoint.GetComponent<Rigidbody>() != frontSection)
            {
                message = "The articulation joint must be attached to the front-section Rigidbody.";
                return false;
            }

            if (articulationJoint.connectedBody != rearSection)
            {
                message = "The articulation joint connectedBody must reference the rear section.";
                return false;
            }

            if (!ValidateWheelOwnership(frontSectionWheels, frontSection, out message))
                return false;

            if (!ValidateWheelOwnership(rearSectionWheels, rearSection, out message))
                return false;

            message = "References and wheel ownership are valid. Joint limits, spring/damper values, mass distribution, and runtime stability still require Unity calibration.";
            return true;
        }

        private static bool ValidateWheelOwnership(
            WheelCollider[] wheels,
            Rigidbody expectedBody,
            out string message)
        {
            if (wheels == null || wheels.Length == 0)
            {
                message = $"No WheelColliders assigned for chassis section '{expectedBody.name}'.";
                return false;
            }

            var uniqueWheels = new HashSet<WheelCollider>();
            foreach (WheelCollider wheel in wheels)
            {
                if (wheel == null)
                {
                    message = $"A null WheelCollider is assigned to chassis section '{expectedBody.name}'.";
                    return false;
                }

                if (!uniqueWheels.Add(wheel))
                {
                    message = $"WheelCollider '{wheel.name}' is assigned more than once to chassis section '{expectedBody.name}'.";
                    return false;
                }

                if (wheel.attachedRigidbody != expectedBody)
                {
                    message = $"WheelCollider '{wheel.name}' is not physically owned by chassis section '{expectedBody.name}'.";
                    return false;
                }
            }

            message = string.Empty;
            return true;
        }
    }
}
