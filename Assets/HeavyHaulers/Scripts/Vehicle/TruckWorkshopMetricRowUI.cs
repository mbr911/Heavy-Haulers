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
            {
                if (beforeAfterLabel == null)
                {
                    // Reference layout shows one line per metric: label plus the new value.
                    string label = PlayerTextLocalization.Resolve(metric.label);
                    string value = metric.after.ToString("0.##");
                    metricLabel.text = PlayerTextLocalization.Display(
                        string.IsNullOrEmpty(metric.unit)
                            ? label + " " + value
                            : label + " " + value + " " + metric.unit);
                }
                else
                {
                    PlayerTextLocalization.Set(metricLabel, metric.label);
                }
            }
            if (beforeAfterLabel != null)
                PlayerTextLocalization.Set(beforeAfterLabel, "workshop.metric.before_after",
                    metric.before.ToString("0.##"), metric.after.ToString("0.##"), metric.unit);
            if (deltaLabel != null)
            {
                string delta = (metric.delta > 0f ? "+" : string.Empty) + metric.delta.ToString("0.##");
                PlayerTextLocalization.Set(deltaLabel, "workshop.metric.delta", delta, metric.unit);
            }
            if (interpretationText != null)
                PlayerTextLocalization.Set(interpretationText, metric.interpretation);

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