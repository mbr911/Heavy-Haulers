using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.World
{
    /// <summary>
    /// Draws the latest known graph route and a short off-road bearing cue.
    /// The bearing cue is intentionally not drawn all the way to the destination.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RoadNavigationRouteView : MonoBehaviour
    {
        [SerializeField] private RoadNavigationTracker tracker;
        [SerializeField] private RoadNetworkCatalog catalog;
        [SerializeField] private LineRenderer routeLine;
        [SerializeField] private LineRenderer destinationBearingLine;
        [SerializeField] private Transform truckMarker;
        [SerializeField, Min(1)] private int samplesPerControlSpan = 8;
        [SerializeField, Min(0.5f)] private float bearingCueLengthMetres = 8f;
        [SerializeField] private float lineHeightOffsetMetres = 0.15f;

        private string displayedPlanKey;
        private RoadNavigationState currentState = RoadNavigationState.NoDestination;

        public RoadNavigationState CurrentState => currentState;
        public Transform TruckMarker => truckMarker;

        private void OnEnable()
        {
            if (tracker == null)
                return;

            tracker.NavigationUpdated += HandleNavigationUpdated;
            HandleNavigationUpdated(tracker.Snapshot);
        }

        private void OnDisable()
        {
            if (tracker != null)
                tracker.NavigationUpdated -= HandleNavigationUpdated;
        }

        public void RefreshFromSnapshot(RoadNavigationSnapshot snapshot)
        {
            HandleNavigationUpdated(snapshot);
        }

        private void HandleNavigationUpdated(RoadNavigationSnapshot snapshot)
        {
            currentState = snapshot.State;

            if (snapshot.State == RoadNavigationState.NoDestination ||
                snapshot.State == RoadNavigationState.DestinationRouteUnavailable)
            {
                if (routeLine != null)
                    routeLine.enabled = false;
                displayedPlanKey = null;
            }

            if (snapshot.SuggestedPlan != null && snapshot.SuggestedPlan.IsSuccessful)
                UpdateRouteLine(snapshot.SuggestedPlan);

            UpdateBearingCue(snapshot);
        }

        private void UpdateRouteLine(RoadRoutePlan plan)
        {
            if (routeLine == null || catalog == null || plan == null || !plan.IsSuccessful)
                return;

            string planKey = string.Join("|", plan.RouteIds);
            if (planKey == displayedPlanKey)
                return;

            var positions = new List<Vector3>();
            for (int routeIndex = 0; routeIndex < plan.RouteIds.Count; routeIndex++)
            {
                RoadRouteDefinition route = catalog.FindRoute(plan.RouteIds[routeIndex]);
                if (route == null)
                    continue;

                for (int sectionIndex = 0; sectionIndex < route.Sections.Count; sectionIndex++)
                {
                    Vector3[] sectionPoints = SampleSection(route.Sections[sectionIndex], samplesPerControlSpan);
                    int first = positions.Count > 0 && sectionPoints.Length > 0 ? 1 : 0;
                    for (int pointIndex = first; pointIndex < sectionPoints.Length; pointIndex++)
                        positions.Add(sectionPoints[pointIndex] + Vector3.up * lineHeightOffsetMetres);
                }
            }

            routeLine.positionCount = positions.Count;
            if (positions.Count > 0)
                routeLine.SetPositions(positions.ToArray());
            routeLine.enabled = positions.Count >= 2;
            displayedPlanKey = planKey;
        }

        private void UpdateBearingCue(RoadNavigationSnapshot snapshot)
        {
            if (destinationBearingLine == null)
                return;

            bool showCue = snapshot.State == RoadNavigationState.OffRouteMovingTowardDestination ||
                snapshot.State == RoadNavigationState.OffRouteMovingAwayOrStable;

            destinationBearingLine.enabled = showCue && truckMarker != null &&
                snapshot.DestinationDirection.sqrMagnitude > 0.001f;
            if (!destinationBearingLine.enabled)
                return;

            Vector3 start = truckMarker.position + Vector3.up * lineHeightOffsetMetres;
            Vector3 end = start + snapshot.DestinationDirection.normalized * bearingCueLengthMetres;
            destinationBearingLine.positionCount = 2;
            destinationBearingLine.SetPosition(0, start);
            destinationBearingLine.SetPosition(1, end);
        }

        public static Vector3[] SampleSection(RoadSurfaceSection section, int samplesPerSpan)
        {
            if (section == null || section.ControlPoints == null || section.ControlPoints.Length < 2)
                return new Vector3[0];

            RoadControlPoint[] controls = section.ControlPoints;
            int steps = Mathf.Max(1, samplesPerSpan);
            var result = new List<Vector3>((controls.Length - 1) * steps + 1);

            for (int span = 0; span < controls.Length - 1; span++)
            {
                RoadControlPoint p0 = controls[Mathf.Max(0, span - 1)];
                RoadControlPoint p1 = controls[span];
                RoadControlPoint p2 = controls[span + 1];
                RoadControlPoint p3 = controls[Mathf.Min(controls.Length - 1, span + 2)];
                if (p0 == null || p1 == null || p2 == null || p3 == null)
                    continue;

                int firstStep = span == 0 ? 0 : 1;
                for (int step = firstStep; step <= steps; step++)
                {
                    float t = step / (float)steps;
                    Vector3 local = CatmullRom(p0.localPosition, p1.localPosition,
                        p2.localPosition, p3.localPosition, t);
                    result.Add(section.transform.TransformPoint(local));
                }
            }

            return result.ToArray();
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private void OnValidate()
        {
            samplesPerControlSpan = Mathf.Max(1, samplesPerControlSpan);
            bearingCueLengthMetres = Mathf.Max(0.5f, bearingCueLengthMetres);
        }
    }
}