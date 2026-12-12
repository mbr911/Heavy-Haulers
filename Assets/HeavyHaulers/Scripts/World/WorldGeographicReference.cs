using UnityEngine;

namespace HeavyHaulers.World
{
    [CreateAssetMenu(menuName = "Heavy Haulers/World/Geographic Reference", fileName = "WorldGeographicReference")]
    public sealed class WorldGeographicReference : ScriptableObject
    {
        [Header("Projection")]
        [SerializeField, Range(1, 60)] private int utmZone = 36;
        [SerializeField] private bool northernHemisphere = true;
        [Header("Local Unity Origin")]
        [SerializeField, Range(-80f, 84f)] private double originLatitude = 17.7d;
        [SerializeField, Range(-180f, 180f)] private double originLongitude = 33.9d;
        [SerializeField] private double originElevationMetres;
        [SerializeField] private bool originElevationConfirmedFromSource;
        [SerializeField] private string horizontalCrs = "EPSG:32636";
        [SerializeField] private string verticalDatum = "EGM2008 (EPSG:3855)";

        public int UtmZone => utmZone;
        public bool NorthernHemisphere => northernHemisphere;
        public double OriginLatitude => originLatitude;
        public double OriginLongitude => originLongitude;
        public double OriginElevationMetres => originElevationMetres;
        public bool OriginElevationConfirmedFromSource => originElevationConfirmedFromSource;
        public string HorizontalCrs => horizontalCrs;
        public string VerticalDatum => verticalDatum;

        public bool TryGetOriginProjected(out double easting, out double northing) =>
            WorldGeographicProjection.TryProjectUtm(originLatitude, originLongitude,
                utmZone, northernHemisphere, out easting, out northing);

        public bool TryToWorldPosition(double latitude, double longitude,
            double elevationMetres, out Vector3 worldPosition)
        {
            worldPosition = Vector3.zero;
            if (!TryGetOriginProjected(out double originEasting, out double originNorthing))
                return false;
            return WorldGeographicProjection.TryToLocalUnity(latitude, longitude, elevationMetres,
                utmZone, northernHemisphere, originEasting, originNorthing,
                originElevationMetres, out worldPosition);
        }

        public bool Validate(out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(horizontalCrs) || string.IsNullOrWhiteSpace(verticalDatum))
            {
                error = "Horizontal CRS and vertical datum identifiers are required.";
                return false;
            }
            if (originLatitude < -80d || originLatitude > 84d ||
                originLongitude < -180d || originLongitude > 180d)
            {
                error = "The geographic origin is outside the supported UTM range.";
                return false;
            }
            if (northernHemisphere != (originLatitude >= 0d))
            {
                error = "The selected UTM hemisphere does not match the geographic origin.";
                return false;
            }
            if (!TryGetOriginProjected(out _, out _))
            {
                error = "The geographic origin cannot be projected using the selected UTM zone.";
                return false;
            }
            if (!originElevationConfirmedFromSource)
            {
                error = "The origin elevation must be sampled from the selected DEM and explicitly confirmed; zero elevation must not be assumed.";
                return false;
            }
            if (double.IsNaN(originElevationMetres) || double.IsInfinity(originElevationMetres))
            {
                error = "The geographic origin elevation is not finite.";
                return false;
            }
            return true;
        }
    }
}
