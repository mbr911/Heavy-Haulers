using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Draws a lightweight, resolution-independent ring arc for the driving dial.
    /// </summary>
    [RequireComponent(typeof(RectTransform), typeof(CanvasRenderer))]
    public sealed class DrivingHudArcGraphic : MaskableGraphic
    {
        [SerializeField, Range(0f, 1f)] private float fillAmount = 1f;
        [SerializeField, Min(1f)] private float thickness = 8f;
        [SerializeField, Min(0f)] private float radiusInset;
        [SerializeField] private float startAngleDegrees = 135f;
        [SerializeField, Range(1f, 359f)] private float sweepAngleDegrees = 270f;
        [SerializeField, Range(8, 128)] private int segments = 72;

        public void SetFillAmount(float value)
        {
            float next = Mathf.Clamp01(value);
            if (Mathf.Approximately(fillAmount, next))
                return;
            fillAmount = next;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (fillAmount <= 0f)
                return;

            Rect rect = rectTransform.rect;
            float outerRadius = Mathf.Max(0f, Mathf.Min(rect.width, rect.height) * 0.5f - radiusInset);
            float innerRadius = Mathf.Max(0f, outerRadius - thickness);
            if (outerRadius <= innerRadius)
                return;

            int count = Mathf.Max(2, Mathf.CeilToInt(segments * fillAmount));
            float angleSpan = sweepAngleDegrees * fillAmount;
            for (int i = 0; i < count; i++)
            {
                float a0 = startAngleDegrees - angleSpan * i / count;
                float a1 = startAngleDegrees - angleSpan * (i + 1) / count;
                AddArcSegment(vh, outerRadius, innerRadius, a0, a1);
            }
        }

        private void AddArcSegment(VertexHelper vh, float outer, float inner, float angle0, float angle1)
        {
            float r0 = angle0 * Mathf.Deg2Rad;
            float r1 = angle1 * Mathf.Deg2Rad;
            Vector2 centre = rectTransform.rect.center;
            int start = vh.currentVertCount;

            AddVertex(vh, centre + new Vector2(Mathf.Cos(r0), Mathf.Sin(r0)) * outer);
            AddVertex(vh, centre + new Vector2(Mathf.Cos(r0), Mathf.Sin(r0)) * inner);
            AddVertex(vh, centre + new Vector2(Mathf.Cos(r1), Mathf.Sin(r1)) * inner);
            AddVertex(vh, centre + new Vector2(Mathf.Cos(r1), Mathf.Sin(r1)) * outer);

            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }

        private void AddVertex(VertexHelper vh, Vector2 position)
        {
            UIVertex vertex = UIVertex.simpleVert;
            vertex.position = position;
            vertex.color = color;
            vh.AddVert(vertex);
        }
    }
}