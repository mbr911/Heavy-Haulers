using System;
using UnityEngine;

namespace HeavyHaulers.World
{
    public enum RoadNavigationState
    {
        NoDestination,
        OnRoadNetwork,
        OffRouteMovingTowardDestination,
        OffRouteMovingAwayOrStable,
        RejoinedRoadNetwork,
        DestinationRouteUnavailable
    }

    public struct RoadNavigationSnapshot
    {
        public RoadNavigationState State { get; }
        public string NearestRouteId { get; }
        public float DistanceToNearestRoadMetres { get; }
        public float DistanceToDestinationRouteMetres { get; }
        public Vector3 NearestRoadPoint { get; }
        public Vector3 DestinationDirection { get; }
        public RoadRoutePlan SuggestedPlan { get; }

        public RoadNavigationSnapshot(RoadNavigationState state, string nearestRouteId,
            float distanceToNearestRoadMetres, float distanceToDestinationRouteMetres,
            Vector3 nearestRoadPoint, Vector3 destinationDirection, RoadRoutePlan suggestedPlan)
        {
            State = state;
            NearestRouteId = nearestRouteId;
            DistanceToNearestRoadMetres = distanceToNearestRoadMetres;
            DistanceToDestinationRouteMetres = distanceToDestinationRouteMetres;
            NearestRoadPoint = nearestRoadPoint;
            DestinationDirection = destinationDirection;
            SuggestedPlan = suggestedPlan;
        }
    }

    /// <summary>
    /// Tracks a truck against authored road centerlines. Off-road movement remains unrestricted.
    /// This component does not claim that terrain between two points is traversable.
    /// </summary>
    public sealed class RoadNavigationTracker : MonoBehaviour
    {
        [SerializeField] private RoadNetworkCatalog catalog;
        [SerializeField] private Transform truck;
        [SerializeField] private string destinationRouteId;
        [SerializeField, Min(1f)] private float roadCaptureDistanceMetres = 12f;
        [SerializeField, Min(0.1f)] private float movementTrendThresholdMetres = 1f;
        [SerializeField, Min(0.05f)] private float updateIntervalSeconds = 0.25f;

        private float updateTimer;
        private float previousDestinationDistance = float.PositiveInfinity;
        private bool wasOffRoad;
        private RoadNavigationSnapshot snapshot;

        public RoadNavigationSnapshot Snapshot => snapshot;
        public Transform Truck => truck;
        public string DestinationRouteId => destinationRouteId;

        public bool TryGetDestinationPoint(out Vector3 point)
        {
            point = Vector3.zero;
            RoadRouteDefinition destination = catalog != null ? catalog.FindRoute(destinationRouteId) : null;
            return destination != null && TryFindNearestPoint(destination, truck != null ? truck.position : Vector3.zero, out point);
        }
        public event Action<RoadNavigationSnapshot> NavigationUpdated;

        public void SetDestination(string routeId)
        {
            destinationRouteId = routeId;
            previousDestinationDistance = float.PositiveInfinity;
            wasOffRoad = false;
            EvaluateNow();
        }

        public void SetNetworkAndDestination(RoadNetworkCatalog network, string routeId)
        {
            catalog = network;
            SetDestination(routeId);
        }

        public void SetTruck(Transform truckTransform)
        {
            truck = truckTransform;
            EvaluateNow();
        }

        private void Update()
        {
            if (truck == null || catalog == null)
                return;

            updateTimer -= Time.deltaTime;
            if (updateTimer > 0f)
                return;

            updateTimer = Mathf.Max(0.05f, updateIntervalSeconds);
            EvaluateNow();
        }

