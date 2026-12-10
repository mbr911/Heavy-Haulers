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

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, "Missing serialized field " + name);
            field.SetValue(target, value);
        }
    }
}
