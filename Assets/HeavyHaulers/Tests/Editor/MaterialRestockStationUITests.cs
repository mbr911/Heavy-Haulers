using HeavyHaulers.Vehicle;
using NUnit.Framework;

namespace HeavyHaulers.Tests
{
    public sealed class MaterialRestockStationUITests
    {
        [Test]
        public void PurchaseEstimateRoundsUpToWholeFundUnit()
        {
            Assert.IsTrue(MaterialRestockStationUI.TryCalculateEstimatedCost(0.25f, 3L, out long cost));
            Assert.AreEqual(1L, cost);
        }

        [Test]
        public void PurchaseEstimateRejectsInvalidVolumeAndPrice()
        {
            Assert.IsFalse(MaterialRestockStationUI.TryCalculateEstimatedCost(0f, 10L, out _));
            Assert.IsFalse(MaterialRestockStationUI.TryCalculateEstimatedCost(-1f, 10L, out _));
            Assert.IsFalse(MaterialRestockStationUI.TryCalculateEstimatedCost(1f, 0L, out _));
        }

        [Test]
        public void PurchaseEstimateRejectsCurrencyOverflow()
        {
            Assert.IsFalse(MaterialRestockStationUI.TryCalculateEstimatedCost(1e20f, long.MaxValue, out _));
        }
    }
}