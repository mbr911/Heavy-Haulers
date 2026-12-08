using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEngine;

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
        public void CombinedCenterOfMassIsMassWeighted()
        {
            var payload = new PayloadMassModel
            {
                volumeCubicMetres = 2f,
                densityKgPerCubicMetre = 1000f,
                verticalCenterMetres = 2f
            };

            Vector3 center = payload.CalculateCombinedCenterOfMass(2000f, new Vector3(0f, 1f, 0f));
            Assert.That(center.y, Is.EqualTo(1.5f).Within(0.0001f));
        }

        [Test]
        public void TruckProfileRejectsDrivenAxlesAboveTotalAxles()
        {
            var profile = new TruckPhysicsProfile
            {
                truckId = "test",
                ratedPowerHp = 100f,
                peakTorqueNm = 400f,
                drivenAxles = 3,
                totalAxles = 2
            };

            Assert.That(profile.IsValid(out _), Is.False);
        }
    }
}
