using System.Reflection;
using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class TruckWorkshopPersistenceTests
    {
        private const string TestTruckId = "heavy-haulers-payload-persistence-test";

        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteKey("HeavyHaulers.WorkshopBuild." + TestTruckId);
            PlayerPrefs.Save();
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey("HeavyHaulers.WorkshopBuild." + TestTruckId);
            PlayerPrefs.Save();
        }

        [Test]
        public void WorkshopSaveVersionSixRestoresPayloadMaterialAndVehicleCondition()
        {
            GameObject first = CreateTruck("PayloadPersistenceFirst");
            try
            {
                TruckVehicleController truck = first.GetComponent<TruckVehicleController>();
                TruckFuelSystem fuel = first.GetComponent<TruckFuelSystem>();
                TruckPowertrainConditionSystem condition = first.GetComponent<TruckPowertrainConditionSystem>();
                TruckDumpBodyController dumpBody = first.GetComponent<TruckDumpBodyController>();
                TruckWorkshopSystem workshop = first.GetComponent<TruckWorkshopSystem>();
                TruckInstanceIdentity identity = first.GetComponent<TruckInstanceIdentity>();

                Assert.IsTrue(identity.InitializePersistentId(TestTruckId));
                Assert.IsTrue(fuel.SetFuelLevel(75f));
                condition.RestorePersistentCondition(92f, 48f, 88f, 0.25f, 0.35f);
                Assert.IsTrue(dumpBody.SetLoad(new PayloadMassModel
                {
                    volumeCubicMetres = 2f,
                    densityKgPerCubicMetre = 1600f,
                    materialType = PayloadMaterialType.Sand,
                    hasMaterialType = true,
                    longitudinalCenterMetres = -0.4f,
                    verticalCenterMetres = 0.9f
                }));
                Assert.IsTrue(workshop.SaveVehicleStateNow(out string saveError), saveError);
            }
            finally
            {
                Object.DestroyImmediate(first);
            }

            GameObject second = CreateTruck("PayloadPersistenceSecond");
            try
            {
                TruckInstanceIdentity identity = second.GetComponent<TruckInstanceIdentity>();
                Assert.IsTrue(identity.InitializePersistentId(TestTruckId));

                TruckVehicleController truck = second.GetComponent<TruckVehicleController>();
                TruckFuelSystem fuel = second.GetComponent<TruckFuelSystem>();
                TruckPowertrainConditionSystem condition = second.GetComponent<TruckPowertrainConditionSystem>();
                PayloadMassModel payload = truck.CurrentPayload;

                Assert.IsNotNull(payload);
                Assert.IsTrue(payload.hasMaterialType);
                Assert.AreEqual(PayloadMaterialType.Sand, payload.materialType);
                Assert.AreEqual(2f, payload.volumeCubicMetres, 0.0001f);
                Assert.AreEqual(1600f, payload.densityKgPerCubicMetre, 0.0001f);
                Assert.AreEqual(75f, fuel.FuelLitres, 0.0001f);
                Assert.AreEqual(0.35f, condition.EngineWear01, 0.0001f);
                Assert.AreEqual(0.25f, condition.ClutchWear01, 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(second);
            }
        }

        [Test]
        public void RejectedSavedVehicleStateBlocksEveryVehiclePersistenceTransaction()
        {
            GameObject truckObject = new GameObject("RejectedVehicleState");
            try
            {
                TruckWorkshopSystem workshop = truckObject.AddComponent<TruckWorkshopSystem>();
                SetPrivateField(workshop, "persistenceBlocked", true);

                Assert.IsTrue(workshop.PersistenceBlocked);
                Assert.IsFalse(workshop.TryCommitFundsDelta(100, out string fundsError));
                Assert.That(fundsError, Does.Contain("persistence is blocked"));
                Assert.IsFalse(workshop.TryCommitStockpileDelta(
                    "test-stockpile", PayloadMaterialType.Sand, -1f, out string stockError));
                Assert.That(stockError, Does.Contain("persistence is blocked"));
                Assert.IsFalse(workshop.TryCommitDeliveryProgress(
                    PayloadMaterialType.Sand, 1f, out string deliveryError));
                Assert.That(deliveryError, Does.Contain("persistence is blocked"));
                Assert.IsFalse(workshop.TryCommitContractCompletion(100, out string completionError));
                Assert.That(completionError, Does.Contain("persistence is blocked"));
                Assert.IsFalse(workshop.SaveVehicleStateNow(out string saveError));
                Assert.That(saveError, Does.Contain("persistence is blocked"));
            }
            finally
            {
                Object.DestroyImmediate(truckObject);
            }
        }

        private static GameObject CreateTruck(string objectName)
        {
            GameObject truckObject = new GameObject(objectName);
            truckObject.SetActive(false);
            truckObject.AddComponent<Rigidbody>();
            truckObject.AddComponent<BoxCollider>();
            truckObject.AddComponent<TruckVehicleController>();

            TruckFuelSystem fuel = truckObject.AddComponent<TruckFuelSystem>();
            SetPrivateField(fuel, "tankCapacityLitres", 100f);
            SetPrivateField(fuel, "startingFuelLitres", 50f);
            SetPrivateField(fuel, "initialFillFraction", 0.5f);

            truckObject.AddComponent<TruckPowertrainConditionSystem>();
            truckObject.AddComponent<TruckDumpBodyController>();
            truckObject.AddComponent<TruckWorkshopSystem>();
            truckObject.AddComponent<TruckInstanceIdentity>();
            truckObject.SetActive(true);
            return truckObject;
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