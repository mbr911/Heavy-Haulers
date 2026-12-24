using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using HeavyHaulers.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Binds the generated workshop screen to the existing truck workshop systems.
    /// The screen never opens a workshop session itself; the physical workshop trigger remains authoritative.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorkshopScreenController : MonoBehaviour
    {
        [SerializeField] private TruckWorkshopPartListUI partList;
        [SerializeField] private TruckWorkshopComparisonPanel comparisonPanel;
        [SerializeField] private Button[] categoryButtons = new Button[8];
        [SerializeField] private Button closeButton;
        [SerializeField] private Button restoreDefaultButton;
        [SerializeField] private Transform partRowsRoot;
        [SerializeField] private Button partButtonPrefab;
        [SerializeField] private Text statusText;
        [SerializeField] private Text partsListTitle;
        [SerializeField] private Text[] localizedTexts;
        [SerializeField] private string[] localizationKeys;

        private UnityAction[] categoryHandlers;
        private int selectedCategoryIndex;

        private static readonly string[] CategorySlots =
        {
            "engine-assembly",
            "gearbox-assembly",
            "rear-axle-assembly",
            "final-drive-ratio",
            "suspension-springs",
            "service-brakes",
            "fuel-tank",
            "dump-body"
        };

        private static readonly string[] CategoryTitleKeys =
        {
            "workshop.screen.category.engine",
            "workshop.screen.category.gearbox",
            "workshop.screen.category.axle",
            "workshop.screen.category.final_drive",
            "workshop.screen.category.suspension",
            "workshop.screen.category.brakes",
            "workshop.screen.category.fuel",
            "workshop.screen.category.body"
        };

        private TruckWorkshopSystem workshop;

        private void OnEnable()
        {
            UiFontLibrary.Apply(transform);
            PlayerTextLocalization.LanguageChanged += RefreshLocalizedText;
            RefreshLocalizedText();
            if (closeButton != null)
                closeButton.onClick.AddListener(CloseScreen);
            if (restoreDefaultButton != null)
                restoreDefaultButton.onClick.AddListener(RestoreDefault);
            categoryHandlers = new UnityAction[categoryButtons.Length];
            for (int i = 0; i < categoryButtons.Length; i++)
            {
                int categoryIndex = i;
                categoryHandlers[i] = () => SelectCategory(categoryIndex);
                if (categoryButtons[i] != null)
                    categoryButtons[i].onClick.AddListener(categoryHandlers[i]);
            }
            BindWorkshop();
            SelectInitialCategory();
            RefreshStatus();
            RefreshRestoreButton();
        }

        private void Update()
        {
            RefreshRestoreButton();
        }

        private void OnDisable()
        {
            PlayerTextLocalization.LanguageChanged -= RefreshLocalizedText;
            if (closeButton != null)
                closeButton.onClick.RemoveListener(CloseScreen);
            if (restoreDefaultButton != null)
                restoreDefaultButton.onClick.RemoveListener(RestoreDefault);
            for (int i = 0; i < categoryButtons.Length; i++)
            {
                if (categoryButtons[i] != null && categoryHandlers != null && i < categoryHandlers.Length)
                    categoryButtons[i].onClick.RemoveListener(categoryHandlers[i]);
            }
        }

        private void BindWorkshop()
        {
            TruckWorkshopSystem[] systems = FindObjectsByType<TruckWorkshopSystem>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            workshop = null;
            for (int i = 0; i < systems.Length; i++)
            {
                if (systems[i] != null)
                {
                    workshop = systems[i];
                    break;
                }
            }
            if (workshop == null)
            {
                PlayerTextLocalization.Set(statusText, "workshop.screen.not_in_workshop");
                return;
            }

            if (comparisonPanel != null)
                comparisonPanel.Configure(workshop, partList);
            if (partList != null)
                partList.Configure(workshop, comparisonPanel,
                    partRowsRoot, partButtonPrefab);
        }

        private void SelectInitialCategory()
        {
            for (int i = 0; i < CategorySlots.Length; i++)
            {
                if (partList != null && partList.HasPartsForSlot(CategorySlots[i]))
                {
                    SelectCategory(i);
                    return;
                }
            }
            SelectCategory(0);
        }

        private void SelectCategory(int index)
        {
            if (index < 0 || index >= CategorySlots.Length)
                return;

            selectedCategoryIndex = index;
            if (partsListTitle != null)
                PlayerTextLocalization.Set(partsListTitle, CategoryTitleKeys[index]);
            if (partList != null)
                partList.SetCategorySlotFilter(CategorySlots[index]);

            for (int i = 0; i < categoryButtons.Length; i++)
            {
                if (categoryButtons[i] == null)
                    continue;
                WorkshopCategoryButtonStyle style =
                    categoryButtons[i].GetComponent<WorkshopCategoryButtonStyle>();
                if (style != null)
                {
                    style.SetSelected(i == index);
                    continue;
                }
                Image image = categoryButtons[i].GetComponent<Image>();
                if (image != null)
                    image.color = i == index
                        ? new Color(0.82f, 0.55f, 0.12f, 1f)
                        : new Color(0.17f, 0.16f, 0.14f, 1f);
            }
            RefreshRestoreButton();
        }

        private void RefreshRestoreButton()
        {
            if (restoreDefaultButton == null)
                return;
            restoreDefaultButton.interactable = workshop != null &&
                workshop.WorkshopSessionOpen && HasNonDefaultSelection();
        }

        private bool HasNonDefaultSelection()
        {
            string selectedId = GetSelectedConfigurationId();
            if (string.IsNullOrWhiteSpace(selectedId) || workshop == null)
                return false;
            foreach (string installedId in workshop.InstalledPartIds)
                if (string.Equals(installedId, selectedId, System.StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        private string GetSelectedConfigurationId()
        {
            if (workshop == null)
                return string.Empty;
            switch (selectedCategoryIndex)
            {
                case 0: return workshop.GetSelectedDafEngineOptionId();
                case 1: return workshop.GetSelectedGearboxOptionId();
                case 2: return workshop.GetSelectedDafAxleOptionId();
                case 3: return workshop.GetSelectedDafFinalDriveOptionId();
                default: return string.Empty;
            }
        }

        private void RestoreDefault()
        {
            if (workshop == null || !workshop.WorkshopSessionOpen)
            {
                PlayerTextLocalization.Set(statusText, "workshop.screen.restore_requires_session");
                RefreshRestoreButton();
                return;
            }

            string selectedId = GetSelectedConfigurationId();
            if (string.IsNullOrWhiteSpace(selectedId) || !HasNonDefaultSelection())
            {
                PlayerTextLocalization.Set(statusText, "workshop.screen.default_already_selected");
                RefreshRestoreButton();
                return;
            }

            if (workshop.TryRemovePart(selectedId, out string error))
            {
                if (partList != null)
                    partList.Refresh();
                if (comparisonPanel != null)
                    comparisonPanel.ClearPreview();
                PlayerTextLocalization.Set(statusText, "workshop.screen.default_restored");
            }
            else
            {
                PlayerTextLocalization.Set(statusText, error);
            }
            RefreshRestoreButton();
        }

        private void RefreshLocalizedText()
        {
            if (localizedTexts != null && localizationKeys != null)
            {
                int count = Mathf.Min(localizedTexts.Length, localizationKeys.Length);
                for (int i = 0; i < count; i++)
                    if (localizedTexts[i] != null)
                        PlayerTextLocalization.Set(localizedTexts[i], localizationKeys[i]);
            }
            if (partsListTitle != null && selectedCategoryIndex >= 0 &&
                selectedCategoryIndex < CategoryTitleKeys.Length)
                PlayerTextLocalization.Set(partsListTitle, CategoryTitleKeys[selectedCategoryIndex]);
            RefreshStatus();
        }

        private void RefreshStatus()
        {
            if (workshop == null)
                return;
            PlayerTextLocalization.Set(statusText, workshop.WorkshopSessionOpen
                ? "workshop.screen.ready"
                : "workshop.screen.not_in_workshop");
        }

        private void CloseScreen()
        {
            if (workshop != null && workshop.WorkshopSessionOpen)
                workshop.EndWorkshopSession();
            gameObject.SetActive(false);
        }
    }

}
