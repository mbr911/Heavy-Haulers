using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.UI
{
    /// <summary>
    /// Reference style for a workshop category button. The design book's .sel class is
    /// "border-color: amber" plus "inset 0 0 0 1px amber", so a selected button shows a
    /// 2 px amber ring: the 1 px border plus a 1 px gap in the dark fill.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorkshopCategoryButtonStyle : MonoBehaviour
    {
        [SerializeField] private Image borderImage;
        [SerializeField] private Image fillImage;
        [SerializeField] private Text label;
        [SerializeField] private Color borderColor = new Color(0.357f, 0.318f, 0.267f, 1f);
        [SerializeField] private Color selectedBorderColor = new Color(0.941f, 0.659f, 0.18f, 1f);
        [SerializeField] private Color textColor = new Color(0.949f, 0.922f, 0.863f, 1f);
        [SerializeField] private Color selectedTextColor = new Color(0.949f, 0.922f, 0.863f, 1f);

        public void SetSelected(bool selected)
        {
            if (borderImage != null)
                borderImage.color = selected ? selectedBorderColor : borderColor;
            if (fillImage != null)
            {
                fillImage.enabled = true;
                RectTransform rect = fillImage.rectTransform;
                float inset = selected ? 2f : 1f;
                rect.offsetMin = new Vector2(inset, inset);
                rect.offsetMax = new Vector2(-inset, -inset);
            }
            if (label != null)
                label.color = selected ? selectedTextColor : textColor;
        }
    }
}
