using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Moves only the speed/RPM dial between full and compact HUD layouts.
    /// Mission and navigation content remain outside this transform.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DrivingHudLayoutModeController : MonoBehaviour
    {
        [SerializeField] private RectTransform dialRoot;
        [SerializeField] private Button toggleButton;
        [SerializeField] private Text speedText;
        [SerializeField] private Text rpmText;
        [SerializeField] private Text speedUnitText;
        [SerializeField] private Vector2 fullSize = new Vector2(340f, 250f);
        [SerializeField] private Vector2 compactSize = new Vector2(220f, 110f);
        [SerializeField] private Vector2 fullAnchor = new Vector2(0.5f, 0.04f);
        [SerializeField] private Vector2 compactAnchor = new Vector2(0.08f, 0.88f);

        private bool compact;

        private void Awake()
        {
            if (toggleButton != null)
                toggleButton.onClick.AddListener(Toggle);
            Apply();
        }

        private void OnDestroy()
        {
            if (toggleButton != null)
                toggleButton.onClick.RemoveListener(Toggle);
        }

        public void Toggle()
        {
            compact = !compact;
            Apply();
        }

        private void Apply()
        {
            if (dialRoot != null)
            {
                dialRoot.anchorMin = dialRoot.anchorMax = compact ? compactAnchor : fullAnchor;
                dialRoot.pivot = new Vector2(0.5f, compact ? 1f : 0f);
                dialRoot.anchoredPosition = Vector2.zero;
                dialRoot.sizeDelta = compact ? compactSize : fullSize;
            }

            if (speedText != null)
                speedText.fontSize = compact ? 19 : 38;
            if (rpmText != null)
            {
                rpmText.fontSize = compact ? 12 : 22;
                rpmText.rectTransform.sizeDelta = compact ? new Vector2(170f, 24f) : new Vector2(250f, 42f);
            }
            if (speedText != null)
                speedText.rectTransform.sizeDelta = compact ? new Vector2(200f, 42f) : new Vector2(310f, 72f);
            if (speedUnitText != null)
            {
                speedUnitText.fontSize = compact ? 9 : 13;
                speedUnitText.rectTransform.sizeDelta = compact ? new Vector2(90f, 18f) : new Vector2(120f, 22f);
            }

            Text label = toggleButton == null ? null : toggleButton.GetComponentInChildren<Text>();
            if (label != null)
                label.text = compact ? "◧" : "◫";
        }
    }
}