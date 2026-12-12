using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Opens the loading screen only while the active company truck is inside a loading zone.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MaterialLoadingScreenRuntimeBinder : MonoBehaviour
    {
        [SerializeField] private MaterialLoadingStation station;
        [SerializeField] private TruckGarageSpawnService garageSpawnService;
        [SerializeField] private MaterialLoadingStationUI loadingUI;
        [SerializeField] private GameObject loadingPanel;
        [SerializeField] private Button closeButton;

        private TruckVehicleController activeTruck;
        private bool wasInsideZone;
        private bool dismissedForCurrentVisit;

        private void OnEnable()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(Dismiss);
            if (garageSpawnService == null)
                garageSpawnService = FindAnyObjectByType<TruckGarageSpawnService>();
            if (station == null)
                station = FindAnyObjectByType<MaterialLoadingStation>();

            if (loadingPanel != null)
                loadingPanel.SetActive(false);

            if (garageSpawnService != null)
            {
                garageSpawnService.ActiveTruckChanged -= HandleActiveTruckChanged;
                garageSpawnService.ActiveTruckChanged += HandleActiveTruckChanged;
                HandleActiveTruckChanged(garageSpawnService.ActiveVehicle);
            }

            UpdateLoadingScreen();
        }

        private void OnDisable()
        {
            if (closeButton != null)
                closeButton.onClick.RemoveListener(Dismiss);
            if (garageSpawnService != null)
                garageSpawnService.ActiveTruckChanged -= HandleActiveTruckChanged;
        }

        private void Update()
        {
            UpdateLoadingScreen();
        }

        private void HandleActiveTruckChanged(TruckVehicleController truck)
        {
            activeTruck = truck;
            if (loadingUI != null)
                loadingUI.ConfigureTruck(activeTruck);
            wasInsideZone = false;
            UpdateLoadingScreen();
        }

        private void UpdateLoadingScreen()
        {
            bool insideZone = station != null && activeTruck != null &&
                station.IsTruckInsideZone(activeTruck);

            if (insideZone != wasInsideZone)
            {
                wasInsideZone = insideZone;
                if (insideZone)
                    dismissedForCurrentVisit = false;
                if (insideZone && loadingUI != null)
                    loadingUI.Configure(station, activeTruck);
                if (loadingPanel != null)
                    loadingPanel.SetActive(insideZone && !dismissedForCurrentVisit);
            }
            else if (insideZone && loadingUI != null)
            {
                loadingUI.Refresh();
            }
        }

        public void Dismiss()
        {
            dismissedForCurrentVisit = true;
            if (loadingPanel != null)
                loadingPanel.SetActive(false);
        }
    }
}
