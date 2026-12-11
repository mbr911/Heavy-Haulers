using System;
using System.IO;
using System.Reflection;
using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HeavyHaulers.Tests
{
    public sealed class TruckMaintenanceStationTests
    {
        private const string TestTruckId = "maintenance-station-test-truck";
        private string saveDirectory;
        private GameObject saveObject;
        private GameObject truckObject;
        private GameObject stationObject;
        private CompanySaveSystem companySave;
        private TruckVehicleController truck;
        private TruckPowertrainConditionSystem condition;
        private TruckMaintenanceStation station;

        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteKey("HeavyHaulers.WorkshopBuild." + TestTruckId);
            saveDirectory = Path.Combine(Path.GetTempPath(), "HeavyHaulersMaintenanceTests_" + Guid.NewGuid().ToString("N"));
            saveObject = new GameObject("MaintenanceSaveTest");
            companySave = saveObject.AddComponent<CompanySaveSystem>();
            SetPrivateField(companySave, "saveDirectoryOverride", saveDirectory);
            Assert.IsTrue(companySave.CreateNewCareer(1000L, string.Empty, out string createError), createError);

            truckObject = new GameObject("MaintenanceTestTruck");
            truckObject.SetActive(false);
            truckObject.AddComponent<Rigidbody>();
            truckObject.AddComponent<BoxCollider>();
            truck = truckObject.AddComponent<TruckVehicleController>();
            condition = truckObject.AddComponent<TruckPowertrainConditionSystem>();
            truckObject.AddComponent<TruckWorkshopSystem>();
            TruckInstanceIdentity identity = truckObject.AddComponent<TruckInstanceIdentity>();
            truckObject.SetActive(true);
            Assert.IsTrue(identity.InitializePersistentId(TestTruckId));
            condition.RestorePersistentCondition(90f, 35f, 75f, 0.3f, 0.5f);

            stationObject = new GameObject("MaintenanceStationTest");
            stationObject.AddComponent<BoxCollider>().isTrigger = true;
            station = stationObject.AddComponent<TruckMaintenanceStation>();
            SetPrivateField(station, "companySave", companySave);
            SetPrivateField(station, "engineRepairCostPerFullWearFundUnits", 1000L);
            SetPrivateField(station, "clutchRepairCostPerFullWearFundUnits", 500L);
            InvokeTriggerEnter(station, truckObject.GetComponent<BoxCollider>());
        }

        [TearDown]
        public void TearDown()
        {
            if (stationObject != null)
                Object.DestroyImmediate(stationObject);
            if (truckObject != null)
                Object.DestroyImmediate(truckObject);
            if (saveObject != null)
                Object.DestroyImmediate(saveObject);
            PlayerPrefs.DeleteKey("HeavyHaulers.WorkshopBuild." + TestTruckId);
            PlayerPrefs.Save();
            if (Directory.Exists(saveDirectory))
                Directory.Delete(saveDirectory, true);
        }

        [Test]
        public void EngineRepairChargesConfiguredPriceAndPersistsWearReset()
        {
            Assert.IsTrue(station.TryServicePowertrain(truck, true, false, out long cost, out string error), error);
            Assert.AreEqual(500L, cost);
            Assert.AreEqual(500L, companySave.CompanyFunds);
            Assert.AreEqual(0f, condition.EngineWear01, 0.0001f);
            Assert.AreEqual(0.3f, condition.ClutchWear01, 0.0001f);
        }

        [Test]
        public void MaintenanceCannotOverdrawCompanyFunds()
        {
            Assert.IsTrue(companySave.TryAdjustFunds(-900L, out string expenseError), expenseError);
            Assert.IsFalse(station.TryServicePowertrain(truck, true, false, out long cost, out string error));
            Assert.That(error, Does.Contain("insufficient"));
            Assert.AreEqual(0L, cost);
            Assert.AreEqual(0.5f, condition.EngineWear01, 0.0001f);
            Assert.AreEqual(100L, companySave.CompanyFunds);
        }

        private static void InvokeTriggerEnter(TruckMaintenanceStation target, Collider collider)
        {
            MethodInfo method = typeof(TruckMaintenanceStation).GetMethod(
                "OnTriggerEnter", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method);
            method.Invoke(target, new object[] { collider });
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