using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [DisallowMultipleComponent]
    public sealed class CompanyContractBoard : MonoBehaviour
    {
        private sealed class DeliverySession
        {
            public string SiteId;
            public TruckDumpBodyController DumpBody;
            public Action<PayloadMaterialType, float> DischargeHandler;
        }

        [SerializeField] private CompanySaveSystem companySave;
        [SerializeField] private DeliveryContractDefinition[] availableContracts =
            Array.Empty<DeliveryContractDefinition>();
        [SerializeField, Min(0f)] private float maximumDeliverySpeedKph = 0.5f;
        [SerializeField, Min(0.1f)] private float deliveryProgressSaveIntervalSeconds = 1f;

        private DeliveryContractDefinition activeContract;
        private readonly Dictionary<TruckVehicleController, DeliverySession> deliverySessions =
            new Dictionary<TruckVehicleController, DeliverySession>();
        private float deliveryProgressSaveTimer;
        private float pendingDeliveryVolume;
        private PayloadMaterialType pendingDeliveryMaterial;
        private bool hasPendingDeliveryMaterial;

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

        public IReadOnlyList<DeliveryContractDefinition> AvailableContracts => availableContracts;
        public CompanySaveSystem CareerSave => companySave;

        public event Action<DeliveryContractDefinition> ContractAccepted;
        public event Action<DeliveryContractDefinition> ContractCompleted;

        private void Awake()
        {
            maximumDeliverySpeedKph = PayloadMassModel.IsFinite(maximumDeliverySpeedKph)
                ? Mathf.Max(0f, maximumDeliverySpeedKph)
                : 0.5f;
            deliveryProgressSaveIntervalSeconds = PayloadMassModel.IsFinite(deliveryProgressSaveIntervalSeconds)
                ? Mathf.Max(0.1f, deliveryProgressSaveIntervalSeconds)
                : 1f;
        }

        private void Update()
        {
            if (pendingDeliveryVolume <= 0f)
                return;

            deliveryProgressSaveTimer += Time.unscaledDeltaTime;
            if (deliveryProgressSaveTimer < deliveryProgressSaveIntervalSeconds)
                return;

            deliveryProgressSaveTimer = 0f;
            FlushPendingDeliveryProgress(out _);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && !FlushPendingDeliveryProgress(out string error) && !string.IsNullOrEmpty(error))
                Debug.LogError("[Contracts] Could not persist delivery progress while pausing: " + error, this);
        }

        private void OnApplicationQuit()
        {
            if (!FlushPendingDeliveryProgress(out string error) && !string.IsNullOrEmpty(error))
                Debug.LogError("[Contracts] Could not persist delivery progress on quit: " + error, this);
        }

        private void OnDisable()
        {
            FlushPendingDeliveryProgress(out _);
            UnregisterAllDeliverySessions();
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
                ClearPendingDeliveryProgress();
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
            ClearPendingDeliveryProgress();
            UnregisterAllDeliverySessions();
            return true;
        }

        public bool RegisterTruckAtDeliverySite(
            TruckVehicleController truck, string deliverySiteId, out string error)
        {
            error = string.Empty;
            if (!TryRestoreActiveContract(out error))
                return false;

            if (activeContract == null)
            {
                error = "There is no active delivery contract.";
                return false;
            }

            if (truck == null || string.IsNullOrWhiteSpace(deliverySiteId) ||
                !string.Equals(activeContract.DeliverySiteId, deliverySiteId, StringComparison.OrdinalIgnoreCase))
            {
                error = "This is not the active contract destination or the truck is invalid.";
                return false;
            }

            TruckDumpBodyController dumpBody = truck.GetComponent<TruckDumpBodyController>();
            if (dumpBody == null)
            {
                error = "The truck has no dump-body controller for physical material delivery.";
                return false;
            }

            if (deliverySessions.TryGetValue(truck, out DeliverySession existing))
            {
                if (existing.DumpBody == dumpBody &&
                    string.Equals(existing.SiteId, deliverySiteId, StringComparison.OrdinalIgnoreCase))
                    return true;

                UnregisterTruckAtDeliverySite(truck);
            }

            if (deliverySessions.Count > 0)
            {
                error = "Only one truck may actively unload for this contract at a time.";
                return false;
            }

            DeliverySession session = new DeliverySession
            {
                SiteId = deliverySiteId,
                DumpBody = dumpBody
            };
            session.DischargeHandler = (materialType, volume) =>
                RecordMaterialDischarged(deliverySiteId, materialType, volume);

            dumpBody.MaterialDischarged += session.DischargeHandler;
            deliverySessions.Add(truck, session);
            return true;
        }

        public void UnregisterTruckAtDeliverySite(TruckVehicleController truck)
        {
            if (truck == null || !deliverySessions.TryGetValue(truck, out DeliverySession session))
                return;

            if (pendingDeliveryVolume > 0f)
                FlushPendingDeliveryProgress(out _);

            if (session.DumpBody != null && session.DischargeHandler != null)
                session.DumpBody.MaterialDischarged -= session.DischargeHandler;

            deliverySessions.Remove(truck);
        }

        public bool TryCompleteDelivery(TruckVehicleController truck, string deliverySiteId, out string error)
        {
            error = string.Empty;
            if (!TryRestoreActiveContract(out error))
                return false;

            if (activeContract == null || companySave == null || !companySave.IsInitialized)
            {
                error = "There is no initialized active delivery contract.";
                return false;
            }

            if (truck == null || !deliverySessions.TryGetValue(truck, out DeliverySession session) ||
                !string.Equals(session.SiteId, deliverySiteId, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(activeContract.DeliverySiteId, deliverySiteId, StringComparison.OrdinalIgnoreCase))
            {
                error = "The truck is not registered inside the active contract destination.";
                return false;
            }

            if (truck.SpeedKph > maximumDeliverySpeedKph)
            {
                error = "Stop the truck completely before finalizing delivery.";
                return false;
            }

            TruckDumpBodyController dumpBody = session.DumpBody;
            TruckWorkshopSystem workshop = truck.GetComponent<TruckWorkshopSystem>();
            if (dumpBody == null || !dumpBody.IsLowered || workshop == null)
            {
                error = "Lower the dump body and ensure vehicle persistence is configured before finalizing.";
                return false;
            }

            if (!FlushPendingDeliveryProgress(out error))
                return false;

            if (!companySave.ActiveContractHasDeliveredMaterial ||
                companySave.ActiveContractDeliveredMaterialType != activeContract.RequiredMaterial ||
                companySave.ActiveContractDeliveredVolumeCubicMetres + 0.0001f <
                    activeContract.RequiredVolumeCubicMetres)
            {
                float delivered = companySave.ActiveContractDeliveredVolumeCubicMetres;
                float remaining = Mathf.Max(0f, activeContract.RequiredVolumeCubicMetres - delivered);
                error = "Physical unloading is incomplete. Remaining required volume: " +
                        remaining.ToString("0.00") + " m3.";
                return false;
            }

            DeliveryContractDefinition completed = activeContract;
            if (workshop.UsesCareerSaveSystem(companySave))
            {
                if (!workshop.TryCommitContractCompletion(completed.RewardFunds, out error))
                    return false;
            }
            else
            {
                if (!workshop.SaveVehicleStateNow(out string vehicleSaveError))
                {
                    error = "The truck's post-unloading state could not be saved: " + vehicleSaveError;
                    return false;
                }

                if (!companySave.TryCompleteActiveContract(completed.RewardFunds, out error))
                    return false;
            }

            activeContract = null;
            ClearPendingDeliveryProgress();
            UnregisterAllDeliverySessions();
            ContractCompleted?.Invoke(completed);
            return true;
        }

        private void RecordMaterialDischarged(
            string deliverySiteId,
            PayloadMaterialType materialType,
            float volumeCubicMetres)
        {
            if (activeContract == null ||
                !string.Equals(activeContract.DeliverySiteId, deliverySiteId, StringComparison.OrdinalIgnoreCase) ||
                activeContract.RequiredMaterial != materialType ||
                !PayloadMassModel.IsFinite(volumeCubicMetres) ||
                volumeCubicMetres <= 0f)
                return;

            if (hasPendingDeliveryMaterial && pendingDeliveryMaterial != materialType)
                return;

            pendingDeliveryMaterial = materialType;
            hasPendingDeliveryMaterial = true;
            pendingDeliveryVolume += volumeCubicMetres;
            if (!PayloadMassModel.IsFinite(pendingDeliveryVolume))
                pendingDeliveryVolume = 0f;
        }

        private bool FlushPendingDeliveryProgress(out string error)
        {
            error = string.Empty;
            if (pendingDeliveryVolume <= 0f)
                return true;

            if (companySave == null || !companySave.IsInitialized)
            {
                error = "The company career save is unavailable for delivery progress.";
                return false;
            }

            if (deliverySessions.Count != 1)
            {
                error = "A single active delivery truck is required to commit physical discharge progress.";
                return false;
            }

            foreach (KeyValuePair<TruckVehicleController, DeliverySession> pair in deliverySessions)
            {
                if (pair.Key == null)
                {
                    error = "The active delivery truck no longer exists.";
                    return false;
                }

                TruckWorkshopSystem workshop = pair.Key.GetComponent<TruckWorkshopSystem>();
                if (workshop == null)
                {
                    error = "The delivery truck has no workshop persistence component.";
                    return false;
                }

                if (workshop.UsesCareerSaveSystem(companySave))
                {
                    if (!workshop.TryCommitDeliveryProgress(
                        pendingDeliveryMaterial, pendingDeliveryVolume, out error))
                        return false;
                }
                else
                {
                    if (!workshop.SaveVehicleStateNow(out error))
                        return false;

                    if (!companySave.TryRecordActiveContractDelivery(
                        pendingDeliveryMaterial, pendingDeliveryVolume, out error))
                        return false;
                }

                ClearPendingDeliveryProgress();
                return true;
            }

            error = "No active delivery truck is available.";
            return false;
        }

        private void ClearPendingDeliveryProgress()
        {
            pendingDeliveryVolume = 0f;
            pendingDeliveryMaterial = default;
            hasPendingDeliveryMaterial = false;
            deliveryProgressSaveTimer = 0f;
        }

        private void UnregisterAllDeliverySessions()
        {
            if (deliverySessions.Count == 0)
                return;

            var trucks = new List<TruckVehicleController>(deliverySessions.Keys);
            foreach (TruckVehicleController truck in trucks)
                UnregisterTruckAtDeliverySite(truck);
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