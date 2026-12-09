using System;
using System.IO;
using System.Reflection;
using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class CompanySaveSystemTests
    {
        private string directory;
        private string savePath;

        private void SetSaveDirectory(CompanySaveSystem system)
        {
            FieldInfo field = typeof(CompanySaveSystem).GetField(
                "saveDirectoryOverride", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            field.SetValue(system, directory);
        }

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "HeavyHaulersTests_" + Guid.NewGuid().ToString("N"));
            savePath = Path.Combine(directory, "career.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }

        [Test]
        public void CareerSaveRoundTripsOwnedFleetAndActiveTruck()
        {
            CompanyCareerSaveData source = new CompanyCareerSaveData
            {
                companyFunds = 125000,
                activeTruckOwnershipId = "truck-2"
            };
            source.ownedTrucks.Add(new OwnedTruckSaveData
            {
                ownershipId = "truck-1",
                truckId = "daf-1600-f218",
                acquisitionCost = 45000
            });
            source.ownedTrucks.Add(new OwnedTruckSaveData
            {
                ownershipId = "truck-2",
                truckId = "ural-next-55571-5121-74",
                acquisitionCost = 80000
            });

            Assert.That(CompanySaveFile.TrySave(savePath, source, out string saveError), Is.True, saveError);
            Assert.That(CompanySaveFile.TryLoad(savePath, out CompanyCareerSaveData loaded, out string loadError),
                Is.True, loadError);
            Assert.That(loaded.companyFunds, Is.EqualTo(125000));
            Assert.That(loaded.ownedTrucks.Count, Is.EqualTo(2));
            Assert.That(loaded.activeTruckOwnershipId, Is.EqualTo("truck-2"));
            Assert.That(loaded.ownedTrucks[1].truckId, Is.EqualTo("ural-next-55571-5121-74"));
        }

        [Test]
        public void SaveValidationRejectsDuplicateOwnershipIds()
        {
            CompanyCareerSaveData data = new CompanyCareerSaveData();
            data.ownedTrucks.Add(new OwnedTruckSaveData
            {
                ownershipId = "same-id",
                truckId = "daf-1600-f218"
            });
            data.ownedTrucks.Add(new OwnedTruckSaveData
            {
                ownershipId = "same-id",
                truckId = "toyota-da116-1976"
            });

            Assert.That(CompanySaveFile.Validate(data, out string error), Is.False);
            Assert.That(error, Does.Contain("Duplicate truck ownership ID"));
        }

        [Test]
        public void SaveValidationRejectsAnActiveTruckNotOwnedByTheCompany()
        {
            CompanyCareerSaveData data = new CompanyCareerSaveData
            {
                activeTruckOwnershipId = "not-owned"
            };

            Assert.That(CompanySaveFile.Validate(data, out string error), Is.False);
            Assert.That(error, Does.Contain("does not belong"));
        }

        [Test]
        public void CorruptPrimarySaveRecoversFromBackup()
        {
            CompanyCareerSaveData original = new CompanyCareerSaveData { companyFunds = 1000 };
            Assert.That(CompanySaveFile.TrySave(savePath, original, out string firstError), Is.True, firstError);

            CompanyCareerSaveData updated = new CompanyCareerSaveData { companyFunds = 2000 };
            Assert.That(CompanySaveFile.TrySave(savePath, updated, out string secondError), Is.True, secondError);
            File.WriteAllText(savePath, "{ invalid json");

            Assert.That(CompanySaveFile.TryLoad(savePath, out CompanyCareerSaveData recovered, out string error),
                Is.True, error);
            Assert.That(recovered.companyFunds, Is.EqualTo(1000));
            Assert.That(error, Does.Contain("recovered"));
        }

        [Test]
        public void NewCareerRequiresKnownFleetTruckAndDoesNotInventStartingFunds()
        {
            GameObject gameObject = new GameObject("CompanySaveSystemTest");
            try
            {
                CompanySaveSystem system = gameObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.That(system.CreateNewCareer(250000, "unknown-truck", out string unknownError), Is.False);
                Assert.That(unknownError, Does.Contain("approved launch fleet"));
                Assert.That(system.IsInitialized, Is.False);
                Assert.That(system.CreateNewCareer(250000, "daf-1600-f218", out string error), Is.True, error);
                Assert.That(system.CompanyFunds, Is.EqualTo(250000));
                Assert.That(system.OwnedTrucks.Count, Is.EqualTo(1));
                Assert.That(system.ActiveTruckOwnershipId, Is.Not.Empty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void PurchaseSelectionSaleAndReloadPreserveCompanyState()
        {
            GameObject gameObject = new GameObject("CompanySaveTransactionTest");
            GameObject reloadObject = new GameObject("CompanySaveReloadTest");
            try
            {
                CompanySaveSystem system = gameObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.That(system.CreateNewCareer(1000, string.Empty, out string createError), Is.True, createError);

                Assert.That(system.TryPurchaseTruck("daf-1600-f218", 400,
                    out string firstId, out string purchaseError), Is.True, purchaseError);
                Assert.That(system.TryPurchaseTruck("ural-next-55571-5121-74", 300,
                    out string secondId, out purchaseError), Is.True, purchaseError);
                Assert.That(system.CompanyFunds, Is.EqualTo(300));
                Assert.That(system.TrySetActiveTruck(secondId, out string selectError), Is.True, selectError);
                Assert.That(system.TrySellTruck(secondId, 200, out string sellError), Is.True, sellError);
                Assert.That(system.ActiveTruckOwnershipId, Is.EqualTo(firstId));
                Assert.That(system.CompanyFunds, Is.EqualTo(500));

                CompanySaveSystem reloaded = reloadObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(reloaded);
                Assert.That(reloaded.Load(out string loadError), Is.True, loadError);
                Assert.That(reloaded.OwnedTrucks.Count, Is.EqualTo(1));
                Assert.That(reloaded.ActiveTruckOwnershipId, Is.EqualTo(firstId));
                Assert.That(reloaded.CompanyFunds, Is.EqualTo(500));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
                UnityEngine.Object.DestroyImmediate(reloadObject);
            }
        }

        [Test]
        public void CreatingNewCareerCannotOverwriteExistingSave()
        {
            GameObject gameObject = new GameObject("CompanySaveOverwriteTest");
            try
            {
                CompanySaveSystem system = gameObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.That(system.CreateNewCareer(500, string.Empty, out string firstError), Is.True, firstError);
                Assert.That(system.CreateNewCareer(900, string.Empty, out string secondError), Is.False);
                Assert.That(secondError, Does.Contain("already exists"));
                Assert.That(system.CompanyFunds, Is.EqualTo(500));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void FinancialAdjustmentsRejectOverspendingAndPersistValidChanges()
        {
            GameObject gameObject = new GameObject("CompanySaveFinanceTest");
            GameObject reloadObject = null;
            try
            {
                CompanySaveSystem system = gameObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.That(system.CreateNewCareer(500, string.Empty, out string createError), Is.True, createError);

                Assert.That(system.TryAdjustFunds(-600, out string overspendError), Is.False);
                Assert.That(overspendError, Does.Contain("insufficient"));
                Assert.That(system.CompanyFunds, Is.EqualTo(500));

                Assert.That(system.TryAdjustFunds(-200, out string expenseError), Is.True, expenseError);
                Assert.That(system.TryAdjustFunds(350, out string incomeError), Is.True, incomeError);
                Assert.That(system.CompanyFunds, Is.EqualTo(650));

                reloadObject = new GameObject("CompanySaveFinanceReload");
                CompanySaveSystem reloaded = reloadObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(reloaded);
                Assert.That(reloaded.Load(out string loadError), Is.True, loadError);
                Assert.That(reloaded.CompanyFunds, Is.EqualTo(650));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
                if (reloadObject != null)
                    UnityEngine.Object.DestroyImmediate(reloadObject);
            }
        }

        [Test]
        public void PurchaseRejectsInsufficientFundsAndPreservesBalance()
        {
            GameObject gameObject = new GameObject("CompanySavePurchaseTest");
            try
            {
                CompanySaveSystem system = gameObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.That(system.CreateNewCareer(100, string.Empty, out string createError), Is.True, createError);
                Assert.That(system.TryPurchaseTruck("shacman-f3000", 101, out _, out string error), Is.False);
                Assert.That(error, Does.Contain("insufficient"));
                Assert.That(system.CompanyFunds, Is.EqualTo(100));
                Assert.That(system.OwnedTrucks.Count, Is.EqualTo(0));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void VersionOneCareerSaveMigratesWithoutLosingFundsOrOwnedTrucks()
        {
            Directory.CreateDirectory(directory);
            string legacyJson = "{\\n" +
                "  \\"schemaVersion\\": 1,\\n" +
                "  \\"companyFunds\\": 7654,\\n" +
                "  \\"activeTruckOwnershipId\\": \\"\\",\\n" +
                "  \\"ownedTrucks\\": []\\n" +
                "}";
            File.WriteAllText(savePath, legacyJson);

            Assert.That(CompanySaveFile.TryLoad(savePath, out CompanyCareerSaveData loaded, out string error),
                Is.True, error);
            Assert.That(loaded.schemaVersion, Is.EqualTo(CompanySaveFile.CurrentSchemaVersion));
            Assert.That(loaded.companyFunds, Is.EqualTo(7654));
            Assert.That(loaded.activeContractId, Is.Empty);
            Assert.That(loaded.completedContractIds, Is.Empty);
        }

        [Test]
        public void ContractAcceptanceAndCompletionPersistAsOneCareerTransaction()
        {
            GameObject gameObject = new GameObject("CompanyContractSaveTest");
            GameObject reloadObject = new GameObject("CompanyContractSaveReloadTest");
            GameObject finalReloadObject = new GameObject("CompanyContractFinalReloadTest");
            try
            {
                CompanySaveSystem system = gameObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.That(system.CreateNewCareer(1000, string.Empty, out string createError), Is.True, createError);
                Assert.That(system.TryAcceptContract("site-sand-01", out string acceptError), Is.True, acceptError);
                Assert.That(system.TryRecordActiveContractDelivery(
                    PayloadMaterialType.Sand, 2.5f, out string progressError), Is.True, progressError);
                Assert.That(system.ActiveContractDeliveredVolumeCubicMetres, Is.EqualTo(2.5f).Within(0.0001f));
                Assert.That(system.ActiveContractId, Is.EqualTo("site-sand-01"));
                Assert.That(system.ActiveContractAcceptedAtUnixSeconds, Is.GreaterThan(0));

                CompanySaveSystem reloaded = reloadObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(reloaded);
                Assert.That(reloaded.Load(out string loadError), Is.True, loadError);
                Assert.That(reloaded.ActiveContractId, Is.EqualTo("site-sand-01"));
                Assert.That(reloaded.ActiveContractDeliveredVolumeCubicMetres, Is.EqualTo(2.5f).Within(0.0001f));
                Assert.AreEqual(PayloadMaterialType.Sand, reloaded.ActiveContractDeliveredMaterialType);
                Assert.That(reloaded.TryCompleteActiveContract(2500, out string completeError), Is.True, completeError);
                Assert.That(reloaded.CompanyFunds, Is.EqualTo(3500));
                Assert.That(reloaded.ActiveContractId, Is.Empty);
                Assert.That(reloaded.ActiveContractDeliveredVolumeCubicMetres, Is.EqualTo(0f));
                Assert.IsFalse(reloaded.ActiveContractHasDeliveredMaterial);
                CollectionAssert.Contains(reloaded.CompletedContractIds, "site-sand-01");

                CompanySaveSystem finalReload = finalReloadObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(finalReload);
                Assert.That(finalReload.Load(out string finalError), Is.True, finalError);
                Assert.That(finalReload.CompanyFunds, Is.EqualTo(3500));
                CollectionAssert.Contains(finalReload.CompletedContractIds, "site-sand-01");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
                UnityEngine.Object.DestroyImmediate(reloadObject);
                UnityEngine.Object.DestroyImmediate(finalReloadObject);
            }
        }

        [Test]
        public void ContractCancellationPersistsAndAllowsReacceptance()
        {
            GameObject gameObject = new GameObject("CompanyContractCancelTest");
            GameObject reloadObject = new GameObject("CompanyContractCancelReloadTest");
            try
            {
                CompanySaveSystem system = gameObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.That(system.CreateNewCareer(0, string.Empty, out string createError), Is.True, createError);
                Assert.That(system.TryAcceptContract("site-gravel-02", out string acceptError), Is.True, acceptError);
                Assert.That(system.TryCancelActiveContract(out string cancelError), Is.True, cancelError);

                CompanySaveSystem reloaded = reloadObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(reloaded);
                Assert.That(reloaded.Load(out string loadError), Is.True, loadError);
                Assert.That(reloaded.ActiveContractId, Is.Empty);
                Assert.That(reloaded.TryAcceptContract("site-gravel-02", out string retryError), Is.True, retryError);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
                UnityEngine.Object.DestroyImmediate(reloadObject);
            }
        }

        [Test]
        public void VersionTwoCareerSaveMigratesContractProgressIntoSchemaFour()
        {
            Directory.CreateDirectory(directory);
            string legacyJson = "{\\n" +
                "  \\"schemaVersion\\": 2,\\n" +
                "  \\"companyFunds\\": 8800,\\n" +
                "  \\"activeTruckOwnershipId\\": \\"\",\\n" +
                "  \\"ownedTrucks\\": [],\\n" +
                "  \\"activeContractId\\": \\"site-concrete-03\",\\n" +
                "  \\"activeContractAcceptedAtUnixSeconds\\": 1700000000,\\n" +
                "  \\"completedContractIds\\": [\\"site-sand-01\\"]\\n" +
                "}";
            File.WriteAllText(savePath, legacyJson);

            Assert.That(CompanySaveFile.TryLoad(savePath, out CompanyCareerSaveData loaded, out string error),
                Is.True, error);
            Assert.That(loaded.schemaVersion, Is.EqualTo(4));
            Assert.That(loaded.companyFunds, Is.EqualTo(8800));
            Assert.That(loaded.activeContractId, Is.EqualTo("site-concrete-03"));
            Assert.That(loaded.activeContractAcceptedAtUnixSeconds, Is.EqualTo(1700000000));
            CollectionAssert.Contains(loaded.completedContractIds, "site-sand-01");
            Assert.That(loaded.materialStockpiles, Is.Empty);
        }

        [Test]
        public void MaterialStockpileAdjustmentsPersistAndRejectUnderflowOrMaterialChanges()
        {
            GameObject gameObject = new GameObject("MaterialStockpileSaveTest");
            GameObject reloadObject = new GameObject("MaterialStockpileReloadTest");
            try
            {
                CompanySaveSystem system = gameObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.That(system.CreateNewCareer(0, string.Empty, out string createError), Is.True, createError);
                Assert.That(system.TryAdjustMaterialStockpile("quarry-north", PayloadMaterialType.CrushedAggregate,
                    12f, out string initializeError), Is.True, initializeError);
                Assert.That(system.TryAdjustMaterialStockpile("quarry-north", PayloadMaterialType.CrushedAggregate,
                    -5f, out string withdrawError), Is.True, withdrawError);
                Assert.That(system.TryAdjustMaterialStockpile("quarry-north", PayloadMaterialType.CrushedAggregate,
                    -8f, out string underflowError), Is.False);
                Assert.That(underflowError, Does.Contain("enough material"));
                Assert.That(system.TryAdjustMaterialStockpile("quarry-north", PayloadMaterialType.Sand,
                    1f, out string mismatchError), Is.False);
                Assert.That(mismatchError, Does.Contain("different material"));

                CompanySaveSystem reloaded = reloadObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(reloaded);
                Assert.That(reloaded.Load(out string loadError), Is.True, loadError);
                Assert.That(reloaded.TryGetMaterialStockpile("quarry-north", out MaterialStockpileSaveData stockpile),
                    Is.True);
                Assert.That(stockpile.availableVolumeCubicMetres, Is.EqualTo(7f).Within(0.0001f));
                Assert.That(stockpile.materialType, Is.EqualTo(PayloadMaterialType.CrushedAggregate));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
                UnityEngine.Object.DestroyImmediate(reloadObject);
            }
        }

        [Test]
        public void ContractDeliveryProgressRejectsMixedMaterialsAndPersists()
        {
            GameObject gameObject = new GameObject("ContractDeliveryProgressTest");
            GameObject reloadObject = new GameObject("ContractDeliveryProgressReloadTest");
            try
            {
                CompanySaveSystem system = gameObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.That(system.CreateNewCareer(0L, string.Empty, out string createError), Is.True, createError);
                Assert.That(system.TryAcceptContract("site-concrete-03", out string acceptError), Is.True, acceptError);
                Assert.That(system.TryRecordActiveContractDelivery(
                    PayloadMaterialType.Concrete, 1.25f, out string progressError), Is.True, progressError);
                Assert.IsFalse(system.TryRecordActiveContractDelivery(
                    PayloadMaterialType.Sand, 0.5f, out string mismatchError));
                StringAssert.Contains("cannot mix", mismatchError);

                CompanySaveSystem reloaded = reloadObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(reloaded);
                Assert.That(reloaded.Load(out string loadError), Is.True, loadError);
                Assert.AreEqual(1.25f, reloaded.ActiveContractDeliveredVolumeCubicMetres, 0.0001f);
                Assert.AreEqual(PayloadMaterialType.Concrete, reloaded.ActiveContractDeliveredMaterialType);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
                UnityEngine.Object.DestroyImmediate(reloadObject);
            }
        }
    }
}
