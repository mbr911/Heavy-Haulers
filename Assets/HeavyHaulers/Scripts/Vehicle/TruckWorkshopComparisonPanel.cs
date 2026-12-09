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
        [SerializeField] private Transform rowsRoot;
        [SerializeField] private TruckWorkshopMetricRowUI metricRowPrefab;
        [SerializeField] private Text partTitle;
        [SerializeField] private Text partDetails;
        [SerializeField] private Text statusText;
        [SerializeField] private Button installButton;
        [SerializeField] private Button removeButton;

        private string pendingPartId;
        private bool pendingRemoval;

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
            Render(preview);
            SetButtons(true, false);
            return true;
        }

        public bool ShowRemovalPreview(string partId)
        {
            if (workshop == null) return ShowError("Workshop system is not assigned.");
            TruckWorkshopPreview preview = workshop.GetRemovalPreview(partId);
            if (!preview.IsValid) return ShowError(preview.Error);
            pendingPartId = partId;
            pendingRemoval = true;
            Render(preview);
            SetButtons(false, true);
            return true;
        }

        private void Render(TruckWorkshopPreview preview)
        {
            if (partTitle != null)
            {
                string action = pendingRemoval ? "Remove: " : preview.ReplacesInstalledPart ? "Replace with: " : "Install: ";
                partTitle.text = action + preview.PartName;
                if (!pendingRemoval && preview.ReplacesInstalledPart)
                    partTitle.text += $"\nReplacing: {preview.ReplacedPartName}";
            }

            if (partDetails != null)
            {
                string prototypeLabel = preview.IsPrototypePart ? "PROTOTYPE FITMENT - verify exact truck compatibility" : "Verified fitment";
                partDetails.text = $"{preview.Description}\n{prototypeLabel}: {preview.FitmentNote}\nEstimated part cost: {preview.PurchaseCost:0} currency units (economy transaction not connected)";
            }

            if (rowsRoot != null)
            {
                for (int i = rowsRoot.childCount - 1; i >= 0; i--)
                    Destroy(rowsRoot.GetChild(i).gameObject);
            }

            float maxDelta = 0f;
            if (preview.Metrics != null)
                foreach (TruckWorkshopMetricDelta metric in preview.Metrics)
                    if (metric != null) maxDelta = Mathf.Max(maxDelta, Mathf.Abs(metric.delta));

            if (rowsRoot != null && metricRowPrefab != null && preview.Metrics != null)
            {
                foreach (TruckWorkshopMetricDelta metric in preview.Metrics)
                {
                    TruckWorkshopMetricRowUI row = Instantiate(metricRowPrefab, rowsRoot);
                    row.Bind(metric, maxDelta);
                }
            }

            if (statusText != null)
                statusText.text = "Green = improvement   Red = trade-off   Grey = unchanged";
        }

        private void ConfirmPendingChange()
        {
            if (workshop == null || string.IsNullOrWhiteSpace(pendingPartId)) return;
            string error;
            bool success = pendingRemoval
                ? workshop.TryRemovePart(pendingPartId, out error)
                : workshop.TryInstallPart(pendingPartId, out error);

            if (statusText != null)
                statusText.text = success
                    ? (pendingRemoval ? "Part removed. Truck physics updated." : "Part installed. Truck physics updated.")
                    : error;

            if (success)
            {
                pendingPartId = null;
                SetButtons(false, false);
            }
        }

        private bool ShowError(string message)
        {
            pendingPartId = null;
            if (statusText != null) statusText.text = message;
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