using System;
using System.IO;
using System.Reflection;
using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HeavyHaulers.Tests
{
    public sealed class TruckFuelStationTests
    {
        private const string TestTruckId = "fuel-station-purchase-test";
        private string saveDirectory;
        private GameObject saveObject;
        private GameObject stationObject;
        private GameObject truckObject;
        private CompanySaveSystem companySave;
        private TruckFuelStation station;
        private TruckVehicleController truck;
        private TruckFuelSystem fuelSystem;

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "HeavyHaulersFuelTests_" + Guid.NewGuid().ToString("N"));
            saveObject = new GameObject("FuelStationSaveTest");
            companySave = saveObject.AddComponent<CompanySaveSystem>();
            SetPrivateField(companySave, "saveDirectoryOverride", saveDirectory);
            Assert.IsTrue(companySave.CreateNewCareer(1000L, string.Empty, out string createError), createError);

            truckObject = new GameObject("FuelTestTruck");
            truckObject.SetActive(false);
            truckObject.AddComponent<Rigidbody>();
            BoxCollider truckCollider = truckObject.AddComponent<BoxCollider>();
            truck = truckObject.AddComponent<TruckVehicleController>();
            fuelSystem = truckObject.AddComponent<TruckFuelSystem>();
            SetPrivateField(fuelSystem, "tankCapacityLitres", 100f);
            SetPrivateField(fuelSystem, "startingFuelLitres", 50f);
            SetPrivateField(fuelSystem, "initialFillFraction", 0.5f);
            truckObject.AddComponent<TruckPowertrainConditionSystem>();
            truckObject.AddComponent<TruckWorkshopSystem>();
            TruckInstanceIdentity identity = truckObject.AddComponent<TruckInstanceIdentity>();
            truckObject.SetActive(true);
            Assert.IsTrue(identity.InitializePersistentId(TestTruckId));

            stationObject = new GameObject("FuelStationTest");
            stationObject.AddComponent<BoxCollider>().isTrigger = true;
            station = stationObject.AddComponent<TruckFuelStation>();
            SetPrivateField(station, "companySave", companySave);
            SetPrivateField(station, "pricePerLitreFundUnits", 2L);
            InvokeTriggerEnter(station, truckCollider);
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
        public void FuelPurchaseChargesCompanyAndFillsRequestedAmount()
        {
            Assert.IsTrue(station.TryRefuel(truck, 10f, out float litres, out long cost, out string error), error);
            Assert.AreEqual(10f, litres, 0.0001f);
            Assert.AreEqual(20L, cost);
            Assert.AreEqual(60f, fuelSystem.FuelLitres, 0.0001f);
            Assert.AreEqual(980L, companySave.CompanyFunds);
        }

        [Test]
        public void FuelPurchaseCannotOverdrawCompanyFunds()
        {
            Assert.IsTrue(companySave.TryAdjustFunds(-995L, out string expenseError), expenseError);
            Assert.IsFalse(station.TryRefuel(truck, 10f, out float litres, out long cost, out string error));
            Assert.That(error, Does.Contain("insufficient"));
            Assert.AreEqual(0f, litres);
            Assert.AreEqual(0L, cost);
            Assert.AreEqual(50f, fuelSystem.FuelLitres, 0.0001f);
            Assert.AreEqual(5L, companySave.CompanyFunds);
        }

        [Test]
        public void FuelStationRejectsUnconfiguredFreeFuel()
        {
            SetPrivateField(station, "pricePerLitreFundUnits", 0L);
            Assert.IsFalse(station.TryRefuel(truck, 1f, out _, out _, out string error));
            StringAssert.Contains("not configured", error);
        }

        private static void InvokeTriggerEnter(TruckFuelStation target, Collider collider)
        {
            MethodInfo method = typeof(TruckFuelStation).GetMethod(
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