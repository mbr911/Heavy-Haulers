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
        public void BodyVolumeCapacityIsSeparateFromMassCapacity()
        {
            var payload = new PayloadMassModel { volumeCubicMetres = 7f, densityKgPerCubicMetre = 1000f };
            Assert.That(payload.FitsCapacity(8000f), Is.True);
            Assert.That(payload.FitsBodyVolume(6f), Is.False);
            Assert.That(payload.FitsBodyVolume(8f), Is.True);
        }

        [Test]
        public void CombinedCenterOfMassSupportsNegativeLongitudinalOffset()
        {
            var payload = new PayloadMassModel { volumeCubicMetres = 1f, densityKgPerCubicMetre = 1000f, longitudinalCenterMetres = -1f };
            Assert.That(payload.LocalCenterOfMass.z, Is.EqualTo(-1f));
        }

        [Test]
        public void TruckPayloadValidationExplainsMassLimitRejection()
        {
            var profile = new TruckPhysicsProfile
            {
                truckId = "test",
                maxPayloadMassKg = 6000f,
                bodyCapacityCubicMetres = 6f
            };
            var payload = new PayloadMassModel
            {
                volumeCubicMetres = 6f,
                densityKgPerCubicMetre = 1800f
            };

            bool accepted = TruckVehicleController.TryValidatePayload(profile, payload, out string reason);

            Assert.That(accepted, Is.False);
            Assert.That(reason, Does.Contain("10800 kg"));
            Assert.That(reason, Does.Contain("6000 kg"));
        }

        [Test]
        public void TruckPayloadValidationExplainsBodyVolumeRejection()
        {
            var profile = new TruckPhysicsProfile
            {
                truckId = "test",
                maxPayloadMassKg = 6000f,
                bodyCapacityCubicMetres = 6f
            };
            var payload = new PayloadMassModel
            {
                volumeCubicMetres = 7f,
                densityKgPerCubicMetre = 500f
            };

            bool accepted = TruckVehicleController.TryValidatePayload(profile, payload, out string reason);

            Assert.That(accepted, Is.False);
            Assert.That(reason, Does.Contain("7.00 m³"));
            Assert.That(reason, Does.Contain("6.00 m³"));
        }

        [Test]
        public void ZeroMassPayloadIsAcceptedAsAnEmptyPayload()
        {
            var profile = new TruckPhysicsProfile { truckId = "test" };
            var payload = new PayloadMassModel { volumeCubicMetres = 0f, densityKgPerCubicMetre = 1800f };

            bool accepted = TruckVehicleController.TryValidatePayload(profile, payload, out string reason);

            Assert.That(accepted, Is.True);
            Assert.That(reason, Is.Empty);
        }

        [Test]
        public void TruckProfileRejectsInvalidGearRatios()
        {
            var profile = new TruckPhysicsProfile { truckId = "test", ratedPowerHp = 100f, peakTorqueNm = 400f, forwardGears = 3, forwardGearRatios = new[] { 4f, 4.2f, 1f } };
            Assert.That(profile.IsValid(out _), Is.False);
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
