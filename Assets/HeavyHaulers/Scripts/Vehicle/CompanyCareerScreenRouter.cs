using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Connects menu, hub and gameplay screen events to their configured panels.
    /// Panels are expected to be siblings under the same active Canvas root.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CompanyCareerScreenRouter : MonoBehaviour
    {
        [Header("Screen controllers")]
        [SerializeField] private CompanyMainMenuController mainMenu;
        [SerializeField] private CompanyHubDashboardUI hubDashboard;
        [SerializeField] private CompanyContractBoardUI contractBoardUI;

        [Header("Panels")]
        [SerializeField] private GameObject initialPanel;
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject hubPanel;
        [SerializeField] private GameObject workshopPanel;
        [SerializeField] private GameObject truckCustomizationPanel;
        [SerializeField] private GameObject contractsPanel;
        [SerializeField] private GameObject garagePanel;
        [SerializeField] private GameObject loadingPanel;
        [SerializeField] private GameObject deliveryPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject[] managedPanels;

        [Header("Navigation")]
        [SerializeField] private Button settingsBackButton;
        [SerializeField] private Button[] backToHubButtons;
        [SerializeField] private string drivingSceneName = "Driving";
        [SerializeField] private Text feedbackText;

        private GameObject previousPanel;

        private void OnEnable()
        {
            BindButtons();

            if (mainMenu != null)
                mainMenu.SettingsRequested += ShowSettings;

            if (hubDashboard != null)
            {
                hubDashboard.WorkshopRequested += ShowWorkshop;
                hubDashboard.TruckCustomizationRequested += ShowTruckCustomization;
                hubDashboard.ContractsRequested += ShowContracts;
                hubDashboard.GarageRequested += ShowGarage;
                hubDashboard.StartDrivingRequested += StartDriving;
            }

            if (contractBoardUI != null)
            {
                contractBoardUI.NextContractRequested += ShowContracts;
                contractBoardUI.ReturnToHubRequested += ShowHub;
                contractBoardUI.DeliveryReceiptShown += ShowDelivery;
            }

            if (initialPanel != null)
                ShowPanel(initialPanel);
        }

        private void OnDisable()
        {
            UnbindButtons();

            if (mainMenu != null)
                mainMenu.SettingsRequested -= ShowSettings;

            if (hubDashboard != null)
            {
                hubDashboard.WorkshopRequested -= ShowWorkshop;
                hubDashboard.TruckCustomizationRequested -= ShowTruckCustomization;
                hubDashboard.ContractsRequested -= ShowContracts;
                hubDashboard.GarageRequested -= ShowGarage;
                hubDashboard.StartDrivingRequested -= StartDriving;
            }

            if (contractBoardUI != null)
            {
                contractBoardUI.NextContractRequested -= ShowContracts;
                contractBoardUI.ReturnToHubRequested -= ShowHub;
                contractBoardUI.DeliveryReceiptShown -= ShowDelivery;
            }
        }

        public void ShowMainMenu()
        {
            ShowPanel(mainMenuPanel);
        }

        public void ShowHub()
        {
            previousPanel = null;
            ShowPanel(hubPanel);
        }

        public void ShowWorkshop()
        {
            ShowPanel(workshopPanel);
        }

        public void ShowTruckCustomization()
        {
            ShowPanel(truckCustomizationPanel);
        }

        public void ShowContracts()
        {
            ShowPanel(contractsPanel);
        }

        public void ShowGarage()
        {
            ShowPanel(garagePanel);
        }

        public void ShowLoading()
        {
            previousPanel = FindActivePanel();
            ShowPanel(loadingPanel);
        }

        public void ShowDelivery()
        {
            previousPanel = FindActivePanel();
            ShowPanel(deliveryPanel);
        }

        public void ShowSettings()
        {
            previousPanel = FindActivePanel();
            ShowPanel(settingsPanel);
        }

        public void ReturnToPreviousPanel()
        {
            GameObject target = previousPanel != null ? previousPanel : initialPanel;
            previousPanel = null;
            ShowPanel(target);
        }

        public void StartDriving()
        {
            if (string.IsNullOrWhiteSpace(drivingSceneName) ||
                !Application.CanStreamedLevelBeLoaded(drivingSceneName))
            {
                SetText(feedbackText, "Driving scene is not in Build Settings.");
                return;
            }

            SceneManager.LoadScene(drivingSceneName);
        }

        private void ShowPanel(GameObject target)
        {
            if (target == null)
            {
                SetText(feedbackText, "Requested screen is not configured.");
                return;
            }

            if (managedPanels != null)
            {
                foreach (GameObject panel in managedPanels)
                {
                    if (panel != null)
                        panel.SetActive(panel == target);
                }
            }

            target.SetActive(true);
            SetText(feedbackText, string.Empty);
        }

        private GameObject FindActivePanel()
        {
            if (managedPanels == null)
                return null;

            foreach (GameObject panel in managedPanels)
            {
                if (panel != null && panel.activeSelf)
                    return panel;
            }

            return null;
        }

        private void BindButtons()
        {
            if (settingsBackButton != null)
                settingsBackButton.onClick.AddListener(ReturnToPreviousPanel);

            if (backToHubButtons == null)
                return;

            foreach (Button button in backToHubButtons)
            {
                if (button != null)
                    button.onClick.AddListener(ShowHub);
            }
        }

        private void UnbindButtons()
        {
            if (settingsBackButton != null)
                settingsBackButton.onClick.RemoveListener(ReturnToPreviousPanel);

            if (backToHubButtons == null)
                return;

            foreach (Button button in backToHubButtons)
            {
                if (button != null)
                    button.onClick.RemoveListener(ShowHub);
            }
        }

        private static void SetText(Text target, string key)
        {
            if (target != null)
                PlayerTextLocalization.Set(target, key);
        }
    }
}
