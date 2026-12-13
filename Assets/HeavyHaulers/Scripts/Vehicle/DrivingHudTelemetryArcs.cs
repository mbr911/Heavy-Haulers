using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Drives speed and RPM arc fill from the currently spawned truck.
    /// The speed scale is derived from the installed top gear, final drive and wheel radius.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DrivingHudTelemetryArcs : MonoBehaviour
    {
        [SerializeField] private TruckGameplayHUDBinder hudBinder;
        [SerializeField] private DrivingHudArcGraphic speedArc;
        [SerializeField] private DrivingHudArcGraphic rpmArc;
        [SerializeField, Min(0.02f)] private float refreshIntervalSeconds = 0.05f;

        private float nextRefresh;

        private void Update()
        {
            if (Time.unscaledTime < nextRefresh)
                return;
            nextRefresh = Time.unscaledTime + Mathf.Max(0.02f, refreshIntervalSeconds);

            TruckVehicleController vehicle = hudBinder == null ? null : hudBinder.ActiveVehicle;
            TruckPhysicsProfile profile = vehicle == null ? null : vehicle.Profile;
            if (profile == null)
            {
                if (speedArc != null) speedArc.SetFillAmount(0f);
                if (rpmArc != null) rpmArc.SetFillAmount(0f);
                return;
            }

            float topGearRatio = profile.GetForwardGearRatio(Mathf.Max(1, profile.forwardGears));
            float theoreticalMaxKph = 0f;
            if (topGearRatio > 0.001f && profile.finalDriveRatio > 0.001f && profile.wheelRadiusMetres > 0.001f)
            {
                float wheelRpm = profile.redlineRpm / (topGearRatio * profile.finalDriveRatio);
                theoreticalMaxKph = wheelRpm * (2f * Mathf.PI * profile.wheelRadiusMetres) * 60f / 1000f * 3.6f;
            }

            if (speedArc != null)
                speedArc.SetFillAmount(theoreticalMaxKph > 1f
                    ? vehicle.SpeedKph / theoreticalMaxKph : 0f);
            if (rpmArc != null)
            {
                float rpmSpan = Mathf.Max(1f, profile.redlineRpm - profile.idleRpm);
                rpmArc.SetFillAmount((vehicle.EngineRpm - profile.idleRpm) / rpmSpan);
            }
        }
    }
}