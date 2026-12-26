using UnityEngine;
using UnityEngine.UI;
using HeavyHaulers.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Builds the selectable component list for a garage workshop screen.
    /// The assigned button prefab must contain a Unity UI Text child.
    /// </summary>
    public sealed class TruckWorkshopPartListUI : MonoBehaviour
    {
        [SerializeField] private TruckWorkshopSystem workshop;
        [SerializeField] private TruckWorkshopComparisonPanel comparisonPanel;
        [SerializeField] private Transform contentRoot;
        [SerializeField] private Button partButtonPrefab;

        private string categorySlotFilter;

        public void Configure(TruckWorkshopSystem system, TruckWorkshopComparisonPanel panel,
            Transform root, Button buttonPrefab)
        {
            workshop = system;
            comparisonPanel = panel;
            contentRoot = root;
            partButtonPrefab = buttonPrefab;
            Refresh();
        }

        public void SetCategorySlotFilter(string slotId)
        {
            categorySlotFilter = slotId;
            Refresh();
        }

        /// <summary>
        /// Reports whether the truck catalogue contains any row for this slot, so the screen can
        /// open on a category that actually has parts. Rows are not instantiated.
        /// </summary>
        public bool HasPartsForSlot(string slotId)
        {
            if (workshop == null)
                return false;
            foreach (TruckWorkshopPart part in workshop.Catalogue)
            {
                if (part == null || string.IsNullOrWhiteSpace(part.partId))
                    continue;
                if (string.Equals(part.slotId, slotId, System.StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private void OnEnable()
        {
            Refresh();
        }

        public void Refresh()
        {
            if (workshop == null || comparisonPanel == null || contentRoot == null || partButtonPrefab == null)
                return;

            for (int i = contentRoot.childCount - 1; i >= 0; i--)
                Destroy(contentRoot.GetChild(i).gameObject);

            foreach (TruckWorkshopPart part in workshop.Catalogue)
            {
                if (part == null || string.IsNullOrWhiteSpace(part.partId)) continue;
                if (!string.IsNullOrWhiteSpace(categorySlotFilter) &&
                    !string.Equals(part.slotId, categorySlotFilter, System.StringComparison.OrdinalIgnoreCase))
                    continue;
                string partId = part.partId;
                bool installed = IsInstalled(partId);
                bool selectedConfiguration = part.configurationOnly &&
                    (string.Equals(workshop.GetSelectedGearboxOptionId(), partId, System.StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(workshop.GetSelectedDafEngineOptionId(), partId, System.StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(workshop.GetSelectedDafFinalDriveOptionId(), partId, System.StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(workshop.GetSelectedDafAxleOptionId(), partId, System.StringComparison.OrdinalIgnoreCase));
                TruckWorkshopPreview preview = installed
                    ? workshop.GetRemovalPreview(partId, false)
                    : workshop.GetInstallPreview(partId, false);

                Button button = Instantiate(partButtonPrefab, contentRoot);
                // Keep rows selectable so the comparison panel can show preview/errors; install remains gated by preview validity.
                button.interactable = !selectedConfiguration;
                bool selectedRow = comparisonPanel != null && string.Equals(comparisonPanel.SelectedPartId, partId, System.StringComparison.OrdinalIgnoreCase);
                WorkshopPartRowStyle rowStyle = button.GetComponent<WorkshopPartRowStyle>();
                if (rowStyle != null)
                {
                    string unknownValue = PlayerTextLocalization.Resolve("workshop.label.unknown");
                    string displayName = PlayerTextLocalization.Resolve(part.displayName);
                    string displayValue = string.IsNullOrWhiteSpace(part.description)
                        ? unknownValue
                        : PlayerTextLocalization.Resolve(part.description);
                    rowStyle.Bind(displayName, displayValue, installed || selectedConfiguration, selectedRow);
                }
                else
                {
                    Text label = button.GetComponentInChildren<Text>();
                    if (label != null)
                    {
                        string unknownValue = PlayerTextLocalization.Resolve("workshop.label.unknown");
                        string stateKey = selectedConfiguration
                            ? "SELECTED - current configuration"
                            : installed ? "workshop.row.installed_inspect" : "workshop.row.available";
                        string availability = preview.IsValid
                            ? string.Empty
                            : " " + PlayerTextLocalization.Resolve("workshop.row.unavailable");
                        string price = preview.IsValid && preview.PurchasePriceFundUnits > 0
                            ? PlayerTextLocalization.Resolve("workshop.label.price_sdg", preview.PurchasePriceFundUnits)
                            : unknownValue;
                        string displayName = PlayerTextLocalization.Resolve(part.displayName);
                        string displayValue = string.IsNullOrWhiteSpace(part.description)
                            ? unknownValue
                            : PlayerTextLocalization.Resolve(part.description);
                        PlayerTextLocalization.Set(label, "workshop.part.row",
                            displayName, displayValue, price,
                            PlayerTextLocalization.Resolve(stateKey), availability);
                    }
                }

                bool removeInstalledPart = installed;
                button.onClick.AddListener(() =>
                {
                    if (removeInstalledPart)
                        comparisonPanel.ShowRemovalPreview(partId);
                    else
                        comparisonPanel.ShowInstallPreview(partId);
                });
            }
        }

        private bool IsInstalled(string partId)
        {
            foreach (string installedId in workshop.InstalledPartIds)
                if (string.Equals(installedId, partId, System.StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }
    }
}