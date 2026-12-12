using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.World
{
    [Serializable]
    public sealed class RoadRouteDefinition
    {
        [SerializeField] private string routeId;
        [SerializeField] private string startRegionId;
        [SerializeField] private string endRegionId;
        [SerializeField] private bool isTwoWay = true;
        [SerializeField] private RoadSurfaceSection[] sections = Array.Empty<RoadSurfaceSection>();

        public string RouteId => routeId;
        public string StartRegionId => startRegionId;
        public string EndRegionId => endRegionId;
        public bool IsTwoWay => isTwoWay;
        public IReadOnlyList<RoadSurfaceSection> Sections => sections ?? Array.Empty<RoadSurfaceSection>();
    }

    [Serializable]
    public sealed class RoadRouteConnection
    {
        [SerializeField] private string connectionId;
        [SerializeField] private string fromRouteId;
        [SerializeField] private string toRouteId;
        [SerializeField] private string junctionId;
        [SerializeField] private bool bidirectional = true;

        public string ConnectionId => connectionId;
        public string FromRouteId => fromRouteId;
        public string ToRouteId => toRouteId;
        public string JunctionId => junctionId;
        public bool Bidirectional => bidirectional;
    }

    [CreateAssetMenu(fileName = "RoadNetworkCatalog", menuName = "Heavy Haulers/World/Road Network Catalog")]
    public sealed class RoadNetworkCatalog : ScriptableObject
    {
        [SerializeField] private RoadRouteDefinition[] routes = Array.Empty<RoadRouteDefinition>();
        [SerializeField] private RoadRouteConnection[] connections = Array.Empty<RoadRouteConnection>();
        [SerializeField] private RoadJunction[] junctions = Array.Empty<RoadJunction>();

        public IReadOnlyList<RoadRouteDefinition> Routes => routes ?? Array.Empty<RoadRouteDefinition>();
        public IReadOnlyList<RoadRouteConnection> Connections => connections ?? Array.Empty<RoadRouteConnection>();
        public IReadOnlyList<RoadJunction> Junctions => junctions ?? Array.Empty<RoadJunction>();

        public RoadRouteDefinition FindRoute(string routeId)
        {
            if (string.IsNullOrWhiteSpace(routeId) || routes == null) return null;
            for (int i = 0; i < routes.Length; i++)
                if (routes[i] != null && string.Equals(routes[i].RouteId, routeId, StringComparison.Ordinal))
                    return routes[i];
            return null;
        }

        public RoadJunction FindJunction(string junctionId)
        {
            if (string.IsNullOrWhiteSpace(junctionId) || junctions == null) return null;
            for (int i = 0; i < junctions.Length; i++)
                if (junctions[i] != null && string.Equals(junctions[i].JunctionId, junctionId, StringComparison.Ordinal))
                    return junctions[i];
            return null;
        }

        public List<string> Validate(WorldRegionCatalog regionCatalog,
            float sectionJoinToleranceMetres = 0.75f, float widthToleranceMetres = 1f)
        {
            List<string> issues = Validate(sectionJoinToleranceMetres, widthToleranceMetres);
            if (regionCatalog == null)
            {
                issues.Add("A world region catalog is required to validate route endpoints.");
                return issues;
            }

            if (routes == null)
                return issues;

            for (int i = 0; i < routes.Length; i++)
            {
                RoadRouteDefinition route = routes[i];
                if (route == null)
                    continue;
                if (regionCatalog.FindRegion(route.StartRegionId) == null)
                    issues.Add("Route '" + route.RouteId + "' references missing start region '" + route.StartRegionId + "'.");
                if (regionCatalog.FindRegion(route.EndRegionId) == null)
                    issues.Add("Route '" + route.RouteId + "' references missing end region '" + route.EndRegionId + "'.");
            }
            return issues;
        }

        public List<string> Validate(float sectionJoinToleranceMetres = 0.75f, float widthToleranceMetres = 1f)
        {
            var issues = new List<string>();
            var routeIds = new HashSet<string>(StringComparer.Ordinal);
            var connectionIds = new HashSet<string>(StringComparer.Ordinal);
            var junctionIds = new HashSet<string>(StringComparer.Ordinal);

            if (routes == null || routes.Length == 0)
                issues.Add("The road network has no routes.");

            if (routes != null)
            {
                for (int i = 0; i < routes.Length; i++)
                {
                    RoadRouteDefinition route = routes[i];
                    if (route == null)
                    {
                        issues.Add($"Route entry {i} is null.");
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(route.RouteId))
                        issues.Add($"Route entry {i} has no route ID.");
                    else if (!routeIds.Add(route.RouteId))
                        issues.Add($"Duplicate route ID: {route.RouteId}.");


                    if (string.IsNullOrWhiteSpace(route.StartRegionId))
                        issues.Add($"Route '{route.RouteId}' has no start region ID.");
                    if (string.IsNullOrWhiteSpace(route.EndRegionId))
                        issues.Add($"Route '{route.RouteId}' has no end region ID.");

                    if (route.Sections.Count == 0)
                        issues.Add($"Route '{route.RouteId}' has no road sections.");

                    for (int sectionIndex = 0; sectionIndex < route.Sections.Count; sectionIndex++)
                    {
                        RoadSurfaceSection section = route.Sections[sectionIndex];
                        if (section == null)
                        {
                            issues.Add($"Route '{route.RouteId}' has a missing section at index {sectionIndex}.");
                            continue;
                        }

                        if (sectionIndex > 0 && route.Sections[sectionIndex - 1] != null)
                            ValidateSectionJoin(route.RouteId, route.Sections[sectionIndex - 1], section,
                                sectionJoinToleranceMetres, widthToleranceMetres, issues);
                    }
                }
            }

            if (junctions != null)
            {
                for (int i = 0; i < junctions.Length; i++)
                {
                    RoadJunction junction = junctions[i];
                    if (junction == null)
                    {
                        issues.Add($"Junction entry {i} is null.");
                        continue;
                    }
                    if (string.IsNullOrWhiteSpace(junction.JunctionId))
                        issues.Add($"Junction entry {i} has no junction ID.");
                    else if (!junctionIds.Add(junction.JunctionId))
                        issues.Add($"Duplicate junction ID: {junction.JunctionId}.");
                    if (junction.Approaches.Count < 3)
                        issues.Add($"Junction '{junction.JunctionId}' has fewer than three approaches.");
                }
            }

            if (connections != null)
            {
                for (int i = 0; i < connections.Length; i++)
                {
                    RoadRouteConnection connection = connections[i];
                    if (connection == null)
                    {
                        issues.Add($"Connection entry {i} is null.");
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(connection.ConnectionId))
                        issues.Add($"Connection entry {i} has no connection ID.");
                    else if (!connectionIds.Add(connection.ConnectionId))
                        issues.Add($"Duplicate connection ID: {connection.ConnectionId}.");

                    if (string.IsNullOrWhiteSpace(connection.JunctionId))
                        issues.Add($"Connection '{connection.ConnectionId}' has no junction ID.");
                    else if (FindJunction(connection.JunctionId) == null)
                        issues.Add($"Connection '{connection.ConnectionId}' references missing junction '{connection.JunctionId}'.");
                    if (FindRoute(connection.FromRouteId) == null)
                        issues.Add($"Connection '{connection.ConnectionId}' references missing route '{connection.FromRouteId}'.");
                    if (FindRoute(connection.ToRouteId) == null)
                        issues.Add($"Connection '{connection.ConnectionId}' references missing route '{connection.ToRouteId}'.");
                    if (!string.IsNullOrWhiteSpace(connection.FromRouteId) &&
                        string.Equals(connection.FromRouteId, connection.ToRouteId, StringComparison.Ordinal))
                        issues.Add($"Connection '{connection.ConnectionId}' connects a route to itself.");
                }
            }

            return issues;
        }

        private static void ValidateSectionJoin(string routeId, RoadSurfaceSection previous,
            RoadSurfaceSection next, float positionTolerance, float widthTolerance, List<string> issues)
        {
            RoadControlPoint[] previousPoints = previous.ControlPoints;
            RoadControlPoint[] nextPoints = next.ControlPoints;
            if (previousPoints == null || previousPoints.Length < 2 || nextPoints == null || nextPoints.Length < 2)
            {
                issues.Add($"Route '{routeId}' contains a section without two valid control points.");
                return;
            }

            RoadControlPoint end = previousPoints[previousPoints.Length - 1];
            RoadControlPoint start = nextPoints[0];
            if (end == null || start == null)
            {
                issues.Add($"Route '{routeId}' contains a null endpoint control point.");
                return;
            }

            Vector3 worldEnd = previous.transform.TransformPoint(end.localPosition);
            Vector3 worldStart = next.transform.TransformPoint(start.localPosition);
            if (Vector3.Distance(worldEnd, worldStart) > Mathf.Max(0f, positionTolerance))
                issues.Add($"Route '{routeId}' has a gap or offset between sections '{previous.name}' and '{next.name}'.");

            if (Mathf.Abs(end.widthMetres - start.widthMetres) > Mathf.Max(0f, widthTolerance))
                issues.Add($"Route '{routeId}' changes width abruptly between sections '{previous.name}' and '{next.name}'.");
        }
    }
}
