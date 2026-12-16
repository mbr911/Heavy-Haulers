using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Owns the in-drive pause overlay, saves before leaving, and freezes simulation time.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DrivingPauseMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Text pauseTitleText;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button layoutButton;
        [SerializeField] private Button contractDetailsButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button hubButton;
        [SerializeField] private Button exitButton;
        [SerializeField] private Text saveStatusText;
        [SerializeField] private CompanyCareerScreenRouter screenRouter;
        [SerializeField] private HudLayoutEditorUI layoutEditor;
        [SerializeField] private SettingsScreenUI settingsUI;

        private void OnEnable()
        {
            PlayerTextLocalization.LanguageChanged += RefreshLabels;
            RefreshLabels();
        }

        private void OnDisable()
        {
            PlayerTextLocalization.LanguageChanged -= RefreshLabels;
        }

        private void Awake()
        {
            if (pausePanel != null)
                pausePanel.SetActive(false);
            if (layoutEditor == null)
                layoutEditor = FindFirstObjectByType<HudLayoutEditorUI>(FindObjectsInactive.Include);
            if (settingsUI == null)
                settingsUI = FindFirstObjectByType<SettingsScreenUI>(FindObjectsInactive.Include);

            Bind(pauseButton, Pause);
            Bind(resumeButton, Resume);
            Bind(settingsButton, OpenSettings);
            Bind(layoutButton, OpenLayoutEditor);
            Bind(contractDetailsButton, OpenContractDetails);
            Bind(hubButton, ReturnToHub);
            Bind(mainMenuButton, ReturnToMainMenu);
            Bind(exitButton, ExitGame);
        }

        private void OnDestroy()
        {
            Unbind(pauseButton, Pause);
            Unbind(resumeButton, Resume);
            Unbind(settingsButton, OpenSettings);
            Unbind(layoutButton, OpenLayoutEditor);
            Unbind(contractDetailsButton, OpenContractDetails);
            Unbind(hubButton, ReturnToHub);
            Unbind(mainMenuButton, ReturnToMainMenu);
            Unbind(exitButton, ExitGame);
            Time.timeScale = 1f;
        }

        public void Pause()
        {
            if (layoutEditor != null)
                layoutEditor.SetEditMode(false);
            SaveCareer();
            Time.timeScale = 0f;
            if (pausePanel != null)
                pausePanel.SetActive(true);
        }

        private bool SaveCareer()
        {
            TruckGarageSpawnService garage = FindFirstObjectByType<TruckGarageSpawnService>();
            string error = string.Empty;
            bool saved = garage != null && garage.SaveCareerStateNow(out error);
            SetSaveStatus(saved ? "Progress saved." :
                garage == null ? "Career save service is unavailable." : "Save failed: " + error);
            return saved;
        }

        private void RefreshLabels()
        {
            if (pauseTitleText != null)
                PlayerTextLocalization.Set(pauseTitleText, "PAUSED");
            SetButtonLabel(resumeButton, "Resume");
            SetButtonLabel(settingsButton, "Settings");
            SetButtonLabel(layoutButton, "Button Layout");
            SetButtonLabel(contractDetailsButton, "Contract Details");
            SetButtonLabel(hubButton, "Back to hub");
            SetButtonLabel(mainMenuButton, "Main Menu · Save");
            SetButtonLabel(exitButton, "Quit");
        }

        private static void SetButtonLabel(Button button, string key)
        {
            if (button != null)
                PlayerTextLocalization.Set(button.GetComponentInChildren<Text>(), key);
        }

        private void SetSaveStatus(string message)
        {
            if (saveStatusText != null)
                PlayerTextLocalization.Set(saveStatusText, message);
        }

        public void Resume()
        {
            if (pausePanel != null)
                pausePanel.SetActive(false);
            Time.timeScale = 1f;
        }

        private void OpenSettings()
        {
            if (screenRouter != null)
                screenRouter.ShowSettings();
        }

        private void OpenLayoutEditor()
        {
            if (settingsUI == null)
                settingsUI = FindFirstObjectByType<SettingsScreenUI>(FindObjectsInactive.Include);
            if (pausePanel != null)
                pausePanel.SetActive(false);
            if (screenRouter != null)
                screenRouter.ShowSettings();

            if (settingsUI != null)
            {
                settingsUI.OpenHudLayoutEditor();
                return;
            }

            if (layoutEditor == null)
                layoutEditor = FindFirstObjectByType<HudLayoutEditorUI>(FindObjectsInactive.Include);
            if (layoutEditor != null)
                layoutEditor.SetEditMode(true);
            else
                SetSaveStatus("HUD layout editor is not present in this scene.");
        }

        private void OpenContractDetails()
        {
            if (screenRouter != null)
            {
                if (pausePanel != null)
                    pausePanel.SetActive(false);
                screenRouter.ShowContracts();
            }
        }

        private void ReturnToHub()
        {
            if (!SaveCareer())
                return;
            if (pausePanel != null)
                pausePanel.SetActive(false);
            Time.timeScale = 1f;
            if (screenRouter != null)
                screenRouter.ShowHub();
        }

        private void ReturnToMainMenu()
        {
            if (!SaveCareer())
                return;
            if (pausePanel != null)
                pausePanel.SetActive(false);
            Time.timeScale = 1f;
            if (screenRouter != null)
                screenRouter.ShowMainMenu();
        }

        private void ExitGame()
        {
            if (!SaveCareer())
                return;
            Time.timeScale = 1f;
            Application.Quit();
        }

        private static void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null) button.onClick.AddListener(action);
        }

        private static void Unbind(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null) button.onClick.RemoveListener(action);
        }
    }
}