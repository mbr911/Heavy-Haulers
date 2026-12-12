using System;
using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Connects a fuel-station interaction to a requested-volume slider and refuel button.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckFuelStationUI : MonoBehaviour
    {
        [SerializeField] private TruckFuelStation fuelStation;
        [SerializeField] private TruckVehicleController activeTruck;
        [SerializeField] private Slider requestedLitresSlider;
        [SerializeField] private Button refuelButton;
        [SerializeField] private Text tankStatusText;
        [SerializeField] private Text priceText;
        [SerializeField] private Text requestedLitresText;
        [SerializeField] private Text estimatedCostText;
        [SerializeField] private Text feedbackText;

        private void OnEnable()
        {
            if (refuelButton != null)
                refuelButton.onClick.AddListener(Refuel);
            if (requestedLitresSlider != null)
                requestedLitresSlider.onValueChanged.AddListener(UpdateRequestedLabel);
            Refresh();
        }

        private void OnDisable()
        {
            if (refuelButton != null)
                refuelButton.onClick.RemoveListener(Refuel);
            if (requestedLitresSlider != null)
                requestedLitresSlider.onValueChanged.RemoveListener(UpdateRequestedLabel);
        }

        public void Configure(TruckFuelStation station, TruckVehicleController truck)
        {
            fuelStation = station;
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
            if (fuelStation == null || activeTruck == null)
            {
                SetText(tankStatusText, "Fuel station or active truck is unavailable.");
                SetText(priceText, string.Empty);
                SetText(estimatedCostText, "Estimated cost: unavailable");
                if (refuelButton != null)
                    refuelButton.interactable = false;
                if (requestedLitresSlider != null)
                    requestedLitresSlider.interactable = false;
                return;
            }

            TruckFuelSystem fuel = activeTruck.GetComponent<TruckFuelSystem>();
            if (fuel == null || !fuel.IsEnabled)
            {
                SetText(tankStatusText, "This truck has no configured fuel tank.");
                SetText(estimatedCostText, "Estimated cost: unavailable");
                if (refuelButton != null)
                    refuelButton.interactable = false;
                if (requestedLitresSlider != null)
                    requestedLitresSlider.interactable = false;
                return;
            }

            float remaining = Mathf.Max(0f, fuel.TankCapacityLitres - fuel.FuelLitres);
            SetText(tankStatusText, "Tank: " + fuel.FuelLitres.ToString("0.0") + " / " +
                fuel.TankCapacityLitres.ToString("0.0") + " L");
            SetText(priceText, "Price: " + fuelStation.PricePerLitreFundUnits.ToString("N0") + " SDG / L");

            if (requestedLitresSlider != null)
            {
                requestedLitresSlider.minValue = 0f;
                requestedLitresSlider.maxValue = Mathf.Max(0f, remaining);
                requestedLitresSlider.SetValueWithoutNotify(remaining);
                requestedLitresSlider.interactable = remaining > 0.0001f;
            }

            UpdateRequestedLabel(requestedLitresSlider == null ? 0f : requestedLitresSlider.value);
        }

        public void Refuel()
        {
            if (fuelStation == null || activeTruck == null || requestedLitresSlider == null)
                return;

            if (fuelStation.TryRefuel(
                activeTruck, requestedLitresSlider.value,
                out float refuelled, out long totalCost, out string error))
            {
                SetText(feedbackText,
                    "Refuelled " + refuelled.ToString("0.0") + " L. Cost: " + totalCost.ToString("N0") + " SDG");
            }
            else
            {
                SetText(feedbackText, error);
            }

            Refresh();
        }

        private void UpdateRequestedLabel(float litres)
        {
            PlayerTextLocalization.Set(requestedLitresText, "Requested: {0} L",
                Mathf.Max(0f, litres).ToString("0.0"));
            if (refuelButton != null)
                refuelButton.interactable = fuelStation != null && activeTruck != null &&
                    requestedLitresSlider != null && litres > 0.0001f &&
                    fuelStation.PricePerLitreFundUnits > 0L;
            if (estimatedCostText != null)
            {
                if (fuelStation == null || fuelStation.PricePerLitreFundUnits <= 0L || litres <= 0f)
                {
                    PlayerTextLocalization.Set(estimatedCostText, "Estimated cost: unavailable");
                }
                else
                {
                    try
                    {
                        decimal estimate = decimal.Ceiling(
                            (decimal)litres * fuelStation.PricePerLitreFundUnits);
                        PlayerTextLocalization.Set(estimatedCostText, estimate > long.MaxValue
                            ? "Estimated cost: out of range"
                            : "Estimated cost: " + ((long)estimate).ToString("N0") + " SDG");
                    }
                    catch (OverflowException)
                    {
                        PlayerTextLocalization.Set(estimatedCostText, "Estimated cost: out of range");
                    }
                }
            }
        }

        private static void SetText(Text target, string value)
        {
            if (target != null)
                PlayerTextLocalization.Set(target, value);
        }
    }
}