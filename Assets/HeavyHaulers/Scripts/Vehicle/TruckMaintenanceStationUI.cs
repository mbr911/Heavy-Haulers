using System;
using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Lets the driver select priced engine and clutch wear repairs at a maintenance bay.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckMaintenanceStationUI : MonoBehaviour
    {
        [SerializeField] private TruckMaintenanceStation maintenanceStation;
        [SerializeField] private TruckVehicleController activeTruck;
        [SerializeField] private Toggle repairEngineToggle;
        [SerializeField] private Toggle repairClutchToggle;
        [SerializeField] private Button serviceButton;
        [SerializeField] private Text engineWearText;
        [SerializeField] private Text clutchWearText;
        [SerializeField] private Text estimatedCostText;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Text maintenanceHistoryText;

        private void OnEnable()
        {
            if (repairEngineToggle != null)
                repairEngineToggle.onValueChanged.AddListener(HandleSelectionChanged);
            if (repairClutchToggle != null)
                repairClutchToggle.onValueChanged.AddListener(HandleSelectionChanged);
            if (serviceButton != null)
                serviceButton.onClick.AddListener(ServiceSelectedSystems);
            Refresh();
        }

        private void OnDisable()
        {
            if (repairEngineToggle != null)
                repairEngineToggle.onValueChanged.RemoveListener(HandleSelectionChanged);
            if (repairClutchToggle != null)
                repairClutchToggle.onValueChanged.RemoveListener(HandleSelectionChanged);
            if (serviceButton != null)
                serviceButton.onClick.RemoveListener(ServiceSelectedSystems);
        }

        public void Configure(TruckMaintenanceStation station, TruckVehicleController truck)
        {
            maintenanceStation = station;
            activeTruck = truck;
            Refresh();
        }

        public void ConfigureTruck(TruckVehicleController truck)
        {
            activeTruck = truck;
            Refresh();
        }

        public void Refresh()
        {
            TruckPowertrainConditionSystem condition = activeTruck == null
                ? null : activeTruck.GetComponent<TruckPowertrainConditionSystem>();
            if (maintenanceStation == null || condition == null)
            {
                SetText(engineWearText, "Engine wear: unavailable");
                SetText(clutchWearText, "Clutch wear: unavailable");
                SetText(estimatedCostText, "Service pricing / vehicle condition unavailable.");
                SetButtonEnabled(false);
                SetToggleEnabled(repairEngineToggle, false);
                SetToggleEnabled(repairClutchToggle, false);
                if (repairEngineToggle != null) repairEngineToggle.SetIsOnWithoutNotify(false);
                if (repairClutchToggle != null) repairClutchToggle.SetIsOnWithoutNotify(false);
                return;
            }

            float engineWear = Mathf.Clamp01(condition.EngineWear01);
            float clutchWear = Mathf.Clamp01(condition.ClutchWear01);
            RefreshMaintenanceHistory();
            SetText(engineWearText, "Engine wear: " + (engineWear * 100f).ToString("0.0") + "%");
            SetText(clutchWearText, "Clutch wear: " + (clutchWear * 100f).ToString("0.0") + "%");

            bool engineAvailable = engineWear > 0.0001f &&
                maintenanceStation.EngineRepairCostPerFullWearFundUnits > 0L;
            bool clutchAvailable = clutchWear > 0.0001f &&
                maintenanceStation.ClutchRepairCostPerFullWearFundUnits > 0L;
            SetToggleEnabled(repairEngineToggle, engineAvailable);
            SetToggleEnabled(repairClutchToggle, clutchAvailable);

            bool repairEngine = repairEngineToggle != null && repairEngineToggle.isOn && engineAvailable;
            bool repairClutch = repairClutchToggle != null && repairClutchToggle.isOn && clutchAvailable;
            if (repairEngineToggle != null && !engineAvailable)
                repairEngineToggle.SetIsOnWithoutNotify(false);
            if (repairClutchToggle != null && !clutchAvailable)
                repairClutchToggle.SetIsOnWithoutNotify(false);

            decimal estimated = 0m;
            if (repairEngine)
                estimated += (decimal)engineWear * maintenanceStation.EngineRepairCostPerFullWearFundUnits;
            if (repairClutch)
                estimated += (decimal)clutchWear * maintenanceStation.ClutchRepairCostPerFullWearFundUnits;

            estimated = decimal.Ceiling(estimated);
            bool validCost = estimated > 0m && estimated <= long.MaxValue;
            SetText(estimatedCostText, validCost
                ? "Estimated cost: " + ((long)estimated).ToString("N0") + " SDG"
                : "Select a worn system with configured pricing.");
            SetButtonEnabled((repairEngine || repairClutch) && validCost);
        }

        public void ServiceSelectedSystems()
        {
            if (maintenanceStation == null || activeTruck == null)
                return;

            bool repairEngine = repairEngineToggle != null && repairEngineToggle.isOn;
            bool repairClutch = repairClutchToggle != null && repairClutchToggle.isOn;
            if (maintenanceStation.TryServicePowertrain(
                activeTruck, repairEngine, repairClutch,
                out long totalCost, out string error))
            {
                SetText(feedbackText, "Service completed. Cost: " + totalCost.ToString("N0") + " SDG");
            }
            else
            {
                SetText(feedbackText, error);
            }

            Refresh();
        }

        private void RefreshMaintenanceHistory()
        {
            CompanySaveSystem save = maintenanceStation == null ? null : maintenanceStation.CompanySave;
            TruckInstanceIdentity identity = activeTruck == null ? null : activeTruck.GetComponent<TruckInstanceIdentity>();
            string ownershipId = identity != null && !identity.IsRuntimeOnlyIdentity &&
                !string.IsNullOrWhiteSpace(identity.PersistentId)
                ? identity.PersistentId
                : save == null ? string.Empty : save.ActiveTruckOwnershipId;
            if (save == null || !save.IsInitialized || string.IsNullOrWhiteSpace(ownershipId))
            {
                SetText(maintenanceHistoryText, "Maintenance history is unavailable for this truck.");
                return;
            }

            var history = new System.Text.StringBuilder();
            int shown = 0;
            for (int i = save.TruckMaintenanceRecords.Count - 1; i >= 0 && shown < 8; i--)
            {
                TruckMaintenanceRecordSaveData record = save.TruckMaintenanceRecords[i];
                if (record == null || !string.Equals(record.ownershipId, ownershipId,
                    StringComparison.OrdinalIgnoreCase))
                    continue;

                string date = DateTimeOffset.FromUnixTimeSeconds(record.servicedAtUnixSeconds)
                    .ToLocalTime().ToString("yyyy-MM-dd HH:mm");
                string systems = record.repairedEngine && record.repairedClutch ? "Engine + clutch" :
                    record.repairedEngine ? "Engine" : "Clutch";
                history.Append(date).Append(" | ").Append(systems)
                    .Append(" | Before: E ").Append((record.engineWearBefore01 * 100f).ToString("0.0"))
                    .Append("% / C ").Append((record.clutchWearBefore01 * 100f).ToString("0.0"))
                    .Append("% | ").Append(record.costFundUnits.ToString("N0")).Append(" SDG")
                    .AppendLine();
                shown++;
            }

            SetText(maintenanceHistoryText, shown == 0 ? "No maintenance records for this truck yet." : history.ToString());
        }

        private void HandleSelectionChanged(bool selected)
        {
            Refresh();
        }

        private void SetButtonEnabled(bool enabled)
        {
            if (serviceButton != null)
                serviceButton.interactable = enabled;
        }

        private static void SetToggleEnabled(Toggle toggle, bool enabled)
        {
            if (toggle != null)
                toggle.interactable = enabled;
        }

        private static void SetText(Text target, string value)
        {
            if (target != null)
                PlayerTextLocalization.Set(target, value);
        }
    }
}