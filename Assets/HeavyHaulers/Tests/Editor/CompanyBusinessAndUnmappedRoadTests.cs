using HeavyHaulers.Vehicle;
using HeavyHaulers.World;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class CompanyBusinessAndUnmappedRoadTests
    {
        [Test]
        public void EmptyCompanyBusinessSaveIsValid()
        {
            Assert.That(CompanyBusinessSystem.ValidateBusinessData(
                new CompanyBusinessSaveData(), out string error), Is.True, error);
        }

        [Test]
        public void BusinessSchemaOneMigratesWithoutDroppingExistingRecords()
        {
            var data = new CompanyBusinessSaveData { schemaVersion = 1, businessDay = 7 };
            data.employees.Add(new CompanyEmployeeRecord {
                employeeId = "buyer-1", displayName = "Buyer", role = CompanyEmployeeRole.ProcurementOfficer
            });
            data.inventory.Add(new CompanyInventoryRecord {
                productId = "oil-filter", displayName = "Oil filter", quantity = 3f,
                reorderPoint = 1f, targetQuantity = 8f, averageDailyUsage = 0.2f,
                supplierLeadTimeDays = 5, supplierReliability = 0.9f
            });
            data.ledger.Add(new CompanyLedgerEntry {
                entryId = 1, businessDay = 7, timestampUnixSeconds = 1,
                category = "inventory-opening", description = "Opening stock", quantityDelta = 3f
            });
            data.nextLedgerEntryId = 2;

            Assert.That(CompanyBusinessSystem.TryMigrateBusinessData(data, out string error), Is.True, error);
            Assert.That(data.schemaVersion, Is.EqualTo(2));
            Assert.That(data.purchaseOrders, Is.Empty);
            Assert.That(data.employees, Has.Count.EqualTo(1));
            Assert.That(data.inventory, Has.Count.EqualTo(1));
            Assert.That(data.ledger, Has.Count.EqualTo(1));
            Assert.That(CompanyBusinessSystem.ValidateBusinessData(data, out error), Is.True, error);
        }

        [Test]
        public void BusinessSaveRejectsDuplicateEmployeeAndInventoryIds()
        {
            var data = new CompanyBusinessSaveData();
            data.employees.Add(new CompanyEmployeeRecord { employeeId = "accountant-1", displayName = "Accountant", role = CompanyEmployeeRole.Accountant });
            data.employees.Add(new CompanyEmployeeRecord { employeeId = "ACCOUNTANT-1", displayName = "Duplicate", role = CompanyEmployeeRole.Accountant });
            Assert.That(CompanyBusinessSystem.ValidateBusinessData(data, out string error), Is.False);
            Assert.That(error, Does.Contain("Employee record"));
        }

        [Test]
        public void BusinessSaveRejectsInvalidSkillProgressionAndNegativeInventory()
        {
            var data = new CompanyBusinessSaveData();
            data.employees.Add(new CompanyEmployeeRecord {
                employeeId = "accountant-1", displayName = "Accountant", role = CompanyEmployeeRole.Accountant,
                experiencePoints = 150, skillLevel = 0
            });
            Assert.That(CompanyBusinessSystem.ValidateBusinessData(data, out _), Is.False);

            data.employees[0].skillLevel = 1;
            data.inventory.Add(new CompanyInventoryRecord {
                productId = "tyre-1200r20", displayName = "Truck tyre",
                quantity = -1f, reorderPoint = 2f, targetQuantity = 10f,
                averageDailyUsage = 0.5f, supplierLeadTimeDays = 14, supplierReliability = 0.8f
            });
            Assert.That(CompanyBusinessSystem.ValidateBusinessData(data, out string error), Is.False);
            Assert.That(error, Does.Contain("Inventory"));
        }

        [Test]
        public void AccountingLedgerAcceptsInventoryMovementWithoutCashAndRejectsEmptyEntries()
        {
            var data = new CompanyBusinessSaveData();
            data.ledger.Add(new CompanyLedgerEntry {
                entryId = 1, businessDay = 0, timestampUnixSeconds = 1,
                category = "inventory-usage", description = "Issued spare part",
                amountFundUnits = 0, quantityDelta = -2.5f
            });
            data.nextLedgerEntryId = 2;
            Assert.That(CompanyBusinessSystem.ValidateBusinessData(data, out string error), Is.True, error);

            data.ledger[0].quantityDelta = 0f;
            Assert.That(CompanyBusinessSystem.ValidateBusinessData(data, out _), Is.False);
        }

        [Test]
        public void InventoryUsageTotalsMustRemainFiniteAndNonNegative()
        {
            var data = new CompanyBusinessSaveData();
            data.inventory.Add(new CompanyInventoryRecord {
                productId = "brake-lining", displayName = "Brake lining",
                quantity = 4f, reorderPoint = 1f, targetQuantity = 8f,
                averageDailyUsage = 0.25f, supplierLeadTimeDays = 7,
                supplierReliability = 0.9f, totalConsumedQuantity = -1f
            });
            Assert.That(CompanyBusinessSystem.ValidateBusinessData(data, out string error), Is.False);
            Assert.That(error, Does.Contain("Inventory"));
        }

        [Test]
        public void WorkshopStockRequirementRejectsMissingInvalidAndInsufficientStock()
        {
            var item = new CompanyInventoryRecord { productId = "brake-lining", quantity = 2.5f };
            Assert.That(CompanyBusinessSystem.HasStockForRequirement(item, 2f), Is.True);
            Assert.That(CompanyBusinessSystem.HasStockForRequirement(item, 3f), Is.False);
            Assert.That(CompanyBusinessSystem.HasStockForRequirement(null, 1f), Is.False);
            Assert.That(CompanyBusinessSystem.HasStockForRequirement(item, 0f), Is.False);
            Assert.That(CompanyBusinessSystem.HasStockForRequirement(item, float.NaN), Is.False);
        }

        [Test]
        public void InventoryConsumptionRejectsUsageCounterOverflow()
        {
            var item = new CompanyInventoryRecord {
                productId = "oil-filter", quantity = 2f, totalConsumedQuantity = float.MaxValue
            };
            Assert.That(CompanyBusinessSystem.CanConsumeStock(item, 1f), Is.False);
            item.totalConsumedQuantity = 3f;
            Assert.That(CompanyBusinessSystem.CanConsumeStock(item, 1f), Is.True);
        }

        [Test]
        public void InventoryReceiptsRejectOverflowAndWrongMarketProductMapping()
        {
            var item = new CompanyInventoryRecord {
                productId = "oil-filter", marketProductId = "supplier-oil-filter", quantity = 4f
            };
            Assert.That(CompanyBusinessSystem.CanReceiveStock(item, 2f), Is.True);
            Assert.That(CompanyBusinessSystem.CanReceiveStock(item, float.PositiveInfinity), Is.False);
            Assert.That(CompanyBusinessSystem.CanReceiveStock(item, float.MaxValue), Is.False);
            Assert.That(CompanyBusinessSystem.IsMappedMarketProduct(item, "supplier-oil-filter"), Is.True);
            Assert.That(CompanyBusinessSystem.IsMappedMarketProduct(item, "other-product"), Is.False);
            Assert.That(CompanyBusinessSystem.IsMappedMarketProduct(item, ""), Is.False);
        }

        [Test]
        public void PurchaseOrderSaveAcceptsPartialReceiptAndRejectsOverDelivery()
        {
            var data = new CompanyBusinessSaveData();
            data.purchaseOrders.Add(new CompanyPurchaseOrderRecord {
                orderId = "order-1", productId = "oil-filter", supplierName = "Supplier A",
                marketProductId = "oil-filter-market", procurementEmployeeId = "buyer-1",
                orderedQuantity = 10f, receivedQuantity = 4f, unitPriceFundUnits = 100,
                totalCostFundUnits = 1000, placedBusinessDay = 2, expectedDeliveryBusinessDay = 5,
                deliveryReferences = new System.Collections.Generic.List<string> { "delivery-001" }
            });
            Assert.That(CompanyBusinessSystem.ValidateBusinessData(data, out string error), Is.True, error);

            data.purchaseOrders[0].receivedQuantity = 11f;
            Assert.That(CompanyBusinessSystem.ValidateBusinessData(data, out _), Is.False);
        }

        [Test]
        public void PurchaseOrderSaveRejectsDuplicateOrderIdsAndCancelledPartialOrders()
        {
            var data = new CompanyBusinessSaveData();
            data.purchaseOrders.Add(new CompanyPurchaseOrderRecord {
                orderId = "order-1", productId = "oil-filter", supplierName = "Supplier A",
                marketProductId = "oil-filter-market", procurementEmployeeId = "buyer-1",
                orderedQuantity = 10f, unitPriceFundUnits = 100, totalCostFundUnits = 1000,
                placedBusinessDay = 2, expectedDeliveryBusinessDay = 5
            });
            data.purchaseOrders.Add(new CompanyPurchaseOrderRecord {
                orderId = "ORDER-1", productId = "brake-pad", supplierName = "Supplier B",
                marketProductId = "brake-pad-market", procurementEmployeeId = "buyer-1",
                orderedQuantity = 2f, unitPriceFundUnits = 50, totalCostFundUnits = 100,
                placedBusinessDay = 2, expectedDeliveryBusinessDay = 3
            });
            Assert.That(CompanyBusinessSystem.ValidateBusinessData(data, out _), Is.False);

            data.purchaseOrders.RemoveAt(1);
            data.purchaseOrders[0].receivedQuantity = 1f;
            data.purchaseOrders[0].cancelled = true;
            Assert.That(CompanyBusinessSystem.ValidateBusinessData(data, out _), Is.False);
        }

        [Test]
        public void PurchaseOrderSaveRejectsDeliveryReferenceReuseAcrossOrders()
        {
            var data = new CompanyBusinessSaveData();
            data.purchaseOrders.Add(new CompanyPurchaseOrderRecord {
                orderId = "order-1", productId = "oil-filter", supplierName = "Supplier A",
                marketProductId = "oil-filter-market", procurementEmployeeId = "buyer-1",
                orderedQuantity = 10f, receivedQuantity = 2f, unitPriceFundUnits = 100,
                totalCostFundUnits = 1000, placedBusinessDay = 2, expectedDeliveryBusinessDay = 5,
                deliveryReferences = new System.Collections.Generic.List<string> { "delivery-shared" }
            });
            data.purchaseOrders.Add(new CompanyPurchaseOrderRecord {
                orderId = "order-2", productId = "brake-pad", supplierName = "Supplier B",
                marketProductId = "brake-pad-market", procurementEmployeeId = "buyer-1",
                orderedQuantity = 2f, receivedQuantity = 1f, unitPriceFundUnits = 50,
                totalCostFundUnits = 100, placedBusinessDay = 2, expectedDeliveryBusinessDay = 3,
                deliveryReferences = new System.Collections.Generic.List<string> { "DELIVERY-SHARED" }
            });
            Assert.That(CompanyBusinessSystem.ValidateBusinessData(data, out string error), Is.False);
            Assert.That(error, Does.Contain("delivery reference"));
        }

        [Test]
        public void ProductionWorkshopPartsRequireRealVisualPrefabAndTraceableSource()
        {
            var part = new TruckWorkshopPart {
                partId = "turbo-reference", displayName = "Turbocharger",
                requiresVisualPrefabForInstallation = true,
                visualFidelity = TruckPartVisualFidelity.ReferenceBased
            };
            Assert.That(TruckWorkshopSystem.ValidateVisualAssetRequirements(part, out _), Is.False);

            var visual = new GameObject("TestTurbochargerVisual");
            try
            {
                part.visualPrefab = visual;
                Assert.That(TruckWorkshopSystem.ValidateVisualAssetRequirements(part, out _), Is.False,
                    "Reference-based assets need a traceable source.");
                part.visualSourceReference = "approved drawing reference";
                Assert.That(TruckWorkshopSystem.ValidateVisualAssetRequirements(part, out string error), Is.True, error);
                part.visualFidelity = TruckPartVisualFidelity.ManufacturerVerified;
                Assert.That(TruckWorkshopSystem.ValidateVisualAssetRequirements(part, out error), Is.True, error);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(visual);
            }
        }

        [Test]
        public void GameplayPrototypeWorkshopPartMayRemainUnverified()
        {
            var part = new TruckWorkshopPart {
                partId = "prototype-bracket", displayName = "Prototype bracket",
                visualFidelity = TruckPartVisualFidelity.GameplayPrototype
            };
            Assert.That(TruckWorkshopSystem.ValidateVisualAssetRequirements(part, out string error), Is.True, error);
        }

        [Test]
        public void UnmappedTrackCurveBeginsAndEndsAtAuthoredWorldAnchors()
        {
            Vector3 start = new Vector3(2f, 3f, 4f);
            Vector3 controlA = new Vector3(5f, 6f, 8f);
            Vector3 controlB = new Vector3(12f, 7f, 9f);
            Vector3 end = new Vector3(20f, 4f, 14f);
            Assert.That(Vector3.Distance(UnmappedTrackGenerator.EvaluateCurve(start, controlA, controlB, end, 0f), start), Is.LessThan(0.0001f));
            Assert.That(Vector3.Distance(UnmappedTrackGenerator.EvaluateCurve(start, controlA, controlB, end, 1f), end), Is.LessThan(0.0001f));
        }

        [Test]
        public void UnmappedTrackHasTwoTyreRutsAndAHighCentreRidge()
        {
            float leftRut = UnmappedTrackGenerator.CalculateTyreRutDepth(0.28f, 0.05f);
            float rightRut = UnmappedTrackGenerator.CalculateTyreRutDepth(0.72f, 0.05f);
            float centre = UnmappedTrackGenerator.CalculateTyreRutDepth(0.5f, 0.05f);
            Assert.That(leftRut, Is.EqualTo(0.05f).Within(0.0001f));
            Assert.That(rightRut, Is.EqualTo(0.05f).Within(0.0001f));
            Assert.That(centre, Is.LessThan(leftRut));
            Assert.That(UnmappedTrackGenerator.CalculateTyreRutDepth(0.28f, -1f), Is.EqualTo(0f));
        }

        [Test]
        public void UnmappedTrackCurveHasFiniteInteriorSamplesAndTangent()
        {
            Vector3 a = Vector3.zero, b = Vector3.right * 5f, c = Vector3.forward * 5f, d = Vector3.forward * 10f;
            for (int i = 0; i <= 20; i++)
            {
                Vector3 point = UnmappedTrackGenerator.EvaluateCurve(a, b, c, d, i / 20f);
                Assert.That(float.IsNaN(point.x) || float.IsInfinity(point.x), Is.False);
                Assert.That(float.IsNaN(point.z) || float.IsInfinity(point.z), Is.False);
            }
            Vector3 tangent = UnmappedTrackGenerator.EvaluateCurveTangent(a, b, c, d, 0.5f);
            Assert.That(tangent.sqrMagnitude, Is.GreaterThan(0f));
        }
    }
}
