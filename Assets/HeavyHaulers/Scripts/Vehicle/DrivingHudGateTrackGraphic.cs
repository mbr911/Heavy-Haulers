using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Renders the verified gearbox gate rails without adding a panel or frame.
    /// </summary>
    [RequireComponent(typeof(RectTransform), typeof(CanvasRenderer))]
    public sealed class DrivingHudGateTrackGraphic : MaskableGraphic
    {
        private TruckGearboxGateTrack[] tracks;

        public void SetTracks(TruckGearboxGateTrack[] source)
        {
            tracks = source;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (tracks == null)
                return;

            Rect rect = rectTransform.rect;
            float scale = Mathf.Min(rect.width, rect.height);
            for (int i = 0; i < tracks.Length; i++)
            {
                TruckGearboxGateTrack track = tracks[i];
                if (track == null)
                    continue;

                Vector2 start = new Vector2(
                    rect.xMin + track.start.x * rect.width,
                    rect.yMin + track.start.y * rect.height);
                Vector2 end = new Vector2(
                    rect.xMin + track.end.x * rect.width,
                    rect.yMin + track.end.y * rect.height);
                Vector2 direction = end - start;
                if (direction.sqrMagnitude < 0.000001f)
                    continue;

                Vector2 perpendicular = new Vector2(-direction.y, direction.x).normalized;
                float halfWidth = Mathf.Max(1f, track.normalizedWidth * scale * 0.5f);
                AddSegment(vh, start, end, perpendicular * halfWidth);
            }
        }

        private void AddSegment(VertexHelper vh, Vector2 start, Vector2 end, Vector2 offset)
        {
            int index = vh.currentVertCount;
            AddVertex(vh, start - offset);
            AddVertex(vh, start + offset);
            AddVertex(vh, end + offset);
            AddVertex(vh, end - offset);
            vh.AddTriangle(index, index + 1, index + 2);
            vh.AddTriangle(index, index + 2, index + 3);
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