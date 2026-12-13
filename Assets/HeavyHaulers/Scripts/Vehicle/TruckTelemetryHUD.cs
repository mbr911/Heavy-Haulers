using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Displays live driver telemetry without changing vehicle control or safety logic.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckTelemetryHUD : MonoBehaviour
    {
        [SerializeField] private TruckVehicleController vehicle;
        [SerializeField] private Text speedText;
        [SerializeField] private Text speedUnitText;
        [SerializeField] private Text engineRpmText;
        [SerializeField] private Text gearText;
        [SerializeField] private Text fuelText;
        [SerializeField] private Image fuelLevelFill;
        [SerializeField] private Text payloadText;
        [SerializeField] private Text engineTemperatureText;
        [SerializeField] private Text clutchTemperatureText;
        [SerializeField] private Text airPressureText;
        [SerializeField] private Text warningsText;
        [SerializeField, Min(0.05f)] private float refreshIntervalSeconds = 0.1f;

        private TruckFuelSystem fuelSystem;
        private TruckPowertrainConditionSystem conditionSystem;
        private TruckAirBrakeSystem airBrakeSystem;
        private float nextRefreshTime;

        private void Awake()
        {
            ResolveVehicle();
            RefreshNow();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefreshTime)
                return;

            nextRefreshTime = Time.unscaledTime + Mathf.Max(0.05f, refreshIntervalSeconds);
            RefreshNow();
        }

        public void Configure(TruckVehicleController target)
        {
            vehicle = target;
            ResolveVehicle();
            RefreshNow();
        }

        public void RefreshNow()
        {
            if (vehicle == null)
            {
                if (speedText != null) speedText.text = "—";
                if (speedUnitText != null) speedUnitText.text = "km/h";
                if (engineRpmText != null) engineRpmText.text = "— rpm";
                SetLocalized(gearText, "HUD gear unavailable");
                SetLocalized(fuelText, "HUD fuel unavailable");
                SetFill(fuelLevelFill, 0f);
                SetLocalized(payloadText, "HUD payload unavailable");
                SetLocalized(engineTemperatureText, "HUD engine temperature unavailable");
                SetLocalized(clutchTemperatureText, "HUD clutch temperature unavailable");
                SetLocalized(airPressureText, "HUD air pressure unavailable");
                SetLocalized(warningsText, "HUD telemetry unavailable");
                return;
            }

            float speed = IsFinite(vehicle.SpeedKph) ? Mathf.Max(0f, vehicle.SpeedKph) : 0f;
            float rpm = IsFinite(vehicle.EngineRpm) ? Mathf.Max(0f, vehicle.EngineRpm) : 0f;
            if (speedText != null) speedText.text = speed.ToString("0");
            if (speedUnitText != null) speedUnitText.text = "km/h";
            if (engineRpmText != null) engineRpmText.text = rpm.ToString("0") + " rpm";
            SetLocalized(gearText, "HUD gear: {0} | {1}", FormatGear(vehicle.CurrentGear),
                vehicle.IsAutomaticTransmission ? "Automatic" : "Manual");

            if (fuelSystem != null)
            {
                float fuel = Mathf.Max(0f, vehicle.FuelLitres);
                SetLocalized(fuelText, "HUD fuel: {0} L", fuel.ToString("0.0"));
                SetFill(fuelLevelFill, vehicle.FuelLevel01);
            }
            else
            {
                SetLocalized(fuelText, "HUD fuel not fitted");
                SetFill(fuelLevelFill, 0f);
            }

            PayloadMassModel payload = vehicle.CurrentPayload;
            if (payload != null && payload.HasValidPhysicalValues)
            {
                SetLocalized(payloadText, "HUD payload: {0} kg | {1} m3",
                    payload.MassKg.ToString("N0"), payload.volumeCubicMetres.ToString("0.00"));
            }
            else
            {
                SetLocalized(payloadText, "HUD payload: {0} kg | {1} m3", "0", "0.00");
            }

            if (conditionSystem != null)
            {
                SetLocalized(engineTemperatureText, "HUD engine temperature: {0} C",
                    vehicle.EngineTemperatureC.ToString("0"));
                SetLocalized(clutchTemperatureText, "HUD clutch temperature: {0} C",
                    vehicle.ClutchTemperatureC.ToString("0"));
            }
            else
            {
                SetLocalized(engineTemperatureText, "HUD engine temperature not monitored");
                SetLocalized(clutchTemperatureText, "HUD clutch temperature not monitored");
            }

            float airPressure = vehicle.AirPressureBar;
            if (airBrakeSystem != null)
                SetLocalized(airPressureText, "HUD air pressure: {0} bar", airPressure.ToString("0.0"));
            else
                SetLocalized(airPressureText, "HUD air pressure not monitored");

            var warningParts = new System.Collections.Generic.List<string>();
            if (vehicle.EngineOverheatWarning)
                warningParts.Add(PlayerTextLocalization.Resolve("HUD warning engine overheat"));
            if (vehicle.LowAirPressureWarning)
                warningParts.Add(PlayerTextLocalization.Resolve("HUD warning low air pressure"));
            if (!vehicle.HasFuel)
                warningParts.Add(PlayerTextLocalization.Resolve("HUD warning out of fuel"));
            if (warningParts.Count == 0)
                SetLocalized(warningsText, string.Empty);
            else
                SetLocalized(warningsText, "HUD warnings: {0}", string.Join(" | ", warningParts));
        }

        private void ResolveVehicle()
        {
            if (vehicle == null)
                vehicle = GetComponentInParent<TruckVehicleController>();

            fuelSystem = vehicle == null ? null : vehicle.GetComponent<TruckFuelSystem>();
            conditionSystem = vehicle == null ? null : vehicle.GetComponent<TruckPowertrainConditionSystem>();
            airBrakeSystem = vehicle == null ? null : vehicle.GetComponent<TruckAirBrakeSystem>();
        }

        private static string FormatGear(int gear)
        {
            if (gear < 0) return "R";
            if (gear == 0) return "N";
            return gear.ToString();
        }

        private static string AppendWarning(string current, string warning)
        {
            return string.IsNullOrEmpty(current) ? warning : current + " | " + warning;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static void SetLocalized(Text target, string key, params object[] arguments)
        {
            if (target != null)
                PlayerTextLocalization.Set(target, key, arguments);
        }

        private static void SetFill(Image target, float value)
        {
            if (target != null)
                target.fillAmount = Mathf.Clamp01(IsFinite(value) ? value : 0f);
        }
    }
}