using System;
using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Binds the company hub summary to the authoritative career, truck and contract services.
    /// Screen navigation is exposed as events so the scene flow owns panel or scene transitions.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CompanyHubDashboardUI : MonoBehaviour
    {
        [Header("Career services")]
        [SerializeField] private CompanySaveSystem companySave;
        [SerializeField] private TruckGarageSpawnService garageSpawnService;
        [SerializeField] private CompanyContractBoard contractBoard;

        [Header("Company summary")]
        [SerializeField] private Text companyFundsText;
        [SerializeField] private Text activeTruckText;
        [SerializeField] private Text fuelText;
        [SerializeField] private Text wearText;
        [SerializeField] private Text activeContractText;
        [SerializeField] private Text feedbackText;

        [Header("Navigation")]
        [SerializeField] private Button workshopButton;
        [SerializeField] private Button truckCustomizationButton;
        [SerializeField] private Button contractsButton;
        [SerializeField] private Button garageButton;
        [SerializeField] private Button startDrivingButton;
        [SerializeField] private Button refreshButton;

        [SerializeField, Min(0.1f)] private float refreshIntervalSeconds = 0.5f;

        private CompanySaveSystem subscribedSave;
        private TruckGarageSpawnService subscribedGarage;
        private CompanyContractBoard subscribedBoard;
        private float nextRefreshTime;

        public event Action WorkshopRequested;
        public event Action TruckCustomizationRequested;
        public event Action ContractsRequested;
        public event Action GarageRequested;
        public event Action StartDrivingRequested;

        private void Awake()
        {
            BindButtons();
        }

        private void OnEnable()
        {
            nextRefreshTime = 0f;
            ResolveServices();
            BindServiceEvents();
            Refresh();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefreshTime)
                return;

            nextRefreshTime = Time.unscaledTime + Mathf.Max(0.1f, refreshIntervalSeconds);
            ResolveServices();
            BindServiceEvents();
            RefreshSummary();
        }

        private void OnDisable()
        {
            UnbindServiceEvents();
        }

        private void OnDestroy()
        {
            UnbindButtons();
        }

        public void Refresh()
        {
            ResolveServices();
            BindServiceEvents();
            RefreshSummary();
        }

        public void OpenWorkshop()
        {
            if (IsTruckReady())
                WorkshopRequested?.Invoke();
        }

        public void CustomizeTruck()
        {
            if (IsTruckReady())
                TruckCustomizationRequested?.Invoke();
        }

        public void OpenContracts()
        {
            if (companySave != null && companySave.IsInitialized && contractBoard != null)
                ContractsRequested?.Invoke();
        }

        public void OpenGarage()
        {
            if (companySave != null && companySave.IsInitialized && garageSpawnService != null)
                GarageRequested?.Invoke();
        }

        public void StartDriving()
        {
            if (IsTruckReady())
                StartDrivingRequested?.Invoke();
        }

        private void BindButtons()
        {
            if (workshopButton != null) workshopButton.onClick.AddListener(OpenWorkshop);
            if (truckCustomizationButton != null) truckCustomizationButton.onClick.AddListener(CustomizeTruck);
            if (contractsButton != null) contractsButton.onClick.AddListener(OpenContracts);
            if (garageButton != null) garageButton.onClick.AddListener(OpenGarage);
            if (startDrivingButton != null) startDrivingButton.onClick.AddListener(StartDriving);
            if (refreshButton != null) refreshButton.onClick.AddListener(Refresh);
        }

        private void UnbindButtons()
        {
            if (workshopButton != null) workshopButton.onClick.RemoveListener(OpenWorkshop);
            if (truckCustomizationButton != null) truckCustomizationButton.onClick.RemoveListener(CustomizeTruck);
            if (contractsButton != null) contractsButton.onClick.RemoveListener(OpenContracts);
            if (garageButton != null) garageButton.onClick.RemoveListener(OpenGarage);
            if (startDrivingButton != null) startDrivingButton.onClick.RemoveListener(StartDriving);
            if (refreshButton != null) refreshButton.onClick.RemoveListener(Refresh);
        }

        private void ResolveServices()
        {
            if (companySave == null)
                companySave = FindAnyObjectByType<CompanySaveSystem>();
            if (garageSpawnService == null)
                garageSpawnService = FindAnyObjectByType<TruckGarageSpawnService>();
            if (contractBoard == null)
                contractBoard = FindAnyObjectByType<CompanyContractBoard>();
        }

        private void BindServiceEvents()
        {
            if (subscribedSave != companySave)
            {
                if (subscribedSave != null)
                    subscribedSave.FundsTransactionCommitted -= HandleFundsTransactionCommitted;
                subscribedSave = companySave;
                if (subscribedSave != null)
                    subscribedSave.FundsTransactionCommitted += HandleFundsTransactionCommitted;
            }

            if (subscribedGarage != garageSpawnService)
            {
                if (subscribedGarage != null)
                    subscribedGarage.ActiveTruckChanged -= HandleActiveTruckChanged;
                subscribedGarage = garageSpawnService;
                if (subscribedGarage != null)
                    subscribedGarage.ActiveTruckChanged += HandleActiveTruckChanged;
            }

            if (subscribedBoard != contractBoard)
            {
                if (subscribedBoard != null)
                {
                    subscribedBoard.ContractAccepted -= HandleContractChanged;
                    subscribedBoard.ContractCompleted -= HandleContractChanged;
                }
                subscribedBoard = contractBoard;
                if (subscribedBoard != null)
                {
                    subscribedBoard.ContractAccepted += HandleContractChanged;
                    subscribedBoard.ContractCompleted += HandleContractChanged;
                }
            }
        }

        private void UnbindServiceEvents()
        {
            if (subscribedSave != null)
                subscribedSave.FundsTransactionCommitted -= HandleFundsTransactionCommitted;
            if (subscribedGarage != null)
                subscribedGarage.ActiveTruckChanged -= HandleActiveTruckChanged;
            if (subscribedBoard != null)
            {
                subscribedBoard.ContractAccepted -= HandleContractChanged;
                subscribedBoard.ContractCompleted -= HandleContractChanged;
            }

            subscribedSave = null;
            subscribedGarage = null;
            subscribedBoard = null;
        }

        private void RefreshSummary()
        {
            bool careerReady = companySave != null && companySave.IsInitialized;
            if (!careerReady)
            {
                SetText(companyFundsText, "Career is not initialized.");
                SetText(activeTruckText, "No active truck");
                SetText(fuelText, "Fuel system unavailable");
                SetText(wearText, "Powertrain condition unavailable");
                SetText(activeContractText, "No active contract");
                SetText(feedbackText, string.Empty);
                SetNavigationAvailability(false, false);
                return;
            }

            SetText(companyFundsText, "Company funds: {0}", companySave.CompanyFunds.ToString("N0"));

            TruckVehicleController vehicle = garageSpawnService == null
                ? null : garageSpawnService.ActiveVehicle;
            if (vehicle == null)
            {
                SetText(activeTruckText, "No active truck");
                SetText(fuelText, "Fuel system unavailable");
                SetText(wearText, "Powertrain condition unavailable");
            }
            else
            {
                SetText(activeTruckText, "Active truck: {0}", vehicle.name);

                TruckFuelSystem fuelSystem = vehicle.GetComponentInChildren<TruckFuelSystem>(true);
                if (fuelSystem == null || !fuelSystem.IsEnabled)
                    SetText(fuelText, "Fuel system unavailable");
                else
                    SetText(fuelText, "Fuel: {0} / {1} L",
                        fuelSystem.FuelLitres.ToString("0.0"),
                        fuelSystem.TankCapacityLitres.ToString("0.0"));

                TruckPowertrainConditionSystem condition =
                    vehicle.GetComponentInChildren<TruckPowertrainConditionSystem>(true);
                if (condition == null)
                    SetText(wearText, "Powertrain condition unavailable");
                else
                    SetText(wearText, "Engine wear: {0}% | Clutch wear: {1}%",
                        (condition.EngineWear01 * 100f).ToString("0"),
                        (condition.ClutchWear01 * 100f).ToString("0"));
            }

            DeliveryContractDefinition active = contractBoard == null ? null : contractBoard.ActiveContract;
            if (active != null)
            {
                SetText(activeContractText,
                    "Active contract: {0} | {1} | Delivered {2} / {3} m3",
                    active.DisplayName,
                    active.RequiredMaterial.ToString(),
                    companySave.ActiveContractDeliveredVolumeCubicMetres.ToString("0.00"),
                    active.RequiredVolumeCubicMetres.ToString("0.00"));
            }
            else if (contractBoard != null && contractBoard.HasActiveContract)
            {
                SetText(activeContractText, "Active contract is missing from the catalogue.");
            }
            else
            {
                SetText(activeContractText, "No active contract");
            }

            SetText(feedbackText, string.Empty);
            SetNavigationAvailability(true, vehicle != null);
        }

        private bool IsTruckReady()
        {
            return companySave != null && companySave.IsInitialized &&
                   garageSpawnService != null && garageSpawnService.ActiveVehicle != null;
        }

        private void SetNavigationAvailability(bool careerReady, bool truckReady)
        {
            if (workshopButton != null) workshopButton.interactable = careerReady && truckReady;
            if (truckCustomizationButton != null) truckCustomizationButton.interactable = careerReady && truckReady;
            if (contractsButton != null) contractsButton.interactable = careerReady && contractBoard != null;
            if (garageButton != null) garageButton.interactable = careerReady && garageSpawnService != null;
            if (startDrivingButton != null) startDrivingButton.interactable = careerReady && truckReady;
        }

        private void HandleFundsTransactionCommitted(long amount, string category, string description)
        {
            RefreshSummary();
        }

        private void HandleActiveTruckChanged(TruckVehicleController vehicle)
        {
            RefreshSummary();
        }

        private void HandleContractChanged(DeliveryContractDefinition definition)
        {
            RefreshSummary();
        }

        private static void SetText(Text target, string key, params object[] arguments)
        {
            if (target != null)
                PlayerTextLocalization.Set(target, key, arguments);
        }
    }
}
