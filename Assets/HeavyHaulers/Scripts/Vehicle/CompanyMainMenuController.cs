using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Handles safe continue/new-career actions for the main menu.
    /// Existing career files are archived before a confirmed new career is created.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CompanyMainMenuController : MonoBehaviour
    {
        [Header("Career setup")]
        [SerializeField] private CompanySaveSystem companySave;
        [SerializeField] private CompanyCareerBootstrap careerBootstrap;
        [SerializeField] private CompanyCareerScreenRouter screenRouter;
        [SerializeField, Min(0)] private long startingFunds;
        [SerializeField] private string starterTruckId = "man-tgs-8x4-medium-height-tipper";
        [SerializeField] private string hubSceneName = "CompanyHub";

        [Header("Main menu controls")]
        [SerializeField] private Button continueButton;
        [SerializeField] private Button newCareerButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Text lastSaveText;
        [SerializeField] private Text feedbackText;

        [Header("New career confirmation")]
        [SerializeField] private GameObject confirmationPanel;
        [SerializeField] private Text confirmationText;
        [SerializeField] private Button confirmNewCareerButton;
        [SerializeField] private Button cancelNewCareerButton;

        public event Action SettingsRequested;

        private void OnEnable()
        {
            BindButtons();
            if (confirmationPanel != null)
                confirmationPanel.SetActive(false);
            Refresh();
        }

        private void OnDisable()
        {
            UnbindButtons();
        }

        public void Refresh()
        {
            if (companySave == null)
                companySave = FindAnyObjectByType<CompanySaveSystem>();

            bool hasSave = HasExistingSave();
            if (continueButton != null)
                continueButton.interactable = hasSave;

            string path = companySave == null ? string.Empty : companySave.SavePath;
            if (File.Exists(path))
                SetText(lastSaveText, "Last save: {0}",
                    File.GetLastWriteTimeUtc(path).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            else if (File.Exists(path + ".bak"))
                SetText(lastSaveText, "Last save: {0}",
                    File.GetLastWriteTimeUtc(path + ".bak").ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            else
                SetText(lastSaveText, "Last save: —");

            LocalizeButton(continueButton, "Continue career");
            LocalizeButton(newCareerButton, "New career");
            LocalizeButton(settingsButton, "Settings");
            LocalizeButton(quitButton, "Quit");
            LocalizeButton(confirmNewCareerButton, "Confirm");
            LocalizeButton(cancelNewCareerButton, "Cancel");
        }

        public void ContinueCareer()
        {
            if (companySave == null)
                companySave = FindAnyObjectByType<CompanySaveSystem>();
            if (companySave == null)
            {
                SetText(feedbackText, "Could not load career: {0}", "CompanySaveSystem is unavailable.");
                return;
            }

            if (!HasExistingSave())
            {
                CreateNewCareer();
                return;
            }

            if (!companySave.Load(out string error))
            {
                SetText(feedbackText, "Could not load career: {0}", error);
                return;
            }

            if (careerBootstrap == null)
                careerBootstrap = FindAnyObjectByType<CompanyCareerBootstrap>();
            if (careerBootstrap != null && !careerBootstrap.InitializeCareer(out string initializeError))
            {
                SetText(feedbackText, "Career could not be initialized: {0}", initializeError);
                return;
            }

            LoadCompanyHub();
        }

        public void RequestNewCareer()
        {
            if (companySave == null)
                companySave = FindAnyObjectByType<CompanySaveSystem>();
            if (companySave == null)
            {
                SetText(feedbackText, "Could not create a new career: {0}", "CompanySaveSystem is unavailable.");
                return;
            }

            if (HasExistingSave())
            {
                if (confirmationPanel != null)
                    confirmationPanel.SetActive(true);
                SetText(confirmationText, "Create a new career?");
                return;
            }

            CreateNewCareer();
        }

        public void ConfirmNewCareer()
        {
            if (confirmationPanel != null)
                confirmationPanel.SetActive(false);
            CreateNewCareer();
        }

        public void CancelNewCareer()
        {
            if (confirmationPanel != null)
                confirmationPanel.SetActive(false);
        }

        public void OpenSettings()
        {
            SettingsRequested?.Invoke();
        }

        public void QuitGame()
        {
            Application.Quit();
        }

        private void CreateNewCareer()
        {
            // Commit pending delivery and active-truck state before the existing career files are archived.
            if (companySave != null && companySave.IsInitialized)
            {
                TruckGarageSpawnService garage = FindAnyObjectByType<TruckGarageSpawnService>();
                string saveError = string.Empty;
                bool saved = garage != null
                    ? garage.SaveCareerStateNow(out saveError)
                    : companySave.Save(out saveError);
                if (!saved)
                {
                    SetText(feedbackText, "Could not preserve the current career before creating a new one: {0}", saveError);
                    return;
                }
            }

            // The save system archives the old career before committing a replacement.
            if (!companySave.CreateNewCareerPreservingExisting(
                startingFunds, starterTruckId, out string archivePath, out string error))
            {
                SetText(feedbackText, "Could not create a new career: {0}", error);
                Refresh();
                return;
            }

            if (careerBootstrap == null)
                careerBootstrap = FindAnyObjectByType<CompanyCareerBootstrap>();
            if (careerBootstrap != null &&
                !careerBootstrap.ReinitializeAfterNewCareer(out string initializeError))
            {
                SetText(feedbackText, "New career was saved, but its starter truck could not be initialized: {0}", initializeError);
                return;
            }

            if (!string.IsNullOrEmpty(archivePath))
                SetText(feedbackText, "Previous career archived: {0}", Path.GetFileName(archivePath));
            else
                SetText(feedbackText, "New career created.");

            LoadCompanyHub();
        }

        private void LoadCompanyHub()
        {
            // Decision: both career entry buttons open the selection screen before hub or contracts.
            if (screenRouter == null)
                screenRouter = FindAnyObjectByType<CompanyCareerScreenRouter>();
            if (screenRouter != null)
            {
                screenRouter.ShowCareerSelection();
                return;
            }

            if (!string.IsNullOrWhiteSpace(hubSceneName) &&
                Application.CanStreamedLevelBeLoaded(hubSceneName))
            {
                SceneManager.LoadScene(hubSceneName);
                return;
            }

            SetText(feedbackText, "Company hub screen is not configured in this scene.");
        }

        private bool HasExistingSave()
        {
            if (companySave == null)
                return false;

            string path = companySave.SavePath;
            return File.Exists(path) || File.Exists(path + ".bak");
        }

        private void BindButtons()
        {
            if (continueButton != null) continueButton.onClick.AddListener(ContinueCareer);
            if (newCareerButton != null) newCareerButton.onClick.AddListener(RequestNewCareer);
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
            if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
            if (confirmNewCareerButton != null) confirmNewCareerButton.onClick.AddListener(ConfirmNewCareer);
            if (cancelNewCareerButton != null) cancelNewCareerButton.onClick.AddListener(CancelNewCareer);
        }

        private void UnbindButtons()
        {
            if (continueButton != null) continueButton.onClick.RemoveListener(ContinueCareer);
            if (newCareerButton != null) newCareerButton.onClick.RemoveListener(RequestNewCareer);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(OpenSettings);
            if (quitButton != null) quitButton.onClick.RemoveListener(QuitGame);
            if (confirmNewCareerButton != null) confirmNewCareerButton.onClick.RemoveListener(ConfirmNewCareer);
            if (cancelNewCareerButton != null) cancelNewCareerButton.onClick.RemoveListener(CancelNewCareer);
        }

        private static void LocalizeButton(Button button, string key)
        {
            if (button != null)
                PlayerTextLocalization.Set(button.GetComponentInChildren<Text>(), key);
        }

        private static void SetText(Text target, string key, params object[] arguments)
        {
            if (target != null)
                PlayerTextLocalization.Set(target, key, arguments);
        }
    }
}
