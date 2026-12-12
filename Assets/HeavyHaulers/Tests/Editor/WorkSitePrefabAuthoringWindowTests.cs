using HeavyHaulers.Editor;
using HeavyHaulers.Vehicle;
using HeavyHaulers.World;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class WorkSitePrefabAuthoringWindowTests
    {
        [Test]
        public void SupplierShellCreatesIdentityRoadAccessAndLoadingTrigger()
        {
            GameObject root = WorkSitePrefabAuthoringWindow.CreateAuthoringRoot(
                "quarry-north", "prototype-central", WorldWorkSiteKind.Quarry,
                false, "prototype-main-route", 12f);
            try
            {
                Assert.That(root.GetComponent<WorldWorkSiteIdentity>(), Is.Not.Null);
                Assert.That(root.GetComponent<WorldWorkSiteRoadAccess>(), Is.Not.Null);
                Assert.That(root.GetComponent<MaterialLoadingStation>(), Is.Not.Null);
                Assert.That(root.GetComponent<ContractDeliveryZone>(), Is.Null);
                Assert.That(root.GetComponent<BoxCollider>().isTrigger, Is.True);
                Assert.That(root.GetComponent<MaterialLoadingStation>().StockpileId,
                    Is.EqualTo("quarry-north.stockpile"));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void DeliveryShellCreatesPhysicalDeliveryZone()
        {
            GameObject root = WorkSitePrefabAuthoringWindow.CreateAuthoringRoot(
                "site-east", "prototype-central", WorldWorkSiteKind.ConstructionSite,
                true, "prototype-main-route", 10f);
            try
            {
                Assert.That(root.GetComponent<WorldWorkSiteIdentity>().AcceptsContractDeliveries, Is.True);
                Assert.That(root.GetComponent<WorldWorkSiteRoadAccess>(), Is.Not.Null);
                Assert.That(root.GetComponent<ContractDeliveryZone>(), Is.Not.Null);
                Assert.That(root.GetComponent<WorkSiteConstructionProgress>(), Is.Not.Null);
                Assert.That(root.GetComponent<MaterialLoadingStation>(), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void AuthoringRejectsInvalidIdentifiersAndAccessDistance()
        {
            Assert.Throws<System.ArgumentException>(() =>
                WorkSitePrefabAuthoringWindow.CreateAuthoringRoot(
                    " ", "region", WorldWorkSiteKind.Supplier, false, "route", 12f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                WorkSitePrefabAuthoringWindow.CreateAuthoringRoot(
                    "site", "region", WorldWorkSiteKind.Supplier, false, "route", float.NaN));
        }
    }
}
