using System;
using System.Collections;
using HeavyHaulers.UI;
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
        [SerializeField] private GameObject careerSelectionPanel;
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

        public GameObject CareerSelectionPanel => careerSelectionPanel;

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

        public void ShowCareerSelection()
        {
            GameObject active = FindActivePanel();
            EnsureCareerSelectionPanel();
            if (careerSelectionPanel == null)
                return;

            if (active != careerSelectionPanel && active != null)
                previousPanel = active;
            ShowPanel(careerSelectionPanel);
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
            GameObject active = FindActivePanel();
            if (active != drivingHudPanel)
                previousPanel = active;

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

        private void EnsureCareerSelectionPanel()
        {
            if (careerSelectionPanel != null)
            {
                RegisterManagedPanel(careerSelectionPanel);
                return;
            }

            // Standalone Canvas root (like the other screen prefabs): parenting under
            // mainMenuPanel would hide the selection when ShowPanel deactivates the menu.
            GameObject panel = new GameObject("CareerSelectionScreen",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(CanvasRenderer), typeof(Image));
            Canvas canvas = panel.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            CanvasScaler scaler = panel.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image backdrop = panel.GetComponent<Image>();
            backdrop.color = new Color(0.035f, 0.045f, 0.055f, 0.96f);
            backdrop.raycastTarget = true;

            Text title = CreateSelectionText(rect, "CareerSelectionTitle", "Drive or manage your company",
                new Vector2(0f, 240f), new Vector2(1000f, 72f), 40);
            title.fontStyle = FontStyle.Bold;

            CreateSelectionButton(rect, "DriveNowButton", "Drive Now",
                new Vector2(0f, 110f), StartDriving);
            CreateSelectionButton(rect, "CompanyButton", "Company",
                new Vector2(0f, 0f), ShowHub);
            CreateSelectionButton(rect, "SelectionContractsButton", "Contracts",
                new Vector2(0f, -110f), ShowContracts);
            CreateSelectionButton(rect, "SelectionBackButton", "Back",
                new Vector2(0f, -220f), ReturnToPreviousPanel);

            careerSelectionPanel = panel;
            RegisterManagedPanel(panel);
        }

        private void CreateSelectionButton(Transform parent, string name, string key,
            Vector2 anchoredPosition, UnityEngine.Events.UnityAction onClick)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = new Vector2(520f, 78f);

            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.22f, 0.20f, 0.17f, 0.96f);
            image.raycastTarget = true;
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);

            CreateSelectionText(rect, "Label", key, Vector2.zero, new Vector2(500f, 64f), 30);
        }

        private static Text CreateSelectionText(Transform parent, string name, string key,
            Vector2 anchoredPosition, Vector2 size, int fontSize)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Text));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            Text text = textObject.GetComponent<Text>();
            text.font = UiFontLibrary.ArabicCapableFont;
            if (text.font == null)
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.96f, 0.96f, 0.93f, 1f);
            text.raycastTarget = false;
            PlayerTextLocalization.Set(text, key);
            return text;
        }

        private void RegisterManagedPanel(GameObject panel)
        {
            if (panel == null || managedPanels == null)
                return;

            for (int i = 0; i < managedPanels.Length; i++)
                if (managedPanels[i] == panel)
                    return;

            var updated = new GameObject[managedPanels.Length + 1];
            Array.Copy(managedPanels, updated, managedPanels.Length);
            updated[updated.Length - 1] = panel;
            managedPanels = updated;
        }

        public void ConfigureDrivingHud(GameObject hudPanel)
        {
            drivingHudPanel = hudPanel;
            RegisterManagedPanel(hudPanel);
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
