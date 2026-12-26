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
        [SerializeField] private Color borderColor = new Color(0.16862746f, 0.23137255f, 0.2901961f, 1f);      // #2B3B4A
        [SerializeField] private Color fillColor = new Color(0.09411765f, 0.13725491f, 0.18039216f, 1f);        // #18232E
        [SerializeField] private Color selectedBorderColor = new Color(0.20392157f, 0.81960785f, 0.6901961f, 1f); // #34D1B0
        [SerializeField] private Color selectedFillColor = new Color(0.20392157f, 0.81960785f, 0.6901961f, 1f);   // #34D1B0
        [SerializeField] private Color textColor = new Color(0.9098039f, 0.94509804f, 0.9607843f, 1f);           // #E8F1F5
        [SerializeField] private Color selectedTextColor = new Color(0.043137256f, 0.07058824f, 0.09411765f, 1f); // #0B1218

        public bool HasNameText => nameText != null;
        public bool HasDetailText => detailText != null;

        public void Bind(string partName, string description, bool installed)
        {
            Bind(partName, description, installed, false);
        }

        public void Bind(string partName, string description, bool installed, bool selected)
        {
            if (nameText != null)
            {
                PlayerTextLocalization.SetDirect(nameText, partName);
                nameText.color = selected ? selectedTextColor : textColor;
                nameText.fontStyle = FontStyle.Bold;
                if (nameText.fontSize < 18) nameText.fontSize = 18;
            }
            if (detailText != null)
            {
                PlayerTextLocalization.SetDirect(detailText, description);
                detailText.color = selected ? selectedTextColor : new Color(textColor.r, textColor.g, textColor.b, 0.72f);
            }
            if (installedTag != null)
                installedTag.SetActive(installed && !selected);
            if (installedTagText != null && installed)
                PlayerTextLocalization.Set(installedTagText, "workshop.screen.installed");

            if (borderImage != null)
                borderImage.color = selected ? selectedBorderColor : borderColor;
            if (fillImage != null)
            {
                RectTransform rect = fillImage.rectTransform;
                rect.offsetMin = new Vector2(1f, 1f);
                rect.offsetMax = new Vector2(-1f, -1f);
                fillImage.color = selected ? selectedFillColor : fillColor;
            }
        }
    }
}
