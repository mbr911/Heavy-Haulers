using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Owns the in-drive pause overlay and restores simulation time on every exit path.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DrivingPauseMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button returnToHubButton;
        [SerializeField] private Text saveStatusText;
        [SerializeField] private CompanyCareerScreenRouter screenRouter;

        private void Awake()
        {
            if (pausePanel != null)
                pausePanel.SetActive(false);
            if (pauseButton != null)
                pauseButton.onClick.AddListener(Pause);
            if (resumeButton != null)
                resumeButton.onClick.AddListener(Resume);
            if (settingsButton != null)
                settingsButton.onClick.AddListener(OpenSettings);
            if (returnToHubButton != null)
                returnToHubButton.onClick.AddListener(ReturnToHub);
        }

        private void OnDestroy()
        {
            if (pauseButton != null) pauseButton.onClick.RemoveListener(Pause);
            if (resumeButton != null) resumeButton.onClick.RemoveListener(Resume);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(OpenSettings);
            if (returnToHubButton != null) returnToHubButton.onClick.RemoveListener(ReturnToHub);
            Time.timeScale = 1f;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                Time.timeScale = 1f;
        }

        public void Pause()
        {
            TruckGarageSpawnService garage = FindFirstObjectByType<TruckGarageSpawnService>();
            string error = string.Empty;
            if (garage != null && garage.SaveCareerStateNow(out error))
                SetSaveStatus("Progress saved.");
            else
                SetSaveStatus(garage == null
                    ? "Career save service is unavailable."
                    : "Save failed: " + error);

            Time.timeScale = 0f;
            if (pausePanel != null)
                pausePanel.SetActive(true);
        }

        private void SetSaveStatus(string message)
        {
            if (saveStatusText != null)
                saveStatusText.text = message;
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

        private void ReturnToHub()
        {
            Resume();
            if (screenRouter != null)
                screenRouter.ShowHub();
        }
    }
}
