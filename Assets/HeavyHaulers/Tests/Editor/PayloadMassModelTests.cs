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
        public void EngineTorqueCurveInterpolatesBetweenMeasuredPoints()
        {
            var profile = new TruckPhysicsProfile
            {
                truckId = "test",
                ratedPowerHp = 200f,
                peakTorqueNm = 500f,
                idleRpm = 600f,
                peakTorqueRpm = 1400f,
                redlineRpm = 2400f,
                engineTorqueCurve = new[]
                {
                    new EngineTorquePoint { rpm = 600f, torqueNm = 300f },
                    new EngineTorquePoint { rpm = 1400f, torqueNm = 500f },
                    new EngineTorquePoint { rpm = 2400f, torqueNm = 350f }
                }
            };

            Assert.That(profile.IsValid(out _), Is.True);
            Assert.That(profile.EvaluateEngineTorqueNm(1000f), Is.EqualTo(400f).Within(0.001f));
            Assert.That(profile.EvaluateEngineTorqueNm(1900f), Is.EqualTo(425f).Within(0.001f));
        }

        [Test]
        public void TruckProfileRejectsUnorderedTorqueCurve()
        {
            var profile = new TruckPhysicsProfile
            {
                truckId = "test",
                engineTorqueCurve = new[]
                {
                    new EngineTorquePoint { rpm = 1400f, torqueNm = 500f },
                    new EngineTorquePoint { rpm = 1000f, torqueNm = 450f }
                }
            };

            Assert.That(profile.IsValid(out _), Is.False);
        }

        [Test]
        public void TruckProfileRejectsNonFiniteGearRatio()
        {
            var profile = new TruckPhysicsProfile
            {
                truckId = "test",
                forwardGears = 2,
                forwardGearRatios = new[] { 4f, float.NaN }
            };

            Assert.That(profile.IsValid(out _), Is.False);
        }

        [Test]
        public void PayloadRejectsNonFiniteAndOverflowedPhysicalValues()
        {
            var nanPayload = new PayloadMassModel
            {
                volumeCubicMetres = float.NaN,
                densityKgPerCubicMetre = 1000f
            };
            var overflowPayload = new PayloadMassModel
            {
                volumeCubicMetres = float.MaxValue,
                densityKgPerCubicMetre = float.MaxValue
            };

            Assert.That(nanPayload.HasValidPhysicalValues, Is.False);
            Assert.That(overflowPayload.HasValidPhysicalValues, Is.False);
        }

        [Test]
        public void SignedPayloadCenterOffsetsRemainValid()
        {
            var payload = new PayloadMassModel
            {
                volumeCubicMetres = 1f,
                densityKgPerCubicMetre = 1000f,
                longitudinalCenterMetres = -1f,
                verticalCenterMetres = -0.2f
            };

            Assert.That(payload.HasValidPhysicalValues, Is.True);
            Assert.That(payload.LocalCenterOfMass.z, Is.EqualTo(-1f));
            Assert.That(payload.LocalCenterOfMass.y, Is.EqualTo(-0.2f));
        }

        [Test]
        public void FuelSystemUsesSourcedTankCapacityAndConsumesFuel()
        {
            var gameObject = new GameObject("FuelSystemTest");
            try
            {
                var fuel = gameObject.AddComponent<TruckFuelSystem>();
                Assert.That(fuel.ConfigureSourcedTankCapacity(120f), Is.True);
                Assert.That(fuel.TankCapacityLitres, Is.EqualTo(120f));
                Assert.That(fuel.FuelLitres, Is.EqualTo(120f));

                fuel.Simulate(100f, 60f);

                Assert.That(fuel.FuelLitres, Is.LessThan(120f));
                Assert.That(fuel.FuelLitres, Is.GreaterThan(0f));
                Assert.That(fuel.CanRunEngine, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void FuelSystemStopsEngineWhenTankIsEmpty()
        {
            var gameObject = new GameObject("EmptyFuelSystemTest");
            try
            {
                var fuel = gameObject.AddComponent<TruckFuelSystem>();
                Assert.That(fuel.ConfigureSourcedTankCapacity(120f), Is.True);
                Assert.That(fuel.SetFuelLevel(0f), Is.True);
                Assert.That(fuel.CanRunEngine, Is.False);
                Assert.That(fuel.Refuel(25f), Is.True);
                Assert.That(fuel.CanRunEngine, Is.True);
                Assert.That(fuel.FuelLitres, Is.EqualTo(25f));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void AirBrakeReservoirPressureFallsUnderSustainedBraking()
        {
            var gameObject = new GameObject("AirBrakeTest");
            try
            {
                var brakes = gameObject.AddComponent<TruckAirBrakeSystem>();
                float initialPressure = brakes.AirPressureBar;

                brakes.Simulate(1f, false, 1f);

                Assert.That(brakes.AirPressureBar, Is.LessThan(initialPressure));
                Assert.That(brakes.ServiceBrakeAvailability, Is.GreaterThan(0f));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void AirBrakeLowPressureAppliesSpringParkingBrake()
        {
            var gameObject = new GameObject("AirBrakeLowPressureTest");
            try
            {
                var brakes = gameObject.AddComponent<TruckAirBrakeSystem>();
                brakes.SetReservoirPressureForTesting(3f);

                Assert.That(brakes.LowPressureWarning, Is.True);
                Assert.That(brakes.SpringParkingBrakeApplied, Is.True);
                Assert.That(brakes.ServiceBrakeAvailability, Is.EqualTo(0f));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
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
        [Test]
        public void FuelSimulationIgnoresNonFiniteTimeSteps()
        {
            var gameObject = new UnityEngine.GameObject("FuelInvalidTimeStepTest");
            try
            {
                var fuel = gameObject.AddComponent<TruckFuelSystem>();
                Assert.That(fuel.ConfigureSourcedTankCapacity(120f), Is.True);
                Assert.That(fuel.SetFuelLevel(80f), Is.True);

                fuel.Simulate(100f, float.NaN);
                fuel.Simulate(100f, float.PositiveInfinity);
                fuel.Simulate(100f, float.NegativeInfinity);

                Assert.That(fuel.FuelLitres, Is.EqualTo(80f).Within(0.001f));
                Assert.That(fuel.CanRunEngine, Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

    }
}
