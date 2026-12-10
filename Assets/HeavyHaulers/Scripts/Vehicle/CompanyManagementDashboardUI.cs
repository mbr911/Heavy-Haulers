using System.Text;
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
        [SerializeField] private Text feedbackText;
        [Header("Optional controls")]
        [SerializeField] private Button refreshButton;
        [SerializeField] private Button reconcileBooksButton;
        [SerializeField] private InputField accountantEmployeeIdInput;
        [SerializeField] private CompanyBusinessSystem businessSystem;
        [SerializeField] private CompanySaveSystem careerSave;

        private void Awake()
        {
            if (businessSystem == null) businessSystem = CompanyBusinessSystem.Instance;
            if (careerSave == null) careerSave = FindObjectOfType<CompanySaveSystem>();
            if (refreshButton != null) refreshButton.onClick.AddListener(Refresh);
            if (reconcileBooksButton != null) reconcileBooksButton.onClick.AddListener(ReconcileBooks);
        }

        private bool hasRefreshedReadyState;

        private void OnEnable() { hasRefreshedReadyState = false; Refresh(); }
        private void Start() { Refresh(); }
        private void LateUpdate()
        {
            if (hasRefreshedReadyState) return;
            if (businessSystem == null) businessSystem = CompanyBusinessSystem.Instance;
            if (careerSave == null) careerSave = FindObjectOfType<CompanySaveSystem>();
            if (businessSystem != null && businessSystem.IsInitialized && careerSave != null && careerSave.IsInitialized)
                Refresh();
        }

        private void OnDestroy()
        {
            if (refreshButton != null) refreshButton.onClick.RemoveListener(Refresh);
            if (reconcileBooksButton != null) reconcileBooksButton.onClick.RemoveListener(ReconcileBooks);
        }

        public void Refresh()
        {
            if (businessSystem == null) businessSystem = CompanyBusinessSystem.Instance;
            if (careerSave == null) careerSave = FindObjectOfType<CompanySaveSystem>();
            if (businessSystem == null || !businessSystem.IsInitialized ||
                careerSave == null || !careerSave.IsInitialized)
            {
                hasRefreshedReadyState = false;
                SetText(companySummaryText, "Company accounts are waiting for an initialized career save.");
                SetText(employeeListText, string.Empty);
                SetText(inventoryListText, string.Empty);
                SetText(recentLedgerText, string.Empty);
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
                "\nInventory reorder alerts: " + reorderAlerts);
            SetText(employeeListText, employees.Length == 0 ? "No employees have been hired." : employees.ToString());
            SetText(inventoryListText, inventory.Length == 0 ? "No company inventory has been registered." : inventory.ToString());
            SetText(recentLedgerText, ledger.Length == 0 ? "No accounting entries yet." : ledger.ToString());
        }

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
            if (target != null) target.text = value ?? string.Empty;
        }
    }
}
