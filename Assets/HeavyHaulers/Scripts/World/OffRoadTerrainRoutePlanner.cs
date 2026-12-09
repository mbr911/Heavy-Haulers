using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.World
{
    public enum OffRoadPlanStatus
    {
        Success,
        InvalidRequest,
        NoTraversablePath,
        SearchLimitReached,
        WorldStreamingPending,
        RouteCorridorLimitReached
    }

    [Serializable]
    public sealed class OffRoadRouteResult
    {
        public OffRoadPlanStatus Status { get; }
        public IReadOnlyList<Vector3> Points { get; }
        public float EstimatedCost { get; }
        public int ExpandedNodes { get; }

        public bool IsSuccessful => Status == OffRoadPlanStatus.Success;

        public OffRoadRouteResult(OffRoadPlanStatus status, List<Vector3> points, float cost, int expanded)
        {
            Status = status;
            Points = points ?? new List<Vector3>();
            EstimatedCost = cost;
            ExpandedNodes = expanded;
        }
    }

    /// <summary>
    /// Terrain-aware A* planner. It samples real colliders and never constrains vehicle movement.
    /// Surface tuning values are gameplay defaults, not factory vehicle capability data.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OffRoadTerrainRoutePlanner : MonoBehaviour
    {
        [SerializeField] private LayerMask groundMask = -1;
        [SerializeField] private RoadNavigationTracker navigationTracker;
        [SerializeField] private WorldChunkStreamer chunkStreamer;
        [SerializeField, Min(1f)] private float automaticRefreshSeconds = 12f;
        [SerializeField, Min(1f)] private float minimumTruckMovementForRefreshMetres = 12f;
        [SerializeField, Min(0.5f)] private float minimumDestinationMovementForRefreshMetres = 4f;
        [SerializeField, Min(0.5f)] private float failedRouteRetrySeconds = 3f;
        private float refreshTimer;
        private string lastDestinationRouteId;
        private Vector3 lastRouteStart;
        private Vector3 lastRouteDestination;
        private bool hasRouteRequest;
        public OffRoadRouteResult CurrentRoute { get; private set; }
        [SerializeField, Min(1f)] private float gridSpacingMetres = 8f;
        [SerializeField, Min(1f)] private float sampleRayHeightMetres = 120f;
        [SerializeField, Min(1f)] private float sampleRayDepthMetres = 260f;
        [SerializeField, Min(1f)] private float searchMarginMetres = 48f;
        [SerializeField, Min(100)] private int maximumExpandedNodes = 6000;
        [SerializeField, Min(128)] private int maximumTerrainPhysicsSamples = 12000;
        [SerializeField, Range(1f, 89f)] private float maximumSlopeDegrees = 28f;
        [SerializeField, Min(0f)] private float maximumStepHeightMetres = 1.1f;
        [SerializeField, Min(0f)] private float obstacleClearanceMetres = 1.8f;
        [SerializeField, Min(0.1f)] private float slopeCostMultiplier = 2.5f;
        [SerializeField, Min(0.1f)] private float softGroundCostMultiplier = 3f;
        [SerializeField, Min(0.1f)] private float lowGripCostMultiplier = 2f;
        [SerializeField] private bool smoothSuggestedPath = true;
        [SerializeField, Range(0.1f, 1f)] private float smoothingSampleSpacingFactor = 0.5f;
        [SerializeField, Min(32)] private int maximumSmoothingPhysicsSamples = 1024;

        private readonly Dictionary<Vector2Int, TerrainSample> samples = new Dictionary<Vector2Int, TerrainSample>();
        private readonly Dictionary<Vector2Int, SmoothingSample> smoothingSamples =
            new Dictionary<Vector2Int, SmoothingSample>();
        private float sampleReferenceHeight;
        public int LastGroundRaycastCount { get; private set; }
        public int LastClearanceCastCount { get; private set; }
        public int LastTerrainPhysicsSampleCount => samples.Count;
        public bool LastTerrainSampleBudgetReached { get; private set; }
        private bool terrainSampleBudgetReached;
        private bool worldCoverageMissing;
        public int LastSmoothingCacheHits { get; private set; }
        public int LastSmoothingPhysicsSampleCount => smoothingSamples.Count;

        private struct SmoothingSample
        {
            public float Height;
            public bool Walkable;
        }

        private struct TerrainSample
        {
            public Vector3 Position;
            public Vector3 Normal;
            public float Cost;
            public bool Walkable;
        }

        private sealed class Node
        {
            public Vector2Int Coordinate;
            public float G;
            public float F;
            public Node Parent;
            public int HeapIndex = -1;
        }

        private sealed class MinHeap
        {
            private readonly List<Node> items = new List<Node>();

            public int Count => items.Count;

            public void PushOrDecrease(Node node)
            {
                if (node.HeapIndex < 0)
                {
                    node.HeapIndex = items.Count;
                    items.Add(node);
                }
                SiftUp(node.HeapIndex);
            }

            public Node PopMin()
            {
                Node minimum = items[0];
                int lastIndex = items.Count - 1;
                Swap(0, lastIndex);
                items.RemoveAt(lastIndex);
                minimum.HeapIndex = -1;
                if (items.Count > 0)
                    SiftDown(0);
                return minimum;
            }

            private void SiftUp(int index)
            {
                while (index > 0)
                {
                    int parent = (index - 1) / 2;
                    if (items[parent].F <= items[index].F)
                        break;
                    Swap(parent, index);
                    index = parent;
                }
            }

            private void SiftDown(int index)
            {
                while (true)
                {
                    int left = index * 2 + 1;
                    if (left >= items.Count)
                        return;
                    int right = left + 1;
                    int smallest = right < items.Count && items[right].F < items[left].F
                        ? right : left;
                    if (items[index].F <= items[smallest].F)
                        return;
                    Swap(index, smallest);
                    index = smallest;
                }
            }

            private void Swap(int a, int b)
            {
                if (a == b)
                    return;
                Node temporary = items[a];
                items[a] = items[b];
                items[b] = temporary;
                items[a].HeapIndex = a;
                items[b].HeapIndex = b;
            }
        }

        private void Update()
        {
            if (navigationTracker == null || navigationTracker.Truck == null)
                return;

            RoadNavigationSnapshot snapshot = navigationTracker.Snapshot;
            bool offRoad = snapshot.State == RoadNavigationState.OffRouteMovingTowardDestination ||
                snapshot.State == RoadNavigationState.OffRouteMovingAwayOrStable;
            if (!offRoad)
            {
                if (chunkStreamer != null)
                    chunkStreamer.ClearRouteCorridor();
                CurrentRoute = null;
                lastDestinationRouteId = null;
                hasRouteRequest = false;
                refreshTimer = 0f;
                return;
            }

            refreshTimer -= Time.deltaTime;
            string destinationId = navigationTracker.DestinationRouteId;
            if (!navigationTracker.TryGetDestinationPoint(out Vector3 destinationPoint))
            {
                if (chunkStreamer != null)
                    chunkStreamer.ClearRouteCorridor();
                CurrentRoute = null;
                hasRouteRequest = false;
                return;
            }

            Vector3 truckPosition = navigationTracker.Truck.position;
            bool destinationChanged = !hasRouteRequest ||
                !string.Equals(destinationId, lastDestinationRouteId, StringComparison.Ordinal);
            bool truckMoved = hasRouteRequest && HasMeaningfulRouteMovement(
                lastRouteStart, truckPosition, minimumTruckMovementForRefreshMetres);
            bool destinationMoved = hasRouteRequest && HasMeaningfulRouteMovement(
                lastRouteDestination, destinationPoint, minimumDestinationMovementForRefreshMetres);

            // Replan immediately for meaningful movement or a new destination.
            // Otherwise, keep a slower safety refresh for dynamic terrain and obstacles.
            if (!destinationChanged && !truckMoved && !destinationMoved && refreshTimer > 0f)
                return;

            lastDestinationRouteId = destinationId;
            lastRouteStart = truckPosition;
            lastRouteDestination = destinationPoint;
            hasRouteRequest = true;
            if (chunkStreamer == null)
            {
                CurrentRoute = FindRoute(truckPosition, destinationPoint);
            }
            else if (!chunkStreamer.RequestRouteCorridor(truckPosition, destinationPoint))
            {
                CurrentRoute = new OffRoadRouteResult(OffRoadPlanStatus.RouteCorridorLimitReached, null, 0f, 0);
            }
            else if (!chunkStreamer.IsRouteCorridorLoaded)
            {
                CurrentRoute = new OffRoadRouteResult(OffRoadPlanStatus.WorldStreamingPending, null, 0f, 0);
            }
            else
            {
                CurrentRoute = FindRoute(truckPosition, destinationPoint);
            }

            refreshTimer = CurrentRoute != null && CurrentRoute.IsSuccessful
                ? Mathf.Max(1f, automaticRefreshSeconds)
                : CurrentRoute != null && CurrentRoute.Status == OffRoadPlanStatus.WorldStreamingPending
                    ? 0.5f
                    : Mathf.Max(0.5f, failedRouteRetrySeconds);
        }

        public OffRoadRouteResult FindRoute(Vector3 start, Vector3 destination)
        {
            samples.Clear();
            smoothingSamples.Clear();
            LastGroundRaycastCount = 0;
            LastClearanceCastCount = 0;
            LastSmoothingCacheHits = 0;
            terrainSampleBudgetReached = false;
            worldCoverageMissing = false;
            LastTerrainSampleBudgetReached = false;

            if (!IsFinite(start) || !IsFinite(destination))
                return new OffRoadRouteResult(OffRoadPlanStatus.InvalidRequest, null, 0f, 0);

            float spacing = Mathf.Max(1f, gridSpacingMetres);
            Vector2Int startCell = ToCell(start, spacing);
            Vector2Int goalCell = ToCell(destination, spacing);
            int margin = Mathf.CeilToInt(Mathf.Max(1f, searchMarginMetres) / spacing);
            int minX = Mathf.Min(startCell.x, goalCell.x) - margin;
            int maxX = Mathf.Max(startCell.x, goalCell.x) + margin;
            int minZ = Mathf.Min(startCell.y, goalCell.y) - margin;
            int maxZ = Mathf.Max(startCell.y, goalCell.y) + margin;

            sampleReferenceHeight = Mathf.Max(start.y, destination.y);
            TerrainSample startSample = Sample(startCell, spacing);
            TerrainSample goalSample = Sample(goalCell, spacing);
            if (terrainSampleBudgetReached)
                return CreateSearchLimitResult(0);
            if (worldCoverageMissing)
                return new OffRoadRouteResult(OffRoadPlanStatus.RouteCorridorLimitReached, null, 0f, 0);
            if (!startSample.Walkable || !goalSample.Walkable)
                return new OffRoadRouteResult(OffRoadPlanStatus.NoTraversablePath, null, 0f, 0);

            var open = new MinHeap();
            var nodes = new Dictionary<Vector2Int, Node>();
            var closed = new HashSet<Vector2Int>();
            Node first = new Node { Coordinate = startCell, G = 0f, F = Heuristic(startCell, goalCell, spacing) };
            open.PushOrDecrease(first);
            nodes.Add(startCell, first);

            int expanded = 0;
            while (open.Count > 0 && expanded < Mathf.Max(100, maximumExpandedNodes))
            {
                Node current = open.PopMin();
                if (current.Coordinate == goalCell)
                    return BuildResult(current, start, destination, spacing, expanded);

                closed.Add(current.Coordinate);
                expanded++;
                TerrainSample currentSample = Sample(current.Coordinate, spacing);

                for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (dx == 0 && dz == 0) continue;
                    Vector2Int nextCoordinate = current.Coordinate + new Vector2Int(dx, dz);
                    if (nextCoordinate.x < minX || nextCoordinate.x > maxX ||
                        nextCoordinate.y < minZ || nextCoordinate.y > maxZ ||
                        closed.Contains(nextCoordinate))
                        continue;

                    TerrainSample nextSample = Sample(nextCoordinate, spacing);
                    if (terrainSampleBudgetReached)
                        return CreateSearchLimitResult(expanded);
                    if (!nextSample.Walkable)
                        continue;

                    if (dx != 0 && dz != 0)
                    {
                        Vector2Int sideX = current.Coordinate + new Vector2Int(dx, 0);
                        Vector2Int sideZ = current.Coordinate + new Vector2Int(0, dz);
                        bool sideXWalkable = Sample(sideX, spacing).Walkable;
                        if (terrainSampleBudgetReached)
                            return CreateSearchLimitResult(expanded);
                        bool sideZWalkable = Sample(sideZ, spacing).Walkable;
                        if (terrainSampleBudgetReached)
                            return CreateSearchLimitResult(expanded);
                        if (!CanTraverseDiagonal(sideXWalkable, sideZWalkable))
                            continue;
                    }

                    float horizontal = spacing * (dx != 0 && dz != 0 ? 1.41421356f : 1f);
                    float elevation = Mathf.Abs(nextSample.Position.y - currentSample.Position.y);
                    if (elevation > maximumStepHeightMetres)
                        continue;

                    float edgeCost = horizontal * (1f + nextSample.Cost) +
                        elevation * slopeCostMultiplier;
                    float tentativeG = current.G + edgeCost;
                    if (!nodes.TryGetValue(nextCoordinate, out Node next))
                    {
                        next = new Node { Coordinate = nextCoordinate, G = float.PositiveInfinity };
                        nodes.Add(nextCoordinate, next);
                    }
                    if (tentativeG >= next.G)
                        continue;

                    next.Parent = current;
                    next.G = tentativeG;
                    next.F = tentativeG + Heuristic(nextCoordinate, goalCell, spacing);
                    open.PushOrDecrease(next);
                }
            }

            if (expanded >= maximumExpandedNodes || terrainSampleBudgetReached)
                return CreateSearchLimitResult(expanded);
            if (worldCoverageMissing)
                return new OffRoadRouteResult(OffRoadPlanStatus.RouteCorridorLimitReached, null, 0f, expanded);
            return new OffRoadRouteResult(OffRoadPlanStatus.NoTraversablePath, null, 0f, expanded);
        }

        private TerrainSample Sample(Vector2Int coordinate, float spacing)
        {
            if (samples.TryGetValue(coordinate, out TerrainSample cached))
                return cached;

            if (samples.Count >= Mathf.Max(128, maximumTerrainPhysicsSamples))
            {
                terrainSampleBudgetReached = true;
                LastTerrainSampleBudgetReached = true;
                return new TerrainSample { Walkable = false };
            }

            Vector3 position = new Vector3(coordinate.x * spacing,
                sampleReferenceHeight + sampleRayHeightMetres, coordinate.y * spacing);
            TerrainSample result = new TerrainSample { Walkable = false };
            if (chunkStreamer != null && !chunkStreamer.IsWorldPositionLoaded(position))
            {
                worldCoverageMissing = true;
                samples[coordinate] = result;
                return result;
            }
            LastGroundRaycastCount++;
            if (Physics.Raycast(position, Vector3.down, out RaycastHit hit,
                sampleRayDepthMetres, groundMask, QueryTriggerInteraction.Ignore))
            {
                float slope = Vector3.Angle(hit.normal, Vector3.up);
                LastClearanceCastCount++;
                bool blocked = Physics.SphereCast(hit.point + Vector3.up * 0.15f,
                    0.35f, Vector3.up, out RaycastHit obstacle,
                    obstacleClearanceMetres, groundMask, QueryTriggerInteraction.Ignore);
                if (hit.collider != null && !blocked && slope <= maximumSlopeDegrees)
                {
                    SurfaceGripSurface surface = hit.collider.GetComponentInParent<SurfaceGripSurface>();
                    SurfaceGrip profile = surface != null ? surface.Profile : null;
                    float grip = profile != null ? Mathf.Clamp(profile.forwardGrip, 0.05f, 2f) : 0.65f;
                    float resistance = profile != null ? Mathf.Clamp01(profile.rollingResistance) : 0.08f;
                    float sink = profile != null ? Mathf.Clamp01(profile.sinkFactor) : 0.1f;
                    float gripPenalty = (1f / grip) * lowGripCostMultiplier;
                    float softPenalty = (resistance + sink) * softGroundCostMultiplier;
                    float slopePenalty = Mathf.Pow(slope / Mathf.Max(1f, maximumSlopeDegrees), 2f) *
                        slopeCostMultiplier;
                    result = new TerrainSample
                    {
                        Position = hit.point,
                        Normal = hit.normal,
                        Cost = gripPenalty + softPenalty + slopePenalty,
                        Walkable = true
                    };
                }
            }

            samples[coordinate] = result;
            return result;
        }

        private OffRoadRouteResult CreateSearchLimitResult(int expanded)
        {
            return new OffRoadRouteResult(OffRoadPlanStatus.SearchLimitReached, null, 0f, expanded);
        }

        private OffRoadRouteResult BuildResult(Node goal, Vector3 start, Vector3 destination,
            float spacing, int expanded)
        {
            var reversed = new List<Vector3>();
            Node cursor = goal;
            while (cursor != null)
            {
                TerrainSample sample = Sample(cursor.Coordinate, spacing);
                reversed.Add(sample.Position);
                cursor = cursor.Parent;
            }
            reversed.Reverse();
            if (reversed.Count > 0)
            {
                reversed[0] = start;
                reversed[reversed.Count - 1] = destination;
            }
            List<Vector3> output = smoothSuggestedPath ? SmoothPath(reversed, spacing) : reversed;
            return new OffRoadRouteResult(OffRoadPlanStatus.Success, output, goal.G, expanded);
        }


        private List<Vector3> SmoothPath(List<Vector3> source, float spacing)
        {
            if (source == null || source.Count < 3)
                return source ?? new List<Vector3>();

            var smoothed = new List<Vector3> { source[0] };
            int anchor = 0;
            float sampleSpacing = Mathf.Max(0.5f, spacing * smoothingSampleSpacingFactor);
            while (anchor < source.Count - 1)
            {
                int furthest = anchor + 1;
                for (int candidate = source.Count - 1; candidate > anchor + 1; candidate--)
                {
                    if (HasClearTerrainLine(source[anchor], source[candidate], sampleSpacing))
                    {
                        furthest = candidate;
                        break;
                    }

                    if (smoothingSamples.Count >= Mathf.Max(32, maximumSmoothingPhysicsSamples))
                        break;
                }
                smoothed.Add(source[furthest]);
                anchor = furthest;
            }
            return smoothed;
        }

        private bool HasClearTerrainLine(Vector3 start, Vector3 end, float sampleSpacing)
        {
            float distance = Vector2.Distance(new Vector2(start.x, start.z), new Vector2(end.x, end.z));
            int count = Mathf.Max(1, Mathf.CeilToInt(distance / sampleSpacing));
            float previousHeight = 0f;
            for (int i = 0; i <= count; i++)
            {
                Vector3 point = Vector3.Lerp(start, end, i / (float)count);
                if (!TryGetSmoothingSample(point, out SmoothingSample sample) || !sample.Walkable)
                    return false;

                if (i > 0 && Mathf.Abs(sample.Height - previousHeight) > maximumStepHeightMetres)
                    return false;
                previousHeight = sample.Height;
            }
            return true;
        }

        private bool TryGetSmoothingSample(Vector3 point, out SmoothingSample sample)
        {
            const float cachePrecision = 100f;
            Vector2Int key = new Vector2Int(
                Mathf.RoundToInt(point.x * cachePrecision),
                Mathf.RoundToInt(point.z * cachePrecision));
            if (smoothingSamples.TryGetValue(key, out sample))
            {
                LastSmoothingCacheHits++;
                return true;
            }

            if (smoothingSamples.Count >= Mathf.Max(32, maximumSmoothingPhysicsSamples))
            {
                sample = default;
                return false;
            }

            Vector3 quantizedPoint = new Vector3(key.x / cachePrecision, 0f, key.y / cachePrecision);
            Vector3 rayOrigin = new Vector3(quantizedPoint.x,
                sampleReferenceHeight + sampleRayHeightMetres, quantizedPoint.z);
            LastGroundRaycastCount++;
            sample = new SmoothingSample { Walkable = false };
            if (!Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit,
                sampleRayDepthMetres, groundMask, QueryTriggerInteraction.Ignore) || hit.collider == null)
            {
                smoothingSamples.Add(key, sample);
                return true;
            }

            if (Vector3.Angle(hit.normal, Vector3.up) > maximumSlopeDegrees)
            {
                smoothingSamples.Add(key, sample);
                return true;
            }

            LastClearanceCastCount++;
            bool blocked = Physics.SphereCast(hit.point + Vector3.up * 0.15f,
                0.35f, Vector3.up, out RaycastHit obstacle, obstacleClearanceMetres,
                groundMask, QueryTriggerInteraction.Ignore);
            sample = new SmoothingSample { Height = hit.point.y, Walkable = !blocked };
            smoothingSamples.Add(key, sample);
            return true;
        }

        public static bool CanSmoothSegment(IList<bool> walkableSamples,
            IList<float> heightSamples, float maximumStep)
        {
            if (walkableSamples == null || heightSamples == null || walkableSamples.Count == 0 ||
                walkableSamples.Count != heightSamples.Count || maximumStep < 0f)
                return false;
            for (int i = 0; i < walkableSamples.Count; i++)
            {
                if (!walkableSamples[i] || float.IsNaN(heightSamples[i]) || float.IsInfinity(heightSamples[i]))
                    return false;
                if (i > 0 && Mathf.Abs(heightSamples[i] - heightSamples[i - 1]) > maximumStep)
                    return false;
            }
            return true;
        }

        private static Vector2Int ToCell(Vector3 point, float spacing)
        {
            return new Vector2Int(Mathf.RoundToInt(point.x / spacing), Mathf.RoundToInt(point.z / spacing));
        }

        public static bool CanTraverseDiagonal(bool xSideWalkable, bool zSideWalkable)
        {
            return xSideWalkable && zSideWalkable;
        }

        private static float Heuristic(Vector2Int a, Vector2Int b, float spacing)
        {
            int dx = Mathf.Abs(a.x - b.x);
            int dz = Mathf.Abs(a.y - b.y);
            int diagonal = Mathf.Min(dx, dz);
            int straight = Mathf.Max(dx, dz) - diagonal;
            return spacing * (diagonal * 1.41421356f + straight);
        }

        private static bool IsFinite(Vector3 value)
        {
            return !(float.IsNaN(value.x) || float.IsNaN(value.y) || float.IsNaN(value.z) ||
                float.IsInfinity(value.x) || float.IsInfinity(value.y) || float.IsInfinity(value.z));
        }

        public static bool HasMeaningfulRouteMovement(Vector3 previousPosition,
            Vector3 currentPosition, float thresholdMetres)
        {
            if (!IsFinite(previousPosition) || !IsFinite(currentPosition))
                return true;
            return Vector3.Distance(previousPosition, currentPosition) >= Mathf.Max(0.1f, thresholdMetres);
        }

        private void OnValidate()
        {
            gridSpacingMetres = Mathf.Max(1f, gridSpacingMetres);
            sampleRayHeightMetres = Mathf.Max(1f, sampleRayHeightMetres);
            sampleRayDepthMetres = Mathf.Max(sampleRayHeightMetres, sampleRayDepthMetres);
            searchMarginMetres = Mathf.Max(1f, searchMarginMetres);
            maximumExpandedNodes = Mathf.Max(100, maximumExpandedNodes);
            maximumTerrainPhysicsSamples = Mathf.Max(128, maximumTerrainPhysicsSamples);
            maximumSlopeDegrees = Mathf.Clamp(maximumSlopeDegrees, 1f, 89f);
            automaticRefreshSeconds = Mathf.Max(1f, automaticRefreshSeconds);
            minimumTruckMovementForRefreshMetres = Mathf.Max(1f, minimumTruckMovementForRefreshMetres);
            minimumDestinationMovementForRefreshMetres =
                Mathf.Max(0.5f, minimumDestinationMovementForRefreshMetres);
            failedRouteRetrySeconds = Mathf.Max(0.5f, failedRouteRetrySeconds);
            smoothingSampleSpacingFactor = Mathf.Clamp(smoothingSampleSpacingFactor, 0.1f, 1f);
            maximumSmoothingPhysicsSamples = Mathf.Max(32, maximumSmoothingPhysicsSamples);
        }
    }
}
