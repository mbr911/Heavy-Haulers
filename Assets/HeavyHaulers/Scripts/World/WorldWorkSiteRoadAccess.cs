using System;
using HeavyHaulers.World;
using UnityEngine;

namespace HeavyHaulers.World
{
    /// <summary>
    /// Links a work-site entrance to a named road route and validates its geometric access envelope.
    /// The component does not invent or generate a production driveway mesh.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorldWorkSiteRoadAccess : MonoBehaviour
    {
        [SerializeField] private string routeId;
        [SerializeField] private Transform accessPoint;
        [SerializeField, Min(0f)] private float maximumAccessDistanceMetres = 12f;

        public string RouteId => routeId;
        public Transform AccessPoint => accessPoint != null ? accessPoint : transform;
        public float MaximumAccessDistanceMetres => maximumAccessDistanceMetres;

        public bool ValidateAgainst(RoadNetworkCatalog catalog, out string error)
        {
            error = string.Empty;
            if (catalog == null)
            {
                error = "The road network catalog is missing.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(routeId) || routeId != routeId.Trim())
            {
                error = "A valid road route ID is required.";
                return false;
            }
            if (!IsFinite(maximumAccessDistanceMetres) || maximumAccessDistanceMetres < 0f)
            {
                error = "Maximum road-access distance must be finite and non-negative.";
                return false;
            }

            RoadRouteDefinition route = catalog.FindRoute(routeId);
            if (route == null)
            {
                error = "The assigned road route does not exist: " + routeId;
                return false;
            }
            if (route.Sections == null || route.Sections.Count == 0)
            {
                error = "The assigned road route has no physical road sections.";
                return false;
            }

            Vector3 entrancePosition = AccessPoint.position;
            if (!IsFinite(entrancePosition))
            {
                error = "The work-site access point has a non-finite world position.";
                return false;
            }

            float closestDistance = float.PositiveInfinity;
            float closestRoadHalfWidth = 0f;
            bool foundRoadGeometry = false;
            for (int i = 0; i < route.Sections.Count; i++)
            {
                RoadSurfaceSection section = route.Sections[i];
                if (section == null ||
                    !section.TryFindClosestPoint(
                        entrancePosition, out _, out float distance, out float width))
                    continue;

                foundRoadGeometry = true;
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestRoadHalfWidth = Mathf.Max(2f, width) * 0.5f;
                }
            }

            if (!foundRoadGeometry)
            {
                error = "The assigned route has no usable road-section geometry.";
                return false;
            }

            float permittedDistance = closestRoadHalfWidth + maximumAccessDistanceMetres;
            if (closestDistance > permittedDistance)
            {
                error = "The work-site entrance is " + closestDistance.ToString("0.0") +
                    " m from the route centreline; the permitted access envelope is " +
                    permittedDistance.ToString("0.0") + " m.";
                return false;
            }

            return true;
        }

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);

        private static bool IsFinite(Vector3 value) =>
            IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
    }
}
