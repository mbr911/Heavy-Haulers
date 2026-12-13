using System;
using System.IO;
using System.Text;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    [DisallowMultipleComponent]
    public sealed class CompanyManagementDashboardUI : MonoBehaviour
    {
        [Header("Summary")]
        [SerializeField] private Text companySummaryText;
        [SerializeField] private Text employeeListText;
        [SerializeField] private Text inventoryListText;
        [SerializeField] private Text recentLedgerText;
        [SerializeField] private Text purchaseOrdersText;
        [SerializeField] private Text feedbackText;
        [Header("Optional controls")]
        [SerializeField] private Button refreshButton;
        [SerializeField] private Button reconcileBooksButton;
        [SerializeField] private InputField accountantEmployeeIdInput;
        [SerializeField] private CompanyBusinessSystem businessSystem;
        [SerializeField] private CompanySaveSystem careerSave;
        [Header("Employee hiring")]
        [SerializeField] private InputField employeeIdInput, employeeNameInput, dailyWageInput;
        [SerializeField] private Dropdown employeeRoleDropdown;
        [SerializeField] private Button hireEmployeeButton;
        [SerializeField] private InputField employmentEmployeeIdInput;
        [SerializeField] private Button activateEmployeeButton, deactivateEmployeeButton;
        [Header("Inventory setup")]
        [SerializeField] private InputField inventoryProductIdInput, inventoryNameInput, supplierNameInput;
        [SerializeField] private InputField openingQuantityInput, reorderPointInput, targetQuantityInput;
        [SerializeField] private InputField averageDailyUsageInput, supplierLeadDaysInput, supplierReliabilityInput;
        [SerializeField] private InputField marketProductIdInput;
        [SerializeField] private Button registerInventoryButton, assignMarketQuoteButton;
        [Header("Stock purchasing")]
        [SerializeField] private InputField purchaseProductIdInput, purchaseMarketQuoteIdInput;
        [SerializeField] private InputField purchaseQuantityInput, procurementEmployeeIdInput;
        [SerializeField] private Button purchaseInventoryButton;
        [Header("Supplier purchase orders")]
        [SerializeField] private InputField orderIdInput, deliveryReferenceInput, deliveryQuantityInput;
        [SerializeField] private Button placeInventoryOrderButton, receiveInventoryOrderButton, cancelInventoryOrderButton;
        [Header("Company identity")]
        [SerializeField] private InputField companyNameInput, companyLogoIdInput;
        [SerializeField] private InputField companyPrimaryColorInput, companySecondaryColorInput;
        [SerializeField] private Button saveCompanyIdentityButton;
        [SerializeField] private Text companyIdentityPreviewText;
        private CompanyBrandingProfile brandingProfile;

        private void Awake()
        {
            if (businessSystem == null) businessSystem = CompanyBusinessSystem.Instance;
            BindBusinessEvents();
            if (careerSave == null) careerSave = FindAnyObjectByType<CompanySaveSystem>();
            if (refreshButton != null) refreshButton.onClick.AddListener(Refresh);
            if (reconcileBooksButton != null) reconcileBooksButton.onClick.AddListener(ReconcileBooks);
            if (hireEmployeeButton != null) hireEmployeeButton.onClick.AddListener(HireEmployee);
            if (activateEmployeeButton != null) activateEmployeeButton.onClick.AddListener(ActivateEmployee);
            if (deactivateEmployeeButton != null) deactivateEmployeeButton.onClick.AddListener(DeactivateEmployee);
            if (registerInventoryButton != null) registerInventoryButton.onClick.AddListener(RegisterInventoryItem);
            if (assignMarketQuoteButton != null) assignMarketQuoteButton.onClick.AddListener(AssignInventoryMarketQuote);
            if (purchaseInventoryButton != null) purchaseInventoryButton.onClick.AddListener(PurchaseInventory);
            if (placeInventoryOrderButton != null) placeInventoryOrderButton.onClick.AddListener(PlaceInventoryOrder);
            if (receiveInventoryOrderButton != null) receiveInventoryOrderButton.onClick.AddListener(ReceiveInventoryOrder);
            if (cancelInventoryOrderButton != null) cancelInventoryOrderButton.onClick.AddListener(CancelInventoryOrder);
            if (saveCompanyIdentityButton != null) saveCompanyIdentityButton.onClick.AddListener(SaveCompanyIdentity);
            LoadCompanyIdentity();
        }

        private bool hasRefreshedReadyState;
        private CompanyBusinessSystem subscribedBusinessSystem;

        private void OnEnable()
        {
            hasRefreshedReadyState = false;
            BindBusinessEvents();
            Refresh();
        }
        private void Start() { Refresh(); }
        private void LateUpdate()
        {
            if (hasRefreshedReadyState) return;
            if (businessSystem == null) businessSystem = CompanyBusinessSystem.Instance;
            if (careerSave == null) careerSave = FindAnyObjectByType<CompanySaveSystem>();
            BindBusinessEvents();
            if (businessSystem != null && businessSystem.IsInitialized && careerSave != null && careerSave.IsInitialized)
                Refresh();
        }

        private void OnDisable()
        {
            if (subscribedBusinessSystem != null)
                subscribedBusinessSystem.DataChanged -= HandleBusinessDataChanged;
            subscribedBusinessSystem = null;
        }

        private void BindBusinessEvents()
        {
            CompanyBusinessSystem current = businessSystem == null ? CompanyBusinessSystem.Instance : businessSystem;
            if (current == subscribedBusinessSystem) return;
            if (subscribedBusinessSystem != null)
                subscribedBusinessSystem.DataChanged -= HandleBusinessDataChanged;
            subscribedBusinessSystem = current;
            if (subscribedBusinessSystem != null)
                subscribedBusinessSystem.DataChanged += HandleBusinessDataChanged;
        }

        private void HandleBusinessDataChanged() { Refresh(); }

        private void OnDestroy()
        {
            if (refreshButton != null) refreshButton.onClick.RemoveListener(Refresh);
            if (reconcileBooksButton != null) reconcileBooksButton.onClick.RemoveListener(ReconcileBooks);
            if (hireEmployeeButton != null) hireEmployeeButton.onClick.RemoveListener(HireEmployee);
            if (activateEmployeeButton != null) activateEmployeeButton.onClick.RemoveListener(ActivateEmployee);
            if (deactivateEmployeeButton != null) deactivateEmployeeButton.onClick.RemoveListener(DeactivateEmployee);
            if (registerInventoryButton != null) registerInventoryButton.onClick.RemoveListener(RegisterInventoryItem);
            if (assignMarketQuoteButton != null) assignMarketQuoteButton.onClick.RemoveListener(AssignInventoryMarketQuote);
            if (purchaseInventoryButton != null) purchaseInventoryButton.onClick.RemoveListener(PurchaseInventory);
            if (placeInventoryOrderButton != null) placeInventoryOrderButton.onClick.RemoveListener(PlaceInventoryOrder);
            if (receiveInventoryOrderButton != null) receiveInventoryOrderButton.onClick.RemoveListener(ReceiveInventoryOrder);
            if (cancelInventoryOrderButton != null) cancelInventoryOrderButton.onClick.RemoveListener(CancelInventoryOrder);
            if (saveCompanyIdentityButton != null) saveCompanyIdentityButton.onClick.RemoveListener(SaveCompanyIdentity);
        }

        public void LoadCompanyIdentity()
        {
            string path = CompanyBrandingProfileFile.DefaultPath;
            if (CompanyBrandingProfileFile.TryLoad(path, out brandingProfile, out string loadError))
            {
                ApplyBrandingProfileToFields();
                SetText(companyIdentityPreviewText, "Company identity loaded.");
                return;
            }

            brandingProfile = CompanyBrandingProfileFile.CreateDefault();
            ApplyBrandingProfileToFields();
            SetText(companyIdentityPreviewText, File.Exists(path)
                ? "Saved company identity could not be loaded: " + loadError
                : "Default company identity is ready. Save it to keep your choices.");
        }

        public void SaveCompanyIdentity()
        {
            if (brandingProfile == null)
                brandingProfile = CompanyBrandingProfileFile.CreateDefault();

            brandingProfile.companyName = Read(companyNameInput);
            brandingProfile.logoId = Read(companyLogoIdInput);
            brandingProfile.primaryColorHex = Read(companyPrimaryColorInput);
            brandingProfile.secondaryColorHex = Read(companySecondaryColorInput);

            if (!CompanyBrandingProfileFile.TrySave(
                CompanyBrandingProfileFile.DefaultPath, brandingProfile, out string error))
            {
                SetText(companyIdentityPreviewText, error);
                return;
            }

            SetText(companyIdentityPreviewText,
                "Company identity saved: " + brandingProfile.companyName +
                " | Logo " + brandingProfile.logoId +
                " | " + brandingProfile.primaryColorHex +
                " / " + brandingProfile.secondaryColorHex);
        }

        private void ApplyBrandingProfileToFields()
        {
            if (brandingProfile == null) return;
            if (companyNameInput != null) companyNameInput.text = brandingProfile.companyName;
            if (companyLogoIdInput != null) companyLogoIdInput.text = brandingProfile.logoId;
            if (companyPrimaryColorInput != null) companyPrimaryColorInput.text = brandingProfile.primaryColorHex;
            if (companySecondaryColorInput != null) companySecondaryColorInput.text = brandingProfile.secondaryColorHex;
        }

        public void Refresh()
        {
            if (businessSystem == null) businessSystem = CompanyBusinessSystem.Instance;
            if (careerSave == null) careerSave = FindAnyObjectByType<CompanySaveSystem>();
            if (businessSystem == null || !businessSystem.IsInitialized ||
                careerSave == null || !careerSave.IsInitialized)
            {
                hasRefreshedReadyState = false;
                SetText(companySummaryText, "Company accounts are waiting for an initialized career save.");
                SetText(employeeListText, string.Empty);
                SetText(inventoryListText, string.Empty);
                SetText(recentLedgerText, string.Empty);
                SetText(purchaseOrdersText, string.Empty);
                return;
            }

            hasRefreshedReadyState = true;
            long dailyPayroll = 0L, arrears = 0L;
            int employed = 0, reorderAlerts = 0;
            var employees = new StringBuilder();
            foreach (CompanyEmployeeRecord employee in businessSystem.Employees)
            {
                if (employee == null) continue;
                if (employee.employed)
                {
                    employed++;
                    dailyPayroll = SafeAdd(dailyPayroll, employee.dailyWageFundUnits);
                }
                arrears = SafeAdd(arrears, employee.unpaidWagesFundUnits);
                employees.Append(employee.displayName).Append(" | ").Append(employee.role)
                    .Append(" | Level ").Append(employee.skillLevel)
                    .Append(" | XP ").Append(employee.experiencePoints)
                    .Append(" | Daily ").Append(employee.dailyWageFundUnits.ToString("N0")).Append(" SDG")
                    .Append(" | Arrears ").Append(employee.unpaidWagesFundUnits.ToString("N0")).Append(" SDG")
                    .Append(employee.employed ? " | Active" : " | Inactive").AppendLine();
            }

            var inventory = new StringBuilder();
            foreach (CompanyInventoryRecord item in businessSystem.Inventory)
            {
                if (item == null) continue;
                float cover = item.averageDailyUsage <= 0.0001f
                    ? float.PositiveInfinity : item.quantity / item.averageDailyUsage;
                bool low = item.quantity <= item.reorderPoint ||
                    cover <= item.supplierLeadTimeDays / Mathf.Max(0.35f, item.supplierReliability) + 2f;
                if (low) reorderAlerts++;
                inventory.Append(item.displayName).Append(" [").Append(item.productId).Append("]")
                    .Append(" | Qty ").Append(item.quantity.ToString("0.###"))
                    .Append(" | Reorder at ").Append(item.reorderPoint.ToString("0.###"))
                    .Append(" | Target ").Append(item.targetQuantity.ToString("0.###"))
                    .Append(" | Used total ").Append(item.totalConsumedQuantity.ToString("0.###"))
                    .Append(" | Cover ").Append(float.IsInfinity(cover) ? "unlimited" : cover.ToString("0.0") + " days")
                    .Append(" | Supplier ").Append(string.IsNullOrWhiteSpace(item.supplierName) ? "not set" : item.supplierName)
                    .Append(" | Lead ").Append(item.supplierLeadTimeDays).Append(" days")
                    .Append(low ? " | REORDER REVIEW" : string.Empty);
                if (!string.IsNullOrWhiteSpace(item.marketProductId))
                {
                    if (businessSystem.TryGetProcurementAdvice(item.productId, item.marketProductId,
                        out ProcurementAdvice advice, out string adviceError))
                    {
                        inventory.Append(" | Quote ").Append(advice.CurrentUnitPriceFundUnits.ToString("N0"))
                            .Append(" SDG | Advice: ").Append(advice.Decision)
                            .Append(" | Order ").Append(advice.RecommendedOrderQuantity.ToString("0.###"))
                            .Append(" | Accountant L").Append(advice.AccountantSkillLevel)
                            .Append(" | ").Append(advice.Explanation);
                    }
                    else inventory.Append(" | Market advice unavailable: ").Append(adviceError);
                }
                else inventory.Append(" | No supplier quote ID configured");
                inventory.AppendLine();
            }

            var orders = new StringBuilder();
            int activeOrders = 0;
            foreach (CompanyPurchaseOrderRecord order in businessSystem.PurchaseOrders)
            {
                if (order == null) continue;
                string status = order.cancelled ? "CANCELLED" :
                    order.receivedQuantity + 0.0001f >= order.orderedQuantity ? "RECEIVED" :
                    order.receivedQuantity > 0f ? "PARTIAL" : "AWAITING DELIVERY";
                if (!order.cancelled && order.receivedQuantity + 0.0001f < order.orderedQuantity) activeOrders++;
                orders.Append(order.orderId).Append(" | ").Append(order.productId)
                    .Append(" | ").Append(order.supplierName)
                    .Append(" | ").Append(status)
                    .Append(" | Received ").Append(order.receivedQuantity.ToString("0.###"))
                    .Append('/').Append(order.orderedQuantity.ToString("0.###"))
                    .Append(" | Expected day ").Append(order.expectedDeliveryBusinessDay)
                    .Append(" | Paid ").Append(order.totalCostFundUnits.ToString("N0")).Append(" SDG")
                    .AppendLine();
            }

            var ledger = new StringBuilder();
            int start = Mathf.Max(0, businessSystem.Ledger.Count - 12);
            for (int i = businessSystem.Ledger.Count - 1; i >= start; i--)
            {
                CompanyLedgerEntry entry = businessSystem.Ledger[i];
                if (entry == null) continue;
                ledger.Append("#").Append(entry.entryId).Append(" Day ").Append(entry.businessDay)
                    .Append(" | ").Append(entry.category).Append(" | ").Append(entry.description)
                    .Append(" | ").Append(entry.amountFundUnits.ToString("N0")).Append(" SDG")
                    .Append(Mathf.Abs(entry.quantityDelta) > 0.000001f
                        ? " | Qty " + entry.quantityDelta.ToString("+0.###;-0.###") : string.Empty)
                    .AppendLine();
            }

            SetText(companySummaryText,
                "Business day: " + businessSystem.BusinessDay +
                "\nCompany funds: " + careerSave.CompanyFunds.ToString("N0") + " SDG" +
                "\nActive employees: " + employed +
                "\nDaily payroll: " + dailyPayroll.ToString("N0") + " SDG" +
                "\nUnpaid wage liabilities: " + arrears.ToString("N0") + " SDG" +
                "\nInventory reorder alerts: " + reorderAlerts +
                "\nOpen supplier orders: " + activeOrders);
            SetText(employeeListText, employees.Length == 0 ? "No employees have been hired." : employees.ToString());
            SetText(inventoryListText, inventory.Length == 0 ? "No company inventory has been registered." : inventory.ToString());
            SetText(recentLedgerText, ledger.Length == 0 ? "No accounting entries yet." : ledger.ToString());
            SetText(purchaseOrdersText, orders.Length == 0 ? "No supplier purchase orders." : orders.ToString());
        }

        public void HireEmployee()
        {
            if (!TryGetBusinessSystem(out CompanyBusinessSystem business)) return;
            string id = Read(employeeIdInput), name = Read(employeeNameInput);
            if (!long.TryParse(Read(dailyWageInput), NumberStyles.Integer, CultureInfo.InvariantCulture, out long wage) || wage < 0L)
            { SetText(feedbackText, "Enter a valid non-negative daily wage in SDG."); return; }
            int roleIndex = employeeRoleDropdown == null ? 0 : employeeRoleDropdown.value;
            if (!Enum.IsDefined(typeof(CompanyEmployeeRole), roleIndex))
            { SetText(feedbackText, "Choose a valid employee role."); return; }
            if (business.TryAddEmployee(id, name, (CompanyEmployeeRole)roleIndex, wage, out string error))
                SetText(feedbackText, "Employee added. Daily wage: " + wage.ToString("N0") + " SDG.");
            else SetText(feedbackText, error);
            Refresh();
        }

        public void ActivateEmployee() => SetEmployeeEmployment(true);

        public void DeactivateEmployee() => SetEmployeeEmployment(false);

        private void SetEmployeeEmployment(bool employed)
        {
            if (!TryGetBusinessSystem(out CompanyBusinessSystem business)) return;
            string employeeId = Read(employmentEmployeeIdInput);
            if (string.IsNullOrWhiteSpace(employeeId))
            {
                SetText(feedbackText, "Enter the employee ID to change employment status.");
                return;
            }

            if (business.TrySetEmployeeEmployed(employeeId, employed, out string error))
                SetText(feedbackText, employed
                    ? "Employee reactivated; daily payroll will resume."
                    : "Employee deactivated; daily payroll will stop.");
            else
                SetText(feedbackText, error);
            Refresh();
        }

        public void RegisterInventoryItem()
        {
            if (!TryGetBusinessSystem(out CompanyBusinessSystem business)) return;
            if (!TryFloat(openingQuantityInput, out float opening) ||
                !TryFloat(reorderPointInput, out float reorder) ||
                !TryFloat(targetQuantityInput, out float target) ||
                !TryFloat(averageDailyUsageInput, out float usage) ||
                !int.TryParse(Read(supplierLeadDaysInput), NumberStyles.Integer, CultureInfo.InvariantCulture, out int lead) ||
                !TryFloat(supplierReliabilityInput, out float reliability))
            { SetText(feedbackText, "Enter valid inventory quantities, lead time and supplier reliability (0 to 1)."); return; }
            if (business.TryRegisterInventoryItem(Read(inventoryProductIdInput), Read(inventoryNameInput),
                Read(supplierNameInput), opening, reorder, target, usage, lead, reliability, out string error))
                SetText(feedbackText, "Inventory item registered.");
            else SetText(feedbackText, error);
            Refresh();
        }

        public void AssignInventoryMarketQuote()
        {
            if (!TryGetBusinessSystem(out CompanyBusinessSystem business)) return;
            if (business.TrySetInventoryMarketProductId(Read(inventoryProductIdInput),
                Read(marketProductIdInput), out string error))
                SetText(feedbackText, "Verified market quote ID assigned to inventory item.");
            else SetText(feedbackText, error);
            Refresh();
        }

        public void PurchaseInventory()
        {
            if (!TryGetBusinessSystem(out CompanyBusinessSystem business)) return;
            if (!TryFloat(purchaseQuantityInput, out float quantity) || quantity <= 0f)
            { SetText(feedbackText, "Enter a positive purchase quantity."); return; }
            if (business.TryPurchaseInventory(Read(purchaseProductIdInput), Read(purchaseMarketQuoteIdInput),
                quantity, Read(supplierNameInput), Read(procurementEmployeeIdInput),
                out long totalCost, out string error))
                SetText(feedbackText, "Inventory purchased for " + totalCost.ToString("N0") + " SDG.");
            else SetText(feedbackText, error);
            Refresh();
        }

        public void PlaceInventoryOrder()
        {
            if (!TryGetBusinessSystem(out CompanyBusinessSystem business)) return;
            if (!TryFloat(purchaseQuantityInput, out float quantity) || quantity <= 0f)
            { SetText(feedbackText, "Enter a positive purchase-order quantity."); return; }
            if (business.TryPlaceInventoryOrder(Read(purchaseProductIdInput), Read(supplierNameInput),
                Read(procurementEmployeeIdInput), quantity, out string orderId, out long totalCost, out string error))
                SetText(feedbackText, "Order " + orderId + " placed. " + totalCost.ToString("N0") + " SDG paid; delivery is pending.");
            else SetText(feedbackText, error);
            Refresh();
        }

        public void ReceiveInventoryOrder()
        {
            if (!TryGetBusinessSystem(out CompanyBusinessSystem business)) return;
            if (!TryFloat(deliveryQuantityInput, out float quantity) || quantity <= 0f)
            { SetText(feedbackText, "Enter a positive received quantity."); return; }
            if (business.TryReceiveInventoryOrder(Read(orderIdInput), Read(deliveryReferenceInput), quantity, out string error))
                SetText(feedbackText, "Supplier delivery received and added to company stock.");
            else SetText(feedbackText, error);
            Refresh();
        }

        public void CancelInventoryOrder()
        {
            if (!TryGetBusinessSystem(out CompanyBusinessSystem business)) return;
            if (business.TryCancelInventoryOrder(Read(orderIdInput), out long refund, out string error))
                SetText(feedbackText, "Order cancelled and " + refund.ToString("N0") + " SDG refunded.");
            else SetText(feedbackText, error);
            Refresh();
        }

        private bool TryGetBusinessSystem(out CompanyBusinessSystem business)
        {
            business = businessSystem == null ? CompanyBusinessSystem.Instance : businessSystem;
            if (business == null || !business.IsInitialized)
            {
                SetText(feedbackText, "Company accounting is not initialized.");
                return false;
            }
            return true;
        }

        private static string Read(InputField field) => field == null ? string.Empty : field.text.Trim();
        private static bool TryFloat(InputField field, out float value) =>
            float.TryParse(Read(field), NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
            !float.IsNaN(value) && !float.IsInfinity(value);

        public void ReconcileBooks()
        {
            if (businessSystem == null) businessSystem = CompanyBusinessSystem.Instance;
            string employeeId = accountantEmployeeIdInput == null ? string.Empty : accountantEmployeeIdInput.text;
            if (businessSystem == null)
            {
                SetText(feedbackText, "Company accounting service is unavailable.");
                return;
            }
            if (businessSystem.TryReconcileBooks(employeeId, out string error))
                SetText(feedbackText, "Books reconciled. Accountant experience updated.");
            else
                SetText(feedbackText, error);
            Refresh();
        }

        private static long SafeAdd(long current, long value)
        {
            if (value > 0L && current > long.MaxValue - value) return long.MaxValue;
            return current + value;
        }

        private static void SetText(Text target, string value)
        {
            if (target != null) PlayerTextLocalization.Set(target, value);
        }
    }
}
