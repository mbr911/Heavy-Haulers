using System;
using System.IO;
using System.Reflection;
using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HeavyHaulers.Tests
{
    public sealed class CompanyContractBoardTests
    {
        private GameObject boardObject;
        private CompanyContractBoard board;
        private DeliveryContractDefinition first;
        private DeliveryContractDefinition second;
        private DeliveryContractDefinition duplicate;
        private GameObject saveObject;
        private string saveDirectory;

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "HeavyHaulersContractTests_" + Guid.NewGuid().ToString("N"));
            saveObject = new GameObject("ContractSaveTest");
            CompanySaveSystem save = saveObject.AddComponent<CompanySaveSystem>();
            SetPrivateField(save, "saveDirectoryOverride", saveDirectory);
            Assert.IsTrue(save.CreateNewCareer(0L, string.Empty, out string saveError), saveError);

            boardObject = new GameObject("ContractBoardTest");
            board = boardObject.AddComponent<CompanyContractBoard>();
            SetPrivateField(board, "companySave", save);
            first = CreateContract("site-sand-01", "Sand delivery", PayloadMaterialType.Sand, 4f, 2500L);
            second = CreateContract("site-gravel-01", "Aggregate delivery", PayloadMaterialType.CrushedAggregate, 3f, 3500L);
            SetPrivateField(board, "availableContracts", new[] { first, second });
        }

        [TearDown]
        public void TearDown()
        {
            if (boardObject != null)
                Object.DestroyImmediate(boardObject);
            if (saveObject != null)
                Object.DestroyImmediate(saveObject);
            if (Directory.Exists(saveDirectory))
                Directory.Delete(saveDirectory, true);
            if (first != null)
                Object.DestroyImmediate(first);
            if (second != null)
                Object.DestroyImmediate(second);
            if (duplicate != null)
                Object.DestroyImmediate(duplicate);
        }

        [Test]
        public void ValidCatalogAcceptsKnownContract()
        {
            Assert.IsTrue(board.ValidateCatalog(out string validationError), validationError);
            Assert.IsTrue(board.TryAccept("SITE-SAND-01", out string acceptError), acceptError);
            Assert.AreSame(first, board.ActiveContract);
        }

        [Test]
        public void BoardRejectsSecondActiveContract()
        {
            Assert.IsTrue(board.TryAccept(first.ContractId, out _));
            Assert.IsFalse(board.TryAccept(second.ContractId, out string error));
            StringAssert.Contains("active contract", error);
            Assert.AreSame(first, board.ActiveContract);
        }

        [Test]
        public void BoardCanCancelAcceptedContract()
        {
            Assert.IsTrue(board.TryAccept(first.ContractId, out _));
            Assert.IsTrue(board.CancelActiveContract(out string error), error);
            Assert.IsFalse(board.HasActiveContract);
        }

        [Test]
        public void CareerSaveReassignmentClearsOldDeliverySessionsAndRetryState()
        {
            Assert.IsTrue(board.TryAccept(first.ContractId, out string acceptError), acceptError);
            GameObject truckObject = CreateDeliveryTruck("CareerReassignmentTruck");
            GameObject nextSaveObject = new GameObject("NextCareerSave");
            string nextDirectory = Path.Combine(saveDirectory, "next-career");
            try
            {
                CompanySaveSystem currentSave = saveObject.GetComponent<CompanySaveSystem>();
                CompanySaveSystem nextSave = nextSaveObject.AddComponent<CompanySaveSystem>();
                SetPrivateField(nextSave, "saveDirectoryOverride", nextDirectory);
                Assert.IsTrue(nextSave.CreateNewCareer(0L, string.Empty, out string nextSaveError), nextSaveError);

                TruckVehicleController truck = truckObject.GetComponent<TruckVehicleController>();
                truckObject.GetComponent<TruckWorkshopSystem>().ConfigureCareerSaveSystem(currentSave);
                Assert.IsTrue(board.RegisterTruckAtDeliverySite(
                    truck, first.DeliverySiteId, out string registerError), registerError);
                SetPrivateField(board, "completionRetryRequired", true);
                SetPrivateField(board, "failedCompletionTruck", truck);
                SetPrivateField(board, "failedCompletionSiteId", first.DeliverySiteId);

                board.ConfigureCareerSaveSystem(nextSave);

                Assert.IsFalse((bool)typeof(CompanyContractBoard).GetField(
                    "completionRetryRequired", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(board));
                Assert.IsNull(typeof(CompanyContractBoard).GetField(
                    "failedCompletionTruck", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(board));
                var sessions = (System.Collections.IDictionary)typeof(CompanyContractBoard).GetField(
                    "deliverySessions", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(board);
                Assert.AreEqual(0, sessions.Count);
                Assert.IsNull(board.ActiveContract);
            }
            finally
            {
                Object.DestroyImmediate(truckObject);
                Object.DestroyImmediate(nextSaveObject);
                if (Directory.Exists(nextDirectory))
                    Directory.Delete(nextDirectory, true);
            }
        }

        [Test]
        public void BoardCanCancelSavedContractWhenItsCatalogEntryIsMissing()
        {
            Assert.IsTrue(board.TryAccept(first.ContractId, out string acceptError), acceptError);
            SetPrivateField(board, "availableContracts", Array.Empty<DeliveryContractDefinition>());

            Assert.IsFalse(board.ValidateCatalog(out _),
                "The test must represent a saved contract whose catalog is unavailable.");
            Assert.IsTrue(board.CancelActiveContract(out string cancelError), cancelError);
            Assert.IsFalse(board.HasActiveContract,
                "Cancelling a missing catalog entry must clear the saved active contract.");
            Assert.IsTrue(string.IsNullOrEmpty(saveObject.GetComponent<CompanySaveSystem>().ActiveContractId),
                "The active contract ID must be cleared from the career save.");
        }

        [Test]
        public void CancellingMissingCatalogContractClearsFailedCompletionRetryState()
        {
            Assert.IsTrue(board.TryAccept(first.ContractId, out string acceptError), acceptError);
            SetPrivateField(board, "completionRetryRequired", true);
            SetPrivateField(board, "failedCompletionSiteId", first.DeliverySiteId);
            SetPrivateField(board, "availableContracts", Array.Empty<DeliveryContractDefinition>());

            Assert.IsTrue(board.CancelActiveContract(out string cancelError), cancelError);
            Assert.IsFalse((bool)typeof(CompanyContractBoard).GetField(
                "completionRetryRequired", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(board));
            Assert.IsNull(typeof(CompanyContractBoard).GetField(
                "failedCompletionTruck", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(board));
            Assert.IsNull(typeof(CompanyContractBoard).GetField(
                "failedCompletionSiteId", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(board));
        }

        [Test]
        public void CatalogRejectsDuplicateIds()
        {
            SetPrivateField(board, "availableContracts", new[] { first, CreateDuplicate() });
            Assert.IsFalse(board.ValidateCatalog(out string error));
            StringAssert.Contains("Duplicate contract ID", error);
        }

        [Test]
        public void MaterialDefinitionTagsCreatedPayload()
        {
            PayloadMaterialDefinition material = ScriptableObject.CreateInstance<PayloadMaterialDefinition>();
            try
            {
                SetPrivateField(material, "materialType", PayloadMaterialType.MudMortar);
                PayloadMassModel payload = material.CreatePayload(2.5f);
                Assert.IsTrue(payload.hasMaterialType);
                Assert.AreEqual(PayloadMaterialType.MudMortar, payload.materialType);
                Assert.AreEqual(2.5f, payload.volumeCubicMetres);
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }

        private DeliveryContractDefinition CreateDuplicate()
        {
            duplicate = CreateContract(first.ContractId, "Duplicate", PayloadMaterialType.Sand, 1f, 1L);
            return duplicate;
        }

        private static DeliveryContractDefinition CreateContract(
            string id, string title, PayloadMaterialType material, float volume, long reward)
        {
            DeliveryContractDefinition definition = ScriptableObject.CreateInstance<DeliveryContractDefinition>();
            SetPrivateField(definition, "contractId", id);
            SetPrivateField(definition, "displayName", title);
            SetPrivateField(definition, "deliverySiteId", id + "-destination");
            SetPrivateField(definition, "requiredMaterial", material);
            SetPrivateField(definition, "requiredVolumeCubicMetres", volume);
            SetPrivateField(definition, "rewardFunds", reward);
            return definition;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Missing field: " + fieldName);
            field.SetValue(target, value);
        }

        [Test]
        public void NewBoardRestoresAcceptedContractFromCareerSave()
        {
            Assert.IsTrue(board.TryAccept(first.ContractId, out string acceptError), acceptError);
            GameObject restoredObject = new GameObject("RestoredContractBoardTest");
            try
            {
                CompanyContractBoard restored = restoredObject.AddComponent<CompanyContractBoard>();
                SetPrivateField(restored, "companySave", saveObject.GetComponent<CompanySaveSystem>());
                SetPrivateField(restored, "availableContracts", new[] { first, second });
                Assert.AreSame(first, restored.ActiveContract);
                Assert.IsTrue(restored.HasActiveContract);
            }
            finally
            {
                Object.DestroyImmediate(restoredObject);
            }
        }

        [Test]
        public void DeliveryRegistrationRejectsTruckUsingDifferentCareerSave()
        {
            Assert.IsTrue(board.TryAccept(first.ContractId, out string acceptError), acceptError);
            GameObject truckObject = CreateDeliveryTruck("MismatchedDeliveryTruck");
            GameObject otherSaveObject = new GameObject("OtherCareerSave");
            try
            {
                CompanySaveSystem otherSave = otherSaveObject.AddComponent<CompanySaveSystem>();
                string otherDirectory = Path.Combine(saveDirectory, "other");
                SetPrivateField(otherSave, "saveDirectoryOverride", otherDirectory);
                Assert.IsTrue(otherSave.CreateNewCareer(0L, string.Empty, out string otherSaveError), otherSaveError);
                truckObject.GetComponent<TruckWorkshopSystem>().ConfigureCareerSaveSystem(otherSave);

                Assert.IsFalse(board.RegisterTruckAtDeliverySite(
                    truckObject.GetComponent<TruckVehicleController>(),
                    first.DeliverySiteId, out string error));
                StringAssert.Contains("same company career save", error);
            }
            finally
            {
                Object.DestroyImmediate(truckObject);
                Object.DestroyImmediate(otherSaveObject);
            }
        }

        [Test]
        public void DeliveryRegistrationAcceptsTruckUsingSharedCareerSave()
        {
            Assert.IsTrue(board.TryAccept(first.ContractId, out string acceptError), acceptError);
            GameObject truckObject = CreateDeliveryTruck("SharedSaveDeliveryTruck");
            try
            {
                truckObject.GetComponent<TruckWorkshopSystem>().ConfigureCareerSaveSystem(
                    saveObject.GetComponent<CompanySaveSystem>());
                Assert.IsTrue(board.RegisterTruckAtDeliverySite(
                    truckObject.GetComponent<TruckVehicleController>(),
                    first.DeliverySiteId, out string error), error);
            }
            finally
            {
                Object.DestroyImmediate(truckObject);
            }
        }

        [Test]
        public void DestroyedTruckAfterFailedCompletionAllowsReplacementTruckToRegister()
        {
            Assert.IsTrue(board.TryAccept(first.ContractId, out string acceptError), acceptError);
            GameObject failedTruckObject = CreateDeliveryTruck("FailedCompletionTruck");
            GameObject replacementTruckObject = CreateDeliveryTruck("ReplacementCompletionTruck");
            try
            {
                CompanySaveSystem sharedSave = saveObject.GetComponent<CompanySaveSystem>();
                TruckVehicleController failedTruck = failedTruckObject.GetComponent<TruckVehicleController>();
                failedTruckObject.GetComponent<TruckWorkshopSystem>().ConfigureCareerSaveSystem(sharedSave);
                Assert.IsTrue(board.RegisterTruckAtDeliverySite(
                    failedTruck, first.DeliverySiteId, out string firstRegisterError), firstRegisterError);

                SetPrivateField(board, "completionRetryRequired", true);
                SetPrivateField(board, "failedCompletionTruck", failedTruck);
                SetPrivateField(board, "failedCompletionSiteId", first.DeliverySiteId);
                Object.DestroyImmediate(failedTruckObject);
                failedTruckObject = null;

                TruckVehicleController replacementTruck =
                    replacementTruckObject.GetComponent<TruckVehicleController>();
                replacementTruckObject.GetComponent<TruckWorkshopSystem>().ConfigureCareerSaveSystem(sharedSave);
                Assert.IsTrue(board.RegisterTruckAtDeliverySite(
                    replacementTruck, first.DeliverySiteId, out string replacementRegisterError),
                    replacementRegisterError);
                Assert.IsFalse((bool)typeof(CompanyContractBoard).GetField(
                    "completionRetryRequired", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(board),
                    "A destroyed truck must not leave a failed-completion lock that no live truck can retry.");
            }
            finally
            {
                if (failedTruckObject != null)
                    Object.DestroyImmediate(failedTruckObject);
                if (replacementTruckObject != null)
                    Object.DestroyImmediate(replacementTruckObject);
            }
        }

        [Test]
        public void WorkshopSaveReassignmentCommitsPendingDeliveryBeforeSwitchingCareer()
        {
            Assert.IsTrue(board.TryAccept(first.ContractId, out string acceptError), acceptError);
            GameObject truckObject = CreateDeliveryTruck("DeferredUnregisterTruck");
            GameObject otherSaveObject = new GameObject("TemporaryOtherCareerSave");
            string otherDirectory = Path.Combine(saveDirectory, "temporary-other");
            try
            {
                CompanySaveSystem sharedSave = saveObject.GetComponent<CompanySaveSystem>();
                Assert.IsTrue(sharedSave.TryPurchaseTruck(
                    "shacman-f3000", 0L, out string ownershipId, out string purchaseError), purchaseError);

                CompanySaveSystem otherSave = otherSaveObject.AddComponent<CompanySaveSystem>();
                SetPrivateField(otherSave, "saveDirectoryOverride", otherDirectory);
                Assert.IsTrue(otherSave.CreateNewCareer(0L, string.Empty, out string otherError), otherError);

                TruckVehicleController truck = truckObject.GetComponent<TruckVehicleController>();
                TruckWorkshopSystem workshop = truckObject.GetComponent<TruckWorkshopSystem>();
                TruckInstanceIdentity identity = truckObject.AddComponent<TruckInstanceIdentity>();
                Assert.IsTrue(identity.InitializePersistentId(ownershipId));
                workshop.ConfigureCareerSaveSystem(sharedSave);
                Assert.IsTrue(board.RegisterTruckAtDeliverySite(truck, first.DeliverySiteId, out string registerError), registerError);

                MethodInfo recordMethod = typeof(CompanyContractBoard).GetMethod(
                    "RecordMaterialDischarged", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(recordMethod);
                recordMethod.Invoke(board, new object[] { first.DeliverySiteId, PayloadMaterialType.Sand, 1f });

                workshop.ConfigureCareerSaveSystem(otherSave);
                Assert.IsTrue(workshop.UsesCareerSaveSystem(otherSave));
                Assert.AreEqual(1f, sharedSave.ActiveContractDeliveredVolumeCubicMetres,
                    "Pending physical delivery must commit to its original career before save ownership changes.");
                Assert.AreEqual(0f, otherSave.ActiveContractDeliveredVolumeCubicMetres);

                board.UnregisterTruckAtDeliverySite(truck);
                var sessions = (System.Collections.IDictionary)typeof(CompanyContractBoard).GetField(
                    "deliverySessions", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(board);
                Assert.AreEqual(0, sessions.Count);
                Assert.AreEqual(1f, sharedSave.ActiveContractDeliveredVolumeCubicMetres);
            }
            finally
            {
                Object.DestroyImmediate(truckObject);
                Object.DestroyImmediate(otherSaveObject);
            }
        }

        [Test]
        public void SaveVehicleStateNowFlushesPendingDeliveryProgress()
        {
            Assert.IsTrue(board.TryAccept(first.ContractId, out string acceptError), acceptError);
            GameObject truckObject = CreateTruckWithPendingDelivery("SaveVehicleStateFlushTruck");
            try
            {
                TruckWorkshopSystem workshop = truckObject.GetComponent<TruckWorkshopSystem>();
                Assert.IsTrue(workshop.SaveVehicleStateNow(out string saveError), saveError);
                Assert.AreEqual(1f, saveObject.GetComponent<CompanySaveSystem>().ActiveContractDeliveredVolumeCubicMetres);
                Assert.AreEqual(0f, GetPendingDeliveryVolume());
            }
            finally
            {
                Object.DestroyImmediate(truckObject);
            }
        }

        [Test]
        public void GarageTruckSwitchFlushesPendingDeliveryBeforeReplacingActiveTruck()
        {
            Assert.IsTrue(board.TryAccept(first.ContractId, out string acceptError), acceptError);
            GameObject currentTruck = CreateTruckWithPendingDelivery("GarageSwitchCurrentTruck");
            GameObject nextTruck = new GameObject("GarageSwitchNextTruck");
            GameObject serviceObject = new GameObject("GarageSwitchService");
            try
            {
                TruckGarageSpawnService service = serviceObject.AddComponent<TruckGarageSpawnService>();
                SetPrivateField(service, "activeTruckInstance", currentTruck);

                MethodInfo saveMethod = typeof(TruckGarageSpawnService).GetMethod(
                    "TrySaveActiveTruckBeforeReplacement", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(saveMethod);
                object[] arguments = { nextTruck, string.Empty };
                Assert.IsTrue((bool)saveMethod.Invoke(service, arguments), arguments[1] as string);

                Assert.AreEqual(1f, saveObject.GetComponent<CompanySaveSystem>().ActiveContractDeliveredVolumeCubicMetres);
                Assert.AreEqual(0f, GetPendingDeliveryVolume());
            }
            finally
            {
                Object.DestroyImmediate(currentTruck);
                Object.DestroyImmediate(nextTruck);
                Object.DestroyImmediate(serviceObject);
            }
        }

        [Test]
        public void AutomaticWorkshopSaveFlushesPendingDeliveryProgress()
        {
            Assert.IsTrue(board.TryAccept(first.ContractId, out string acceptError), acceptError);
            GameObject truckObject = CreateTruckWithPendingDelivery("AutomaticWorkshopFlushTruck");
            try
            {
                MethodInfo saveMethod = typeof(TruckWorkshopSystem).GetMethod(
                    "SaveInstalledPartIds", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(saveMethod);
                Assert.IsTrue((bool)saveMethod.Invoke(truckObject.GetComponent<TruckWorkshopSystem>(), null));
                Assert.AreEqual(1f, saveObject.GetComponent<CompanySaveSystem>().ActiveContractDeliveredVolumeCubicMetres);
                Assert.AreEqual(0f, GetPendingDeliveryVolume());
            }
            finally
            {
                Object.DestroyImmediate(truckObject);
            }
        }

        [Test]
        public void DestroyedTruckWithoutPendingProgressDoesNotLeaveDeliverySession()
        {
            Assert.IsTrue(board.TryAccept(first.ContractId, out string acceptError), acceptError);
            GameObject truckObject = CreateDeliveryTruck("DestroyedEmptyDeliveryTruck");
            try
            {
                CompanySaveSystem sharedSave = saveObject.GetComponent<CompanySaveSystem>();
                Assert.IsTrue(sharedSave.TryPurchaseTruck(
                    "shacman-f3000", 0L, out string ownershipId, out string purchaseError), purchaseError);
                TruckInstanceIdentity identity = truckObject.AddComponent<TruckInstanceIdentity>();
                Assert.IsTrue(identity.InitializePersistentId(ownershipId));
                TruckWorkshopSystem workshop = truckObject.GetComponent<TruckWorkshopSystem>();
                workshop.ConfigureCareerSaveSystem(sharedSave);
                Assert.IsTrue(board.RegisterTruckAtDeliverySite(
                    truckObject.GetComponent<TruckVehicleController>(), first.DeliverySiteId, out string registerError), registerError);

                Object.DestroyImmediate(truckObject.GetComponent<TruckVehicleController>());
                MethodInfo flushMethod = typeof(TruckWorkshopSystem).GetMethod(
                    "TryFlushPendingDeliveryBeforePersistence", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(flushMethod);
                object[] arguments = { string.Empty };
                Assert.IsTrue((bool)flushMethod.Invoke(workshop, arguments), arguments[0] as string);

                var sessions = (System.Collections.IDictionary)typeof(CompanyContractBoard).GetField(
                    "deliverySessions", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(board);
                Assert.AreEqual(0, sessions.Count);
            }
            finally
            {
                Object.DestroyImmediate(truckObject);
            }
        }

        [Test]
        public void DestroyedTruckCannotLeavePendingDeliveryProgressOrSessionBehind()
        {
            Assert.IsTrue(board.TryAccept(first.ContractId, out string acceptError), acceptError);
            GameObject truckObject = CreateTruckWithPendingDelivery("OrphanedDeliveryTruck");
            try
            {
                TruckVehicleController truck = truckObject.GetComponent<TruckVehicleController>();
                TruckWorkshopSystem workshop = truckObject.GetComponent<TruckWorkshopSystem>();
                Object.DestroyImmediate(truck);

                MethodInfo flushMethod = typeof(TruckWorkshopSystem).GetMethod(
                    "TryFlushPendingDeliveryBeforePersistence", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(flushMethod);
                object[] arguments = { string.Empty };
                Assert.IsTrue((bool)flushMethod.Invoke(workshop, arguments), arguments[0] as string);

                Assert.AreEqual(1f, saveObject.GetComponent<CompanySaveSystem>().ActiveContractDeliveredVolumeCubicMetres);
                Assert.AreEqual(0f, GetPendingDeliveryVolume());
                var sessions = (System.Collections.IDictionary)typeof(CompanyContractBoard).GetField(
                    "deliverySessions", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(board);
                Assert.AreEqual(0, sessions.Count,
                    "A destroyed truck must not leave an orphaned delivery session blocking future deliveries.");
            }
            finally
            {
                Object.DestroyImmediate(truckObject);
            }
        }

        [Test]
        public void DestroyingDeliveryTruckFlushesPendingDeliveryProgressBeforeRemoval()
        {
            Assert.IsTrue(board.TryAccept(first.ContractId, out string acceptError), acceptError);
            GameObject truckObject = CreateTruckWithPendingDelivery("DestroyFlushTruck");

            Object.DestroyImmediate(truckObject);

            Assert.AreEqual(1f, saveObject.GetComponent<CompanySaveSystem>().ActiveContractDeliveredVolumeCubicMetres,
                "The truck must commit its pending delivery before its components are destroyed.");
            Assert.AreEqual(0f, GetPendingDeliveryVolume());
        }

        private GameObject CreateTruckWithPendingDelivery(string objectName)
        {
            GameObject truckObject = CreateDeliveryTruck(objectName);
            CompanySaveSystem sharedSave = saveObject.GetComponent<CompanySaveSystem>();
            Assert.IsTrue(sharedSave.TryPurchaseTruck(
                "shacman-f3000", 0L, out string ownershipId, out string purchaseError), purchaseError);

            TruckInstanceIdentity identity = truckObject.AddComponent<TruckInstanceIdentity>();
            Assert.IsTrue(identity.InitializePersistentId(ownershipId));
            truckObject.GetComponent<TruckWorkshopSystem>().ConfigureCareerSaveSystem(sharedSave);
            TruckVehicleController truck = truckObject.GetComponent<TruckVehicleController>();
            Assert.IsTrue(board.RegisterTruckAtDeliverySite(truck, first.DeliverySiteId, out string registerError), registerError);

            MethodInfo recordMethod = typeof(CompanyContractBoard).GetMethod(
                "RecordMaterialDischarged", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(recordMethod);
            recordMethod.Invoke(board, new object[] { first.DeliverySiteId, PayloadMaterialType.Sand, 1f });
            Assert.AreEqual(1f, GetPendingDeliveryVolume());
            return truckObject;
        }

        private float GetPendingDeliveryVolume()
        {
            FieldInfo pendingField = typeof(CompanyContractBoard).GetField(
                "pendingDeliveryVolume", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(pendingField);
            return (float)pendingField.GetValue(board);
        }

        private static GameObject CreateDeliveryTruck(string objectName)
        {
            GameObject truckObject = new GameObject(objectName);
            truckObject.SetActive(false);
            truckObject.AddComponent<Rigidbody>();
            truckObject.AddComponent<BoxCollider>();
            truckObject.AddComponent<TruckVehicleController>();
            truckObject.AddComponent<TruckDumpBodyController>();
            truckObject.AddComponent<TruckWorkshopSystem>();
            truckObject.SetActive(true);
            return truckObject;
        }

        [Test]
        public void DumpPayloadCopyPreservesMaterialIdentity()
        {
            PayloadMassModel payload = new PayloadMassModel
            {
                volumeCubicMetres = 3f,
                densityKgPerCubicMetre = 1700f,
                materialType = PayloadMaterialType.CrushedAggregate,
                hasMaterialType = true
            };
            MethodInfo copyMethod = typeof(TruckDumpBodyController).GetMethod(
                "CopyPayload", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(copyMethod);
            PayloadMassModel copy = (PayloadMassModel)copyMethod.Invoke(null, new object[] { payload });
            Assert.IsTrue(copy.hasMaterialType);
            Assert.AreEqual(PayloadMaterialType.CrushedAggregate, copy.materialType);
            Assert.AreEqual(payload.volumeCubicMetres, copy.volumeCubicMetres);
        }
    }
}
