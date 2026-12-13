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
                truckId = "toyota-da116-1976",
                acquisitionCost = 80000
            });

            Assert.That(CompanySaveFile.TrySave(savePath, source, out string saveError), Is.True, saveError);
            Assert.That(CompanySaveFile.TryLoad(savePath, out CompanyCareerSaveData loaded, out string loadError),
                Is.True, loadError);
            Assert.That(loaded.companyFunds, Is.EqualTo(125000));
            Assert.That(loaded.ownedTrucks.Count, Is.EqualTo(2));
            Assert.That(loaded.activeTruckOwnershipId, Is.EqualTo("truck-2"));
            Assert.That(loaded.ownedTrucks[1].truckId, Is.EqualTo("toyota-da116-1976"));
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
        public void NewCareerRequiresKnownFleetTruckAndAcceptsUralLaunchTruck()
        {
            GameObject gameObject = new GameObject("CompanySaveSystemTest");
            try
            {
                CompanySaveSystem system = gameObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.That(system.CreateNewCareer(250000, "unknown-truck", out string unknownError), Is.False);
                Assert.That(unknownError, Does.Contain("approved launch fleet"));
                Assert.That(system.CreateNewCareer(250000, "ural-next-55571-5121-74", out string uralError), Is.True, uralError);
                Assert.That(system.CompanyFunds, Is.EqualTo(250000));
                Assert.That(system.OwnedTrucks.Count, Is.EqualTo(1));
                Assert.That(system.OwnedTrucks[0].truckId, Is.EqualTo("ural-next-55571-5121-74"));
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
                Assert.That(system.TryPurchaseTruck("toyota-da116-1976", 300,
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
        public void ConfirmedNewCareerArchivesPreviousPrimaryAndBackup()
        {
            GameObject gameObject = new GameObject("CompanySaveArchiveTest");
            try
            {
                CompanySaveSystem system = gameObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.That(system.CreateNewCareer(500, string.Empty, out string createError), Is.True, createError);
                Assert.That(system.TryAdjustFunds(100, out string adjustError), Is.True, adjustError);
                Assert.That(File.Exists(savePath), Is.True);
                Assert.That(File.Exists(savePath + ".bak"), Is.True);

                Assert.That(system.CreateNewCareerPreservingExisting(
                    900, string.Empty, out string archivePath, out string archiveError), Is.True, archiveError);

                Assert.That(archivePath, Is.Not.Empty);
                Assert.That(File.Exists(archivePath), Is.True);
                Assert.That(File.Exists(archivePath + ".bak"), Is.True);
                Assert.That(CompanySaveFile.TryLoad(
                    archivePath, out CompanyCareerSaveData archived, out string archivedError), Is.True, archivedError);
                Assert.That(archived.companyFunds, Is.EqualTo(600));
                Assert.That(system.CompanyFunds, Is.EqualTo(900));
                Assert.That(File.Exists(savePath), Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void InvalidStarterTruckDoesNotMoveOrReplaceExistingCareer()
        {
            GameObject gameObject = new GameObject("CompanySaveArchiveRollbackTest");
            try
            {
                CompanySaveSystem system = gameObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.That(system.CreateNewCareer(500, string.Empty, out string createError), Is.True, createError);

                Assert.That(system.CreateNewCareerPreservingExisting(
                    900, "unknown-truck", out string archivePath, out string error), Is.False);
                Assert.That(error, Does.Contain("approved launch fleet"));
                Assert.That(archivePath, Is.Empty);
                Assert.That(File.Exists(savePath), Is.True);
                Assert.That(CompanySaveFile.TryLoad(
                    savePath, out CompanyCareerSaveData preserved, out string loadError), Is.True, loadError);
                Assert.That(preserved.companyFunds, Is.EqualTo(500));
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
            char quote = (char)34;
            string legacyJson = "{" + quote + "schemaVersion" + quote + ":1,"
                + quote + "companyFunds" + quote + ":7654,"
                + quote + "activeTruckOwnershipId" + quote + ":" + quote + quote + ","
                + quote + "ownedTrucks" + quote + ":[]}";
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
        public void VersionTwoCareerSaveMigratesContractProgressIntoSchemaFive()
        {
            Directory.CreateDirectory(directory);
            string legacyJson = "{\n" +
                "  \"schemaVersion\": 2,\n" +
                "  \"companyFunds\": 8800,\n" +
                "  \"activeTruckOwnershipId\": \"\",\n" +
                "  \"ownedTrucks\": [],\n" +
                "  \"activeContractId\": \"site-concrete-03\",\n" +
                "  \"activeContractAcceptedAtUnixSeconds\": 1700000000,\n" +
                "  \"completedContractIds\": [\"site-sand-01\"]\n" +
                "}";
            File.WriteAllText(savePath, legacyJson);

            Assert.That(CompanySaveFile.TryLoad(savePath, out CompanyCareerSaveData loaded, out string error),
                Is.True, error);
            Assert.That(loaded.schemaVersion, Is.EqualTo(5));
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

        [Test]
        public void VersionFourCareerSaveMigratesOwnedTruckStateField()
        {
            Directory.CreateDirectory(directory);
            string legacyJson = "{\n" +
                "  \"schemaVersion\": 4,\n" +
                "  \"companyFunds\": 5000,\n" +
                "  \"activeTruckOwnershipId\": \"legacy-truck-001\",\n" +
                "  \"ownedTrucks\": [{\"ownershipId\":\"legacy-truck-001\",\"truckId\":\"daf-1600-f218\",\"acquisitionCost\":0,\"acquiredAtUnixSeconds\":1700000000}],\n" +
                "  \"completedContractIds\": [],\n" +
                "  \"materialStockpiles\": []\n" +
                "}";
            File.WriteAllText(savePath, legacyJson);

            Assert.IsTrue(CompanySaveFile.TryLoad(savePath, out CompanyCareerSaveData loaded, out string error), error);
            Assert.AreEqual(6, loaded.schemaVersion);
            Assert.That(loaded.truckMaintenanceRecords, Is.Empty);
            Assert.AreEqual(string.Empty, loaded.ownedTrucks[0].vehicleStateJson);
            Assert.AreEqual("legacy-truck-001", loaded.activeTruckOwnershipId);
        }

        [Test]
        public void TruckMaintenanceHistoryPersistsPerOwnershipRecordAndSurvivesReload()
        {
            GameObject systemObject = new GameObject("TruckMaintenanceHistorySaveTest");
            GameObject reloadObject = new GameObject("TruckMaintenanceHistoryReloadTest");
            try
            {
                CompanySaveSystem system = systemObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.That(system.CreateNewCareer(25000L, "daf-1600-f218", out string createError), Is.True, createError);
                string ownershipId = system.ActiveTruckOwnershipId;
                Assert.That(system.TryPurchaseTruck("toyota-da116-1976", 5000L,
                    out string secondOwnershipId, out string purchaseError), Is.True, purchaseError);

                Assert.That(system.TryRecordTruckMaintenance(
                    ownershipId, true, false, 0.42f, 0.1f, 1250L, out string recordError), Is.True, recordError);
                Assert.That(system.TruckMaintenanceRecords.Count, Is.EqualTo(1));
                Assert.That(system.TruckMaintenanceRecords[0].truckId, Is.EqualTo("daf-1600-f218"));
                Assert.That(system.TruckMaintenanceRecords[0].engineWearBefore01, Is.EqualTo(0.42f).Within(0.0001f));
                Assert.That(system.TryRecordTruckMaintenance(
                    "not-owned", false, true, 0f, 0.3f, 500L, out _), Is.False);
                Assert.That(system.TrySellTruck(ownershipId, 1000L, out string saleError), Is.True, saleError);
                Assert.That(system.ActiveTruckOwnershipId, Is.EqualTo(secondOwnershipId));

                CompanySaveSystem reloaded = reloadObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(reloaded);
                Assert.That(reloaded.Load(out string loadError), Is.True, loadError);
                Assert.That(reloaded.TruckMaintenanceRecords.Count, Is.EqualTo(1));
                TruckMaintenanceRecordSaveData record = reloaded.TruckMaintenanceRecords[0];
                Assert.That(record.ownershipId, Is.EqualTo(ownershipId));
                Assert.That(record.repairedEngine, Is.True);
                Assert.That(record.repairedClutch, Is.False);
                Assert.That(record.costFundUnits, Is.EqualTo(1250L));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(systemObject);
                UnityEngine.Object.DestroyImmediate(reloadObject);
            }
        }

        [Test]
        public void VersionFiveCareerSaveMigratesToEmptyMaintenanceHistory()
        {
            Directory.CreateDirectory(directory);
            char quote = (char)34;
            string legacyJson = "{" + quote + "schemaVersion" + quote + ":5,"
                + quote + "companyFunds" + quote + ":5000,"
                + quote + "activeTruckOwnershipId" + quote + ":" + quote + "legacy-truck-001" + quote + ","
                + quote + "ownedTrucks" + quote + ":[{" + quote + "ownershipId" + quote + ":" + quote + "legacy-truck-001" + quote + ","
                + quote + "truckId" + quote + ":" + quote + "daf-1600-f218" + quote + ","
                + quote + "acquisitionCost" + quote + ":0}],"
                + quote + "completedContractIds" + quote + ":[],"
                + quote + "materialStockpiles" + quote + ":[]}";
            File.WriteAllText(savePath, legacyJson);

            Assert.That(CompanySaveFile.TryLoad(savePath, out CompanyCareerSaveData loaded, out string error), Is.True, error);
            Assert.That(loaded.schemaVersion, Is.EqualTo(7));
            Assert.That(loaded.truckMaintenanceRecords, Is.Empty);
            Assert.That(loaded.workSiteMaterialDeliveries, Is.Empty);
            Assert.That(loaded.completedSiteDeliveryContractIds, Is.Empty);
            Assert.That(loaded.ownedTrucks[0].ownershipId, Is.EqualTo("legacy-truck-001"));
        }

        [Test]
        public void CompletedContractAtomicallyAddsMaterialToWorkSiteLedger()
        {
            GameObject saveObject = new GameObject("WorkSiteDeliveryLedgerTest");
            try
            {
                CompanySaveSystem save = saveObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(save);
                Assert.That(save.CreateNewCareer(10000L, "daf-1600-f218", out string createError), Is.True, createError);
                Assert.That(save.TryAcceptContract("site-sand-001", out string acceptError), Is.True, acceptError);
                string ownershipId = save.ActiveTruckOwnershipId;
                Assert.That(save.TrySetOwnedTruckVehicleStateJson(ownershipId, "{}", out string stateError), Is.False,
                    "Invalid vehicle state must not be used to complete a contract.");

                float notifiedSiteVolume = 0f;
                int notifiedDeliveryCount = 0;
                save.WorkSiteMaterialDeliveryCommitted += (siteId, materialType, totalVolume, deliveryCount) =>
                {
                    if (siteId == "atbara-site-01" && materialType == PayloadMaterialType.Sand)
                    {
                        notifiedSiteVolume = totalVolume;
                        notifiedDeliveryCount = deliveryCount;
                    }
                };
                Assert.That(save.TryRecordActiveContractDelivery(PayloadMaterialType.Sand, 12.5f, out string deliveryError), Is.True, deliveryError);
                Assert.That(save.TryCompleteActiveContractAndSetOwnedTruckVehicleState(
                    2500L, ownershipId, "{\"version\":0,\"partIds\":[]}", "atbara-site-01", PayloadMaterialType.CrushedAggregate, 12.5f,
                    out _), Is.False, "The site ledger must not accept a material different from the completed contract cargo.");
                Assert.That(save.ActiveContractId, Is.EqualTo("site-sand-001"));
                Assert.That(save.TryCompleteActiveContractAndSetOwnedTruckVehicleState(
                    2500L, ownershipId, "{\"version\":0,\"partIds\":[]}", "atbara-site-01", PayloadMaterialType.Sand, 12.5f,
                    out string completionError), Is.True, completionError);

                Assert.That(save.TryGetWorkSiteMaterialDelivery(
                    "atbara-site-01", PayloadMaterialType.Sand, out WorkSiteMaterialDeliverySaveData ledger), Is.True);
                Assert.That(ledger.deliveredVolumeCubicMetres, Is.EqualTo(12.5f).Within(0.0001f));
                Assert.That(ledger.completedDeliveryCount, Is.EqualTo(1));
                Assert.That(notifiedSiteVolume, Is.EqualTo(12.5f).Within(0.0001f));
                Assert.That(notifiedDeliveryCount, Is.EqualTo(1));
                Assert.That(save.CompanyFunds, Is.EqualTo(12500L));
                Assert.That(save.TryAcceptContract("site-sand-002", out string nextAcceptError), Is.True, nextAcceptError);
                Assert.That(save.TryRecordActiveContractDelivery(PayloadMaterialType.Sand, 7.5f, out string nextDeliveryError), Is.True, nextDeliveryError);
                Assert.That(save.TryCompleteActiveContractAndSetOwnedTruckVehicleState(
                    1000L, ownershipId, "{\"version\":0,\"partIds\":[]}", "atbara-site-01", PayloadMaterialType.Sand, 7.5f,
                    out string nextCompletionError), Is.True, nextCompletionError);
                Assert.That(save.TryGetWorkSiteMaterialDelivery(
                    "atbara-site-01", PayloadMaterialType.Sand, out ledger), Is.True);
                Assert.That(ledger.deliveredVolumeCubicMetres, Is.EqualTo(20f).Within(0.0001f));
                Assert.That(ledger.completedDeliveryCount, Is.EqualTo(2));

                CompanySaveSystem reloaded = new GameObject("WorkSiteDeliveryLedgerReload").AddComponent<CompanySaveSystem>();
                try
                {
                    SetSaveDirectory(reloaded);
                    Assert.That(reloaded.Load(out string loadError), Is.True, loadError);
                    Assert.That(reloaded.TryGetWorkSiteMaterialDelivery(
                        "atbara-site-01", PayloadMaterialType.Sand, out ledger), Is.True);
                    Assert.That(ledger.deliveredVolumeCubicMetres, Is.EqualTo(20f).Within(0.0001f));
                    Assert.That(ledger.completedDeliveryCount, Is.EqualTo(2));
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(reloaded.gameObject);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(saveObject);
            }
        }

        [Test]
        public void VersionSixCareerSaveMigratesToEmptyWorkSiteDeliveryLedger()
        {
            Directory.CreateDirectory(directory);
            char quote = (char)34;
            string legacyJson = "{" + quote + "schemaVersion" + quote + ":6,"
                + quote + "companyFunds" + quote + ":5000,"
                + quote + "activeTruckOwnershipId" + quote + ":" + quote + "legacy-truck-001" + quote + ","
                + quote + "ownedTrucks" + quote + ":[{" + quote + "ownershipId" + quote + ":" + quote + "legacy-truck-001" + quote + ","
                + quote + "truckId" + quote + ":" + quote + "daf-1600-f218" + quote + ","
                + quote + "acquisitionCost" + quote + ":0}],"
                + quote + "completedContractIds" + quote + ":[],"
                + quote + "materialStockpiles" + quote + ":[],"
                + quote + "truckMaintenanceRecords" + quote + ":[]}";
            File.WriteAllText(savePath, legacyJson);

            Assert.That(CompanySaveFile.TryLoad(savePath, out CompanyCareerSaveData loaded, out string error), Is.True, error);
            Assert.That(loaded.schemaVersion, Is.EqualTo(7));
            Assert.That(loaded.workSiteMaterialDeliveries, Is.Empty);
            Assert.That(loaded.completedSiteDeliveryContractIds, Is.Empty);
        }

        [Test]
        public void OwnedTruckStateFundsStockpileAndContractTransactionsShareOneCareerSave()
        {
            GameObject systemObject = new GameObject("CentralVehicleSaveTest");
            GameObject reloadObject = new GameObject("CentralVehicleSaveReloadTest");
            try
            {
                CompanySaveSystem system = systemObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.IsTrue(system.CreateNewCareer(1000L, "daf-1600-f218", out string createError), createError);
                string ownershipId = system.ActiveTruckOwnershipId;

                const string firstState = "{\"version\":6,\"partIds\":[\"part-a\"]}";
                const string fuelState = "{\"version\":6,\"partIds\":[\"part-a\"],\"fuelLitres\":80}";
                const string loadingState = "{\"version\":6,\"partIds\":[\"part-a\"],\"payloadVolumeCubicMetres\":2}";
                const string deliveryState = "{\"version\":6,\"partIds\":[\"part-a\"],\"payloadVolumeCubicMetres\":0}";
                const string completedState = "{\"version\":6,\"partIds\":[\"part-a\"],\"payloadVolumeCubicMetres\":0}";

                Assert.IsTrue(system.TrySetOwnedTruckVehicleStateJson(ownershipId, firstState, out string stateError), stateError);
                Assert.IsTrue(system.TryAdjustFundsAndSetOwnedTruckVehicleState(
                    ownershipId, -200L, fuelState, out string fuelError), fuelError);
                Assert.AreEqual(800L, system.CompanyFunds);

                Assert.IsTrue(system.TryAdjustMaterialStockpile(
                    "quarry-yard", PayloadMaterialType.Sand, 10f, out string stockInitError), stockInitError);
                Assert.IsTrue(system.TryAdjustMaterialStockpileAndSetOwnedTruckVehicleState(
                    "quarry-yard", PayloadMaterialType.Sand, -4f, ownershipId, loadingState, out string loadError), loadError);

                Assert.IsTrue(system.TryAcceptContract("contract-yard-sand", out string acceptError), acceptError);
                Assert.IsTrue(system.TryRecordActiveContractDeliveryAndSetOwnedTruckVehicleState(
                    PayloadMaterialType.Sand, 2.5f, ownershipId, deliveryState, out string progressError), progressError);
                Assert.IsTrue(system.TryCompleteActiveContractAndSetOwnedTruckVehicleState(
                    500L, ownershipId, completedState, out string completeError), completeError);

                CompanySaveSystem reloaded = reloadObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(reloaded);
                Assert.IsTrue(reloaded.Load(out string reloadError), reloadError);
                Assert.AreEqual(1300L, reloaded.CompanyFunds);
                Assert.IsTrue(reloaded.TryGetMaterialStockpile("quarry-yard", out MaterialStockpileSaveData stockpile));
                Assert.AreEqual(6f, stockpile.availableVolumeCubicMetres, 0.0001f);
                Assert.IsTrue(reloaded.TryGetOwnedTruckVehicleStateJson(ownershipId, out string savedState));
                Assert.AreEqual(completedState, savedState);
                Assert.AreEqual(string.Empty, reloaded.ActiveContractId);
                CollectionAssert.Contains(reloaded.CompletedContractIds, "contract-yard-sand");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(systemObject);
                UnityEngine.Object.DestroyImmediate(reloadObject);
            }
        }

        [Test]
        public void AtomicFundsAndVehicleStateTransactionRollsBackOnInsufficientFunds()
        {
            GameObject gameObject = new GameObject("AtomicFundsRollbackTest");
            try
            {
                CompanySaveSystem system = gameObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.IsTrue(system.CreateNewCareer(100L, "daf-1600-f218", out string createError), createError);
                string ownershipId = system.ActiveTruckOwnershipId;
                const string originalState = "{\"version\":6,\"partIds\":[],\"fuelLitres\":20}";
                const string rejectedState = "{\"version\":6,\"partIds\":[],\"fuelLitres\":90}";
                Assert.IsTrue(system.TrySetOwnedTruckVehicleStateJson(ownershipId, originalState, out string stateError), stateError);

                Assert.IsFalse(system.TryAdjustFundsAndSetOwnedTruckVehicleState(
                    ownershipId, -200L, rejectedState, out string error));
                StringAssert.Contains("overdraw", error);
                Assert.AreEqual(100L, system.CompanyFunds);
                Assert.IsTrue(system.TryGetOwnedTruckVehicleStateJson(ownershipId, out string savedState));
                Assert.AreEqual(originalState, savedState);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void VehicleStateUpdatesRejectMalformedAndUnsupportedJson()
        {
            GameObject gameObject = new GameObject("VehicleStateValidationTest");
            try
            {
                CompanySaveSystem system = gameObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.That(system.CreateNewCareer(0L, "daf-1600-f218", out string createError), Is.True, createError);
                string ownershipId = system.ActiveTruckOwnershipId;

                Assert.That(system.TrySetOwnedTruckVehicleStateJson(
                    ownershipId, "{}", out _), Is.False);
                Assert.That(system.TrySetOwnedTruckVehicleStateJson(
                    ownershipId, "{\"version\":99,\"partIds\":[]}", out _), Is.False);
                Assert.That(system.TryGetOwnedTruckVehicleStateJson(ownershipId, out string savedState), Is.True);
                Assert.That(savedState, Is.Empty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }
        [Test]
        public void MaterialStockpilePurchaseAtomicallyDeductsFundsAndPersistsInventory()
        {
            GameObject gameObject = new GameObject("MaterialPurchaseTransactionTest");
            GameObject reloadObject = new GameObject("MaterialPurchaseReloadTest");
            try
            {
                CompanySaveSystem system = gameObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.IsTrue(system.CreateNewCareer(500L, string.Empty, out string createError), createError);

                Assert.IsTrue(system.TryPurchaseMaterialStockpile(
                    "supplier-sand", PayloadMaterialType.Sand, 2.5f, 125L,
                    out long totalCost, out string purchaseError), purchaseError);
                Assert.AreEqual(313L, totalCost);
                Assert.AreEqual(187L, system.CompanyFunds);
                Assert.IsTrue(system.TryGetMaterialStockpile(
                    "supplier-sand", out MaterialStockpileSaveData stockpile));
                Assert.AreEqual(2.5f, stockpile.availableVolumeCubicMetres, 0.0001f);

                Assert.IsFalse(system.TryPurchaseMaterialStockpile(
                    "supplier-sand", PayloadMaterialType.Sand, 2f, 100L,
                    out long rejectedCost, out string insufficientError));
                Assert.AreEqual(0L, rejectedCost);
                StringAssert.Contains("insufficient", insufficientError);
                Assert.AreEqual(187L, system.CompanyFunds);
                Assert.AreEqual(2.5f, stockpile.availableVolumeCubicMetres, 0.0001f);

                Assert.IsTrue(system.TryPurchaseMaterialStockpile(
                    "supplier-sand", PayloadMaterialType.Sand, 1f, 100L,
                    out long restockCost, out string restockError), restockError);
                Assert.AreEqual(100L, restockCost);
                Assert.AreEqual(87L, system.CompanyFunds);
                Assert.IsTrue(system.TryGetMaterialStockpile(
                    "supplier-sand", out stockpile));
                Assert.AreEqual(3.5f, stockpile.availableVolumeCubicMetres, 0.0001f);

                CompanySaveSystem reloaded = reloadObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(reloaded);
                Assert.IsTrue(reloaded.Load(out string loadError), loadError);
                Assert.AreEqual(87L, reloaded.CompanyFunds);
                Assert.IsTrue(reloaded.TryGetMaterialStockpile(
                    "supplier-sand", out MaterialStockpileSaveData persisted));
                Assert.AreEqual(3.5f, persisted.availableVolumeCubicMetres, 0.0001f);
                Assert.AreEqual(PayloadMaterialType.Sand, persisted.materialType);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
                UnityEngine.Object.DestroyImmediate(reloadObject);
            }
        }

        [Test]
        public void MaterialStockpilePurchaseRejectsOverflowAndMaterialIdentityChanges()
        {
            GameObject gameObject = new GameObject("MaterialPurchaseValidationTest");
            try
            {
                CompanySaveSystem system = gameObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.IsTrue(system.CreateNewCareer(long.MaxValue, string.Empty, out string createError), createError);
                Assert.IsFalse(system.TryPurchaseMaterialStockpile(
                    "supplier-sand", PayloadMaterialType.Sand, 2f, long.MaxValue,
                    out _, out string overflowError));
                StringAssert.Contains("currency range", overflowError);
                Assert.AreEqual(long.MaxValue, system.CompanyFunds);

                Assert.IsFalse(system.TryPurchaseMaterialStockpile(
                    "supplier-sand", PayloadMaterialType.Sand, 1f, 0L,
                    out _, out string freePurchaseError));
                StringAssert.Contains("non-zero", freePurchaseError);
                Assert.IsTrue(system.TryAdjustMaterialStockpile(
                    "supplier-sand", PayloadMaterialType.Sand, 1f, out string initializeError), initializeError);
                Assert.IsFalse(system.TryPurchaseMaterialStockpile(
                    "supplier-sand", PayloadMaterialType.CrushedAggregate, 1f, 100L,
                    out _, out string mismatchError));
                StringAssert.Contains("different material", mismatchError);
                Assert.IsTrue(system.TryGetMaterialStockpile(
                    "supplier-sand", out MaterialStockpileSaveData stockpile));
                Assert.AreEqual(PayloadMaterialType.Sand, stockpile.materialType);
                Assert.AreEqual(1f, stockpile.availableVolumeCubicMetres, 0.0001f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void MaterialStockpilePurchaseRollsBackFundsAndInventoryWhenSaveFails()
        {
            GameObject gameObject = new GameObject("MaterialPurchaseSaveFailureTest");
            string blockedPath = Path.Combine(directory, "not-a-directory");
            try
            {
                CompanySaveSystem system = gameObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.IsTrue(system.CreateNewCareer(900L, string.Empty, out string createError), createError);

                File.WriteAllText(blockedPath, "block directory creation");
                FieldInfo field = typeof(CompanySaveSystem).GetField(
                    "saveDirectoryOverride", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(field);
                field.SetValue(system, blockedPath);

                Assert.IsFalse(system.TryPurchaseMaterialStockpile(
                    "supplier-sand", PayloadMaterialType.Sand, 2f, 100L,
                    out long totalCost, out string saveError));
                Assert.AreEqual(0L, totalCost);
                StringAssert.Contains("Could not write career save", saveError);
                Assert.AreEqual(900L, system.CompanyFunds);
                Assert.IsFalse(system.TryGetMaterialStockpile("supplier-sand", out _));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void SavingAfterBackupRecoveryPreservesTheLastKnownGoodBackup()
        {
            Assert.That(CompanySaveFile.TrySave(savePath,
                new CompanyCareerSaveData { companyFunds = 1000 }, out string firstError), Is.True, firstError);
            Assert.That(CompanySaveFile.TrySave(savePath,
                new CompanyCareerSaveData { companyFunds = 2000 }, out string secondError), Is.True, secondError);
            File.WriteAllText(savePath, "{ corrupt primary");
            Assert.That(CompanySaveFile.TryLoad(savePath, out CompanyCareerSaveData recovered, out string loadError),
                Is.True, loadError);
            Assert.That(recovered.companyFunds, Is.EqualTo(1000));
            Assert.That(CompanySaveFile.TrySave(savePath,
                new CompanyCareerSaveData { companyFunds = 3000 }, out string thirdError), Is.True, thirdError);
            File.WriteAllText(savePath, "{ corrupt again");
            Assert.That(CompanySaveFile.TryLoad(savePath, out CompanyCareerSaveData recoveredAgain, out string reloadError),
                Is.True, reloadError);
            Assert.That(recoveredAgain.companyFunds, Is.EqualTo(1000));
        }

        [Test]
        public void NewerPrimarySchemaIsNotSilentlyReplacedByAnOlderBackup()
        {
            Assert.That(CompanySaveFile.TrySave(savePath,
                new CompanyCareerSaveData { companyFunds = 1000 }, out string saveError), Is.True, saveError);
            File.Copy(savePath, savePath + ".bak", true);
            File.WriteAllText(savePath, "{ \"schemaVersion\": 999, \"companyFunds\": 5000 }");
            Assert.That(CompanySaveFile.TryLoad(savePath, out _, out string loadError), Is.False);
            Assert.That(loadError, Does.Contain("Unsupported career save schema version"));
        }

        [Test]
        public void FailedPreSaveGameplayCommitBlocksAndRollsBackTheOuterTransaction()
        {
            GameObject gameObject = new GameObject("CompanySavePreCommitGateTest");
            GameObject reloadObject = new GameObject("CompanySavePreCommitGateReload");
            try
            {
                CompanySaveSystem system = gameObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.That(system.CreateNewCareer(500, string.Empty, out string createError), Is.True, createError);

                bool callbackInvoked = false;
                long fundsObservedBeforeMutation = -1;
                system.BeforeSaveRequested += () =>
                {
                    callbackInvoked = true;
                    fundsObservedBeforeMutation = system.CompanyFunds;
                    return false;
                };

                Assert.That(system.TryAdjustFunds(100, out string transactionError), Is.False);
                Assert.That(transactionError, Does.Contain("pending gameplay transaction"));
                Assert.That(callbackInvoked, Is.True);
                Assert.That(fundsObservedBeforeMutation, Is.EqualTo(500));
                Assert.That(system.CompanyFunds, Is.EqualTo(500));

                CompanySaveSystem reloaded = reloadObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(reloaded);
                Assert.That(reloaded.Load(out string loadError), Is.True, loadError);
                Assert.That(reloaded.CompanyFunds, Is.EqualTo(500));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
                UnityEngine.Object.DestroyImmediate(reloadObject);
            }
        }

        [Test]
        public void TryGetOwnedTruckReturnsDetachedRecord()
        {
            GameObject gameObject = new GameObject("CompanySaveOwnedTruckCopyTest");
            try
            {
                CompanySaveSystem system = gameObject.AddComponent<CompanySaveSystem>();
                SetSaveDirectory(system);
                Assert.That(system.CreateNewCareer(1000, "daf-1600-f218", out string createError), Is.True, createError);

                string ownershipId = system.ActiveTruckOwnershipId;
                Assert.That(system.TryGetOwnedTruck(ownershipId, out OwnedTruckSaveData first), Is.True);
                first.truckId = "not-a-real-truck";
                first.acquisitionCost = 999;

                Assert.That(system.TryGetOwnedTruck(ownershipId, out OwnedTruckSaveData second), Is.True);
                Assert.That(second.truckId, Is.EqualTo("daf-1600-f218"));
                Assert.That(second.acquisitionCost, Is.EqualTo(0));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

    }
}
