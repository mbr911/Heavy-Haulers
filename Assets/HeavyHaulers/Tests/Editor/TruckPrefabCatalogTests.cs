using System.Collections.Generic;
using System.Reflection;
using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class TruckPrefabCatalogTests
    {
        [Test]
        public void CatalogRejectsDuplicateUnknownAndIdentityMissingPrefabs()
        {
            TruckPrefabCatalog catalog = ScriptableObject.CreateInstance<TruckPrefabCatalog>();
            GameObject validPrefab = new GameObject("ValidTruckPrefab");
            GameObject missingIdentityPrefab = new GameObject("MissingIdentityPrefab");
            AddTruckPersistenceComponents(validPrefab, true);
            AddTruckPersistenceComponents(missingIdentityPrefab, false);

            SetPrivateField(catalog, "entries", new[]
            {
                new TruckPrefabEntry { truckId = "daf-1600-f218", prefab = validPrefab },
                new TruckPrefabEntry { truckId = "daf-1600-f218", prefab = validPrefab },
                new TruckPrefabEntry { truckId = "unknown-truck", prefab = validPrefab },
                new TruckPrefabEntry { truckId = "toyota-da116-1976", prefab = missingIdentityPrefab }
            });

            try
            {
                Assert.That(catalog.Validate(false, out List<string> errors), Is.False);
                Assert.That(errors.Exists(error => error.Contains("Duplicate")), Is.True);
                Assert.That(errors.Exists(error => error.Contains("unknown fleet truck")), Is.True);
                Assert.That(errors.Exists(error => error.Contains("TruckInstanceIdentity")), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(validPrefab);
                Object.DestroyImmediate(missingIdentityPrefab);
            }
        }

        [Test]
        public void CompleteFleetValidationReportsEveryMissingPrefab()
        {
            TruckPrefabCatalog catalog = ScriptableObject.CreateInstance<TruckPrefabCatalog>();
            SetPrivateField(catalog, "entries", new TruckPrefabEntry[0]);

            try
            {
                Assert.That(catalog.Validate(true, out List<string> errors), Is.False);
                Assert.That(errors.FindAll(error => error.Contains("missing approved fleet truck")).Count,
                    Is.EqualTo(TruckFleetSpecifications.All.Count));
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void LaunchFleetContainsFiveApprovedTrucksAndKeepsUralResearchSeparate()
        {
            Assert.That(TruckFleetSpecifications.All.Count, Is.EqualTo(5));
            CollectionAssert.AreEqual(
                new[] { "daf-1600-f218", "toyota-da116-1976", "shacman-f3000",
                    "renault-kerax-380-34", "hino-700-zs-4041" },
                System.Array.ConvertAll(
                    new List<TruckFleetSpecification>(TruckFleetSpecifications.All).ToArray(),
                    specification => specification.TruckId));
            Assert.That(TruckFleetSpecifications.IsApprovedLaunchTruck("daf-1600-f218"), Is.True);
            Assert.That(TruckFleetSpecifications.IsApprovedLaunchTruck("hino-700-zs-4041"), Is.True);
            Assert.That(TruckFleetSpecifications.IsApprovedLaunchTruck("ural-next-55571-5121-74"), Is.False);
            Assert.That(TruckFleetSpecifications.TryGet("ural-next-55571-5121-74", out _), Is.False);
            Assert.That(TruckFleetSpecifications.TryGetResearchSpecification(
                "ural-next-55571-5121-74", out TruckFleetSpecification ural), Is.True);
            Assert.That(ural.DisplayName, Does.Contain("Ural NEXT"));
        }

        [Test]
        public void LaunchCatalogRejectsResearchOnlyUralEntry()
        {
            TruckPrefabCatalog catalog = ScriptableObject.CreateInstance<TruckPrefabCatalog>();
            GameObject prefab = new GameObject("ResearchOnlyUralPrefab");
            AddTruckPersistenceComponents(prefab, true);
            SetPrivateField(catalog, "entries", new[]
            {
                new TruckPrefabEntry { truckId = "ural-next-55571-5121-74", prefab = prefab }
            });

            try
            {
                Assert.That(catalog.Validate(false, out List<string> errors), Is.False);
                Assert.That(errors.Exists(error => error.Contains("research-only")), Is.True);
                Assert.That(catalog.TryGetPrefab("ural-next-55571-5121-74", out _), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(prefab);
            }
        }

        [Test]
        public void SpawnInjectsOwnedTruckIdentityBeforeFirstFrame()
        {
            GameObject managerObject = new GameObject("GarageSpawnServiceTest");
            GameObject prefab = new GameObject("TruckPrefab");
            GameObject spawnPointObject = new GameObject("SpawnPoint");
            CompanySaveSystem save = managerObject.AddComponent<CompanySaveSystem>();
            TruckGarageSpawnService service = managerObject.AddComponent<TruckGarageSpawnService>();
            TruckPrefabCatalog catalog = ScriptableObject.CreateInstance<TruckPrefabCatalog>();
            AddTruckPersistenceComponents(prefab, true);
            SetPrivateField(catalog, "entries", new[]
            {
                new TruckPrefabEntry { truckId = "daf-1600-f218", prefab = prefab }
            });
            SetPrivateField(service, "companySave", save);
            SetPrivateField(service, "prefabCatalog", catalog);
            string saveDirectory = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), "HHSpawnTest_" + System.Guid.NewGuid().ToString("N"));
            SetPrivateField(save, "saveDirectoryOverride", saveDirectory);

            try
            {
                Assert.That(save.CreateNewCareer(0, "daf-1600-f218", out string createError), Is.True, createError);
                Assert.That(service.TrySpawnActiveTruck(spawnPointObject.transform,
                    out GameObject spawned, out string spawnError), Is.True, spawnError);
                TruckInstanceIdentity identity = spawned.GetComponent<TruckInstanceIdentity>();
                Assert.That(identity.IsRuntimeOnlyIdentity, Is.False);
                Assert.That(identity.PersistentId, Is.EqualTo(save.ActiveTruckOwnershipId));
            }
            finally
            {
                if (service.ActiveTruckInstance != null)
                    Object.DestroyImmediate(service.ActiveTruckInstance);
                Object.DestroyImmediate(managerObject);
                Object.DestroyImmediate(prefab);
                Object.DestroyImmediate(spawnPointObject);
                Object.DestroyImmediate(catalog);
                if (System.IO.Directory.Exists(saveDirectory))
                    System.IO.Directory.Delete(saveDirectory, true);
            }
        }

        [Test]
        public void SwitchingOwnedTruckUpdatesActiveRecordAndReusesSpawnedInstance()
        {
            GameObject managerObject = new GameObject("GarageSwitchServiceTest");
            GameObject firstPrefab = new GameObject("FirstTruckPrefab");
            GameObject secondPrefab = new GameObject("SecondTruckPrefab");
            GameObject spawnPointObject = new GameObject("SpawnPoint");
            CompanySaveSystem save = managerObject.AddComponent<CompanySaveSystem>();
            TruckGarageSpawnService service = managerObject.AddComponent<TruckGarageSpawnService>();
            TruckPrefabCatalog catalog = ScriptableObject.CreateInstance<TruckPrefabCatalog>();
            AddTruckPersistenceComponents(firstPrefab, true);
            AddTruckPersistenceComponents(secondPrefab, true);
            SetPrivateField(catalog, "entries", new[]
            {
                new TruckPrefabEntry { truckId = "daf-1600-f218", prefab = firstPrefab },
                new TruckPrefabEntry { truckId = "toyota-da116-1976", prefab = secondPrefab }
            });
            SetPrivateField(service, "companySave", save);
            SetPrivateField(service, "prefabCatalog", catalog);
            string saveDirectory = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), "HHSpawnSwitchTest_" + System.Guid.NewGuid().ToString("N"));
            SetPrivateField(save, "saveDirectoryOverride", saveDirectory);

            try
            {
                Assert.That(save.CreateNewCareer(0, "daf-1600-f218", out string createError), Is.True, createError);
                Assert.That(save.TryPurchaseTruck("toyota-da116-1976", 0,
                    out string secondOwnershipId, out string purchaseError), Is.True, purchaseError);

                Assert.That(service.TrySpawnActiveTruck(spawnPointObject.transform,
                    out GameObject firstSpawn, out string firstError), Is.True, firstError);
                Assert.That(service.TrySpawnOwnedTruck(secondOwnershipId, spawnPointObject.transform,
                    out GameObject secondSpawn, out string secondError), Is.True, secondError);
                Assert.That(secondSpawn, Is.Not.SameAs(firstSpawn));
                Assert.That(save.ActiveTruckOwnershipId, Is.EqualTo(secondOwnershipId));
                Assert.That(secondSpawn.GetComponent<TruckInstanceIdentity>().PersistentId,
                    Is.EqualTo(secondOwnershipId));
                Assert.That(save.TryGetOwnedTruckVehicleStateJson(
                    firstSpawn.GetComponent<TruckInstanceIdentity>().PersistentId, out string firstTruckState), Is.True);
                Assert.That(firstTruckState, Is.Not.Empty,
                    "The outgoing truck state must be saved before its instance is destroyed.");

                Assert.That(service.TrySpawnOwnedTruck(secondOwnershipId, spawnPointObject.transform,
                    out GameObject reusedSpawn, out string reuseError), Is.True, reuseError);
                Assert.That(reusedSpawn, Is.SameAs(secondSpawn));
            }
            finally
            {
                if (service.ActiveTruckInstance != null)
                    Object.DestroyImmediate(service.ActiveTruckInstance);
                Object.DestroyImmediate(managerObject);
                Object.DestroyImmediate(firstPrefab);
                Object.DestroyImmediate(secondPrefab);
                Object.DestroyImmediate(spawnPointObject);
                Object.DestroyImmediate(catalog);
                if (System.IO.Directory.Exists(saveDirectory))
                    System.IO.Directory.Delete(saveDirectory, true);
            }
        }

        private static void AddTruckPersistenceComponents(GameObject prefab, bool addIdentity)
        {
            prefab.AddComponent<Rigidbody>();
            prefab.AddComponent<TruckVehicleController>();
            prefab.AddComponent<TruckWorkshopSystem>();
            if (addIdentity)
                prefab.AddComponent<TruckInstanceIdentity>();
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, "Missing serialized field " + fieldName);
            field.SetValue(target, value);
        }
        [Test]
        public void FailedOutgoingTruckSavePreventsVehicleSwitch()
        {
            GameObject managerObject = new GameObject("GarageFailedSwitchServiceTest");
            GameObject firstPrefab = new GameObject("FirstTruckPrefab");
            GameObject secondPrefab = new GameObject("SecondTruckPrefab");
            GameObject spawnPointObject = new GameObject("SpawnPoint");
            CompanySaveSystem save = managerObject.AddComponent<CompanySaveSystem>();
            TruckGarageSpawnService service = managerObject.AddComponent<TruckGarageSpawnService>();
            TruckPrefabCatalog catalog = ScriptableObject.CreateInstance<TruckPrefabCatalog>();
            AddTruckPersistenceComponents(firstPrefab, true);
            AddTruckPersistenceComponents(secondPrefab, true);
            SetPrivateField(catalog, "entries", new[]
            {
                new TruckPrefabEntry { truckId = "daf-1600-f218", prefab = firstPrefab },
                new TruckPrefabEntry { truckId = "toyota-da116-1976", prefab = secondPrefab }
            });
            SetPrivateField(service, "companySave", save);
            SetPrivateField(service, "prefabCatalog", catalog);
            string saveDirectory = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), "HHSpawnFailureTest_" + System.Guid.NewGuid().ToString("N"));
            string blockingFile = saveDirectory + ".file";
            SetPrivateField(save, "saveDirectoryOverride", saveDirectory);

            try
            {
                Assert.That(save.CreateNewCareer(0, "daf-1600-f218", out string createError), Is.True, createError);
                Assert.That(save.TryPurchaseTruck("toyota-da116-1976", 0,
                    out string secondOwnershipId, out string purchaseError), Is.True, purchaseError);
                Assert.That(service.TrySpawnActiveTruck(spawnPointObject.transform,
                    out GameObject firstSpawn, out string firstError), Is.True, firstError);

                System.IO.File.WriteAllText(blockingFile, "not a directory");
                SetPrivateField(save, "saveDirectoryOverride", blockingFile);
                Assert.That(service.TrySpawnOwnedTruck(secondOwnershipId, spawnPointObject.transform,
                    out GameObject rejectedSpawn, out string switchError), Is.False);
                Assert.That(switchError, Does.Contain("could not be saved"));
                Assert.That(rejectedSpawn, Is.Null);
                Assert.That(service.ActiveTruckInstance, Is.SameAs(firstSpawn));
                Assert.That(save.ActiveTruckOwnershipId,
                    Is.EqualTo(firstSpawn.GetComponent<TruckInstanceIdentity>().PersistentId));
            }
            finally
            {
                if (service.ActiveTruckInstance != null)
                    Object.DestroyImmediate(service.ActiveTruckInstance);
                Object.DestroyImmediate(managerObject);
                Object.DestroyImmediate(firstPrefab);
                Object.DestroyImmediate(secondPrefab);
                Object.DestroyImmediate(spawnPointObject);
                Object.DestroyImmediate(catalog);
                if (System.IO.Directory.Exists(saveDirectory))
                    System.IO.Directory.Delete(saveDirectory, true);
                if (System.IO.File.Exists(blockingFile))
                    System.IO.File.Delete(blockingFile);
            }
        }
    }
}
