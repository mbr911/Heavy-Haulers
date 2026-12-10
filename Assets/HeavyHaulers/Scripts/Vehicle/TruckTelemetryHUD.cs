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
                SetText(speedText, "-- km/h");
                SetText(engineRpmText, "-- rpm");
                SetText(gearText, "--");
                SetText(fuelText, "Fuel: unavailable");
                SetFill(fuelLevelFill, 0f);
                SetText(payloadText, "Payload: unavailable");
                SetText(engineTemperatureText, "Engine: --");
                SetText(clutchTemperatureText, "Clutch: --");
                SetText(airPressureText, "Air: --");
                SetText(warningsText, "Vehicle telemetry is unavailable.");
                return;
            }

            float speed = IsFinite(vehicle.SpeedKph) ? Mathf.Max(0f, vehicle.SpeedKph) : 0f;
            float rpm = IsFinite(vehicle.EngineRpm) ? Mathf.Max(0f, vehicle.EngineRpm) : 0f;
            if (speedText != null) speedText.text = speed.ToString("0.0") + " km/h";
            if (engineRpmText != null) engineRpmText.text = rpm.ToString("0") + " rpm";
            if (gearText != null) gearText.text = FormatGear(vehicle.CurrentGear) +
                (vehicle.IsAutomaticTransmission ? " | AUTO" : " | MANUAL");

            if (fuelSystem != null)
            {
                float fuel = Mathf.Max(0f, vehicle.FuelLitres);
                SetText(fuelText, "Fuel: " + fuel.ToString("0.0") + " L");
                SetFill(fuelLevelFill, vehicle.FuelLevel01);
            }
            else
            {
                SetText(fuelText, "Fuel: not fitted");
                SetFill(fuelLevelFill, 0f);
            }

            PayloadMassModel payload = vehicle.CurrentPayload;
            if (payload != null && payload.HasValidPhysicalValues)
            {
                SetText(payloadText, "Payload: " + payload.MassKg.ToString("N0") + " kg | " +
                    payload.volumeCubicMetres.ToString("0.00") + " m3");
            }
            else
            {
                SetText(payloadText, "Payload: 0 kg | 0.00 m3");
            }

            if (conditionSystem != null)
            {
                SetText(engineTemperatureText,
                    "Engine: " + vehicle.EngineTemperatureC.ToString("0") + " C");
                SetText(clutchTemperatureText,
                    "Clutch: " + vehicle.ClutchTemperatureC.ToString("0") + " C");
            }
            else
            {
                SetText(engineTemperatureText, "Engine: not monitored");
                SetText(clutchTemperatureText, "Clutch: not monitored");
            }

            float airPressure = vehicle.AirPressureBar;
            SetText(airPressureText, airBrakeSystem != null
                ? "Air: " + airPressure.ToString("0.0") + " bar"
                : "Air: not monitored");

            string warnings = string.Empty;
            if (vehicle.EngineOverheatWarning)
                warnings = "ENGINE OVERHEAT";
            if (vehicle.LowAirPressureWarning)
                warnings = AppendWarning(warnings, "LOW AIR PRESSURE");
            if (!vehicle.HasFuel)
                warnings = AppendWarning(warnings, "OUT OF FUEL");
            SetText(warningsText, warnings);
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

        private static void SetText(Text target, string value)
        {
            if (target != null && target.text != value)
                PlayerTextLocalization.Set(target, value);
        }

        private static void SetFill(Image target, float value)
        {
            if (target != null)
                target.fillAmount = Mathf.Clamp01(IsFinite(value) ? value : 0f);
        }
    }
}