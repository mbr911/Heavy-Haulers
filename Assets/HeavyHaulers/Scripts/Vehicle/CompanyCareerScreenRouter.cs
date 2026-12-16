using System;
using System.Collections;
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
        [SerializeField] private GameObject drivingHudPanel;
        [SerializeField] private GameObject worldLoadingPanel;
        [SerializeField] private Image worldLoadingBar;
        [SerializeField] private Text worldLoadingPercentText;
        [SerializeField] private GameObject[] managedPanels;

        [Header("Navigation")]
        [SerializeField] private Button settingsBackButton;
        [SerializeField] private Button[] backToHubButtons;
        [SerializeField] private string drivingSceneName = "Driving";
        [SerializeField] private Text feedbackText;

        private GameObject previousPanel;

        public bool IsDrivingHudVisible => drivingHudPanel != null && drivingHudPanel.activeSelf;

        private void OnEnable()
        {
            RefreshBindings();
        }

        private void OnDisable()
        {
            UnbindAll();
        }

        public void RefreshBindings()
        {
            UnbindAll();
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
                contractBoardUI.ReturnToHubRequested += ReturnToPreviousPanel;
                contractBoardUI.DeliveryReceiptShown += ShowDelivery;
            }

            if (initialPanel != null)
                ShowPanel(initialPanel);
        }

        private void UnbindAll()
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
                contractBoardUI.ReturnToHubRequested -= ReturnToPreviousPanel;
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
            if (workshopPanel != null)
            {
                if (FindActivePanel() != workshopPanel)
                    previousPanel = FindActivePanel();
                ShowPanel(workshopPanel);
            }
            else
                SetText(feedbackText, "Park the truck in the marked Atbara workshop bay to open parts and upgrades.");
        }

        public void ShowTruckCustomization()
        {
            if (truckCustomizationPanel != null)
            {
                if (FindActivePanel() != truckCustomizationPanel)
                    previousPanel = FindActivePanel();
                ShowPanel(truckCustomizationPanel);
            }
            else
                SetText(feedbackText, "Detailed truck customization is deferred. Available part upgrades are in the physical workshop.");
        }

        public void ShowContracts()
        {
            if (FindActivePanel() != contractsPanel)
                previousPanel = FindActivePanel();
            ShowPanel(contractsPanel);
        }

        public void ShowGarage()
        {
            if (garagePanel != null && FindActivePanel() != garagePanel)
                previousPanel = FindActivePanel();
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
            // The first release keeps the Atbara world and career UI in one scene,
            // so entering driving is instant UI navigation with no loading screen.
            if (drivingHudPanel != null)
            {
                ShowPanel(drivingHudPanel);
                return;
            }

            // A real scene load happens only on this future path; show loading there.
            if (worldLoadingPanel != null)
                ShowPanel(worldLoadingPanel);
            StartCoroutine(LoadDrivingSceneRoutine());
        }

        private IEnumerator LoadDrivingSceneRoutine()
        {
            yield return null;
            if (string.IsNullOrWhiteSpace(drivingSceneName) ||
                !Application.CanStreamedLevelBeLoaded(drivingSceneName))
            {
                SetText(feedbackText, "Driving scene is not in Build Settings.");
                ShowPanel(initialPanel != null ? initialPanel : mainMenuPanel);
                yield break;
            }

            AsyncOperation operation = SceneManager.LoadSceneAsync(drivingSceneName);
            while (!operation.isDone)
            {
                float progress = Mathf.Clamp01(operation.progress / 0.9f);
                if (worldLoadingBar != null)
                    worldLoadingBar.fillAmount = progress;
                if (worldLoadingPercentText != null)
                    PlayerTextLocalization.SetDirect(worldLoadingPercentText,
                        Mathf.RoundToInt(progress * 100f) + "%");
                yield return null;
            }
            if (worldLoadingBar != null)
                worldLoadingBar.fillAmount = 1f;
            if (worldLoadingPercentText != null)
                PlayerTextLocalization.SetDirect(worldLoadingPercentText, "100%");
        }

        public void ConfigureDrivingHud(GameObject hudPanel)
        {
            drivingHudPanel = hudPanel;
            if (hudPanel == null || managedPanels == null)
                return;

            for (int i = 0; i < managedPanels.Length; i++)
                if (managedPanels[i] == hudPanel)
                    return;

            var updated = new GameObject[managedPanels.Length + 1];
            System.Array.Copy(managedPanels, updated, managedPanels.Length);
            updated[updated.Length - 1] = hudPanel;
            managedPanels = updated;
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
