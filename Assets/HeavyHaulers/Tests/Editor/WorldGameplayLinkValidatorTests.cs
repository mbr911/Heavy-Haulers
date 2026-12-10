using System.Collections.Generic;
using HeavyHaulers.Vehicle;
using HeavyHaulers.World;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class WorldGameplayLinkValidatorTests
    {

        [Test]
        public void ValidatorRejectsRoadRoutesThatReferenceUnknownRegions()
        {
            WorldChunkCatalog chunks = ScriptableObject.CreateInstance<WorldChunkCatalog>();
            GameObject chunkPrefab = new GameObject("ChunkPrefab");
            chunks.chunks = new[] { new WorldChunkEntry { coordinate = Vector2Int.zero, prefab = chunkPrefab } };

            WorldRegionCatalog regions = ScriptableObject.CreateInstance<WorldRegionCatalog>();
            WorldRegionEntry knownRegion = new WorldRegionEntry();
            SetField(knownRegion, "regionId", "known-region");
            SetField(knownRegion, "displayName", "Known Region");
            SetField(knownRegion, "chunkCoordinates", new[] { Vector2Int.zero });
            SetField(knownRegion, "connectedRegionIds", new string[0]);
            SetField(regions, "regions", new[] { knownRegion });

            GameObject sectionObject = new GameObject("RoadSection");
            RoadSurfaceSection section = sectionObject.AddComponent<RoadSurfaceSection>();
            RoadRouteDefinition route = new RoadRouteDefinition();
            SetField(route, "routeId", "route-01");
            SetField(route, "startRegionId", "missing-region");
            SetField(route, "endRegionId", "known-region");
            SetField(route, "sections", new[] { section });
            RoadNetworkCatalog roads = ScriptableObject.CreateInstance<RoadNetworkCatalog>();
            SetField(roads, "routes", new[] { route });

            var issues = WorldGameplayLinkValidator.Validate(
                chunks, regions, roads,
                new List<WorldWorkSiteIdentity>(),
                new List<DeliveryContractDefinition>());

            Assert.That(issues.Exists(issue => issue.Contains("references missing start region 'missing-region'")), Is.True);
            Assert.That(issues.Exists(issue => issue.Contains("references missing end region")), Is.False);

            Object.DestroyImmediate(roads);
            Object.DestroyImmediate(sectionObject);
            Object.DestroyImmediate(regions);
            Object.DestroyImmediate(chunks);
            Object.DestroyImmediate(chunkPrefab);
        }

        [Test]
        public void WorkSiteIdentityRequiresStableSiteAndRegionIds()
        {
            GameObject siteObject = new GameObject("WorkSite");
            WorldWorkSiteIdentity site = siteObject.AddComponent<WorldWorkSiteIdentity>();

            Assert.That(site.Validate(out string missingError), Is.False);
            Assert.That(missingError.Contains("Work-site ID"), Is.True);

            SetField(site, "siteId", "quarry-north-01");
            SetField(site, "regionId", "industrial-north");
            Assert.That(site.Validate(out string validError), Is.True, validError);

            Object.DestroyImmediate(siteObject);
        }

        [Test]
        public void ValidatorRejectsContractsPointingToMissingOrNonDeliverySites()
        {
            WorldRegionCatalog regions = ScriptableObject.CreateInstance<WorldRegionCatalog>();
            WorldChunkCatalog chunks = ScriptableObject.CreateInstance<WorldChunkCatalog>();
            RoadNetworkCatalog roads = ScriptableObject.CreateInstance<RoadNetworkCatalog>();
            DeliveryContractDefinition contract = ScriptableObject.CreateInstance<DeliveryContractDefinition>();
            SetField(contract, "contractId", "contract-sand-01");
            SetField(contract, "displayName", "Sand delivery");
            SetField(contract, "deliverySiteId", "site-missing");
            SetField(contract, "requiredVolumeCubicMetres", 5f);
            SetField(contract, "rewardFunds", 100L);

            var issues = WorldGameplayLinkValidator.Validate(
                chunks, regions, roads, new List<WorldWorkSiteIdentity>(), new[] { contract });

            Assert.That(issues.Exists(issue => issue.Contains("targets missing work site")), Is.True);

            GameObject siteObject = new GameObject("SupplierSite");
            WorldWorkSiteIdentity site = siteObject.AddComponent<WorldWorkSiteIdentity>();
            SetField(site, "siteId", "site-missing");
            SetField(site, "regionId", "region-missing");
            SetField(site, "acceptsContractDeliveries", false);

            issues = WorldGameplayLinkValidator.Validate(
                chunks, regions, roads, new[] { site }, new[] { contract },
                new HashSet<string>(), new HashSet<PayloadMaterialType>());

            Assert.That(issues.Exists(issue => issue.Contains("not marked as a delivery destination")), Is.True);
            Assert.That(issues.Exists(issue => issue.Contains("no physical ContractDeliveryZone")), Is.True);
            Assert.That(issues.Exists(issue => issue.Contains("no linked supplier station")), Is.True);
            Assert.That(issues.Exists(issue => issue.Contains("references missing region")), Is.True);

            SetField(site, "acceptsContractDeliveries", true);
            issues = WorldGameplayLinkValidator.Validate(
                chunks, regions, roads, new[] { site }, new[] { contract },
                new HashSet<string> { "site-missing" }, new HashSet<PayloadMaterialType> { PayloadMaterialType.Sand });

            Assert.That(issues.Exists(issue => issue.Contains("targets missing work site")), Is.False);
            Assert.That(issues.Exists(issue => issue.Contains("no physical ContractDeliveryZone")), Is.False);
            Assert.That(issues.Exists(issue => issue.Contains("no linked supplier station")), Is.False);
            Assert.That(issues.Exists(issue => issue.Contains("not marked as a delivery destination")), Is.False);

            Object.DestroyImmediate(siteObject);
            Object.DestroyImmediate(contract);
            Object.DestroyImmediate(chunks);
            Object.DestroyImmediate(regions);
            Object.DestroyImmediate(roads);
        }

        [Test]
        public void WorkSiteRoadAccessMustResolveToNearPhysicalRouteGeometry()
        {
            GameObject roadObject = new GameObject("RoadSection");
            RoadSurfaceSection section = roadObject.AddComponent<RoadSurfaceSection>();
            SetField(section, "controlPoints", new[]
            {
                new RoadControlPoint { localPosition = new Vector3(0f, 0f, 0f), widthMetres = 7f },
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
            var field = target.GetType().GetField(name,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, "Missing serialized field " + name);
            field.SetValue(target, value);
        }
    }
}
