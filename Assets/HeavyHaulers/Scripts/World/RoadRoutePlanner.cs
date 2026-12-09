using System;
using System.Collections.Generic;

namespace HeavyHaulers.World
{
    public enum RoadRoutePlanStatus
    {
        Success,
        MissingCatalog,
        MissingStartRoute,
        MissingDestinationRoute,
        NoPath
    }

    public sealed class RoadRoutePlan
    {
        private readonly List<string> routeIds;
        private readonly List<string> connectionIds;

        public RoadRoutePlanStatus Status { get; }
        public IReadOnlyList<string> RouteIds => routeIds;
        public IReadOnlyList<string> ConnectionIds => connectionIds;
        public bool IsSuccessful => Status == RoadRoutePlanStatus.Success;

        internal RoadRoutePlan(RoadRoutePlanStatus status, List<string> routes = null,
            List<string> connections = null)
        {
            Status = status;
            routeIds = routes ?? new List<string>();
            connectionIds = connections ?? new List<string>();
        }
    }

    /// <summary>
    /// Finds a route through the authored road graph. Each route connection has equal
    /// provisional cost; physical distance and terrain costs are intentionally not inferred.
    /// </summary>
    public sealed class RoadRoutePlanner
    {
        private readonly RoadNetworkCatalog catalog;

        public RoadRoutePlanner(RoadNetworkCatalog catalog)
        {
            this.catalog = catalog;
        }

        public RoadRoutePlan FindPlan(string startRouteId, string destinationRouteId)
        {
            if (catalog == null)
                return new RoadRoutePlan(RoadRoutePlanStatus.MissingCatalog);

            if (catalog.FindRoute(startRouteId) == null)
                return new RoadRoutePlan(RoadRoutePlanStatus.MissingStartRoute);

            if (catalog.FindRoute(destinationRouteId) == null)
                return new RoadRoutePlan(RoadRoutePlanStatus.MissingDestinationRoute);

            if (string.Equals(startRouteId, destinationRouteId, StringComparison.Ordinal))
                return new RoadRoutePlan(RoadRoutePlanStatus.Success,
                    new List<string> { startRouteId }, new List<string>());

            var visited = new HashSet<string>(StringComparer.Ordinal);
            var previousRoute = new Dictionary<string, string>(StringComparer.Ordinal);
            var previousConnection = new Dictionary<string, string>(StringComparer.Ordinal);
            var pending = new Queue<string>();

            visited.Add(startRouteId);
            pending.Enqueue(startRouteId);

            while (pending.Count > 0)
            {
                string currentRouteId = pending.Dequeue();
                for (int i = 0; i < catalog.Connections.Count; i++)
                {
                    RoadRouteConnection connection = catalog.Connections[i];
                    if (connection == null || string.IsNullOrWhiteSpace(connection.ConnectionId))
                        continue;

                    string nextRouteId = null;
                    if (string.Equals(connection.FromRouteId, currentRouteId, StringComparison.Ordinal))
                    {
                        nextRouteId = connection.ToRouteId;
                    }
                    else if (connection.Bidirectional &&
                        string.Equals(connection.ToRouteId, currentRouteId, StringComparison.Ordinal))
                    {
                        nextRouteId = connection.FromRouteId;
                    }

                    if (string.IsNullOrWhiteSpace(nextRouteId) ||
                        catalog.FindRoute(nextRouteId) == null ||
                        !visited.Add(nextRouteId))
                        continue;

                    previousRoute[nextRouteId] = currentRouteId;
                    previousConnection[nextRouteId] = connection.ConnectionId;

                    if (string.Equals(nextRouteId, destinationRouteId, StringComparison.Ordinal))
                        return BuildPlan(startRouteId, destinationRouteId, previousRoute, previousConnection);

                    pending.Enqueue(nextRouteId);
                }
            }

            return new RoadRoutePlan(RoadRoutePlanStatus.NoPath);
        }

        private static RoadRoutePlan BuildPlan(string startRouteId, string destinationRouteId,
            Dictionary<string, string> previousRoute, Dictionary<string, string> previousConnection)
        {
            var routeIds = new List<string> { destinationRouteId };
            var connectionIds = new List<string>();
            string currentRouteId = destinationRouteId;

            while (!string.Equals(currentRouteId, startRouteId, StringComparison.Ordinal))
            {
                connectionIds.Add(previousConnection[currentRouteId]);
                currentRouteId = previousRoute[currentRouteId];
                routeIds.Add(currentRouteId);
            }

            routeIds.Reverse();
            connectionIds.Reverse();
            return new RoadRoutePlan(RoadRoutePlanStatus.Success, routeIds, connectionIds);
        }
    }
}
