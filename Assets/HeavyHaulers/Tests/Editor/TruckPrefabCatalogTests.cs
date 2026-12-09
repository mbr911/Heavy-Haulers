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
            validPrefab.AddComponent<TruckInstanceIdentity>();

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
        public void SpawnInjectsOwnedTruckIdentityBeforeFirstFrame()
        {
            GameObject managerObject = new GameObject("GarageSpawnServiceTest");
            GameObject prefab = new GameObject("TruckPrefab");
            GameObject spawnPointObject = new GameObject("SpawnPoint");
            CompanySaveSystem save = managerObject.AddComponent<CompanySaveSystem>();
            TruckGarageSpawnService service = managerObject.AddComponent<TruckGarageSpawnService>();
            TruckPrefabCatalog catalog = ScriptableObject.CreateInstance<TruckPrefabCatalog>();
            prefab.AddComponent<TruckInstanceIdentity>();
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

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, "Missing serialized field " + fieldName);
            field.SetValue(target, value);
        }
    }
}
