using HeavyHaulers.World;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class RoadRoutePlannerTests
    {
        [Test]
        public void FindsShortestRouteAcrossConnectedRoads()
        {
            RoadNetworkCatalog catalog = CreateCatalog(
                new[] { CreateRoute("A"), CreateRoute("B"), CreateRoute("C"), CreateRoute("D") },
                new[]
                {
                    CreateConnection("A-B", "A", "B", true),
                    CreateConnection("B-D", "B", "D", true),
                    CreateConnection("A-C", "A", "C", true),
                    CreateConnection("C-D", "C", "D", true)
                });

            RoadRoutePlan plan = new RoadRoutePlanner(catalog).FindPlan("A", "D");

            Assert.That(plan.Status, Is.EqualTo(RoadRoutePlanStatus.Success));
            Assert.That(plan.RouteIds.Count, Is.EqualTo(3));
            Assert.That(plan.ConnectionIds.Count, Is.EqualTo(2));
            Assert.That(plan.RouteIds[0], Is.EqualTo("A"));
            Assert.That(plan.RouteIds[2], Is.EqualTo("D"));
            Assert.That(plan.ConnectionIds[0], Is.EqualTo("A-B"));

            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void DoesNotTraverseOneWayConnectionBackwards()
        {
            RoadNetworkCatalog catalog = CreateCatalog(
                new[] { CreateRoute("A"), CreateRoute("B") },
                new[] { CreateConnection("A-to-B", "A", "B", false) });

            RoadRoutePlanner planner = new RoadRoutePlanner(catalog);

            Assert.That(planner.FindPlan("A", "B").IsSuccessful, Is.True);
            Assert.That(planner.FindPlan("B", "A").Status, Is.EqualTo(RoadRoutePlanStatus.NoPath));

            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void AllowsReverseTravelOnBidirectionalConnection()
        {
            RoadNetworkCatalog catalog = CreateCatalog(
                new[] { CreateRoute("A"), CreateRoute("B") },
                new[] { CreateConnection("A-B", "A", "B", true) });

            RoadRoutePlan plan = new RoadRoutePlanner(catalog).FindPlan("B", "A");

            Assert.That(plan.IsSuccessful, Is.True);
            Assert.That(plan.RouteIds[0], Is.EqualTo("B"));
            Assert.That(plan.RouteIds[1], Is.EqualTo("A"));
            Assert.That(plan.ConnectionIds[0], Is.EqualTo("A-B"));

            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void HandlesSameRouteAndMissingOrDisconnectedRoutes()
        {
            RoadNetworkCatalog catalog = CreateCatalog(
                new[] { CreateRoute("A"), CreateRoute("B") },
                new RoadRouteConnection[0]);
            RoadRoutePlanner planner = new RoadRoutePlanner(catalog);

            RoadRoutePlan same = planner.FindPlan("A", "A");
            Assert.That(same.IsSuccessful, Is.True);
            Assert.That(same.RouteIds.Count, Is.EqualTo(1));
            Assert.That(same.ConnectionIds, Is.Empty);
            Assert.That(planner.FindPlan("unknown", "A").Status,
                Is.EqualTo(RoadRoutePlanStatus.MissingStartRoute));
            Assert.That(planner.FindPlan("A", "unknown").Status,
                Is.EqualTo(RoadRoutePlanStatus.MissingDestinationRoute));
            Assert.That(planner.FindPlan("A", "B").Status,
                Is.EqualTo(RoadRoutePlanStatus.NoPath));
            Assert.That(new RoadRoutePlanner(null).FindPlan("A", "B").Status,
                Is.EqualTo(RoadRoutePlanStatus.MissingCatalog));

            Object.DestroyImmediate(catalog);
        }

        private static RoadNetworkCatalog CreateCatalog(RoadRouteDefinition[] routes,
            RoadRouteConnection[] connections)
        {
            RoadNetworkCatalog catalog = ScriptableObject.CreateInstance<RoadNetworkCatalog>();
            SetField(catalog, "routes", routes);
            SetField(catalog, "connections", connections);
            return catalog;
        }

        private static RoadRouteDefinition CreateRoute(string id)
        {
            var route = new RoadRouteDefinition();
            SetField(route, "routeId", id);
            return route;
        }

        private static RoadRouteConnection CreateConnection(string id, string from, string to,
            bool bidirectional)
        {
            var connection = new RoadRouteConnection();
            SetField(connection, "connectionId", id);
            SetField(connection, "fromRouteId", from);
            SetField(connection, "toRouteId", to);
            SetField(connection, "bidirectional", bidirectional);
            return connection;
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
