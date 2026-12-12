using System;
using UnityEngine;

namespace HeavyHaulers.World
{
    /// <summary>
    /// Converts WGS84 latitude/longitude to local Unity metres using the WGS84
    /// Transverse Mercator equations for a configured UTM zone.
    /// </summary>
    public static class WorldGeographicProjection
    {
        private const double SemiMajorAxis = 6378137.0;
        private const double Flattening = 1.0 / 298.257223563;
        private const double ScaleFactor = 0.9996;
        private const double FalseEasting = 500000.0;

        public static bool TryProjectUtm(double latitudeDegrees, double longitudeDegrees,
            int zone, bool northernHemisphere, out double easting, out double northing)
        {
            easting = 0d;
            northing = 0d;
            if (!IsFinite(latitudeDegrees) || !IsFinite(longitudeDegrees) ||
                latitudeDegrees < -80d || latitudeDegrees > 84d ||
                longitudeDegrees < -180d || longitudeDegrees > 180d || zone < 1 || zone > 60)
                return false;
            if (northernHemisphere != (latitudeDegrees >= 0d))
                return false;

            double centralMeridian = zone * 6d - 183d;
            double longitudeDelta = longitudeDegrees - centralMeridian;
            if (Math.Abs(longitudeDelta) > 6d)
                return false;

            double radians = Math.PI / 180d;
            double latitude = latitudeDegrees * radians;
            double longitudeOffset = longitudeDelta * radians;
            double eccentricitySquared = Flattening * (2d - Flattening);
            double secondEccentricitySquared = eccentricitySquared / (1d - eccentricitySquared);
            double sinLatitude = Math.Sin(latitude);
            double cosLatitude = Math.Cos(latitude);
            double tanLatitude = Math.Tan(latitude);
            double n = SemiMajorAxis / Math.Sqrt(1d - eccentricitySquared * sinLatitude * sinLatitude);
            double t = tanLatitude * tanLatitude;
            double c = secondEccentricitySquared * cosLatitude * cosLatitude;
            double a = cosLatitude * longitudeOffset;

            double e4 = eccentricitySquared * eccentricitySquared;
            double e6 = e4 * eccentricitySquared;
            double meridianArc = SemiMajorAxis *
                ((1d - eccentricitySquared / 4d - 3d * e4 / 64d - 5d * e6 / 256d) * latitude
                - (3d * eccentricitySquared / 8d + 3d * e4 / 32d + 45d * e6 / 1024d) * Math.Sin(2d * latitude)
                + (15d * e4 / 256d + 45d * e6 / 1024d) * Math.Sin(4d * latitude)
                - (35d * e6 / 3072d) * Math.Sin(6d * latitude));

            double a2 = a * a;
            double a3 = a2 * a;
            double a4 = a3 * a;
            double a5 = a4 * a;
            double a6 = a5 * a;
            easting = FalseEasting + ScaleFactor * n *
                (a + (1d - t + c) * a3 / 6d +
                (5d - 18d * t + t * t + 72d * c - 58d * secondEccentricitySquared) * a5 / 120d);
            northing = ScaleFactor * (meridianArc + n * tanLatitude *
                (a2 / 2d + (5d - t + 9d * c + 4d * c * c) * a4 / 24d +
                (61d - 58d * t + t * t + 600d * c - 330d * secondEccentricitySquared) * a6 / 720d));
            if (!northernHemisphere)
                northing += 10000000d;
            return IsFinite(easting) && IsFinite(northing);
        }

        public static bool TryToLocalUnity(double latitudeDegrees, double longitudeDegrees,
            double elevationMetres, int zone, bool northernHemisphere,
            double originEasting, double originNorthing, double originElevationMetres,
            out Vector3 worldPosition)
        {
            worldPosition = Vector3.zero;
            if (!IsFinite(elevationMetres) || !IsFinite(originEasting) ||
                !IsFinite(originNorthing) || !IsFinite(originElevationMetres) ||
                !TryProjectUtm(latitudeDegrees, longitudeDegrees, zone, northernHemisphere,
                    out double easting, out double northing))
                return false;

            double east = easting - originEasting;
            double north = northing - originNorthing;
            double up = elevationMetres - originElevationMetres;
            if (Math.Abs(east) > float.MaxValue || Math.Abs(north) > float.MaxValue ||
                Math.Abs(up) > float.MaxValue)
                return false;

            worldPosition = new Vector3((float)east, (float)up, (float)north);
            return IsFinite(worldPosition.x) && IsFinite(worldPosition.y) && IsFinite(worldPosition.z);
        }

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
