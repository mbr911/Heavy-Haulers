using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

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
        [SerializeField] private Button[] categoryButtons = new Button[4];
        [SerializeField] private Button closeButton;
        [SerializeField] private Transform partRowsRoot;
        [SerializeField] private Button partButtonPrefab;
        [SerializeField] private Text statusText;
        [SerializeField] private Text[] localizedTexts;
        [SerializeField] private string[] localizationKeys;

        private UnityAction[] categoryHandlers;

        private static readonly string[] CategorySlots =
        {
            "engine-assembly",
            "gearbox-assembly",
            "rear-axle-assembly",
            "final-drive-ratio"
        };

        private TruckWorkshopSystem workshop;

        private void OnEnable()
        {
            PlayerTextLocalization.LanguageChanged += RefreshLocalizedText;
            RefreshLocalizedText();
            if (closeButton != null)
                closeButton.onClick.AddListener(CloseScreen);
            categoryHandlers = new UnityAction[categoryButtons.Length];
            for (int i = 0; i < categoryButtons.Length; i++)
            {
                int categoryIndex = i;
                categoryHandlers[i] = () => SelectCategory(categoryIndex);
                if (categoryButtons[i] != null)
                    categoryButtons[i].onClick.AddListener(categoryHandlers[i]);
            }
            BindWorkshop();
            SelectCategory(0);
            RefreshStatus();
        }

        private void OnDisable()
        {
            PlayerTextLocalization.LanguageChanged -= RefreshLocalizedText;
            if (closeButton != null)
                closeButton.onClick.RemoveListener(CloseScreen);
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
                if (systems[i] != null && systems[i].WorkshopSessionOpen)
                {
                    workshop = systems[i];
                    break;
                }
            }
            if (workshop == null && systems.Length > 0)
                workshop = systems[0];

            if (workshop == null)
            {
                PlayerTextLocalization.Set(statusText, "workshop.screen.no_vehicle");
                return;
            }

            if (comparisonPanel != null)
                comparisonPanel.Configure(workshop, partList);
            if (partList != null)
                partList.Configure(workshop, comparisonPanel,
                    partRowsRoot, partButtonPrefab);
        }

        private void SelectCategory(int index)
        {
            if (index < 0 || index >= CategorySlots.Length)
                return;

            if (partList != null)
                partList.SetCategorySlotFilter(CategorySlots[index]);

            for (int i = 0; i < categoryButtons.Length; i++)
            {
                if (categoryButtons[i] == null)
                    continue;
                Image image = categoryButtons[i].GetComponent<Image>();
                if (image != null)
                    image.color = i == index
                        ? new Color(0.82f, 0.55f, 0.12f, 1f)
                        : new Color(0.17f, 0.16f, 0.14f, 1f);
            }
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
