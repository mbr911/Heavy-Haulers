using System;
using System.IO;
using System.Reflection;
using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HeavyHaulers.Tests
{
    public sealed class MaterialLoadingStationTests
    {
        private string saveDirectory;
        private GameObject saveObject;
        private GameObject stationObject;
        private CompanySaveSystem companySave;
        private MaterialLoadingStation station;
        private PayloadMaterialDefinition material;

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "HeavyHaulersLoadingTests_" + Guid.NewGuid().ToString("N"));
            saveObject = new GameObject("LoadingStationSaveTest");
            companySave = saveObject.AddComponent<CompanySaveSystem>();
            SetPrivateField(companySave, "saveDirectoryOverride", saveDirectory);
            Assert.IsTrue(companySave.CreateNewCareer(0L, string.Empty, out string createError), createError);

            material = ScriptableObject.CreateInstance<PayloadMaterialDefinition>();
            SetPrivateField(material, "materialType", PayloadMaterialType.Sand);
            SetPrivateField(material, "bulkDensityKgPerCubicMetre", 1650f);

            stationObject = new GameObject("MaterialLoadingStationTest");
            stationObject.AddComponent<BoxCollider>().isTrigger = true;
            station = stationObject.AddComponent<MaterialLoadingStation>();
            SetPrivateField(station, "companySave", companySave);
            SetPrivateField(station, "material", material);
            SetPrivateField(station, "stockpileId", "test-sand-stockpile");
            SetPrivateField(station, "startingStockVolumeCubicMetres", 14f);
        }

        [TearDown]
        public void TearDown()
        {
            if (stationObject != null)
                Object.DestroyImmediate(stationObject);
            if (saveObject != null)
                Object.DestroyImmediate(saveObject);
            if (material != null)
                Object.DestroyImmediate(material);
            if (Directory.Exists(saveDirectory))
                Directory.Delete(saveDirectory, true);
        }

        [Test]
        public void InitializationCreatesPersistentStartingStockOnce()
        {
            Assert.IsTrue(station.InitializeStockpile(out string initializeError), initializeError);
            Assert.AreEqual(14f, station.AvailableVolumeCubicMetres);

            Assert.IsTrue(companySave.TryAdjustMaterialStockpile(
                "test-sand-stockpile", PayloadMaterialType.Sand, -6f, out string withdrawalError), withdrawalError);
            Assert.AreEqual(8f, station.AvailableVolumeCubicMetres);

            Assert.IsTrue(station.InitializeStockpile(out string secondInitializeError), secondInitializeError);
            Assert.AreEqual(8f, station.AvailableVolumeCubicMetres);
        }

        [Test]
        public void ExistingStockpileCannotChangeItsMaterialCategory()
        {
            Assert.IsTrue(companySave.TryAdjustMaterialStockpile(
                "test-sand-stockpile", PayloadMaterialType.CrushedAggregate, 5f, out string createError), createError);
            Assert.IsFalse(station.InitializeStockpile(out string error));
            StringAssert.Contains("different material category", error);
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