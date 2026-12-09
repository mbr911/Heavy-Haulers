using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class BrakeSystemTests
    {
        [Test]
        public void DualCircuitAirBrakeAppliesProgressivelyWithPedalTravel()
        {
            var gameObject = new GameObject("AirBrakeProgressionTest");
            try
            {
                var brakes = gameObject.AddComponent<TruckAirBrakeSystem>();
                brakes.Simulate(1800f, 0f, 0.5f, false, 0.02f);
                float partial = brakes.GetWheelServiceBrakeFactor(true);
                brakes.Simulate(1800f, 0f, 1f, false, 0.02f);
                float full = brakes.GetWheelServiceBrakeFactor(true);

                Assert.That(partial, Is.GreaterThan(0f));
                Assert.That(full, Is.GreaterThan(partial));
            }
            finally { Object.DestroyImmediate(gameObject); }
        }

        [Test]
        public void PrimaryAndSecondaryCircuitsRemainIndependentAfterFailure()
        {
            var gameObject = new GameObject("AirBrakeCircuitFailureTest");
            try
            {
                var brakes = gameObject.AddComponent<TruckAirBrakeSystem>();
                brakes.Simulate(1800f, 0f, 0.5f, false, 0.02f);
                brakes.SetCircuitPressuresForTesting(9f, 0f);
                Assert.That(brakes.GetWheelServiceBrakeFactor(true), Is.GreaterThan(0f));
                Assert.That(brakes.GetWheelServiceBrakeFactor(false), Is.EqualTo(0f));
                Assert.That(brakes.LowPressureWarning, Is.True);
            }
            finally { Object.DestroyImmediate(gameObject); }
        }

        [Test]
        public void CompressorFailureAllowsPressureToDecay()
        {
            var gameObject = new GameObject("AirBrakeCompressorFailureTest");
            try
            {
                var brakes = gameObject.AddComponent<TruckAirBrakeSystem>();
                float before = brakes.SupplyPressureBar;
                brakes.SetCompressorOperational(false);
                for (int i = 0; i < 10; i++)
                    brakes.Simulate(1800f, 0f, 0f, false, 0.1f);
                Assert.That(brakes.SupplyPressureBar, Is.LessThan(before));
            }
            finally { Object.DestroyImmediate(gameObject); }
        }

        [Test]
        public void HydraulicBrakeBuildsPressureAndCanLoseCircuitIndependently()
        {
            var gameObject = new GameObject("HydraulicBrakeTest");
            try
            {
                var brakes = gameObject.AddComponent<TruckHydraulicBrakeSystem>();
                brakes.Simulate(0.5f, 0.02f);
                Assert.That(brakes.GetWheelBrakeFactor(true), Is.GreaterThan(0f));
                brakes.SetCircuitOperational(false, false);
                brakes.Simulate(1f, 0.2f);
                Assert.That(brakes.GetWheelBrakeFactor(false), Is.EqualTo(0f));
            }
            finally { Object.DestroyImmediate(gameObject); }
        }

        [Test]
        public void HydraulicFluidLeakReducesAvailablePressure()
        {
            var gameObject = new GameObject("HydraulicBrakeLeakTest");
            try
            {
                var brakes = gameObject.AddComponent<TruckHydraulicBrakeSystem>();
                brakes.Simulate(1f, 0.2f);
                float before = brakes.RearLinePressureBar;
                brakes.SetLeakRate(0.5f);
                brakes.Simulate(1f, 1f);
                Assert.That(brakes.FluidIntegrity, Is.LessThan(1f));
                Assert.That(brakes.RearLinePressureBar, Is.LessThan(before));
            }
            finally { Object.DestroyImmediate(gameObject); }
        }

        [Test]
        public void AirBrakeFoundationTorqueIncreasesWithDeliveredChamberPressure()
        {
            var gameObject = new GameObject("AirBrakeTorqueTest");
            try
            {
                var brakes = gameObject.AddComponent<TruckAirBrakeSystem>();
                brakes.Simulate(1800f, 0f, 0.4f, false, 0.02f);
                float partialTorque = brakes.GetWheelBrakeTorqueNm(true);
                brakes.Simulate(1800f, 0f, 1f, false, 0.02f);
                float greaterTorque = brakes.GetWheelBrakeTorqueNm(true);
                Assert.That(partialTorque, Is.GreaterThan(0f));
                Assert.That(greaterTorque, Is.GreaterThan(partialTorque));
            }
            finally { Object.DestroyImmediate(gameObject); }
        }

        [Test]
        public void AbsControllerDumpsBrakeDemandWhenWheelLocks()
        {
            var gameObject = new GameObject("AbsControllerTest");
            try
            {
                var wheel = gameObject.AddComponent<WheelCollider>();
                var abs = gameObject.AddComponent<TruckAbsController>();
                float modulated = abs.ModulateBrakeTorque(wheel, 1000f, 10f, 0.1f);
                Assert.That(modulated, Is.LessThan(1000f));
                Assert.That(abs.IsModulating(wheel), Is.True);
            }
            finally { Object.DestroyImmediate(gameObject); }
        }

        [Test]
        public void AbsControllerRejectsNonFiniteRequestedBrakeTorque()
        {
            var gameObject = new GameObject("AbsInvalidTorqueTest");
            try
            {
                var wheel = gameObject.AddComponent<WheelCollider>();
                var abs = gameObject.AddComponent<TruckAbsController>();

                Assert.That(abs.ModulateBrakeTorque(wheel, float.NaN, 10f, 0.1f), Is.EqualTo(0f));
                Assert.That(abs.ModulateBrakeTorque(wheel, float.PositiveInfinity, 10f, 0.1f), Is.EqualTo(0f));
            }
            finally { Object.DestroyImmediate(gameObject); }
        }

        [Test]
        public void SpringBrakeRemainsLatchedUntilReleasePressureIsRecovered()
        {
            var gameObject = new GameObject("SpringBrakeRecoveryTest");
            try
            {
                var brakes = gameObject.AddComponent<TruckAirBrakeSystem>();
                brakes.SetReservoirPressureForTesting(3f);
                Assert.That(brakes.SpringParkingBrakeApplied, Is.True);

                brakes.Simulate(1800f, 0f, 0f, false, 0.25f);
                Assert.That(brakes.SpringParkingBrakeApplied, Is.True);

                for (int i = 0; i < 50 && brakes.SpringParkingBrakeApplied; i++)
                    brakes.Simulate(1800f, 0f, 0f, false, 0.25f);

                Assert.That(brakes.SupplyPressureBar, Is.GreaterThan(4f));
                Assert.That(brakes.SpringParkingBrakeApplied, Is.False);
            }
            finally { Object.DestroyImmediate(gameObject); }
        }
    }
}