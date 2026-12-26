using UnityEngine;
using UnityEngine.UI;
using HeavyHaulers.Vehicle;

namespace HeavyHaulers.UI
{
    /// <summary>
    /// Reference style for one workshop option row: bold part name, muted description and
    /// the amber "Installed" tag. An installed or selected row keeps the dark fill and gains
    /// the .sel 2 px amber ring (1 px border plus a 1 px gap), exactly like the design book.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorkshopPartRowStyle : MonoBehaviour
    {
        [SerializeField] private Image borderImage;
        [SerializeField] private Image fillImage;
        [SerializeField] private Text nameText;
        [SerializeField] private Text detailText;
        [SerializeField] private GameObject installedTag;
        [SerializeField] private Text installedTagText;
        [SerializeField] private Color borderColor = new Color(0.357f, 0.318f, 0.267f, 1f);
        [SerializeField] private Color installedBorderColor = new Color(0.941f, 0.659f, 0.18f, 1f);
        [SerializeField] private Color selectedBorderColor = new Color(0.2039216f, 0.8196079f, 0.6901961f, 1f);
        [SerializeField] private Color selectedFillColor = new Color(0.1608f, 0.2471f, 0.2314f, 1f);

        public bool HasNameText => nameText != null;
        public bool HasDetailText => detailText != null;

        public void Bind(string partName, string description, bool installed)
        {
            Bind(partName, description, installed, false);
        }

        public void Bind(string partName, string description, bool installed, bool selected)
        {
            if (nameText != null)
                PlayerTextLocalization.SetDirect(nameText, partName);
            if (detailText != null)
                PlayerTextLocalization.SetDirect(detailText, description);
            if (installedTag != null)
                installedTag.SetActive(installed);
            if (installedTagText != null && installed)
                PlayerTextLocalization.Set(installedTagText, "workshop.screen.installed");

            bool highlighted = selected || installed;
            if (borderImage != null)
                borderImage.color = selected ? selectedBorderColor : (installed ? installedBorderColor : borderColor);
            if (fillImage != null)
            {
                RectTransform rect = fillImage.rectTransform;
                float inset = highlighted ? 2f : 1f;
                rect.offsetMin = new Vector2(inset, inset);
                rect.offsetMax = new Vector2(-inset, -inset);
                fillImage.color = selected ? selectedFillColor : new Color(0.122f, 0.153f, 0.188f, 1f);
            }
        }
    }
}
