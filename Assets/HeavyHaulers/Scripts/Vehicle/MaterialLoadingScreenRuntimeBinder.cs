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
        [SerializeField] private CompanyCareerScreenRouter screenRouter;
        [SerializeField] private CompanyContractBoard contractBoard;

        private TruckVehicleController activeTruck;
        private bool wasInsideZone;
        private bool dismissedForCurrentVisit;

        private void OnEnable()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(Dismiss);
            if (garageSpawnService == null)
                garageSpawnService = FindAnyObjectByType<TruckGarageSpawnService>();
            if (screenRouter == null)
                screenRouter = FindAnyObjectByType<CompanyCareerScreenRouter>();
            if (contractBoard == null)
                contractBoard = FindAnyObjectByType<CompanyContractBoard>(FindObjectsInactive.Include);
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
            bool drivingActive = screenRouter == null ||
                (screenRouter.IsDrivingHudVisible && Time.timeScale > 0f);
            bool activeContractAllows = contractBoard == null ||
                contractBoard.IsLoadingStationForActiveContract(station, activeTruck, out _);
            bool insideZone = drivingActive && activeContractAllows && station != null &&
                activeTruck != null && station.IsTruckInsideZone(activeTruck);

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
