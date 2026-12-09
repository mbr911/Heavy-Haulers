using HeavyHaulers.World;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class RoadNavigationTrackerTests
    {
        [Test]
        public void TracksOffRoadMovementAndRejoinsKnownRoadNetwork()
        {
            RoadSurfaceSection routeASection = CreateSection("RouteASection",
                new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 10f));
            RoadSurfaceSection routeBSection = CreateSection("RouteBSection",
                new Vector3(20f, 0f, 0f), new Vector3(20f, 0f, 10f));
            RoadNetworkCatalog catalog = ScriptableObject.CreateInstance<RoadNetworkCatalog>();
            RoadRouteDefinition routeA = CreateRoute("A", routeASection);
            RoadRouteDefinition routeB = CreateRoute("B", routeBSection);
            var connection = new RoadRouteConnection();
            SetField(connection, "connectionId", "A-B");
            SetField(connection, "fromRouteId", "A");
            SetField(connection, "toRouteId", "B");
            SetField(connection, "bidirectional", true);
            SetField(catalog, "routes", new[] { routeA, routeB });
            SetField(catalog, "connections", new[] { connection });

            GameObject truck = new GameObject("Truck");
            truck.transform.position = new Vector3(4f, 0f, 5f);
            GameObject trackerObject = new GameObject("NavigationTracker");
            RoadNavigationTracker tracker = trackerObject.AddComponent<RoadNavigationTracker>();
            SetField(tracker, "catalog", catalog);
            SetField(tracker, "truck", truck.transform);
            SetField(tracker, "destinationRouteId", "B");
            SetField(tracker, "roadCaptureDistanceMetres", 2f);
            SetField(tracker, "movementTrendThresholdMetres", 0.5f);

            RoadNavigationSnapshot initial = tracker.EvaluateNow();
            Assert.That(initial.State, Is.EqualTo(RoadNavigationState.OffRouteMovingAwayOrStable));
            Assert.That(initial.NearestRouteId, Is.EqualTo("A"));

            truck.transform.position = new Vector3(5f, 0f, 5f);
            RoadNavigationSnapshot shortcut = tracker.EvaluateNow();
            Assert.That(shortcut.State, Is.EqualTo(RoadNavigationState.OffRouteMovingTowardDestination));
            Assert.That(shortcut.DestinationDirection.x, Is.GreaterThan(0f));

            truck.transform.position = new Vector3(1f, 0f, 5f);
            RoadNavigationSnapshot rejoined = tracker.EvaluateNow();
            Assert.That(rejoined.State, Is.EqualTo(RoadNavigationState.RejoinedRoadNetwork));
            Assert.That(rejoined.NearestRouteId, Is.EqualTo("A"));
            Assert.That(rejoined.SuggestedPlan, Is.Not.Null);
            Assert.That(rejoined.SuggestedPlan.IsSuccessful, Is.True);

            Object.DestroyImmediate(trackerObject);
            Object.DestroyImmediate(truck);
            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(routeASection.gameObject);
            Object.DestroyImmediate(routeBSection.gameObject);
        }

        [Test]
        public void ReportsMissingDestinationWithoutConstrainingTruck()
        {
            RoadNetworkCatalog catalog = ScriptableObject.CreateInstance<RoadNetworkCatalog>();
            GameObject truck = new GameObject("Truck");
            GameObject trackerObject = new GameObject("NavigationTracker");
            RoadNavigationTracker tracker = trackerObject.AddComponent<RoadNavigationTracker>();
            SetField(tracker, "catalog", catalog);
            SetField(tracker, "truck", truck.transform);
            SetField(tracker, "destinationRouteId", "not-authored");

            Assert.That(tracker.EvaluateNow().State, Is.EqualTo(RoadNavigationState.NoDestination));

            Object.DestroyImmediate(trackerObject);
            Object.DestroyImmediate(truck);
            Object.DestroyImmediate(catalog);
        }

        private static RoadSurfaceSection CreateSection(string objectName, Vector3 start, Vector3 end)
        {
            GameObject go = new GameObject(objectName);
            RoadSurfaceSection section = go.AddComponent<RoadSurfaceSection>();
            section.ControlPoints[0].localPosition = start;
            section.ControlPoints[1].localPosition = end;
            return section;
        }

        private static RoadRouteDefinition CreateRoute(string id, params RoadSurfaceSection[] sections)
        {
            var route = new RoadRouteDefinition();
            SetField(route, "routeId", id);
            SetField(route, "sections", sections);
            return route;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Missing serialized field {fieldName}.");
            field.SetValue(target, value);
        }
    }
}
