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
        [SerializeField] private Vector2 fullSize = new Vector2(625f, 625f);
        [SerializeField] private Vector2 compactSize = new Vector2(683f, 75f);
        [SerializeField] private Vector2 fullAnchor = new Vector2(0.5f, 0.016f);
        [SerializeField] private Vector2 compactAnchor = new Vector2(0.195f, 0.975f);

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
                speedText.fontSize = compact ? 34 : 84;
            if (rpmText != null)
            {
                rpmText.fontSize = compact ? 18 : 30;
                rpmText.rectTransform.sizeDelta = compact ? new Vector2(170f, 24f) : new Vector2(250f, 42f);
            }
            if (speedText != null)
                speedText.rectTransform.sizeDelta = compact ? new Vector2(140f, 50f) : new Vector2(310f, 96f);
            if (speedUnitText != null)
            {
                speedUnitText.fontSize = compact ? 12 : 22;
                speedUnitText.rectTransform.sizeDelta = compact ? new Vector2(90f, 18f) : new Vector2(140f, 30f);
            }

            Text label = toggleButton == null ? null : toggleButton.GetComponentInChildren<Text>();
            if (label != null)
                label.text = compact ? "◧" : "◫";
        }
    }
}