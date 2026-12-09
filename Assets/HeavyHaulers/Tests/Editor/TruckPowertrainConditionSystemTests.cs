using System.Reflection;
using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class TruckPowertrainConditionSystemTests
    {
        private GameObject truckObject;
        private TruckPowertrainConditionSystem condition;

        [SetUp]
        public void SetUp()
        {
            truckObject = new GameObject("PowertrainConditionTest");
            condition = truckObject.AddComponent<TruckPowertrainConditionSystem>();
        }

        [TearDown]
        public void TearDown()
        {
            if (truckObject != null)
                Object.DestroyImmediate(truckObject);
        }

        [Test]
        public void EngineWearReducesAvailableTorqueAndCanBeRepaired()
        {
            condition.RestorePersistentCondition(85f, 30f, 45f, 0.35f, 0.6f);
            Assert.AreEqual(0.6f, condition.EngineWear01, 0.0001f);
            Assert.Less(condition.EngineTorqueAvailability, 1f);
            Assert.IsTrue(condition.RepairWear(true, false));
            Assert.AreEqual(0f, condition.EngineWear01, 0.0001f);
            Assert.AreEqual(0.35f, condition.ClutchWear01, 0.0001f);
        }

        [Test]
        public void ClutchWearCanBeRepairedIndependently()
        {
            condition.RestorePersistentCondition(85f, 30f, 45f, 0.7f, 0.2f);
            Assert.IsTrue(condition.RepairWear(false, true));
            Assert.AreEqual(0.2f, condition.EngineWear01, 0.0001f);
            Assert.AreEqual(0f, condition.ClutchWear01, 0.0001f);
        }

        [Test]
        public void RepairReturnsFalseWhenSelectedSystemsHaveNoWear()
        {
            condition.RestorePersistentCondition(85f, 30f, 45f, 0f, 0f);
            Assert.IsFalse(condition.RepairWear(true, true));
        }

        [Test]
        public void EngineWearAccumulatesOnlyWhenConfiguredHighLoadThermalStressExists()
        {
            SetPrivateField(condition, "engineWearRatePerHourAtHighLoad", 3600f);
            SetPrivateField(condition, "engineWearLoadThreshold", 0.5f);
            SetPrivateField(condition, "engineWearTemperatureThresholdC", 100f);
            condition.RestorePersistentCondition(150f, 30f, 45f, 0f, 0f);

            condition.Simulate(0f, 1000f, 1f, 0f, 0f, 25f, 1f);
            Assert.Greater(condition.EngineWear01, 0f);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Missing field: " + fieldName);
            field.SetValue(target, value);
        }
    }
}