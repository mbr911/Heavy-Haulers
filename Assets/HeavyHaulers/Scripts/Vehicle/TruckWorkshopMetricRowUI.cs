using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// One row in the workshop before/after comparison chart.
    /// </summary>
    public sealed class TruckWorkshopMetricRowUI : MonoBehaviour
    {
        [SerializeField] private Text metricLabel;
        [SerializeField] private Text beforeAfterLabel;
        [SerializeField] private Text deltaLabel;
        [SerializeField] private Text interpretationText;
        [SerializeField] private Image deltaBar;
        [SerializeField] private Color beneficialColor = new Color(0.18f, 0.68f, 0.36f, 1f);
        [SerializeField] private Color adverseColor = new Color(0.82f, 0.25f, 0.20f, 1f);
        [SerializeField] private Color neutralColor = new Color(0.55f, 0.58f, 0.62f, 1f);

        public void Bind(TruckWorkshopMetricDelta metric)
        {
            if (metric == null) return;
            if (metricLabel != null)
                metricLabel.text = PlayerTextLocalization.Resolve(metric.label);
            if (beforeAfterLabel != null)
                beforeAfterLabel.text = PlayerTextLocalization.Resolve($"{metric.before:0.##} → {metric.after:0.##} {metric.unit}");
            if (deltaLabel != null)
                deltaLabel.text = PlayerTextLocalization.Resolve($"{(metric.delta > 0f ? "+" : string.Empty)}{metric.delta:0.##} {metric.unit}");
            if (interpretationText != null)
                interpretationText.text = PlayerTextLocalization.Resolve(metric.interpretation);

            bool improvement = metric.higherIsBetter ? metric.delta > 0f : metric.delta < 0f;
            bool adverse = metric.higherIsBetter ? metric.delta < 0f : metric.delta > 0f;
            Color barColor = metric.isTradeoff
                ? neutralColor
                : improvement ? beneficialColor : adverse ? adverseColor : neutralColor;
            if (deltaBar != null)
            {
                deltaBar.color = barColor;
                float relativeScale = Mathf.Max(0.001f, Mathf.Max(Mathf.Abs(metric.before), Mathf.Abs(metric.after)));
                deltaBar.fillAmount = Mathf.Clamp01(Mathf.Abs(metric.delta) / relativeScale);
            }
        }
    }
}