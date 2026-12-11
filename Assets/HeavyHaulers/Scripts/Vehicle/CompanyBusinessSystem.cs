using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HeavyHaulers.Vehicle
{
    public enum CompanyEmployeeRole { Accountant, ProcurementOfficer, Storekeeper, Mechanic, Driver }
    public enum ProcurementDecision { StockAdequate, ReorderUrgent, BuyNow, WaitForPrice }

    [Serializable] public sealed class CompanyEmployeeRecord
    {
        public string employeeId, displayName;
        public CompanyEmployeeRole role;
        public long dailyWageFundUnits, unpaidWagesFundUnits, experiencePoints;
        public int skillLevel;
        public bool employed = true;
    }

    [Serializable] public sealed class CompanyInventoryRecord
    {
        public string productId, displayName, supplierName, marketProductId;
        public float quantity, reorderPoint, targetQuantity, averageDailyUsage;
        public int supplierLeadTimeDays;
        public float supplierReliability = 1f;
        public long lastPurchasePriceFundUnits, lastPurchaseDay;
        public float totalConsumedQuantity;
    }

    [Serializable] public sealed class CompanyLedgerEntry
    {
        public long entryId, businessDay, timestampUnixSeconds;
        public float quantityDelta;
        public string category, description, employeeId;
        public long amountFundUnits, balanceAfterFundUnits;
    }

    [Serializable] public sealed class CompanyPurchaseOrderRecord
    {
        public string orderId, productId, supplierName, marketProductId, procurementEmployeeId;
        public float orderedQuantity, receivedQuantity;
        public long unitPriceFundUnits, totalCostFundUnits, placedBusinessDay, expectedDeliveryBusinessDay;
        public bool cancelled;
        public List<string> deliveryReferences = new List<string>();
    }

    [Serializable] public sealed class CompanyBusinessSaveData
    {
        public int schemaVersion = 2;
        public long businessDay, nextLedgerEntryId = 1;
        public List<CompanyEmployeeRecord> employees = new List<CompanyEmployeeRecord>();
        public List<CompanyInventoryRecord> inventory = new List<CompanyInventoryRecord>();
        public List<CompanyLedgerEntry> ledger = new List<CompanyLedgerEntry>();
        public List<CompanyPurchaseOrderRecord> purchaseOrders = new List<CompanyPurchaseOrderRecord>();
    }

    public sealed class ProcurementAdvice
    {
        public ProcurementDecision Decision { get; internal set; }
        public float DaysOfStockRemaining { get; internal set; }
        public float RecommendedOrderQuantity { get; internal set; }
        public long CurrentUnitPriceFundUnits { get; internal set; }
        public double RecentPriceChangePercent { get; internal set; }
        public int AccountantSkillLevel { get; internal set; }
        public string Explanation { get; internal set; }
    }

    [DisallowMultipleComponent]
    public sealed class CompanyBusinessSystem : MonoBehaviour
    {
        private const int MaximumLedgerEntries = 2000;
        private const long ExperiencePerSkillLevel = 100;
        [SerializeField] private CompanySaveSystem companySave;
        [SerializeField] private MarketPriceFeedClient marketFeed;
        [SerializeField] private string saveFileName = "heavy-haulers-business.json";
        private CompanyBusinessSaveData data;
        private CompanySaveSystem subscribedCareerSave;
        private bool suppressCareerLedgerEvents;
        public static CompanyBusinessSystem Instance { get; private set; }
        public event Action DataChanged;

        public bool IsInitialized => data != null;
        public long BusinessDay => data == null ? 0L : data.businessDay;
        public IReadOnlyList<CompanyEmployeeRecord> Employees => data == null ? Array.Empty<CompanyEmployeeRecord>() : data.employees;
        public IReadOnlyList<CompanyInventoryRecord> Inventory => data == null ? Array.Empty<CompanyInventoryRecord>() : data.inventory;
        public IReadOnlyList<CompanyLedgerEntry> Ledger => data == null ? Array.Empty<CompanyLedgerEntry>() : data.ledger;
        public IReadOnlyList<CompanyPurchaseOrderRecord> PurchaseOrders => data == null ? Array.Empty<CompanyPurchaseOrderRecord>() : data.purchaseOrders;
        private string SavePath => Path.Combine(Application.persistentDataPath, saveFileName);

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (TryLoad(out data, out string error)) return;
            if (File.Exists(SavePath) || File.Exists(SavePath + ".bak"))
            {
                Debug.LogError("[CompanyBusiness] Existing business data is invalid; refusing to overwrite it. " + error, this);
                return;
            }
            data = new CompanyBusinessSaveData();
            if (!Save(out error))
            {
                data = null;
                Debug.LogError("[CompanyBusiness] Could not create business data: " + error, this);
            }
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            BindDependencies();
        }

        private void Start()
        {
            BindDependencies();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (subscribedCareerSave != null)
                subscribedCareerSave.FundsTransactionCommitted -= OnCareerFundsTransactionCommitted;
            subscribedCareerSave = null;
        }

        private void OnDestroy()
        {
            if (subscribedCareerSave != null)
                subscribedCareerSave.FundsTransactionCommitted -= OnCareerFundsTransactionCommitted;
            if (Instance == this) Instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            BindDependencies();
        }

        private void BindDependencies()
        {
            CompanySaveSystem discoveredSave = FindAnyObjectByType<CompanySaveSystem>();
            if (discoveredSave != null && (discoveredSave != companySave || discoveredSave != subscribedCareerSave))
                Configure(discoveredSave, MarketPriceFeedClient.Instance);
            else if (marketFeed == null)
                marketFeed = MarketPriceFeedClient.Instance;
        }

        private void OnCareerFundsTransactionCommitted(long amount, string category, string description)
        {
            if (suppressCareerLedgerEvents || data == null || amount == 0L) return;
            AddLedger(category, description, string.Empty, amount);
            if (!Save(out string error))
                Debug.LogError("[CompanyBusiness] A company funds transaction committed but its accounting entry could not be saved: " + error, this);
        }

        private bool TryAdjustCompanyFunds(long delta, out string error)
        {
            suppressCareerLedgerEvents = true;
            try { return companySave.TryAdjustFunds(delta, out error); }
            finally { suppressCareerLedgerEvents = false; }
        }

        public void Configure(CompanySaveSystem saveSystem, MarketPriceFeedClient feed)
        {
            if (subscribedCareerSave != null)
                subscribedCareerSave.FundsTransactionCommitted -= OnCareerFundsTransactionCommitted;
            companySave = saveSystem;
            marketFeed = feed;
            subscribedCareerSave = companySave;
            if (subscribedCareerSave != null)
                subscribedCareerSave.FundsTransactionCommitted += OnCareerFundsTransactionCommitted;
        }

        public bool TryAddEmployee(string employeeId, string displayName, CompanyEmployeeRole role, long dailyWageFundUnits, out string error)
        {
            error = string.Empty;
            if (!EnsureReady(out error)) return false;
            if (string.IsNullOrWhiteSpace(employeeId) || string.IsNullOrWhiteSpace(displayName) ||
                dailyWageFundUnits < 0 || !Enum.IsDefined(typeof(CompanyEmployeeRole), role) || FindEmployee(employeeId) != null)
            { error = "Employee identity, role, wage or uniqueness is invalid."; return false; }
            data.employees.Add(new CompanyEmployeeRecord { employeeId = employeeId.Trim(), displayName = displayName.Trim(), role = role, dailyWageFundUnits = dailyWageFundUnits });
            if (Save(out error)) return true;
            data.employees.RemoveAt(data.employees.Count - 1);
            return false;
        }

        public bool TrySetEmployeeEmployed(string employeeId, bool employed, out string error)
        {
            error = string.Empty;
            if (!EnsureReady(out error)) return false;
            CompanyEmployeeRecord employee = FindEmployee(employeeId);
            if (employee == null) { error = "Employee was not found."; return false; }
            bool previous = employee.employed;
            employee.employed = employed;
            if (Save(out error)) return true;
            employee.employed = previous;
            return false;
        }

        public bool TryRegisterInventoryItem(string productId, string displayName, string supplierName,
            float openingQuantity, float reorderPoint, float targetQuantity, float averageDailyUsage,
            int supplierLeadTimeDays, float supplierReliability, out string error)
        {
            error = string.Empty;
            if (!EnsureReady(out error)) return false;
            if (string.IsNullOrWhiteSpace(productId) || string.IsNullOrWhiteSpace(displayName) ||
                !Finite(openingQuantity) || openingQuantity < 0f || !Finite(reorderPoint) || reorderPoint < 0f ||
                !Finite(targetQuantity) || targetQuantity < reorderPoint || !Finite(averageDailyUsage) ||
                averageDailyUsage < 0f || supplierLeadTimeDays < 0 || !Finite(supplierReliability) ||
                supplierReliability < 0f || supplierReliability > 1f || FindInventory(productId) != null)
            { error = "Inventory item configuration is invalid or duplicated."; return false; }
            data.inventory.Add(new CompanyInventoryRecord {
                productId = productId.Trim(), displayName = displayName.Trim(), supplierName = supplierName ?? string.Empty,
                quantity = openingQuantity, reorderPoint = reorderPoint, targetQuantity = targetQuantity,
                averageDailyUsage = averageDailyUsage, supplierLeadTimeDays = supplierLeadTimeDays, supplierReliability = supplierReliability
            });
            if (openingQuantity > 0f)
                AddLedger("inventory-opening", "Opening stock: " + displayName, string.Empty, 0L, openingQuantity);
            if (Save(out error)) return true;
            data.inventory.RemoveAt(data.inventory.Count - 1);
            if (openingQuantity > 0f)
            {
                data.ledger.RemoveAt(data.ledger.Count - 1);
                data.nextLedgerEntryId--;
            }
            return false;
        }

        public bool TrySetInventoryMarketProductId(string productId, string marketProductId, out string error)
        {
            error = string.Empty;
            if (!EnsureReady(out error)) return false;
            CompanyInventoryRecord item = FindInventory(productId);
            if (item == null || string.IsNullOrWhiteSpace(marketProductId))
            { error = "An existing stock item and market quote ID are required."; return false; }
            string previous = item.marketProductId;
            item.marketProductId = marketProductId.Trim();
            if (Save(out error)) return true;
            item.marketProductId = previous;
            return false;
        }

        public bool TryGetInventoryQuantity(string productId, out float quantity, out string error)
        {
            quantity = 0f;
            error = string.Empty;
            if (!EnsureReady(out error)) return false;
            CompanyInventoryRecord item = FindInventory(productId);
            if (item == null)
            {
                error = "Inventory item was not found.";
                return false;
            }
            quantity = item.quantity;
            return true;
        }

        public static bool HasStockForRequirement(CompanyInventoryRecord item, float requiredQuantity)
        {
            return item != null && Finite(requiredQuantity) && requiredQuantity > 0f &&
                Finite(item.quantity) && item.quantity + 0.0001f >= requiredQuantity;
        }

        public static bool CanConsumeStock(CompanyInventoryRecord item, float requiredQuantity)
        {
            return HasStockForRequirement(item, requiredQuantity) &&
                Finite(item.totalConsumedQuantity) &&
                item.totalConsumedQuantity <= float.MaxValue - requiredQuantity;
        }

        public static bool CanReceiveStock(CompanyInventoryRecord item, float receivedQuantity)
        {
            return item != null && Finite(receivedQuantity) && receivedQuantity > 0f &&
                Finite(item.quantity) && item.quantity <= float.MaxValue - receivedQuantity;
        }

        public static bool IsMappedMarketProduct(CompanyInventoryRecord item, string marketProductId)
        {
            return item != null && !string.IsNullOrWhiteSpace(item.marketProductId) &&
                !string.IsNullOrWhiteSpace(marketProductId) &&
                string.Equals(item.marketProductId.Trim(), marketProductId.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        public bool TryCanConsumeStock(string productId, float requiredQuantity,
            out bool canConsume, out float availableQuantity, out string error)
        {
            canConsume = false;
            availableQuantity = 0f;
            error = string.Empty;
            if (!EnsureReady(out error)) return false;
            CompanyInventoryRecord item = FindInventory(productId);
            if (item == null)
            {
                error = "Inventory item was not found.";
                return false;
            }
            availableQuantity = item.quantity;
            canConsume = CanConsumeStock(item, requiredQuantity);
            if (!Finite(requiredQuantity) || requiredQuantity <= 0f)
            {
                error = "Required stock quantity must be finite and positive.";
                return false;
            }
            return true;
        }

        public bool TryConsumeStock(string productId, float quantity, out string error)
        {
            error = string.Empty;
            if (!EnsureReady(out error)) return false;
            CompanyInventoryRecord item = FindInventory(productId);
            if (!CanConsumeStock(item, quantity))
            { error = "Inventory item is missing or stock is insufficient."; return false; }
            float previous = item.quantity;
            item.quantity = Mathf.Max(0f, item.quantity - quantity);
            item.totalConsumedQuantity += quantity;
            AddLedger("inventory-usage", "Issued " + quantity.ToString("0.###") + " units from " + item.displayName,
                string.Empty, 0L, -quantity);
            if (Save(out error)) return true;
            item.quantity = previous;
            item.totalConsumedQuantity -= quantity;
            data.ledger.RemoveAt(data.ledger.Count - 1);
            data.nextLedgerEntryId--;
            return false;
        }

        public bool TryPurchaseInventory(string productId, string marketProductId, float quantity,
            string supplierName, string procurementEmployeeId, out long totalCostFundUnits, out string error)
        {
            totalCostFundUnits = 0L;
            error = string.Empty;
            if (!EnsureReady(out error)) return false;
            CompanyInventoryRecord item = FindInventory(productId);
            CompanyEmployeeRecord buyer = FindEmployee(procurementEmployeeId);
            if (item == null || buyer == null || buyer.role != CompanyEmployeeRole.ProcurementOfficer ||
                !CanReceiveStock(item, quantity) || !IsMappedMarketProduct(item, marketProductId) || marketFeed == null ||
                !TryGetUsableMarketPrice(marketProductId, out long unitPrice) || unitPrice <= 0L)
            { error = "A valid inventory item, procurement officer, quantity and verified market quote are required."; return false; }

            decimal rawCost;
            try { rawCost = decimal.Ceiling((decimal)unitPrice * (decimal)quantity); }
            catch (OverflowException)
            { error = "Purchase total is outside the supported currency range."; return false; }
            if (rawCost <= 0m || rawCost > long.MaxValue)
            { error = "Purchase total is outside the supported currency range."; return false; }
            totalCostFundUnits = (long)rawCost;
            if (totalCostFundUnits > companySave.CompanyFunds)
            { error = "Company funds are insufficient for this purchase."; return false; }

            float oldQuantity = item.quantity;
            long oldPrice = item.lastPurchasePriceFundUnits, oldDay = item.lastPurchaseDay;
            string oldSupplier = item.supplierName;
            long oldXp = buyer.experiencePoints; int oldLevel = buyer.skillLevel;
            if (!TryAdjustCompanyFunds(-totalCostFundUnits, out error)) return false;

            item.quantity += quantity;
            item.lastPurchasePriceFundUnits = unitPrice;
            item.lastPurchaseDay = data.businessDay;
            if (!string.IsNullOrWhiteSpace(supplierName)) item.supplierName = supplierName.Trim();
            AddExperience(buyer, 10);
            AddLedger("inventory-purchase", "Purchased " + quantity.ToString("0.###") + " units of " +
                item.displayName + " from " + item.supplierName, buyer.employeeId, -totalCostFundUnits, quantity);

            if (Save(out error)) return true;

            TryAdjustCompanyFunds(totalCostFundUnits, out string rollbackError);
            item.quantity = oldQuantity; item.lastPurchasePriceFundUnits = oldPrice;
            item.lastPurchaseDay = oldDay; item.supplierName = oldSupplier;
            buyer.experiencePoints = oldXp; buyer.skillLevel = oldLevel;
            data.ledger.RemoveAt(data.ledger.Count - 1);
            data.nextLedgerEntryId--;
            if (!string.IsNullOrEmpty(rollbackError)) error += " Funds rollback failed: " + rollbackError;
            return false;
        }

        public bool TryPlaceInventoryOrder(string productId, string supplierName, string procurementEmployeeId,
            float quantity, out string orderId, out long totalCostFundUnits, out string error)
        {
            orderId = string.Empty;
            totalCostFundUnits = 0L;
            error = string.Empty;
            if (!EnsureReady(out error)) return false;
            CompanyInventoryRecord item = FindInventory(productId);
            CompanyEmployeeRecord buyer = FindEmployee(procurementEmployeeId);
            if (item == null || buyer == null || buyer.role != CompanyEmployeeRole.ProcurementOfficer ||
                string.IsNullOrWhiteSpace(supplierName) || string.IsNullOrWhiteSpace(item.supplierName) ||
                !string.Equals(item.supplierName.Trim(), supplierName.Trim(), StringComparison.OrdinalIgnoreCase) ||
                !Finite(quantity) || quantity <= 0f || string.IsNullOrWhiteSpace(item.marketProductId) || marketFeed == null ||
                !TryGetUsableMarketPrice(item.marketProductId, out long unitPrice) || unitPrice <= 0L)
            {
                error = "A configured supplier, procurement officer, positive quantity and current mapped market quote are required.";
                return false;
            }

            int leadDays = Math.Max(1, item.supplierLeadTimeDays);
            if (data.businessDay > long.MaxValue - leadDays)
            { error = "Expected delivery day is outside the supported calendar range."; return false; }

            decimal rawCost;
            try { rawCost = decimal.Ceiling((decimal)unitPrice * (decimal)quantity); }
            catch (OverflowException)
            { error = "Purchase order total is outside the supported currency range."; return false; }
            if (rawCost <= 0m || rawCost > long.MaxValue)
            { error = "Purchase order total is outside the supported currency range."; return false; }
            long orderCost = (long)rawCost;
            if (orderCost > companySave.CompanyFunds)
            { error = "Company funds are insufficient for this purchase order."; return false; }

            var order = new CompanyPurchaseOrderRecord
            {
                orderId = Guid.NewGuid().ToString("N"), productId = item.productId,
                supplierName = supplierName.Trim(), marketProductId = item.marketProductId,
                procurementEmployeeId = buyer.employeeId, orderedQuantity = quantity,
                unitPriceFundUnits = unitPrice, totalCostFundUnits = orderCost,
                placedBusinessDay = data.businessDay,
                expectedDeliveryBusinessDay = data.businessDay + leadDays
            };
            long oldXp = buyer.experiencePoints;
            int oldLevel = buyer.skillLevel;
            List<CompanyLedgerEntry> oldLedger = new List<CompanyLedgerEntry>(data.ledger);
            long oldNextLedgerId = data.nextLedgerEntryId;
            if (!TryAdjustCompanyFunds(-orderCost, out error)) return false;

            data.purchaseOrders.Add(order);
            AddExperience(buyer, 10);
            AddLedger("inventory-order", "Placed order " + order.orderId + " for " + quantity.ToString("0.###") +
                " units of " + item.displayName + " from " + order.supplierName, buyer.employeeId, -orderCost);
            if (Save(out error))
            {
                orderId = order.orderId;
                totalCostFundUnits = orderCost;
                return true;
            }

            data.purchaseOrders.Remove(order);
            buyer.experiencePoints = oldXp;
            buyer.skillLevel = oldLevel;
            data.ledger = oldLedger;
            data.nextLedgerEntryId = oldNextLedgerId;
            if (!TryAdjustCompanyFunds(orderCost, out string refundError))
                error += " Purchase-order payment rollback failed: " + refundError;
            totalCostFundUnits = 0L;
            return false;
        }

        public bool TryReceiveInventoryOrder(string orderId, string deliveryReference, float deliveredQuantity, out string error)
        {
            error = string.Empty;
            if (!EnsureReady(out error)) return false;
            CompanyPurchaseOrderRecord order = FindPurchaseOrder(orderId);
            if (order == null || order.cancelled || string.IsNullOrWhiteSpace(deliveryReference) ||
                !Finite(deliveredQuantity) || deliveredQuantity <= 0f)
            { error = "A pending order, unique delivery reference and positive delivered quantity are required."; return false; }
            string reference = deliveryReference.Trim();
            foreach (CompanyPurchaseOrderRecord candidate in data.purchaseOrders)
                if (candidate != null && candidate.deliveryReferences != null &&
                    candidate.deliveryReferences.Exists(x => string.Equals(x, reference, StringComparison.OrdinalIgnoreCase)))
                { error = "This delivery reference has already been recorded."; return false; }

            float outstanding = order.orderedQuantity - order.receivedQuantity;
            if (outstanding <= 0.0001f || deliveredQuantity > outstanding + 0.0001f)
            { error = "Delivered quantity exceeds the outstanding purchase-order quantity."; return false; }
            float acceptedQuantity = Mathf.Min(outstanding, deliveredQuantity);
            CompanyInventoryRecord item = FindInventory(order.productId);
            if (!CanReceiveStock(item, acceptedQuantity))
            { error = "Inventory is missing or the received quantity would overflow stock."; return false; }

            float oldQuantity = item.quantity;
            long oldPurchasePrice = item.lastPurchasePriceFundUnits, oldPurchaseDay = item.lastPurchaseDay;
            string oldSupplier = item.supplierName;
            float oldReceived = order.receivedQuantity;
            List<string> oldReferences = new List<string>(order.deliveryReferences);
            List<CompanyLedgerEntry> oldLedger = new List<CompanyLedgerEntry>(data.ledger);
            long oldNextLedgerId = data.nextLedgerEntryId;

            item.quantity += acceptedQuantity;
            item.lastPurchasePriceFundUnits = order.unitPriceFundUnits;
            item.lastPurchaseDay = data.businessDay;
            item.supplierName = order.supplierName;
            order.receivedQuantity += acceptedQuantity;
            order.deliveryReferences.Add(reference);
            AddLedger("inventory-receipt", "Received " + acceptedQuantity.ToString("0.###") + " units of " +
                item.displayName + " from " + order.supplierName + " (order " + order.orderId + ", delivery " + reference + ")",
                order.procurementEmployeeId, 0L, acceptedQuantity);
            if (Save(out error)) return true;

            item.quantity = oldQuantity;
            item.lastPurchasePriceFundUnits = oldPurchasePrice;
            item.lastPurchaseDay = oldPurchaseDay;
            item.supplierName = oldSupplier;
            order.receivedQuantity = oldReceived;
            order.deliveryReferences = oldReferences;
            data.ledger = oldLedger;
            data.nextLedgerEntryId = oldNextLedgerId;
            return false;
        }

        public bool TryCancelInventoryOrder(string orderId, out long refundedFunds, out string error)
        {
            refundedFunds = 0L;
            error = string.Empty;
            if (!EnsureReady(out error)) return false;
            CompanyPurchaseOrderRecord order = FindPurchaseOrder(orderId);
            if (order == null || order.cancelled || order.receivedQuantity > 0f)
            { error = "Only an order with no received deliveries can be cancelled and fully refunded."; return false; }
            long refundAmount = order.totalCostFundUnits;
            List<CompanyLedgerEntry> oldLedger = new List<CompanyLedgerEntry>(data.ledger);
            long oldNextLedgerId = data.nextLedgerEntryId;
            if (!TryAdjustCompanyFunds(refundAmount, out error)) return false;
            refundedFunds = refundAmount;
            order.cancelled = true;
            AddLedger("inventory-order-refund", "Cancelled purchase order " + order.orderId + " from " + order.supplierName,
                order.procurementEmployeeId, refundedFunds);
            if (Save(out error))
            {
                refundedFunds = refundAmount;
                return true;
            }

            order.cancelled = false;
            data.ledger = oldLedger;
            data.nextLedgerEntryId = oldNextLedgerId;
            if (!TryAdjustCompanyFunds(-refundAmount, out string rollbackError))
                error += " Purchase-order refund rollback failed: " + rollbackError;
            refundedFunds = 0L;
            return false;
        }

        private CompanyPurchaseOrderRecord FindPurchaseOrder(string orderId)
        {
            if (data == null || string.IsNullOrWhiteSpace(orderId) || data.purchaseOrders == null) return null;
            return data.purchaseOrders.Find(x => x != null &&
                string.Equals(x.orderId, orderId.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public bool TryGetProcurementAdvice(string productId, string marketProductId, out ProcurementAdvice advice, out string error)
        {
            advice = null; error = string.Empty;
            if (!EnsureReady(out error)) return false;
            CompanyInventoryRecord item = FindInventory(productId);
            if (item == null) { error = "Inventory item was not found."; return false; }
            if (!IsMappedMarketProduct(item, marketProductId) || marketFeed == null ||
                !TryGetUsableMarketPrice(marketProductId, out long unitPrice))
            { error = "A recent verified product quote and current exchange-rate observation are required for procurement advice."; return false; }

            CompanyEmployeeRecord accountant = FindMostExperienced(CompanyEmployeeRole.Accountant);
            CompanyEmployeeRecord buyer = FindMostExperienced(CompanyEmployeeRole.ProcurementOfficer);
            int skill = accountant == null ? 0 : accountant.skillLevel;
            float daysLeft = item.averageDailyUsage <= 0.0001f ? float.PositiveInfinity : item.quantity / item.averageDailyUsage;
            float leadTime = item.supplierLeadTimeDays / Mathf.Max(0.35f, item.supplierReliability);
            float safetyDays = 2f + Mathf.Min(8f, skill * 0.5f);
            float orderQuantity = Mathf.Max(0f, item.targetQuantity - item.quantity);
            double movement = 0d;
            bool hasMovement = marketFeed.TryGetLatestPriceChange(marketProductId, out _, out _, out movement);
            ProcurementDecision decision;
            string explanation;
            if (item.quantity <= item.reorderPoint || daysLeft <= leadTime + safetyDays)
            { decision = ProcurementDecision.ReorderUrgent; explanation = "Stock cover is inside the replenishment window; avoid a stockout."; }
            else if (hasMovement && movement >= 3d + skill * 0.35d && daysLeft > leadTime + safetyDays + 2f)
            { decision = ProcurementDecision.WaitForPrice; explanation = "The verified quote has risen while stock covers the lead time; monitor before buying."; }
            else if (hasMovement && movement <= -2d - skill * 0.2d)
            { decision = ProcurementDecision.BuyNow; explanation = "The verified quote has fallen; experienced staff can act with better context."; }
            else
            { decision = orderQuantity > 0f ? ProcurementDecision.BuyNow : ProcurementDecision.StockAdequate; explanation = "Stock cover and the current quote do not indicate a strong reason to delay."; }

            advice = new ProcurementAdvice {
                Decision = decision, DaysOfStockRemaining = daysLeft, RecommendedOrderQuantity = orderQuantity,
                CurrentUnitPriceFundUnits = unitPrice, RecentPriceChangePercent = hasMovement ? movement : 0d,
                AccountantSkillLevel = skill,
                Explanation = explanation + (buyer == null ? " No procurement officer is assigned." :
                    " Procurement lead: " + buyer.displayName + " (level " + buyer.skillLevel + ").")
            };
            return true;
        }

        public bool TryAdvanceBusinessDay(long calendarDayIndex, out long payrollPaid, out long payrollOutstanding, out string error)
        {
            payrollPaid = 0L; payrollOutstanding = 0L; error = string.Empty;
            if (!EnsureReady(out error)) return false;
            if (calendarDayIndex < 1L) { error = "The game calendar must provide a positive, one-based day index."; return false; }
            if (calendarDayIndex <= data.businessDay) return true;
            if (data.businessDay == long.MaxValue) { error = "Business day counter is exhausted."; return false; }
            if (calendarDayIndex != data.businessDay + 1L)
            { error = "A business-day transition was skipped. Process each game-calendar day in order."; return false; }
            long previousDay = data.businessDay;
            int previousLedgerCount = data.ledger.Count;
            long previousNextLedgerId = data.nextLedgerEntryId;
            data.businessDay = calendarDayIndex;
            var changed = new List<CompanyEmployeeRecord>();
            var oldArrears = new List<long>();
            for (int i = 0; i < data.employees.Count; i++)
            {
                CompanyEmployeeRecord employee = data.employees[i];
                if (employee == null || (!employee.employed && employee.unpaidWagesFundUnits == 0L)) continue;
                long newDailyWage = employee.employed ? employee.dailyWageFundUnits : 0L;
                if (employee.unpaidWagesFundUnits > long.MaxValue - newDailyWage)
                {
                    error = "Payroll liability overflow for " + employee.employeeId;
                    RollbackPayroll(changed, oldArrears, previousDay, payrollPaid, previousLedgerCount, previousNextLedgerId);
                    payrollPaid = 0L; payrollOutstanding = 0L;
                    return false;
                }
                long due = employee.unpaidWagesFundUnits + newDailyWage;
                long payment = Math.Min(due, companySave.CompanyFunds);
                if (payment > 0L && !TryAdjustCompanyFunds(-payment, out error))
                { RollbackPayroll(changed, oldArrears, previousDay, payrollPaid, previousLedgerCount, previousNextLedgerId); payrollPaid = 0L; payrollOutstanding = 0L; return false; }
                changed.Add(employee); oldArrears.Add(employee.unpaidWagesFundUnits);
                employee.unpaidWagesFundUnits = due - payment;
                payrollPaid += payment;
                payrollOutstanding = employee.unpaidWagesFundUnits > long.MaxValue - payrollOutstanding
                    ? long.MaxValue : payrollOutstanding + employee.unpaidWagesFundUnits;
                if (payment > 0L) AddLedger("payroll", "Daily payroll: " + employee.displayName, employee.employeeId, -payment);
            }
            if (Save(out error)) return true;
            RollbackPayroll(changed, oldArrears, previousDay, payrollPaid, previousLedgerCount, previousNextLedgerId);
            payrollPaid = 0L; payrollOutstanding = 0L;
            return false;
        }

        private void RollbackPayroll(List<CompanyEmployeeRecord> employees, List<long> arrears,
            long previousDay, long paid, int ledgerCount, long nextLedgerId)
        {
            if (paid > 0L && !TryAdjustCompanyFunds(paid, out string rollbackError))
                Debug.LogError("[CompanyBusiness] Payroll funds rollback failed: " + rollbackError, this);
            for (int i = 0; i < employees.Count; i++) employees[i].unpaidWagesFundUnits = arrears[i];
            data.businessDay = previousDay;
            while (data.ledger.Count > ledgerCount) data.ledger.RemoveAt(data.ledger.Count - 1);
            data.nextLedgerEntryId = nextLedgerId;
        }

        public bool TryReconcileBooks(string accountantEmployeeId, out string error)
        {
            error = string.Empty;
            if (!EnsureReady(out error)) return false;
            CompanyEmployeeRecord accountant = FindEmployee(accountantEmployeeId);
            if (accountant == null || accountant.role != CompanyEmployeeRole.Accountant || !accountant.employed)
            { error = "An active accountant is required to reconcile the books."; return false; }
            long xp = accountant.experiencePoints; int level = accountant.skillLevel;
            AddExperience(accountant, 15);
            if (Save(out error)) return true;
            accountant.experiencePoints = xp; accountant.skillLevel = level;
            return false;
        }

        private bool TryGetUsableMarketPrice(string marketProductId, out long unitPrice)
        {
            unitPrice = 0L;
            if (marketFeed == null || !marketFeed.TryGetProductQuote(marketProductId, out MarketProductQuote quote) ||
                quote.observedAtUnixSeconds <= 0L)
                return false;
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            const long quoteMaxAge = 30L * 24L * 60L * 60L;
            const long rateMaxAge = 72L * 60L * 60L;
            if (quote.observedAtUnixSeconds > now + 300L || now - quote.observedAtUnixSeconds > quoteMaxAge)
                return false;
            if (!string.Equals(quote.sourceCurrencyCode, "SDG", StringComparison.OrdinalIgnoreCase))
            {
                MarketPriceSnapshot snapshot = marketFeed.CurrentSnapshot;
                if (snapshot == null || snapshot.currencyRates == null) return false;
                MarketCurrencyRate matching = null;
                foreach (MarketCurrencyRate rate in snapshot.currencyRates)
                    if (rate != null &&
                        string.Equals(rate.currencyCode, quote.sourceCurrencyCode, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(rate.rateType, quote.exchangeRateType, StringComparison.OrdinalIgnoreCase))
                    { matching = rate; break; }
                if (matching == null || matching.observedAtUnixSeconds <= 0L ||
                    matching.observedAtUnixSeconds > now + 300L || now - matching.observedAtUnixSeconds > rateMaxAge)
                    return false;
            }
            return marketFeed.TryGetProductPrice(marketProductId, out unitPrice) && unitPrice > 0L;
        }

        private CompanyEmployeeRecord FindEmployee(string id) => data == null || string.IsNullOrWhiteSpace(id)
            ? null : data.employees.Find(x => x != null && string.Equals(x.employeeId, id.Trim(), StringComparison.OrdinalIgnoreCase));
        private CompanyInventoryRecord FindInventory(string id) => data == null || string.IsNullOrWhiteSpace(id)
            ? null : data.inventory.Find(x => x != null && string.Equals(x.productId, id.Trim(), StringComparison.OrdinalIgnoreCase));
        private CompanyEmployeeRecord FindMostExperienced(CompanyEmployeeRole role)
        {
            CompanyEmployeeRecord best = null;
            if (data == null) return null;
            foreach (CompanyEmployeeRecord candidate in data.employees)
                if (candidate != null && candidate.employed && candidate.role == role &&
                    (best == null || candidate.skillLevel > best.skillLevel)) best = candidate;
            return best;
        }
        private static void AddExperience(CompanyEmployeeRecord employee, long amount)
        {
            employee.experiencePoints = Math.Min(long.MaxValue - amount, employee.experiencePoints) + amount;
            employee.skillLevel = (int)Math.Min(1000L, employee.experiencePoints / ExperiencePerSkillLevel);
        }
        public bool TryRecordCashMovement(string category, string description, long amountFundUnits,
            string employeeId, out string error)
        {
            error = string.Empty;
            if (!EnsureReady(out error)) return false;
            if (string.IsNullOrWhiteSpace(category) || string.IsNullOrWhiteSpace(description) ||
                amountFundUnits == 0L || amountFundUnits == long.MinValue)
            { error = "A category, description and non-zero amount are required."; return false; }
            long previousNextId = data.nextLedgerEntryId;
            if (!TryAdjustCompanyFunds(amountFundUnits, out error)) return false;
            AddLedger(category.Trim(), description.Trim(), employeeId, amountFundUnits);
            if (Save(out error)) return true;
            data.ledger.RemoveAt(data.ledger.Count - 1);
            data.nextLedgerEntryId = previousNextId;
            if (!TryAdjustCompanyFunds(-amountFundUnits, out string rollbackError))
                error += " Funds rollback failed: " + rollbackError;
            return false;
        }

        private void AddLedger(string category, string description, string employeeId, long amount, float quantityDelta = 0f)
        {
            data.ledger.Add(new CompanyLedgerEntry {
                entryId = data.nextLedgerEntryId++, businessDay = data.businessDay,
                timestampUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds(), category = category,
                description = description, employeeId = employeeId ?? string.Empty, amountFundUnits = amount,
                quantityDelta = quantityDelta,
                balanceAfterFundUnits = companySave == null ? 0L : companySave.CompanyFunds
            });
            if (data.ledger.Count > MaximumLedgerEntries) data.ledger.RemoveAt(0);
        }
        private bool EnsureReady(out string error)
        {
            error = string.Empty;
            if (data == null) { error = "Business save is unavailable; existing data was not overwritten."; return false; }
            if (companySave == null || !companySave.IsInitialized) { error = "Company career save must be initialized."; return false; }
            return true;
        }
        private bool Save(out string error)
        {
            if (!TrySaveBusinessFile(SavePath, data, out error))
                return false;

            // UI listeners must never turn a durable save into a reported transaction failure.
            try { DataChanged?.Invoke(); }
            catch (Exception listenerError) { Debug.LogException(listenerError, this); }
            return true;
        }

        public static bool TrySaveBusinessFile(string path, CompanyBusinessSaveData value, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                error = "Business save path is empty.";
                return false;
            }

            if (!ValidateBusinessData(value, out error))
                return false;

            string temporaryPath = path + ".tmp";
            string backupPath = path + ".bak";
            string backupTemporaryPath = backupPath + ".tmp";
            string displacedPath = path + ".previous";

            try
            {
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                WriteDurableJson(temporaryPath, value);

                // Preserve only a previously valid primary save as the recovery backup.
                if (File.Exists(path) && IsValidBusinessSaveFile(path))
                {
                    File.Copy(path, backupTemporaryPath, true);
                    FlushFile(backupTemporaryPath);
                    if (!IsValidBusinessSaveFile(backupTemporaryPath))
                        throw new IOException("Existing business save could not be validated for backup.");

                    if (File.Exists(backupPath))
                        File.Delete(backupPath);
                    File.Move(backupTemporaryPath, backupPath);
                }

                if (File.Exists(displacedPath))
                    File.Delete(displacedPath);
                if (File.Exists(path))
                    File.Move(path, displacedPath);

                try
                {
                    File.Move(temporaryPath, path);
                }
                catch
                {
                    if (!File.Exists(path) && File.Exists(displacedPath))
                        File.Move(displacedPath, path);
                    throw;
                }

                if (!IsValidBusinessSaveFile(path))
                    throw new IOException("Written business save failed verification.");

                if (File.Exists(displacedPath))
                    File.Delete(displacedPath);

                return true;
            }
            catch (Exception exception)
            {
                error = "Could not save company business records: " + exception.Message;
                try
                {
                    if (File.Exists(displacedPath))
                    {
                        if (File.Exists(path))
                            File.Delete(path);
                        File.Move(displacedPath, path);
                    }
                    else if (File.Exists(path) && !IsValidBusinessSaveFile(path) &&
                             File.Exists(backupPath) && IsValidBusinessSaveFile(backupPath))
                    {
                        File.Delete(path);
                        File.Copy(backupPath, path, true);
                    }
                    else if (!File.Exists(path) && File.Exists(backupPath) &&
                             IsValidBusinessSaveFile(backupPath))
                    {
                        File.Copy(backupPath, path, true);
                    }
                }
                catch (Exception recoveryException)
                {
                    error += " Backup recovery also failed: " + recoveryException.Message;
                }

                return false;
            }
            finally
            {
                TryDeleteFile(temporaryPath);
                TryDeleteFile(backupTemporaryPath);
            }
        }

        private static void WriteDurableJson(string path, CompanyBusinessSaveData value)
        {
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(value, true));
            using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
        }

        private static void FlushFile(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                stream.Flush(true);
        }

        private static bool IsValidBusinessSaveFile(string path)
        {
            try
            {
                CompanyBusinessSaveData candidate =
                    JsonUtility.FromJson<CompanyBusinessSaveData>(File.ReadAllText(path));
                return ValidateBusinessData(candidate, out _);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception)
            {
                // A stale temporary file is ignored by the loader.
            }
        }
        private bool TryLoad(out CompanyBusinessSaveData loaded, out string error)
        {
            loaded = null; error = string.Empty;
            string[] paths = { SavePath, SavePath + ".bak" };
            for (int i = 0; i < paths.Length; i++) {
                if (!File.Exists(paths[i])) continue;
                try {
                    CompanyBusinessSaveData candidate = JsonUtility.FromJson<CompanyBusinessSaveData>(File.ReadAllText(paths[i]));
                    if (!TryMigrateBusinessData(candidate, out error)) continue;
                    if (!ValidateBusinessData(candidate, out error)) continue;
                    if (i == 1) {
                        string recoveredPath = SavePath + ".recovered";
                        File.Copy(paths[i], recoveredPath, true);
                        if (File.Exists(SavePath)) File.Delete(SavePath);
                        File.Move(recoveredPath, SavePath);
                        Debug.LogWarning("[CompanyBusiness] Recovered business records from the validated backup.", this);
                    }
                    loaded = candidate; return true;
                } catch (Exception ex) { error = ex.Message; }
            }
            if (!File.Exists(SavePath) && !File.Exists(SavePath + ".bak")) error = "No business save exists yet.";
            return false;
        }
        public static bool TryMigrateBusinessData(CompanyBusinessSaveData value, out string error)
        {
            error = string.Empty;
            if (value == null)
            { error = "Business save is missing."; return false; }
            if (value.schemaVersion == 1)
            {
                value.purchaseOrders = new List<CompanyPurchaseOrderRecord>();
                value.schemaVersion = 2;
                return true;
            }
            if (value.schemaVersion == 2)
            {
                if (value.purchaseOrders == null)
                    value.purchaseOrders = new List<CompanyPurchaseOrderRecord>();
                return true;
            }
            error = "Business save schema version is not supported.";
            return false;
        }

        public static bool ValidateBusinessData(CompanyBusinessSaveData value, out string error)
        {
            error = string.Empty;
            if (value == null || value.schemaVersion != 2 || value.businessDay < 0 || value.nextLedgerEntryId < 1 ||
                value.employees == null || value.inventory == null || value.ledger == null || value.purchaseOrders == null)
            { error = "Business save header or collections are invalid."; return false; }
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (CompanyEmployeeRecord e in value.employees)
                if (e == null || string.IsNullOrWhiteSpace(e.employeeId) || !ids.Add(e.employeeId) ||
                    e.dailyWageFundUnits < 0 || e.unpaidWagesFundUnits < 0 || e.experiencePoints < 0 ||
                    e.skillLevel != Math.Min(1000L, e.experiencePoints / ExperiencePerSkillLevel) ||
                    !Enum.IsDefined(typeof(CompanyEmployeeRole), e.role))
                { error = "Employee record is invalid."; return false; }
            ids.Clear();
            foreach (CompanyInventoryRecord item in value.inventory)
                if (item == null || string.IsNullOrWhiteSpace(item.productId) || !ids.Add(item.productId) ||
                    !Finite(item.quantity) || item.quantity < 0f || !Finite(item.reorderPoint) || item.reorderPoint < 0f ||
                    !Finite(item.targetQuantity) || item.targetQuantity < item.reorderPoint ||
                    !Finite(item.averageDailyUsage) || item.averageDailyUsage < 0f || item.supplierLeadTimeDays < 0 ||
                    !Finite(item.supplierReliability) || item.supplierReliability < 0f || item.supplierReliability > 1f ||
                    item.lastPurchasePriceFundUnits < 0 || item.lastPurchaseDay < 0 ||
                    !Finite(item.totalConsumedQuantity) || item.totalConsumedQuantity < 0f)
                { error = "Inventory record is invalid."; return false; }
            ids.Clear();
            var allDeliveryReferences = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (CompanyPurchaseOrderRecord order in value.purchaseOrders)
            {
                if (order == null || string.IsNullOrWhiteSpace(order.orderId) || !ids.Add(order.orderId) ||
                    string.IsNullOrWhiteSpace(order.productId) || string.IsNullOrWhiteSpace(order.supplierName) ||
                    string.IsNullOrWhiteSpace(order.marketProductId) || string.IsNullOrWhiteSpace(order.procurementEmployeeId) ||
                    !Finite(order.orderedQuantity) || order.orderedQuantity <= 0f ||
                    !Finite(order.receivedQuantity) || order.receivedQuantity < 0f || order.receivedQuantity > order.orderedQuantity + 0.0001f ||
                    order.unitPriceFundUnits <= 0L || order.totalCostFundUnits <= 0L ||
                    order.placedBusinessDay < 0L || order.expectedDeliveryBusinessDay < order.placedBusinessDay ||
                    order.deliveryReferences == null || (order.cancelled && order.receivedQuantity > 0f))
                { error = "Purchase order record is invalid."; return false; }
                foreach (string reference in order.deliveryReferences)
                    if (string.IsNullOrWhiteSpace(reference) || !allDeliveryReferences.Add(reference))
                    { error = "Purchase order delivery reference is invalid or duplicated."; return false; }
            }
            long previous = 0;
            foreach (CompanyLedgerEntry entry in value.ledger)
                if (entry == null || entry.entryId <= previous || entry.entryId >= value.nextLedgerEntryId ||
                    entry.businessDay < 0 || entry.timestampUnixSeconds < 0 || string.IsNullOrWhiteSpace(entry.category) ||
                    (entry.amountFundUnits == 0 && Mathf.Abs(entry.quantityDelta) < 0.000001f) ||
                    !Finite(entry.quantityDelta))
                { error = "Accounting ledger entry is invalid."; return false; }
                else previous = entry.entryId;
            return true;
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
