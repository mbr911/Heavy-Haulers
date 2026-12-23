using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [DisallowMultipleComponent]
    public sealed class CompanyContractBoard : MonoBehaviour
    {
        private const string SandLoadingSiteId = "atbara-quarry-west-01";
        private const string SandLoadingStationName = "Atbara Sand Supplier";
        private const float LoadedCargoEpsilon = 0.001f;

        private sealed class DeliverySession
        {
            public string SiteId;
            public TruckDumpBodyController DumpBody;
            public Action<PayloadMaterialType, float> DischargeHandler;
            public bool PendingUnregister;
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
        private bool flushingPendingDeliveryProgress;
        private bool completionRetryRequired;
        private TruckVehicleController failedCompletionTruck;
        private string failedCompletionSiteId;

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

        // Active-contract exclusivity helpers. They only filter which site may show/use an
        // interaction; the contract and delivery rules below remain unchanged.
        public bool IsTruckCarryingActiveContractMaterial(TruckVehicleController truck)
        {
            DeliveryContractDefinition contract = ActiveContract;
            if (contract == null || truck == null)
                return false;

            PayloadMassModel payload = truck.CurrentPayload;
            return payload != null && payload.hasMaterialType &&
                   payload.materialType == contract.RequiredMaterial &&
                   payload.volumeCubicMetres > LoadedCargoEpsilon;
        }

        public bool IsDeliverySiteForActiveContract(string deliverySiteId)
        {
            DeliveryContractDefinition contract = ActiveContract;
            return contract != null && !string.IsNullOrWhiteSpace(deliverySiteId) &&
                   string.Equals(contract.DeliverySiteId, deliverySiteId.Trim(),
                       StringComparison.OrdinalIgnoreCase);
        }

        public bool IsLoadingStationForActiveContractMaterial(MaterialLoadingStation station)
        {
            DeliveryContractDefinition contract = ActiveContract;
            if (contract == null)
                return true;
            if (station == null || station.Material == null ||
                station.Material.MaterialType != contract.RequiredMaterial)
                return false;

            // Contracts do not carry a supplier-site field. Sand has one authoritative quarry;
            // other materials keep the existing any-compatible-supplier behaviour.
            if (contract.RequiredMaterial != PayloadMaterialType.Sand)
                return true;

            var identity = station.WorkSiteIdentity;
            return (identity != null && string.Equals(identity.SiteId, SandLoadingSiteId,
                       StringComparison.OrdinalIgnoreCase)) ||
                   string.Equals(station.name, SandLoadingStationName,
                       StringComparison.OrdinalIgnoreCase);
        }

        public bool IsLoadingStationForActiveContract(
            MaterialLoadingStation station, TruckVehicleController truck, out string reason)
        {
            reason = string.Empty;
            if (ActiveContract == null)
                return true;

            if (!IsLoadingStationForActiveContractMaterial(station))
            {
                reason = "This site is not part of the active contract.";
                return false;
            }

            if (IsTruckCarryingActiveContractMaterial(truck))
            {
                reason = "Finish current contract first at its delivery site.";
                return false;
            }

            return true;
        }

        public void ResetForNewCareer()
        {
            // The old save is archived before this method is called, so its committed state is already preserved.
            UnregisterAllDeliverySessions();
            RemoveOrphanedDeliverySessions();
            deliverySessions.Clear();
            activeContract = null;
            deliveryProgressSaveTimer = 0f;
            pendingDeliveryVolume = 0f;
            hasPendingDeliveryMaterial = false;
            flushingPendingDeliveryProgress = false;
            completionRetryRequired = false;
            failedCompletionTruck = null;
            failedCompletionSiteId = null;
        }

        public void ConfigureCareerSaveSystem(CompanySaveSystem saveSystem)
        {
            if (ReferenceEquals(companySave, saveSystem))
                return;

            if (pendingDeliveryVolume > 0f && !FlushPendingDeliveryProgress(out string pendingError))
            {
                Debug.LogError("[Contracts] Career save reassignment was rejected because pending delivery progress could not be committed: " + pendingError, this);
                return;
            }

            RemoveOrphanedDeliverySessions();
            UnregisterAllDeliverySessions();
            completionRetryRequired = false;
            failedCompletionTruck = null;
            failedCompletionSiteId = null;

            if (companySave != null)
                companySave.BeforeSaveRequested -= FlushPendingDeliveryBeforeSave;

            companySave = saveSystem;
            activeContract = null;
            SubscribeBeforeSave();
        }

        public event Action<DeliveryContractDefinition> ContractAccepted;
        public event Action<DeliveryContractDefinition> ContractCompleted;
        public event Action<DeliveryContractDefinition, float, long> DeliveryReceiptCommitted;
        public event Action<string> DeliveryCompletionFailed;

        private void OnEnable()
        {
            SubscribeBeforeSave();
        }

        private void OnDestroy()
        {
            if (companySave != null)
                companySave.BeforeSaveRequested -= FlushPendingDeliveryBeforeSave;
        }

        private void SubscribeBeforeSave()
        {
            if (companySave == null)
                return;

            companySave.BeforeSaveRequested -= FlushPendingDeliveryBeforeSave;
            companySave.BeforeSaveRequested += FlushPendingDeliveryBeforeSave;
        }

        private bool FlushPendingDeliveryBeforeSave()
        {
            if (FlushPendingDeliveryProgress(out string error))
            {
                FinalizePendingUnregisters();
                return true;
            }

            if (!string.IsNullOrEmpty(error))
                Debug.LogError("[Contracts] A career save was blocked because pending delivery progress could not be committed: " + error, this);
            return false;
        }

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
            if (pendingDeliveryVolume > 0f)
            {
                deliveryProgressSaveTimer += Time.unscaledDeltaTime;
                if (deliveryProgressSaveTimer >= deliveryProgressSaveIntervalSeconds)
                {
                    deliveryProgressSaveTimer = 0f;
                    if (FlushPendingDeliveryProgress(out _))
                        FinalizePendingUnregisters();
                }
            }
            else
            {
                FinalizePendingUnregisters();
            }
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
            if (FlushPendingDeliveryProgress(out string error))
            {
                UnregisterAllDeliverySessions();
                return;
            }

            MarkAllSessionsPendingUnregister();
            if (!string.IsNullOrEmpty(error))
                Debug.LogError("[Contracts] Delivery progress remains pending; delivery sessions were retained for retry: " + error, this);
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
                error = "Finish current contract first (complete or cancel the active contract).";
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
            {
                // Cancellation is still available when the saved contract's catalog is missing or invalid.
                if (companySave == null || !companySave.IsInitialized ||
                    string.IsNullOrWhiteSpace(companySave.ActiveContractId))
                    return false;

                if (!companySave.TryCancelActiveContract(out error))
                    return false;

                activeContract = null;
                completionRetryRequired = false;
                failedCompletionTruck = null;
                failedCompletionSiteId = null;
                ClearPendingDeliveryProgress();
                UnregisterAllDeliverySessions();
                return true;
            }

            if (activeContract == null || companySave == null)
            {
                error = "There is no active contract to cancel.";
                return false;
            }

            if (!companySave.TryCancelActiveContract(out error))
                return false;

            activeContract = null;
            completionRetryRequired = false;
            failedCompletionTruck = null;
            failedCompletionSiteId = null;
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

            // A failed reward save must not permanently lock the contract if its truck was destroyed.
            RemoveOrphanedDeliverySessions();
            if (completionRetryRequired && failedCompletionTruck == null)
            {
                completionRetryRequired = false;
                failedCompletionTruck = null;
                failedCompletionSiteId = null;
            }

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

            TruckWorkshopSystem workshop = truck.GetComponent<TruckWorkshopSystem>();
            if (workshop == null || !workshop.UsesCareerSaveSystem(companySave))
            {
                error = "The delivery truck must use the same company career save so cargo and delivery progress commit atomically.";
                return false;
            }

            if (deliverySessions.TryGetValue(truck, out DeliverySession existing))
            {
                if (!existing.PendingUnregister && existing.DumpBody == dumpBody &&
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

            session.PendingUnregister = true;
            DetachDischargeHandler(session);

            if (pendingDeliveryVolume <= 0f)
            {
                FinalizePendingUnregisters();
                return;
            }

            if (FlushPendingDeliveryProgress(out string error))
            {
                FinalizePendingUnregisters();
                return;
            }

            if (!string.IsNullOrEmpty(error))
                Debug.LogError("[Contracts] Delivery session retained because pending progress could not be saved: " + error, this);
        }

        public bool TryCompleteDelivery(TruckVehicleController truck, string deliverySiteId, out string error)
        {
            error = string.Empty;
            if (completionRetryRequired)
            {
                error = "Delivery completion is waiting for a manual retry.";
                return false;
            }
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
            if (dumpBody == null || !dumpBody.IsLowered ||
                workshop == null || !workshop.UsesCareerSaveSystem(companySave))
            {
                error = "Lower the dump body and use the same company career save for atomic cargo and contract completion.";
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
            float deliveredVolume = companySave.ActiveContractDeliveredVolumeCubicMetres;
            if (!workshop.TryCommitContractCompletion(
                completed.RewardFunds, completed.DeliverySiteId, completed.RequiredMaterial, deliveredVolume, out error))
            {
                completionRetryRequired = true;
                failedCompletionTruck = truck;
                failedCompletionSiteId = deliverySiteId;
                DeliveryCompletionFailed?.Invoke(error);
                return false;
            }

            long balanceAfterCommit = companySave.CompanyFunds;
            activeContract = null;
            completionRetryRequired = false;
            failedCompletionTruck = null;
            failedCompletionSiteId = null;
            ClearPendingDeliveryProgress();
            UnregisterAllDeliverySessions();
            ContractCompleted?.Invoke(completed);
            DeliveryReceiptCommitted?.Invoke(completed, deliveredVolume, balanceAfterCommit);
            return true;
        }

        public bool RetryLastDeliveryCompletion(out string error)
        {
            if (!completionRetryRequired || failedCompletionTruck == null ||
                string.IsNullOrWhiteSpace(failedCompletionSiteId))
            {
                error = "There is no failed delivery completion to retry.";
                return false;
            }

            TruckVehicleController truck = failedCompletionTruck;
            string siteId = failedCompletionSiteId;
            completionRetryRequired = false;
            if (TryCompleteDelivery(truck, siteId, out error))
                return true;

            if (!completionRetryRequired)
            {
                completionRetryRequired = true;
                failedCompletionTruck = truck;
                failedCompletionSiteId = siteId;
                DeliveryCompletionFailed?.Invoke(error);
            }
            return false;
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
            if (flushingPendingDeliveryProgress || pendingDeliveryVolume <= 0f)
                return true;

            flushingPendingDeliveryProgress = true;
            try
            {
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
                        // The truck may have been destroyed after its final flush was blocked.
                        // Commit the recorded delivery directly so orphaned progress cannot remain pending forever.
                        DeliverySession orphanedSession = pair.Value;
                        DetachDischargeHandler(orphanedSession);
                        if (!companySave.TryRecordActiveContractDelivery(
                            pendingDeliveryMaterial, pendingDeliveryVolume, out error))
                            return false;

                        deliverySessions.Remove(pair.Key);
                        ClearPendingDeliveryProgress();
                        return true;
                    }

                    TruckWorkshopSystem workshop = pair.Key.GetComponent<TruckWorkshopSystem>();
                    if (workshop == null)
                    {
                        error = "The delivery truck has no workshop persistence component.";
                        return false;
                    }

                    if (!workshop.UsesCareerSaveSystem(companySave))
                    {
                        error = "The delivery truck is not connected to the active company career save.";
                        return false;
                    }

                    if (!workshop.TryCommitDeliveryProgress(
                        pendingDeliveryMaterial, pendingDeliveryVolume, out error))
                        return false;

                    ClearPendingDeliveryProgress();
                    return true;
                }

                error = "No active delivery truck is available.";
                return false;
            }
            finally
            {
                flushingPendingDeliveryProgress = false;
            }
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

        private void MarkAllSessionsPendingUnregister()
        {
            foreach (DeliverySession session in deliverySessions.Values)
            {
                session.PendingUnregister = true;
                DetachDischargeHandler(session);
            }
        }

        private static void DetachDischargeHandler(DeliverySession session)
        {
            if (session == null || session.DumpBody == null || session.DischargeHandler == null)
                return;

            session.DumpBody.MaterialDischarged -= session.DischargeHandler;
            session.DischargeHandler = null;
        }

        public bool TryFlushPendingDeliveryForTruck(TruckVehicleController truck, out string error)
        {
            error = string.Empty;
            if (pendingDeliveryVolume <= 0f)
            {
                if (truck == null)
                    RemoveOrphanedDeliverySessions();
                return true;
            }

            if (truck == null)
            {
                bool hasOrphanedSession = false;
                foreach (KeyValuePair<TruckVehicleController, DeliverySession> pair in deliverySessions)
                {
                    if (pair.Key == null)
                    {
                        hasOrphanedSession = true;
                        break;
                    }
                }

                if (!hasOrphanedSession)
                    return true;
            }
            else if (!deliverySessions.ContainsKey(truck))
            {
                return true;
            }

            if (!FlushPendingDeliveryProgress(out error))
                return false;

            FinalizePendingUnregisters();
            return true;
        }

        private void RemoveOrphanedDeliverySessions()
        {
            var orphanedTrucks = new List<TruckVehicleController>();
            foreach (KeyValuePair<TruckVehicleController, DeliverySession> pair in deliverySessions)
            {
                if (pair.Key != null)
                    continue;

                DetachDischargeHandler(pair.Value);
                orphanedTrucks.Add(pair.Key);
            }

            foreach (TruckVehicleController orphanedTruck in orphanedTrucks)
                deliverySessions.Remove(orphanedTruck);
        }

        private void FinalizePendingUnregisters()
        {
            if (pendingDeliveryVolume > 0f || deliverySessions.Count == 0)
                return;

            var trucksToRemove = new List<TruckVehicleController>();
            foreach (KeyValuePair<TruckVehicleController, DeliverySession> pair in deliverySessions)
            {
                if (pair.Value.PendingUnregister)
                    trucksToRemove.Add(pair.Key);
            }

            foreach (TruckVehicleController truck in trucksToRemove)
                deliverySessions.Remove(truck);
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