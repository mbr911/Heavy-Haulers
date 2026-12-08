using HeavyHaulers.Vehicle;
using NUnit.Framework;

namespace HeavyHaulers.Tests
{
    public sealed class PayloadMassModelTests
    {
        [Test]
        public void MassIsVolumeTimesBulkDensity()
        {
            var payload = new PayloadMassModel
            {
                volumeCubicMetres = 6f,
                densityKgPerCubicMetre = 1800f
            };

            Assert.That(payload.MassKg, Is.EqualTo(10800f));
            Assert.That(payload.MassTonnes, Is.EqualTo(10.8f));
        }

        [Test]
        public void CapacityCheckUsesPayloadMassNotVolume()
        {
            var payload = new PayloadMassModel
            {
                volumeCubicMetres = 6f,
                densityKgPerCubicMetre = 1800f
            };

            Assert.That(payload.FitsCapacity(11000f), Is.True);
            Assert.That(payload.FitsCapacity(10000f), Is.False);
        }

        [Test]
        public void CombinedCenterHeightIsMassWeighted()
        {
            var payload = new PayloadMassModel
            {
                volumeCubicMetres = 2f,
                densityKgPerCubicMetre = 1000f,
                verticalCenterMetres = 2f
            };

            Assert.That(payload.CalculateCombinedCenterHeight(2000f, 1f),
                Is.EqualTo(1.5f).Within(0.0001f));
        }
    }
}
