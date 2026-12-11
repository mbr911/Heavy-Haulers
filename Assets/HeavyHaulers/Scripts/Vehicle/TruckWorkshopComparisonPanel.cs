using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Presents part gains and trade-offs and confirms installation/removal from the workshop.
    /// Hook the row prefab and buttons into the garage UI prefab.
    /// </summary>
    public sealed class TruckWorkshopComparisonPanel : MonoBehaviour
    {
        [SerializeField] private TruckWorkshopSystem workshop;
        [SerializeField] private TruckWorkshopPartListUI partList;
        [SerializeField] private Transform rowsRoot;
        [SerializeField] private TruckWorkshopMetricRowUI metricRowPrefab;
        [SerializeField] private Text partTitle;
        [SerializeField] private Text partDetails;
        [SerializeField] private Text statusText;
        [SerializeField] private Button installButton;
        [SerializeField] private Button removeButton;

        private string pendingPartId;
        private bool pendingRemoval;
        private bool pendingConfigurationOnly;
        private string pendingConfigurationEffectSummary;

        public void Configure(TruckWorkshopSystem system, TruckWorkshopPartListUI list)
        {
            workshop = system;
            partList = list;
        }

        private void Awake()
        {
            if (installButton != null) installButton.onClick.AddListener(ConfirmPendingChange);
            if (removeButton != null) removeButton.onClick.AddListener(ConfirmPendingChange);
            SetButtons(false, false);
        }

        private void OnDestroy()
        {
            if (installButton != null) installButton.onClick.RemoveListener(ConfirmPendingChange);
            if (removeButton != null) removeButton.onClick.RemoveListener(ConfirmPendingChange);
        }

        public bool ShowInstallPreview(string partId)
        {
            if (workshop == null) return ShowError("Workshop system is not assigned.");
            TruckWorkshopPreview preview = workshop.GetInstallPreview(partId);
            if (!preview.IsValid) return ShowError(preview.Error);
            pendingPartId = partId;
            pendingRemoval = false;
            pendingConfigurationOnly = preview.IsConfigurationOnly;
            pendingConfigurationEffectSummary = preview.ConfigurationEffectSummary;
            Render(preview);
            SetButtons(true, false);
            return true;
        }

        public void ClearPreview()
        {
            pendingPartId = null;
            if (partTitle != null)
                PlayerTextLocalization.Set(partTitle, "workshop.screen.select_part");
            if (partDetails != null)
                PlayerTextLocalization.Set(partDetails, "workshop.screen.select_part_hint");
            SetButtons(false, false);
        }

        public bool ShowRemovalPreview(string partId)
        {
            if (workshop == null) return ShowError("Workshop system is not assigned.");
            TruckWorkshopPreview preview = workshop.GetRemovalPreview(partId);
            if (!preview.IsValid) return ShowError(preview.Error);
            pendingPartId = partId;
            pendingRemoval = true;
            pendingConfigurationOnly = preview.IsConfigurationOnly;
            pendingConfigurationEffectSummary = preview.ConfigurationEffectSummary;
            Render(preview);
            SetButtons(false, true);
            return true;
        }

        private void Render(TruckWorkshopPreview preview)
        {
            if (partTitle != null)
            {
                if (pendingRemoval)
                    PlayerTextLocalization.Set(partTitle, "workshop.title.remove", preview.PartName);
                else if (preview.ReplacesInstalledPart)
                    PlayerTextLocalization.Set(partTitle, "workshop.title.replace",
                        preview.PartName, preview.ReplacedPartName);
                else
                    PlayerTextLocalization.Set(partTitle, "workshop.title.install", preview.PartName);
            }

            if (partDetails != null)
            {
                string prototypeLabel = preview.IsPrototypePart
                    ? "PROTOTYPE FITMENT - verify exact truck compatibility"
                    : preview.IsConfigurationOnly
                        ? "Factory-family configuration - exact chassis fitment may remain unconfirmed"
                        : "Verified fitment";
                string priceLabel = pendingRemoval
                    ? "Removal selected. No replacement purchase is charged."
                    : preview.IsConfigurationOnly
                        ? "Configuration selection. No physical part purchase is charged."
                        : preview.PriceRequiresQuote
                            ? "Price on request (supplier quote required)"
                            : $"Verified market price: {preview.PurchasePriceFundUnits:N0} SDG";
                string effectLabel = preview.IsConfigurationOnly
                    ? (string.IsNullOrWhiteSpace(preview.ConfigurationEffectSummary)
                        ? "Configuration selection is saved; no unlisted physical effects are assumed."
                        : preview.ConfigurationEffectSummary)
                    : "Vehicle physics modifiers are applied by the workshop system.";
                PlayerTextLocalization.Set(partDetails, "workshop.details",
                    preview.Description, prototypeLabel, preview.FitmentNote, priceLabel, effectLabel);
            }

            if (rowsRoot != null)
            {
                for (int i = rowsRoot.childCount - 1; i >= 0; i--)
                    Destroy(rowsRoot.GetChild(i).gameObject);
            }

            if (rowsRoot != null && metricRowPrefab != null && preview.Metrics != null)
            {
                foreach (TruckWorkshopMetricDelta metric in preview.Metrics)
                {
                    if (metric == null)
                        continue;
                    if (preview.IsConfigurationOnly && preview.PartId != null &&
                        preview.PartId.StartsWith("daf-", System.StringComparison.Ordinal) &&
                        metric.metricId != "power" && metric.metricId != "torque" &&
                        (metric.metricId == null ||
                         !metric.metricId.StartsWith("daf_", System.StringComparison.Ordinal)))
                        continue;

                    TruckWorkshopMetricRowUI row = Instantiate(metricRowPrefab, rowsRoot);
                    row.Bind(metric);
                }
            }

            if (statusText != null)
                PlayerTextLocalization.Set(statusText, "Green = improvement   Red = downside   Grey = balanced trade-off or unchanged");
        }

        private static string BuildDafMetricSummary(TruckWorkshopPreview preview)
        {
            if (preview == null || preview.Metrics == null) return string.Empty;
            StringBuilder summary = new StringBuilder("BEFORE / AFTER");
            foreach (TruckWorkshopMetricDelta metric in preview.Metrics)
            {
                if (metric == null) continue;
                bool relevant = metric.metricId == "power" || metric.metricId == "torque" ||
                    metric.metricId.StartsWith("daf_", System.StringComparison.Ordinal);
                if (!relevant) continue;
                summary.AppendLine();
                summary.Append(metric.label);
                summary.Append(": ");
                summary.Append(metric.before.ToString("0.##"));
                summary.Append(" -> ");
                summary.Append(metric.after.ToString("0.##"));
                if (!string.IsNullOrWhiteSpace(metric.unit))
                {
                    summary.Append(' ');
                    summary.Append(metric.unit);
                }
            }
            return summary.Length <= "BEFORE / AFTER".Length ? string.Empty : summary.ToString();
        }

        private void ConfirmPendingChange()
        {
            if (workshop == null || string.IsNullOrWhiteSpace(pendingPartId)) return;
            string error;
            bool success = pendingRemoval
                ? workshop.TryRemovePart(pendingPartId, out error)
                : workshop.TryInstallPart(pendingPartId, out error);

            if (statusText != null)
                PlayerTextLocalization.Set(statusText, success
                    ? (pendingConfigurationOnly
                        ? (pendingRemoval
                            ? "Configuration removed. " + (pendingConfigurationEffectSummary ?? string.Empty)
                            : "Configuration saved. " + (pendingConfigurationEffectSummary ?? string.Empty))
                        : (pendingRemoval ? "Part removed. Truck physics updated." : "Part installed. Truck physics updated."))
                    : error);

            if (success)
            {
                pendingPartId = null;
                SetButtons(false, false);
                if (partList != null) partList.Refresh();
            }
        }

        private bool ShowError(string message)
        {
            pendingPartId = null;
            if (statusText != null) PlayerTextLocalization.Set(statusText, message);
            SetButtons(false, false);
            return false;
        }

        private void SetButtons(bool canInstall, bool canRemove)
        {
            if (installButton != null) installButton.interactable = canInstall;
            if (removeButton != null) removeButton.interactable = canRemove;
        }
    }
}