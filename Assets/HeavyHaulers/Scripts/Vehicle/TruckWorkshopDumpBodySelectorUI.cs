using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Binds verified truck dump-body configurations to a workshop dropdown and confirmation button.
    /// Assign the references on the workshop UI prefab.
    /// </summary>
    public sealed class TruckWorkshopDumpBodySelectorUI : MonoBehaviour
    {
        [SerializeField] private TruckWorkshopSystem workshop;
        [SerializeField] private Dropdown configurationDropdown;
        [SerializeField] private Button applyButton;
        [SerializeField] private Text statusText;

        private readonly List<TruckDumpBodyOption> options = new List<TruckDumpBodyOption>();

        private void Awake()
        {
            if (applyButton != null)
                applyButton.onClick.AddListener(ApplySelection);
            Refresh();
        }

        private void OnEnable()
        {
            Refresh();
        }

        private void OnDestroy()
        {
            if (applyButton != null)
                applyButton.onClick.RemoveListener(ApplySelection);
        }

        public void Refresh()
        {
            options.Clear();
            if (workshop == null || configurationDropdown == null)
            {
                SetStatus("Assign the truck workshop and dump-body dropdown.");
                SetInteractable(false);
                return;
            }

            IReadOnlyList<TruckDumpBodyOption> available = workshop.GetDumpBodyOptions();
            var labels = new List<string>();
            int selectedIndex = 0;
            for (int i = 0; i < available.Count; i++)
            {
                TruckDumpBodyOption option = available[i];
                options.Add(option);
                string body = option.BodyType == TruckDumpBodyType.Bucket ? "Bucket" : "Box";
                string tailgate = option.HasTailgate ? "with tailgate" : "without tailgate";
                string heating = option.ExhaustGasHeated ? "exhaust heated" : "not heated";
                labels.Add($"{body} · {option.CapacityCubicMetres:0.##} m³ · {tailgate} · {heating}");
                if (string.Equals(option.ConfigurationId, workshop.SelectedDumpBodyConfigurationId,
                    System.StringComparison.OrdinalIgnoreCase))
                    selectedIndex = i;
            }

            configurationDropdown.ClearOptions();
            configurationDropdown.AddOptions(labels);
            configurationDropdown.value = selectedIndex;
            configurationDropdown.RefreshShownValue();
            SetInteractable(options.Count > 0);
            if (options.Count == 0)
                SetStatus("No verified dump-body configurations are listed for this truck.");
            else
                SetStatus("Select a verified body configuration. The truck must be empty, stopped and inside the workshop.");
        }

        private void ApplySelection()
        {
            if (workshop == null || configurationDropdown == null ||
                configurationDropdown.value < 0 || configurationDropdown.value >= options.Count)
                return;

            TruckDumpBodyOption option = options[configurationDropdown.value];
            if (workshop.TrySelectDumpBodyConfiguration(option.ConfigurationId, out string error))
            {
                SetStatus($"Applied {option.BodyType} body · {option.CapacityCubicMetres:0.##} m³.");
                Refresh();
            }
            else
            {
                SetStatus(error);
            }
        }

        private void SetInteractable(bool interactable)
        {
            if (configurationDropdown != null)
                configurationDropdown.interactable = interactable;
            if (applyButton != null)
                applyButton.interactable = interactable;
        }

        private void SetStatus(string message)
        {
            if (statusText != null)
                statusText.text = PlayerTextLocalization.Resolve(message);
        }
    }
}