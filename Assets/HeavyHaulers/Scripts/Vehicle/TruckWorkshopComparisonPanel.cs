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

        public string SelectedPartId => pendingPartId;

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
            if (workshop == null) return ShowError("workshop.screen.no_vehicle");
            TruckWorkshopPreview preview = workshop.GetInstallPreview(partId);
            if (!preview.IsValid)
            {
                Render(preview);
                return ShowError(preview.Error);
            }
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
            if (partList != null) partList.Refresh();
            if (partTitle != null)
                PlayerTextLocalization.Set(partTitle, "workshop.screen.select_part");
            if (partDetails != null)
                PlayerTextLocalization.Set(partDetails, "workshop.screen.select_part_hint");
            SetButtons(false, false);
        }

        public bool ShowRemovalPreview(string partId)
        {
            if (workshop == null) return ShowError("workshop.screen.no_vehicle");
            TruckWorkshopPreview preview = workshop.GetRemovalPreview(partId);
            if (!preview.IsValid)
            {
                Render(preview);
                return ShowError(preview.Error);
            }
            pendingPartId = partId;
            pendingRemoval = true;
            pendingConfigurationOnly = preview.IsConfigurationOnly;
            pendingConfigurationEffectSummary = preview.ConfigurationEffectSummary;
            Render(preview);
            SetButtons(false, true);
            if (partList != null) partList.Refresh();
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
                string unknownValue = PlayerTextLocalization.Resolve("workshop.label.unknown");
                string prototypeKey = preview.IsPrototypePart
                    ? "workshop.detail.prototype"
                    : preview.IsConfigurationOnly
                        ? "workshop.detail.factory"
                        : "workshop.detail.verified";
                string priceLabel;
                if (pendingRemoval)
                    priceLabel = PlayerTextLocalization.Resolve("workshop.detail.removal");
                else if (!preview.IsValid || preview.PurchasePriceFundUnits <= 0L)
                    priceLabel = unknownValue;
                else if (preview.IsConfigurationOnly)
                    priceLabel = PlayerTextLocalization.Resolve("workshop.detail.configuration");
                else if (preview.PriceRequiresQuote)
                    priceLabel = PlayerTextLocalization.Resolve("workshop.detail.quote");
                else
                    priceLabel = PlayerTextLocalization.Resolve("workshop.detail.market", preview.PurchasePriceFundUnits);
                string prototypeLabel = preview.IsValid
                    ? PlayerTextLocalization.Resolve(prototypeKey)
                    : unknownValue;
                TruckWorkshopPart selectedPart = FindCataloguePart(preview.PartId);
                string descriptionValue = BuildSelectedEntrySpecs(selectedPart, preview, unknownValue, priceLabel);
                string localizedPartName = string.IsNullOrWhiteSpace(preview.PartName)
                    ? unknownValue
                    : PlayerTextLocalization.Resolve(preview.PartName);
                PlayerTextLocalization.Set(partDetails, "workshop.details",
                    localizedPartName, descriptionValue, prototypeLabel, priceLabel);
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
                PlayerTextLocalization.Set(statusText, "workshop.label.improvement_legend");
        }

        private string BuildSelectedEntrySpecs(TruckWorkshopPart part, TruckWorkshopPreview preview, string unknownValue, string priceLabel)
        {
            string displacement = unknownValue;
            string power = unknownValue;
            string torque = unknownValue;
            string ratio = unknownValue;
            bool hasSpecField = false;

            string rawValue = part == null ? string.Empty : (part.description ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(rawValue))
            {
                string[] segments = rawValue.Split('|');
                if (segments.Length == 3)
                {
                    power = NormalizeSpecValue(segments[0], unknownValue);
                    torque = NormalizeSpecValue(segments[1], unknownValue);
                    displacement = NormalizeSpecValue(segments[2], unknownValue);
                    hasSpecField = hasSpecField || !IsUnknown(power, unknownValue) || !IsUnknown(torque, unknownValue) || !IsUnknown(displacement, unknownValue);
                }
                else
                {
                    string resolved = PlayerTextLocalization.Resolve(rawValue).Trim();
                    if (!string.IsNullOrWhiteSpace(resolved) && !IsUnknown(resolved, unknownValue))
                    {
                        ratio = resolved;
                        hasSpecField = true;
                    }
                }
            }

            string derivedRatio = DeriveRatio(part, preview);
            if (!string.IsNullOrWhiteSpace(derivedRatio))
            {
                ratio = derivedRatio;
                hasSpecField = true;
            }

            bool hasPrice = !IsUnknown(priceLabel, unknownValue);
            if (!hasSpecField && !hasPrice)
                return PlayerTextLocalization.Resolve("workshop.production.note");

            return PlayerTextLocalization.Resolve("workshop.spec.entry_summary",
                IsolateNumeric(displacement),
                IsolateNumeric(power),
                IsolateNumeric(torque),
                IsolateNumeric(ratio),
                IsolateNumeric(priceLabel));
        }

        private TruckWorkshopPart FindCataloguePart(string partId)
        {
            if (workshop == null || string.IsNullOrWhiteSpace(partId))
                return null;
            foreach (TruckWorkshopPart part in workshop.Catalogue)
            {
                if (part != null && string.Equals(part.partId, partId, System.StringComparison.OrdinalIgnoreCase))
                    return part;
            }
            return null;
        }

        private static string NormalizeSpecValue(string value, string unknownValue)
        {
            if (string.IsNullOrWhiteSpace(value))
                return unknownValue;
            string trimmed = value.Trim();
            return trimmed == "-" ? unknownValue : trimmed;
        }

        private static string DeriveRatio(TruckWorkshopPart part, TruckWorkshopPreview preview)
        {
            if (part != null && part.configuredFinalDriveRatio > 0f)
                return part.configuredFinalDriveRatio.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            if (preview == null || preview.PartId == null)
                return string.Empty;
            if (preview.PartId.IndexOf("ratio", System.StringComparison.OrdinalIgnoreCase) < 0 &&
                preview.PartId.IndexOf("final-drive", System.StringComparison.OrdinalIgnoreCase) < 0)
                return string.Empty;
            foreach (TruckWorkshopMetricDelta metric in preview.Metrics ?? System.Array.Empty<TruckWorkshopMetricDelta>())
            {
                if (metric == null || !string.Equals(metric.metricId, "final_drive", System.StringComparison.OrdinalIgnoreCase))
                    continue;
                if (Mathf.Abs(metric.after) > 0.001f)
                    return metric.after.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            }
            return string.Empty;
        }

        private static bool IsUnknown(string value, string unknownValue)
        {
            return string.IsNullOrWhiteSpace(value) || string.Equals(value.Trim(), unknownValue, System.StringComparison.Ordinal) || value.Trim() == "-";
        }

        private static string IsolateNumeric(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return value;
            string trimmed = value.Trim();
            if (trimmed == "-")
                return trimmed;
            // Wrap Latin/numeric/unit tokens in LRI..PDI to keep order stable in RTL labels.
            return System.Text.RegularExpressions.Regex.Replace(trimmed, @"[A-Za-z0-9][A-Za-z0-9\.,/\u00B7\u00D7%\- ]*[A-Za-z0-9%]|[0-9]+", m => "\u2066" + m.Value + "\u2069");
        }

        private static string FormatEngineSpecs(string value, string unknownValue)
        {
            if (string.IsNullOrWhiteSpace(value))
                return PlayerTextLocalization.Resolve("workshop.production.note");

            string[] parts = value.Split('|');
            if (parts.Length != 3)
                return value;

            string power = string.IsNullOrWhiteSpace(parts[0]) ? unknownValue : parts[0].Trim();
            string torque = string.IsNullOrWhiteSpace(parts[1]) ? unknownValue : parts[1].Trim();
            string displacement = string.IsNullOrWhiteSpace(parts[2]) ? unknownValue : parts[2].Trim();
            if (string.IsNullOrEmpty(power)) power = unknownValue;
            if (string.IsNullOrEmpty(torque)) torque = unknownValue;
            if (string.IsNullOrEmpty(displacement)) displacement = unknownValue;

            bool hasAnySpec = !IsUnknown(power, unknownValue) || !IsUnknown(torque, unknownValue) || !IsUnknown(displacement, unknownValue);
            if (!hasAnySpec)
                return PlayerTextLocalization.Resolve("workshop.production.note");

            return PlayerTextLocalization.Resolve("workshop.spec.engine_summary", displacement, power, torque);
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
                if (success)
                {
                    string successKey = pendingConfigurationOnly
                        ? (pendingRemoval ? "workshop.status.configuration_removed" : "workshop.status.configuration_saved")
                        : (pendingRemoval ? "workshop.status.removed" : "workshop.status.installed");
                    PlayerTextLocalization.Set(statusText, successKey);
                }
                else
                {
                    PlayerTextLocalization.Set(statusText, error);
                }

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