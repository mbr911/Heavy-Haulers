using System;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [DisallowMultipleComponent]
    public sealed class CompanyContractBoard : MonoBehaviour
    {
        [SerializeField] private CompanySaveSystem companySave;
        [SerializeField] private DeliveryContractDefinition[] availableContracts =
            Array.Empty<DeliveryContractDefinition>();
        [SerializeField, Min(0f)] private float maximumDeliverySpeedKph = 0.5f;

        private DeliveryContractDefinition activeContract;

        public DeliveryContractDefinition ActiveContract
        {
            get
            {
                TryRestoreActiveContract(out _);
                return activeContract;
            }
        }
        public bool HasActiveContract => activeContract != null ||
            (companySave != null && companySave.IsInitialized &&
             !string.IsNullOrWhiteSpace(companySave.ActiveContractId));
        public event Action<DeliveryContractDefinition> ContractAccepted;
        public event Action<DeliveryContractDefinition> ContractCompleted;

        private void Awake()
        {
            maximumDeliverySpeedKph = PayloadMassModel.IsFinite(maximumDeliverySpeedKph)
                ? Mathf.Max(0f, maximumDeliverySpeedKph)
                : 0.5f;
        }

        public bool ValidateCatalog(out string error)
        {
            error = string.Empty;
            if (availableContracts == null || availableContracts.Length == 0)
            {
                error = "No delivery contracts are configured.";
                return false;
            }

            for (int i = 0; i < availableContracts.Length; i++)
            {
                DeliveryContractDefinition definition = availableContracts[i];
                if (definition == null)
                {
                    error = "Contract catalog contains a missing definition at index " + i + ".";
                    return false;
                }

                if (!definition.Validate(out string definitionError))
                {
                    error = definition.ContractId + ": " + definitionError;
                    return false;
                }

                for (int j = 0; j < i; j++)
                {
                    if (string.Equals(availableContracts[j].ContractId, definition.ContractId,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        error = "Duplicate contract ID: " + definition.ContractId;
                        return false;
                    }
                }
            }

            return true;
        }

        public bool TryAccept(string contractId, out string error)
        {
            error = string.Empty;
            if (!TryRestoreActiveContract(out error))
                return false;

            if (activeContract != null)
            {
                error = "Complete or cancel the active contract before accepting another.";
                return false;
            }

            if (companySave == null || !companySave.IsInitialized)
            {
                error = "The company career save must be initialized before accepting a contract.";
                return false;
            }

            if (!ValidateCatalog(out error))
                return false;

            if (string.IsNullOrWhiteSpace(contractId))
            {
                error = "A contract ID is required.";
                return false;
            }

            foreach (DeliveryContractDefinition definition in availableContracts)
            {
                if (!string.Equals(definition.ContractId, contractId, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!companySave.TryAcceptContract(definition.ContractId, out error))
                    return false;

                activeContract = definition;
                ContractAccepted?.Invoke(activeContract);
                return true;
            }

            error = "The requested contract is not available.";
            return false;
        }

        public bool CancelActiveContract(out string error)
        {
            error = string.Empty;
            if (!TryRestoreActiveContract(out error))
                return false;

            if (activeContract == null || companySave == null)
            {
                error = "There is no active contract to cancel.";
                return false;
            }

            if (!companySave.TryCancelActiveContract(out error))
                return false;

            activeContract = null;
            return true;
        }

        public bool TryCompleteDelivery(TruckVehicleController truck, string deliverySiteId, out string error)
        {
            error = string.Empty;
            if (!TryRestoreActiveContract(out error))
                return false;

            if (activeContract == null)
            {
                error = "There is no active delivery contract.";
                return false;
            }

            if (companySave == null || !companySave.IsInitialized)
            {
                error = "The company career save is not connected or initialized.";
                return false;
            }

            if (truck == null)
            {
                error = "A valid truck is required for delivery.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(deliverySiteId) ||
                !string.Equals(activeContract.DeliverySiteId, deliverySiteId, StringComparison.OrdinalIgnoreCase))
            {
                error = "This is not the destination site assigned to the active contract.";
                return false;
            }

            if (truck.SpeedKph > maximumDeliverySpeedKph)
            {
                error = "Stop the truck completely before unloading at the delivery site.";
                return false;
            }

            TruckDumpBodyController dumpBody = truck.GetComponent<TruckDumpBodyController>();
            TruckWorkshopSystem workshop = truck.GetComponent<TruckWorkshopSystem>();
            if (dumpBody == null || !dumpBody.IsLowered || workshop == null)
            {
                error = "The dump body must be lowered and workshop vehicle persistence must be configured.";
                return false;
            }

            PayloadMassModel payload = truck.CurrentPayload;
            if (payload == null || !payload.HasValidPhysicalValues || !payload.hasMaterialType)
            {
                error = "The truck must carry a recognized material payload.";
                return false;
            }

            if (payload.materialType != activeContract.RequiredMaterial)
            {
                error = "The loaded material does not match the active contract.";
                return false;
            }

            if (payload.volumeCubicMetres + 0.0001f < activeContract.RequiredVolumeCubicMetres)
            {
                error = "The delivered volume is below the contract requirement.";
                return false;
            }

            DeliveryContractDefinition completed = activeContract;
            if (!dumpBody.SetLoad(null))
            {
                error = "The payload could not be handed over safely.";
                return false;
            }

            if (!workshop.SaveVehicleStateNow(out string vehicleSaveError))
            {
                if (!dumpBody.SetLoad(payload))
                    vehicleSaveError += " Payload restoration also failed; inspect the truck before continuing.";
                else
                    workshop.SaveVehicleStateNow(out _);
                error = "Truck payload removal could not be saved: " + vehicleSaveError;
                return false;
            }

            if (!companySave.TryCompleteActiveContract(completed.RewardFunds, out string paymentError))
            {
                if (!dumpBody.SetLoad(payload))
                    paymentError += " Payload restoration also failed; inspect the truck before continuing.";
                else if (!workshop.SaveVehicleStateNow(out string restoreSaveError))
                    paymentError += " Restored payload could not be persisted: " + restoreSaveError;
                error = "Contract completion could not be saved: " + paymentError;
                return false;
            }

            activeContract = null;
            ContractCompleted?.Invoke(completed);
            return true;
        }

        private bool TryRestoreActiveContract(out string error)
        {
            error = string.Empty;
            if (activeContract != null)
                return true;

            if (companySave == null || !companySave.IsInitialized ||
                string.IsNullOrWhiteSpace(companySave.ActiveContractId))
                return true;

            if (!ValidateCatalog(out error))
                return false;

            foreach (DeliveryContractDefinition definition in availableContracts)
            {
                if (string.Equals(definition.ContractId, companySave.ActiveContractId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    activeContract = definition;
                    return true;
                }
            }

            error = "The saved active contract is missing from the configured contract catalog: " +
                    companySave.ActiveContractId;
            return false;
        }
    }
}