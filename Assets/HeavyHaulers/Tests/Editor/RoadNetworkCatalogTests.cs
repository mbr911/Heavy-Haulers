using HeavyHaulers.World;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class RoadNetworkCatalogTests
    {
        [Test]
        public void CatalogFindsRoutesAndAcceptsConnectedSections()
        {
            RoadSurfaceSection first = CreateSection("First", Vector3.zero, new Vector3(0f, 0f, 10f));
            RoadSurfaceSection second = CreateSection("Second", new Vector3(0f, 0f, 10f), new Vector3(0f, 0f, 20f));
            RoadNetworkCatalog catalog = ScriptableObject.CreateInstance<RoadNetworkCatalog>();
            SetRoutes(catalog, new[] { CreateRoute("north-link", first, second) });

            Assert.That(catalog.FindRoute("north-link"), Is.Not.Null);
            Assert.That(catalog.Validate(), Is.Empty);

            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(first.gameObject);
            Object.DestroyImmediate(second.gameObject);
        }


        [Test]
        public void CatalogRequiresRouteRegionEndpoints()
        {
            RoadSurfaceSection section = CreateSection("UnassignedRoute", Vector3.zero, new Vector3(0f, 0f, 10f));
            RoadNetworkCatalog catalog = ScriptableObject.CreateInstance<RoadNetworkCatalog>();
            RoadRouteDefinition route = CreateRoute("unassigned", section);
            SetField(route, "startRegionId", string.Empty);
            SetField(route, "endRegionId", null);
            SetRoutes(catalog, new[] { route });

            var issues = catalog.Validate();
            Assert.That(issues.Exists(issue => issue.Contains("no start region ID")), Is.True);
            Assert.That(issues.Exists(issue => issue.Contains("no end region ID")), Is.True);

            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(section.gameObject);
        }

        [Test]
        public void CatalogReportsMissingSectionAndDuplicateRouteIds()
        {
            RoadSurfaceSection section = CreateSection("Only", Vector3.zero, new Vector3(0f, 0f, 10f));
            RoadNetworkCatalog catalog = ScriptableObject.CreateInstance<RoadNetworkCatalog>();
            SetRoutes(catalog, new[] { CreateRoute("duplicate", section), CreateRoute("duplicate", (RoadSurfaceSection)null) });

            var issues = catalog.Validate();
            Assert.That(issues.Exists(issue => issue.Contains("Duplicate route ID")), Is.True);
            Assert.That(issues.Exists(issue => issue.Contains("missing section")), Is.True);

            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(section.gameObject);
        }


        [Test]
        public void CatalogReportsConnectionsToMissingJunctions()
        {
            RoadSurfaceSection first = CreateSection("RouteA", Vector3.zero, new Vector3(0f, 0f, 10f));
            RoadSurfaceSection second = CreateSection("RouteB", new Vector3(10f, 0f, 0f), new Vector3(10f, 0f, 10f));
            RoadNetworkCatalog catalog = ScriptableObject.CreateInstance<RoadNetworkCatalog>();
            SetRoutes(catalog, new[] { CreateRoute("route-a", first), CreateRoute("route-b", second) });

            var connection = new RoadRouteConnection();
            SetField(connection, "connectionId", "a-to-b");
            SetField(connection, "fromRouteId", "route-a");
            SetField(connection, "toRouteId", "route-b");
            SetField(connection, "junctionId", "missing-junction");
            SetField(catalog, "connections", new[] { connection });

            var issues = catalog.Validate();
            Assert.That(issues.Exists(issue => issue.Contains("references missing junction")), Is.True);

            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(first.gameObject);
            Object.DestroyImmediate(second.gameObject);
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
            SetField(route, "startRegionId", "prototype-start");
            SetField(route, "endRegionId", "prototype-end");
            SetField(route, "sections", sections);
            return route;
        }

        private static void SetRoutes(RoadNetworkCatalog catalog, RoadRouteDefinition[] routes)
        {
            SetField(catalog, "routes", routes);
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
