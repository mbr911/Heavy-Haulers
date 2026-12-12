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
        [SerializeField] private Button returnToHubButton;
        [SerializeField] private CompanyCareerScreenRouter screenRouter;

        private void Awake()
        {
            if (pausePanel != null)
                pausePanel.SetActive(false);
            if (pauseButton != null)
                pauseButton.onClick.AddListener(Pause);
            if (resumeButton != null)
                resumeButton.onClick.AddListener(Resume);
            if (returnToHubButton != null)
                returnToHubButton.onClick.AddListener(ReturnToHub);
        }

        private void OnDestroy()
        {
            if (pauseButton != null) pauseButton.onClick.RemoveListener(Pause);
            if (resumeButton != null) resumeButton.onClick.RemoveListener(Resume);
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
            Time.timeScale = 0f;
            if (pausePanel != null)
                pausePanel.SetActive(true);
        }

        public void Resume()
        {
            if (pausePanel != null)
                pausePanel.SetActive(false);
            Time.timeScale = 1f;
        }

        private void ReturnToHub()
        {
            Resume();
            if (screenRouter != null)
                screenRouter.ShowHub();
        }
    }
}
