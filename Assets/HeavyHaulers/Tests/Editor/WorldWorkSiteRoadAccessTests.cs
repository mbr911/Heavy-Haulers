using System.Reflection;
using HeavyHaulers.World;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class WorldWorkSiteRoadAccessTests
    {
        [Test]
        public void EntranceMustResolveToNearPhysicalRouteGeometry()
        {
            GameObject roadObject = new GameObject("RoadSection");
            RoadSurfaceSection section = roadObject.AddComponent<RoadSurfaceSection>();
            SetField(section, "controlPoints", new[]
            {
                new RoadControlPoint { localPosition = Vector3.zero, widthMetres = 7f },
                new RoadControlPoint { localPosition = new Vector3(0f, 0f, 100f), widthMetres = 7f }
            });

            RoadRouteDefinition route = new RoadRouteDefinition();
            SetField(route, "routeId", "prototype-main-route");
            SetField(route, "startRegionId", "prototype-central");
            SetField(route, "endRegionId", "prototype-central");
            SetField(route, "sections", new[] { section });
            RoadNetworkCatalog roads = ScriptableObject.CreateInstance<RoadNetworkCatalog>();
            SetField(roads, "routes", new[] { route });

            GameObject siteObject = new GameObject("SupplierEntrance");
            siteObject.transform.position = new Vector3(0f, 0f, 55f);
            WorldWorkSiteRoadAccess access = siteObject.AddComponent<WorldWorkSiteRoadAccess>();
            SetField(access, "routeId", "prototype-main-route");
            SetField(access, "maximumAccessDistanceMetres", 12f);

            Assert.That(access.ValidateAgainst(roads, out string validError), Is.True, validError);

            siteObject.transform.position = new Vector3(0f, 0f, 85f);
            Assert.That(access.ValidateAgainst(roads, out string distantError), Is.False);
            Assert.That(distantError.Contains("permitted access envelope"), Is.True);

            Object.DestroyImmediate(siteObject);
            Object.DestroyImmediate(roads);
            Object.DestroyImmediate(roadObject);
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(
                name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, "Missing serialized field " + name);
            field.SetValue(target, value);
        }
    }
}
