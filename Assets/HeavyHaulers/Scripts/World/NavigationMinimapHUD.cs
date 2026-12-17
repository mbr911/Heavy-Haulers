using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.World
{
    /// <summary>
    /// Creates a borderless, softly faded navigation minimap under an existing screen-space Canvas.
    /// Assign a navigation tracker, road catalog and active truck before enabling this component.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NavigationMinimapHUD : MonoBehaviour
    {
        [SerializeField] private RoadNavigationTracker tracker;
        [SerializeField] private RoadNetworkCatalog catalog;
        [SerializeField] private Transform truck;
        [SerializeField] private OffRoadTerrainRoutePlanner offRoadPlanner;
        [SerializeField] private float mapRangeMetres = 180f;
        [SerializeField] private float mapCameraHeightMetres = 260f;
        [SerializeField] private int mapResolution = 512;
        [SerializeField] private LayerMask mapCullingMask = -1;
        [SerializeField] private Vector2 mapSize = new Vector2(357f, 357f);
        [SerializeField] private Vector2 screenOffset = new Vector2(37f, 37f);
        [SerializeField] private Color routeColor = new Color(0.08f, 0.62f, 1f, 0.96f);
        [SerializeField] private Color destinationColor = new Color(1f, 0.78f, 0.12f, 1f);

        private Camera mapCamera;
        private RenderTexture mapTexture;
        private RawImage mapImage;
        private NavigationMinimapLineGraphic routeGraphic;
        private NavigationMinimapLineGraphic bearingGraphic;
        private NavigationMinimapLineGraphic offRoadGraphic;
        private NavigationMinimapMarkerGraphic truckMarker;
        private NavigationMinimapMarkerGraphic destinationMarker;
        private Material fadeMaterial;
        private readonly List<Vector3> routeWorldSegments = new List<Vector3>();
        private string displayedPlanKey;

        public Camera MapCamera => mapCamera;
        public RawImage MapImage => mapImage;

        public void Configure(RoadNavigationTracker navigationTracker, RoadNetworkCatalog roadCatalog,
            Transform truckTransform)
        {
            if (tracker != null)
                tracker.NavigationUpdated -= HandleNavigationUpdated;
            tracker = navigationTracker;
            catalog = roadCatalog;
            truck = truckTransform;
            if (isActiveAndEnabled && tracker != null)
            {
                tracker.NavigationUpdated += HandleNavigationUpdated;
                HandleNavigationUpdated(tracker.Snapshot);
            }
        }

        public void ConfigureTruck(Transform truckTransform)
        {
            truck = truckTransform;
            if (tracker != null)
                tracker.SetTruck(truckTransform);

            if (isActiveAndEnabled && tracker != null)
                HandleNavigationUpdated(tracker.Snapshot);
        }

        public string[] GetSetupWarnings()
        {
            var warnings = new List<string>();
            if (GetComponentInParent<Canvas>() == null)
                warnings.Add("Place the minimap under a Canvas.");
            if (tracker == null)
                warnings.Add("Assign a RoadNavigationTracker.");
            if (catalog == null)
                warnings.Add("Assign the active RoadNetworkCatalog.");
            if (truck == null)
                warnings.Add("Assign the active truck Transform.");
            if (offRoadPlanner == null)
                warnings.Add("Assign an OffRoadTerrainRoutePlanner to display terrain-aware shortcuts.");
            if (Shader.Find("HeavyHaulers/Navigation/Soft Fade Map") == null)
                warnings.Add("The soft-fade shader is missing or not included in the build.");
            return warnings.ToArray();
        }

        private void OnEnable()
        {
            BuildView();
            if (tracker != null)
            {
                tracker.NavigationUpdated += HandleNavigationUpdated;
                HandleNavigationUpdated(tracker.Snapshot);
            }
        }

        private void LateUpdate()
        {
            if (truck == null || mapCamera == null)
                return;

            mapCamera.transform.position = truck.position + Vector3.up * Mathf.Max(20f, mapCameraHeightMetres);
            mapCamera.transform.rotation = Quaternion.Euler(90f, truck.eulerAngles.y, 0f);
            mapCamera.orthographicSize = Mathf.Max(10f, mapRangeMetres);
            UpdateBearing();
            UpdateOffRoadProjection();
            UpdateDestinationMarker(tracker != null ? tracker.Snapshot : default(RoadNavigationSnapshot));
            UpdateRouteProjection();
        }

        private void OnDisable()
        {
            if (tracker != null)
                tracker.NavigationUpdated -= HandleNavigationUpdated;
            ReleaseView();
        }

        private void BuildView()
        {
            if (mapImage != null || GetComponentInParent<Canvas>() == null)
                return;

            RectTransform root = transform as RectTransform;
            if (root == null)
                return;

            root.anchorMin = Vector2.one;
            root.anchorMax = Vector2.one;
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = new Vector2(
                -(screenOffset.x + mapSize.x * 0.5f),
                -(screenOffset.y + mapSize.y * 0.5f));
            root.sizeDelta = mapSize;

            GameObject mapObject = new GameObject("FadedWorldMap", typeof(RectTransform), typeof(RawImage));
            mapObject.transform.SetParent(transform, false);
            RectTransform mapRect = mapObject.GetComponent<RectTransform>();
            Stretch(mapRect);
            mapImage = mapObject.GetComponent<RawImage>();
            mapImage.raycastTarget = false;

            Shader fadeShader = Shader.Find("HeavyHaulers/Navigation/Soft Fade Map");
            if (fadeShader != null)
            {
                fadeMaterial = new Material(fadeShader);
                mapImage.material = fadeMaterial;
            }

            mapTexture = new RenderTexture(Mathf.Clamp(mapResolution, 128, 2048),
                Mathf.Clamp(mapResolution, 128, 2048), 16, RenderTextureFormat.ARGB32)
            {
                name = "HeavyHaulers_Minimap_RT",
                useMipMap = false,
                autoGenerateMips = false
            };
            mapTexture.Create();
            mapImage.texture = mapTexture;

            GameObject cameraObject = new GameObject("MinimapCamera", typeof(Camera));
            mapCamera = cameraObject.GetComponent<Camera>();
            mapCamera.targetTexture = mapTexture;
            mapCamera.orthographic = true;
            mapCamera.orthographicSize = Mathf.Max(10f, mapRangeMetres);
            mapCamera.clearFlags = CameraClearFlags.SolidColor;
            mapCamera.backgroundColor = new Color(0.08f, 0.09f, 0.1f, 1f);
            mapCamera.cullingMask = mapCullingMask & ~(1 << 5);
            mapCamera.depth = -100f;
            mapCamera.enabled = true;

            routeGraphic = CreateLine("RouteLine", routeColor, 5f);
            bearingGraphic = CreateLine("DestinationBearing", destinationColor, 3f);
            offRoadGraphic = CreateLine("OffRoadSuggestedPath", new Color(1f, 0.58f, 0.12f, 0.98f), 4f);
            destinationMarker = CreateMarker("DestinationMarker", destinationColor, 15f, false);
            truckMarker = CreateMarker("TruckDirection", Color.white, 20f, true);
        }

        private NavigationMinimapLineGraphic CreateLine(string objectName, Color color, float width)
        {
            GameObject lineObject = new GameObject(objectName, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(NavigationMinimapLineGraphic));
            lineObject.transform.SetParent(transform, false);
            RectTransform rect = lineObject.GetComponent<RectTransform>();
            Stretch(rect);
            NavigationMinimapLineGraphic graphic = lineObject.GetComponent<NavigationMinimapLineGraphic>();
            graphic.color = color;
            graphic.LineWidth = width;
            graphic.raycastTarget = false;
            return graphic;
        }

        private NavigationMinimapMarkerGraphic CreateMarker(string objectName, Color color,
            float size, bool arrow)
        {
            GameObject markerObject = new GameObject(objectName, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(NavigationMinimapMarkerGraphic));
            markerObject.transform.SetParent(transform, false);
            RectTransform rect = markerObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(size, size);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            NavigationMinimapMarkerGraphic graphic = markerObject.GetComponent<NavigationMinimapMarkerGraphic>();
            graphic.color = color;
            graphic.IsArrow = arrow;
            graphic.raycastTarget = false;
            return graphic;
        }

        private void HandleNavigationUpdated(RoadNavigationSnapshot snapshot)
        {
            if (routeGraphic == null)
                return;

            if (snapshot.SuggestedPlan != null && snapshot.SuggestedPlan.IsSuccessful)
                DrawPlan(snapshot.SuggestedPlan);
            if (snapshot.State == RoadNavigationState.NoDestination ||
                snapshot.State == RoadNavigationState.DestinationRouteUnavailable)
            {
                routeGraphic.Clear();
                routeWorldSegments.Clear();
                displayedPlanKey = null;
                destinationMarker.gameObject.SetActive(false);
            }
            else
            {
                destinationMarker.gameObject.SetActive(true);
            }
            UpdateBearing();
            UpdateOffRoadProjection();
            UpdateDestinationMarker(snapshot);
            UpdateRouteProjection();
        }

        private void UpdateDestinationMarker(RoadNavigationSnapshot snapshot)
        {
            if (destinationMarker == null || truck == null)
                return;

            bool hasDestination = snapshot.State != RoadNavigationState.NoDestination &&
                snapshot.State != RoadNavigationState.DestinationRouteUnavailable &&
                snapshot.DestinationDirection.sqrMagnitude > 0.001f;
            destinationMarker.gameObject.SetActive(hasDestination);
            if (!hasDestination)
                return;

            Vector3 localDirection = Quaternion.Inverse(Quaternion.Euler(0f, truck.eulerAngles.y, 0f)) *
                snapshot.DestinationDirection;
            Vector2 direction = new Vector2(localDirection.x, localDirection.z).normalized;
            float distanceFraction = Mathf.Clamp(snapshot.DistanceToDestinationRouteMetres /
                Mathf.Max(10f, mapRangeMetres), 0f, 0.88f);
            RectTransform markerRect = destinationMarker.rectTransform;
            markerRect.anchoredPosition = new Vector2(direction.x * distanceFraction * mapSize.x * 0.5f,
                direction.y * distanceFraction * mapSize.y * 0.5f);
        }

        private void DrawPlan(RoadRoutePlan plan)
        {
            if (catalog == null || plan == null || !plan.IsSuccessful)
                return;

            string key = string.Join("|", plan.RouteIds);
            if (key == displayedPlanKey)
                return;

            routeWorldSegments.Clear();
            for (int routeIndex = 0; routeIndex < plan.RouteIds.Count; routeIndex++)
            {
                RoadRouteDefinition route = catalog.FindRoute(plan.RouteIds[routeIndex]);
                if (route == null)
                    continue;

                for (int sectionIndex = 0; sectionIndex < route.Sections.Count; sectionIndex++)
                {
                    Vector3[] samples = RoadNavigationRouteView.SampleSection(route.Sections[sectionIndex], 8);
                    for (int i = 0; i < samples.Length - 1; i++)
                    {
                        routeWorldSegments.Add(samples[i]);
                        routeWorldSegments.Add(samples[i + 1]);
                    }
                }
            }
            displayedPlanKey = key;
            UpdateRouteProjection();
        }

        private void UpdateRouteProjection()
        {
            if (routeGraphic == null || truck == null)
                return;

            var visibleSegments = new List<Vector2>();
            for (int i = 0; i + 1 < routeWorldSegments.Count; i += 2)
            {
                Vector2 a = WorldToMap(routeWorldSegments[i]);
                Vector2 b = WorldToMap(routeWorldSegments[i + 1]);
                if (TryClipSegmentToMap(a, b, out Vector2 clippedA, out Vector2 clippedB))
                {
                    visibleSegments.Add(clippedA);
                    visibleSegments.Add(clippedB);
                }
            }
            routeGraphic.SetSegments(visibleSegments);
        }

        private void UpdateOffRoadProjection()
        {
            if (offRoadGraphic == null || offRoadPlanner == null || truck == null ||
                offRoadPlanner.CurrentRoute == null || !offRoadPlanner.CurrentRoute.IsSuccessful)
            {
                if (offRoadGraphic != null) offRoadGraphic.Clear();
                return;
            }

            var segments = new List<Vector2>();
            IReadOnlyList<Vector3> worldPoints = offRoadPlanner.CurrentRoute.Points;
            for (int i = 0; i + 1 < worldPoints.Count; i++)
            {
                Vector2 a = WorldToMap(worldPoints[i]);
                Vector2 b = WorldToMap(worldPoints[i + 1]);
                if (TryClipSegmentToMap(a, b, out Vector2 clippedA, out Vector2 clippedB))
                {
                    segments.Add(clippedA);
                    segments.Add(clippedB);
                }
            }
            offRoadGraphic.SetSegments(segments);
        }

        private void UpdateBearing()
        {
            if (truck == null || bearingGraphic == null || tracker == null)
                return;

            RoadNavigationSnapshot snapshot = tracker.Snapshot;
            bool offRoad = snapshot.State == RoadNavigationState.OffRouteMovingTowardDestination ||
                snapshot.State == RoadNavigationState.OffRouteMovingAwayOrStable;
            if (!offRoad || snapshot.DestinationDirection.sqrMagnitude < 0.001f)
            {
                bearingGraphic.Clear();
                return;
            }

            Vector3 localDirection = Quaternion.Inverse(Quaternion.Euler(0f, truck.eulerAngles.y, 0f)) *
                snapshot.DestinationDirection;
            Vector2 direction = new Vector2(localDirection.x, localDirection.z).normalized;
            bearingGraphic.SetPoints(new[] { Vector2.zero, direction * 0.72f });
        }

        private Vector2 WorldToMap(Vector3 worldPosition)
        {
            if (truck == null)
                return Vector2.zero;

            return WorldToMapCoordinates(worldPosition, truck.position, truck.eulerAngles.y, mapRangeMetres);
        }

        public static Vector2 WorldToMapCoordinates(Vector3 worldPosition, Vector3 truckPosition,
            float truckYawDegrees, float rangeMetres)
        {
            Vector3 local = Quaternion.Inverse(Quaternion.Euler(0f, truckYawDegrees, 0f)) *
                (worldPosition - truckPosition);
            float range = Mathf.Max(10f, rangeMetres);
            return new Vector2(local.x / range, local.z / range);
        }

        public static bool TryClipSegmentToMap(Vector2 start, Vector2 end,
            out Vector2 clippedStart, out Vector2 clippedEnd)
        {
            clippedStart = start;
            clippedEnd = end;
            if (!IsFinite(start) || !IsFinite(end))
                return false;

            Vector2 delta = end - start;
            float tMin = 0f;
            float tMax = 1f;
            if (!ClipBoundary(-delta.x, start.x + 1f, ref tMin, ref tMax) ||
                !ClipBoundary(delta.x, 1f - start.x, ref tMin, ref tMax) ||
                !ClipBoundary(-delta.y, start.y + 1f, ref tMin, ref tMax) ||
                !ClipBoundary(delta.y, 1f - start.y, ref tMin, ref tMax))
                return false;

            clippedStart = start + delta * tMin;
            clippedEnd = start + delta * tMax;
            return true;
        }

        private static bool ClipBoundary(float p, float q, ref float tMin, ref float tMax)
        {
            if (Mathf.Abs(p) < 0.000001f)
                return q >= 0f;
            float ratio = q / p;
            if (p < 0f)
            {
                if (ratio > tMax) return false;
                if (ratio > tMin) tMin = ratio;
            }
            else
            {
                if (ratio < tMin) return false;
                if (ratio < tMax) tMax = ratio;
            }
            return true;
        }

        private static bool IsFinite(Vector2 value)
        {
            return !(float.IsNaN(value.x) || float.IsNaN(value.y) ||
                float.IsInfinity(value.x) || float.IsInfinity(value.y));
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void ReleaseView()
        {
            if (mapCamera != null)
                Destroy(mapCamera.gameObject);
            if (mapImage != null)
                Destroy(mapImage.gameObject);
            if (routeGraphic != null)
                Destroy(routeGraphic.gameObject);
            if (bearingGraphic != null)
                Destroy(bearingGraphic.gameObject);
            if (offRoadGraphic != null)
                Destroy(offRoadGraphic.gameObject);
            if (truckMarker != null)
                Destroy(truckMarker.gameObject);
            if (destinationMarker != null)
                Destroy(destinationMarker.gameObject);
            if (mapTexture != null)
            {
                mapTexture.Release();
                Destroy(mapTexture);
            }
            if (fadeMaterial != null)
                Destroy(fadeMaterial);
            mapCamera = null;
            mapTexture = null;
            mapImage = null;
            routeGraphic = null;
            bearingGraphic = null;
            offRoadGraphic = null;
            truckMarker = null;
            destinationMarker = null;
            fadeMaterial = null;
        }

        private void OnValidate()
        {
            mapRangeMetres = Mathf.Max(10f, mapRangeMetres);
            mapCameraHeightMetres = Mathf.Max(20f, mapCameraHeightMetres);
            mapResolution = Mathf.Clamp(mapResolution, 128, 2048);
            mapSize.x = Mathf.Max(120f, mapSize.x);
            mapSize.y = Mathf.Max(120f, mapSize.y);
        }
    }

    /// <summary>
    /// Draws a screen-space polyline using a thin quad for each segment.
    /// Points are normalized to the minimap rectangle, with the origin at its center.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class NavigationMinimapLineGraphic : Graphic
    {
        [SerializeField, Min(1f)] private float lineWidth = 4f;
        private readonly List<Vector2> points = new List<Vector2>();
        private bool disjointSegments;

        public float LineWidth { get => lineWidth; set { lineWidth = Mathf.Max(1f, value); SetVerticesDirty(); } }

        public void SetPoints(IList<Vector2> values)
        {
            disjointSegments = false;
            points.Clear();
            if (values != null)
                for (int i = 0; i < values.Count; i++)
                    points.Add(values[i]);
            SetVerticesDirty();
        }

        public void SetSegments(IList<Vector2> endpoints)
        {
            disjointSegments = true;
            points.Clear();
            if (endpoints != null)
                for (int i = 0; i + 1 < endpoints.Count; i += 2)
                {
                    points.Add(endpoints[i]);
                    points.Add(endpoints[i + 1]);
                }
            SetVerticesDirty();
        }

        public void Clear()
        {
            points.Clear();
            disjointSegments = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (points.Count < 2)
                return;

            Rect rect = GetPixelAdjustedRect();
            int step = disjointSegments ? 2 : 1;
            for (int i = 0; i + 1 < points.Count; i += step)
            {
                Vector2 a = NormalizedToLocal(points[i], rect);
                Vector2 b = NormalizedToLocal(points[i + 1], rect);
                Vector2 delta = b - a;
                if (delta.sqrMagnitude < 0.01f)
                    continue;

                Vector2 normal = new Vector2(-delta.y, delta.x).normalized * (lineWidth * 0.5f);
                int index = vh.currentVertCount;
                AddVertex(vh, a - normal);
                AddVertex(vh, a + normal);
                AddVertex(vh, b + normal);
                AddVertex(vh, b - normal);
                vh.AddTriangle(index, index + 1, index + 2);
                vh.AddTriangle(index, index + 2, index + 3);
            }
        }

        private static Vector2 NormalizedToLocal(Vector2 point, Rect rect)
        {
            return new Vector2(rect.center.x + point.x * rect.width * 0.5f,
                rect.center.y + point.y * rect.height * 0.5f);
        }

        private void AddVertex(VertexHelper vh, Vector2 position)
        {
            UIVertex vertex = UIVertex.simpleVert;
            vertex.color = color;
            vertex.position = position;
            vh.AddVert(vertex);
        }
    }

    /// <summary>
    /// Minimal geometric marker; the truck marker is a forward-pointing triangle.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class NavigationMinimapMarkerGraphic : Graphic
    {
        public bool IsArrow { get; set; }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            Vector2 center = rect.center;
            if (IsArrow)
            {
                vh.AddVert(new Vector3(center.x, rect.yMax, 0f), color, Vector2.zero);
                vh.AddVert(new Vector3(rect.xMin, rect.yMin, 0f), color, Vector2.zero);
                vh.AddVert(new Vector3(rect.xMax, rect.yMin, 0f), color, Vector2.zero);
                vh.AddTriangle(0, 1, 2);
            }
            else
            {
                const int segments = 20;
                vh.AddVert(center, color, Vector2.zero);
                for (int i = 0; i < segments; i++)
                {
                    float angle = i * Mathf.PI * 2f / segments;
                    vh.AddVert(new Vector3(center.x + Mathf.Cos(angle) * rect.width * 0.5f,
                        center.y + Mathf.Sin(angle) * rect.height * 0.5f, 0f), color, Vector2.zero);
                }
                for (int i = 0; i < segments; i++)
                    vh.AddTriangle(0, i + 1, (i + 1) % segments + 1);
            }
        }
    }
}