        public RoadNavigationSnapshot EvaluateNow()
        {
            if (catalog == null || truck == null)
                return Publish(new RoadNavigationSnapshot(RoadNavigationState.DestinationRouteUnavailable,
                    null, float.PositiveInfinity, float.PositiveInfinity, Vector3.zero, Vector3.zero, null));

            RoadRouteDefinition destination = catalog.FindRoute(destinationRouteId);
            if (destination == null)
            {
                wasOffRoad = false;
                return Publish(new RoadNavigationSnapshot(RoadNavigationState.NoDestination,
                    null, float.PositiveInfinity, float.PositiveInfinity, Vector3.zero, Vector3.zero, null));
            }

            FindNearestRoute(truck.position, out string nearestRouteId,
                out Vector3 nearestRoadPoint, out float roadDistance);

            if (!TryFindNearestPoint(destination, truck.position, out Vector3 destinationPoint))
            {
                wasOffRoad = false;
                return Publish(new RoadNavigationSnapshot(RoadNavigationState.DestinationRouteUnavailable,
                    null, float.PositiveInfinity, float.PositiveInfinity, Vector3.zero, Vector3.zero, null));
            }

            Vector3 destinationOffset = destinationPoint - truck.position;
            float destinationDistance = destinationOffset.magnitude;
            Vector3 destinationDirection = destinationDistance > 0.001f
                ? destinationOffset / destinationDistance
                : Vector3.zero;

            bool onKnownRoad = !string.IsNullOrEmpty(nearestRouteId) &&
                roadDistance <= Mathf.Max(1f, roadCaptureDistanceMetres);

            RoadNavigationState state;
            RoadRoutePlan suggestedPlan = null;

            if (onKnownRoad)
            {
                bool rejoined = wasOffRoad;
                state = rejoined ? RoadNavigationState.RejoinedRoadNetwork :
                    RoadNavigationState.OnRoadNetwork;
                wasOffRoad = false;
                if (!string.Equals(nearestRouteId, destinationRouteId, StringComparison.Ordinal))
                    suggestedPlan = new RoadRoutePlanner(catalog).FindPlan(nearestRouteId, destinationRouteId);
                else
                    suggestedPlan = new RoadRoutePlanner(catalog).FindPlan(destinationRouteId, destinationRouteId);
            }
            else
            {
                bool movingTowardDestination = !float.IsPositiveInfinity(previousDestinationDistance) &&
                    destinationDistance < previousDestinationDistance - Mathf.Max(0.1f, movementTrendThresholdMetres);
                state = movingTowardDestination
                    ? RoadNavigationState.OffRouteMovingTowardDestination
                    : RoadNavigationState.OffRouteMovingAwayOrStable;
                wasOffRoad = true;
            }

            previousDestinationDistance = destinationDistance;
            return Publish(new RoadNavigationSnapshot(state, nearestRouteId, roadDistance,
                destinationDistance, nearestRoadPoint, destinationDirection, suggestedPlan));
        }

        private RoadNavigationSnapshot Publish(RoadNavigationSnapshot value)
        {
            snapshot = value;
            NavigationUpdated?.Invoke(snapshot);
            return snapshot;
        }

        private void FindNearestRoute(Vector3 position, out string routeId,
            out Vector3 nearestPoint, out float nearestDistance)
        {
            routeId = null;
            nearestPoint = Vector3.zero;
            nearestDistance = float.PositiveInfinity;

            for (int routeIndex = 0; routeIndex < catalog.Routes.Count; routeIndex++)
            {
                RoadRouteDefinition route = catalog.Routes[routeIndex];
                if (route == null)
                    continue;

                if (!TryFindNearestPoint(route, position, out Vector3 point))
                    continue;

                float distance = Vector3.Distance(position, point);
                if (distance >= nearestDistance)
                    continue;

                nearestDistance = distance;
                nearestPoint = point;
                routeId = route.RouteId;
            }
        }

        private static bool TryFindNearestPoint(RoadRouteDefinition route, Vector3 position,
            out Vector3 nearest)
        {
            nearest = Vector3.zero;
            float nearestSqrDistance = float.PositiveInfinity;
            for (int sectionIndex = 0; sectionIndex < route.Sections.Count; sectionIndex++)
            {
                RoadSurfaceSection section = route.Sections[sectionIndex];
                if (section == null || section.ControlPoints == null)
                    continue;

                RoadControlPoint[] points = section.ControlPoints;
                for (int pointIndex = 0; pointIndex < points.Length - 1; pointIndex++)
                {
                    if (points[pointIndex] == null || points[pointIndex + 1] == null)
                        continue;

                    Vector3 start = section.transform.TransformPoint(points[pointIndex].localPosition);
                    Vector3 end = section.transform.TransformPoint(points[pointIndex + 1].localPosition);
                    Vector3 candidate = ClosestPointOnSegment(position, start, end);
                    float sqrDistance = (position - candidate).sqrMagnitude;
                    if (sqrDistance >= nearestSqrDistance)
                        continue;

                    nearestSqrDistance = sqrDistance;
                    nearest = candidate;
                }
            }
            return !float.IsPositiveInfinity(nearestSqrDistance);
        }

        private static Vector3 ClosestPointOnSegment(Vector3 point, Vector3 start, Vector3 end)
        {
            Vector3 segment = end - start;
            float lengthSquared = segment.sqrMagnitude;
            if (lengthSquared <= 0.000001f)
                return start;

            float t = Mathf.Clamp01(Vector3.Dot(point - start, segment) / lengthSquared);
            return start + segment * t;
        }

        private void OnValidate()
        {
            roadCaptureDistanceMetres = Mathf.Max(1f, roadCaptureDistanceMetres);
            movementTrendThresholdMetres = Mathf.Max(0.1f, movementTrendThresholdMetres);
            updateIntervalSeconds = Mathf.Max(0.05f, updateIntervalSeconds);
        }
    }
}
