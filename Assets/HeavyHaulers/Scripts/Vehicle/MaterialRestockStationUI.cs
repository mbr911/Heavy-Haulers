using System;
using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Presents supplier stock, configured unit pricing and a safe material restock purchase.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MaterialRestockStationUI : MonoBehaviour
    {
        [SerializeField] private MaterialLoadingStation loadingStation;
        [SerializeField] private TruckVehicleController activeTruck;
        [SerializeField] private Slider requestedVolumeSlider;
        [SerializeField] private Button purchaseButton;
        [SerializeField] private Text stockStatusText;
        [SerializeField] private Text companyFundsText;
        [SerializeField] private Text priceText;
        [SerializeField] private Text requestedVolumeText;
        [SerializeField] private Text estimatedCostText;
        [SerializeField] private Text feedbackText;

        private bool supplierInteractionReady;

        private void OnEnable()
        {
            if (requestedVolumeSlider != null)
                requestedVolumeSlider.onValueChanged.AddListener(UpdatePurchasePreview);
            if (purchaseButton != null)
                purchaseButton.onClick.AddListener(PurchaseRestock);
            Refresh();
        }

        private void OnDisable()
        {
            if (requestedVolumeSlider != null)
                requestedVolumeSlider.onValueChanged.RemoveListener(UpdatePurchasePreview);
            if (purchaseButton != null)
                purchaseButton.onClick.RemoveListener(PurchaseRestock);
        }

        public void Configure(MaterialLoadingStation station, TruckVehicleController truck)
        {
            loadingStation = station;
            activeTruck = truck;
            Refresh();
        }

        public void ConfigureTruck(TruckVehicleController truck)
        {
            activeTruck = truck;
            Refresh();
        }

        public void Refresh()
        {
            supplierInteractionReady = loadingStation != null &&
                loadingStation.IsInitialized &&
                activeTruck != null &&
                loadingStation.IsTruckInsideZone(activeTruck) &&
                activeTruck.SpeedKph <= loadingStation.MaximumLoadingSpeedKph &&
                loadingStation.RestockPricePerCubicMetreFundUnits > 0L;

            if (loadingStation == null)
            {
                SetText(stockStatusText, "Material supplier is unavailable.");
                SetText(companyFundsText, "Company funds: unavailable");
                SetText(priceText, "Unit price: unavailable");
                if (requestedVolumeSlider != null)
                    requestedVolumeSlider.interactable = false;
                UpdatePurchasePreview(requestedVolumeSlider == null ? 0f : requestedVolumeSlider.value);
                return;
            }

            string materialName = loadingStation.Material == null
                ? "Unconfigured material"
                : loadingStation.Material.MaterialType.ToString();
            SetText(stockStatusText, materialName + " | Available stock: " +
                loadingStation.AvailableVolumeCubicMetres.ToString("0.00") + " m3");
            SetText(companyFundsText, "Company funds: " +
                loadingStation.AvailableCompanyFunds.ToString("N0") + " fund units");
            SetText(priceText, loadingStation.RestockPricePerCubicMetreFundUnits > 0L
                ? "Price: " + loadingStation.RestockPricePerCubicMetreFundUnits.ToString("N0") + " fund units / m3"
                : "Price not configured; purchasing is disabled.");

            if (requestedVolumeSlider != null)
                requestedVolumeSlider.interactable = supplierInteractionReady;

            UpdatePurchasePreview(requestedVolumeSlider == null ? 0f : requestedVolumeSlider.value);
        }

        public void PurchaseRestock()
        {
            if (!supplierInteractionReady || loadingStation == null ||
                activeTruck == null || requestedVolumeSlider == null)
                return;

            if (loadingStation.TryPurchaseRestock(
                activeTruck, requestedVolumeSlider.value,
                out long totalCost, out string error))
            {
                SetText(feedbackText, "Purchased " + requestedVolumeSlider.value.ToString("0.00") +
                    " m3. Paid " + totalCost.ToString("N0") + " fund units.");
            }
            else
            {
                SetText(feedbackText, error);
            }

            Refresh();
        }

        private void UpdatePurchasePreview(float volume)
        {
            volume = PayloadMassModel.IsFinite(volume) ? Mathf.Max(0f, volume) : 0f;
            SetText(requestedVolumeText, "Requested: " + volume.ToString("0.00") + " m3");

            long estimate = 0L;
            bool validEstimate = loadingStation != null &&
                TryCalculateEstimatedCost(volume,
                    loadingStation.RestockPricePerCubicMetreFundUnits, out estimate);
            if (validEstimate)
            {
                SetText(estimatedCostText, "Estimated cost: " + estimate.ToString("N0") + " fund units");
            }
            else
            {
                SetText(estimatedCostText, "Estimated cost: unavailable");
            }

            bool affordable = validEstimate && estimate > 0L &&
                estimate <= (loadingStation == null ? 0L : loadingStation.AvailableCompanyFunds);
            if (purchaseButton != null)
                purchaseButton.interactable = supplierInteractionReady && volume > 0.0001f && affordable;
        }

        public static bool TryCalculateEstimatedCost(float volumeCubicMetres, long pricePerCubicMetre, out long cost)
        {
            cost = 0L;
            if (!PayloadMassModel.IsFinite(volumeCubicMetres) ||
                volumeCubicMetres <= 0f || pricePerCubicMetre <= 0L)
                return false;

            try
            {
                decimal calculated = decimal.Ceiling((decimal)volumeCubicMetres * pricePerCubicMetre);
                if (calculated <= 0m || calculated > long.MaxValue)
                    return false;

                cost = (long)calculated;
                return true;
            }
            catch (OverflowException)
            {
                return false;
            }
        }

        private static void SetText(Text target, string value)
        {
            if (target != null)
                target.text = value ?? string.Empty;
        }
    }
}