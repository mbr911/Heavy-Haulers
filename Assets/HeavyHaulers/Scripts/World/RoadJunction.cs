using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.World
{
    [Serializable]
    public sealed class RoadJunctionApproach
    {
        public Vector3 localPosition;
        public Vector3 outwardDirection = Vector3.forward;
        [Min(2f)] public float widthMetres = 7f;
        [Range(-15f, 15f)] public float crossfallDegrees;
    }

    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider), typeof(SurfaceGripSurface))]
    public sealed class RoadJunction : MonoBehaviour
    {
        [SerializeField] private string junctionId;
        [SerializeField] private SurfaceGrip surfaceProfile;
        [SerializeField] private Material visualMaterial;
        [SerializeField] private Vector3 centerLocalPosition;
        [SerializeField] private RoadJunctionApproach[] approaches = Array.Empty<RoadJunctionApproach>();
        [SerializeField, Min(0.1f)] private float centerBlendHeight = 0.25f;

        public string JunctionId => junctionId;
        public IReadOnlyList<RoadJunctionApproach> Approaches => approaches ?? Array.Empty<RoadJunctionApproach>();

        public Mesh GenerateMesh()
        {
            if (approaches == null || approaches.Length < 3)
                throw new InvalidOperationException("A road junction needs at least three approaches.");

            var boundary = new List<Vector3>(approaches.Length * 2);
            for (int i = 0; i < approaches.Length; i++)
            {
                RoadJunctionApproach approach = approaches[i];
                if (approach == null) throw new InvalidOperationException($"Junction approach {i} is null.");
                Vector3 direction = approach.outwardDirection;
                direction.y = 0f;
                if (direction.sqrMagnitude < 0.001f)
                    throw new InvalidOperationException($"Junction approach {i} has no horizontal direction.");
                direction.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;
                float halfWidth = Mathf.Max(2f, approach.widthMetres) * 0.5f;
                float slope = Mathf.Tan(approach.crossfallDegrees * Mathf.Deg2Rad);
                Vector3 left = approach.localPosition - right * halfWidth;
                Vector3 rightEdge = approach.localPosition + right * halfWidth;
                left.y -= halfWidth * slope;
                rightEdge.y += halfWidth * slope;
                boundary.Add(left);
                boundary.Add(rightEdge);
            }

            boundary = BuildConvexBoundary(boundary);
            if (boundary.Count < 3)
                throw new InvalidOperationException("Junction approaches do not form a valid surface boundary.");

            Vector3 center = centerLocalPosition;
            float averageHeight = 0f;
            for (int i = 0; i < boundary.Count; i++) averageHeight += boundary[i].y;
            center.y = averageHeight / boundary.Count;

            float maxRadius = 0.1f;
            for (int i = 0; i < boundary.Count; i++)
                maxRadius = Mathf.Max(maxRadius, Vector2.Distance(
                    new Vector2(center.x, center.z), new Vector2(boundary[i].x, boundary[i].z)));

            var vertices = new Vector3[boundary.Count + 1];
            vertices[0] = center;
            for (int i = 0; i < boundary.Count; i++)
            {
                Vector3 point = boundary[i];
                float blend = Mathf.Clamp01(Vector2.Distance(new Vector2(center.x, center.z),
                    new Vector2(point.x, point.z)) / maxRadius);
                point.y = Mathf.Lerp(center.y, point.y, blend);
                vertices[i + 1] = point;
            }

            var triangles = new int[boundary.Count * 3];
            for (int i = 0; i < boundary.Count; i++)
            {
                int next = (i + 1) % boundary.Count;
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = next + 1;
                triangles[i * 3 + 2] = i + 1;
            }

            Mesh mesh = new Mesh { name = name + "_JunctionSurface" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public void AssignGeneratedMesh(Mesh mesh, bool runtimeOwned = false)
        {
            GetComponent<MeshFilter>().sharedMesh = mesh;
            MeshCollider collider = GetComponent<MeshCollider>();
            collider.sharedMesh = null;
            collider.sharedMesh = mesh;
            MeshRenderer renderer = GetComponent<MeshRenderer>();
            if (visualMaterial != null) renderer.sharedMaterial = visualMaterial;
            GetComponent<SurfaceGripSurface>().SetProfile(surfaceProfile);
            if (runtimeOwned && mesh != null) mesh.hideFlags = HideFlags.DontSave;
        }

        private static List<Vector3> BuildConvexBoundary(List<Vector3> points)
        {
            points.Sort((a, b) =>
            {
                int x = a.x.CompareTo(b.x);
                return x != 0 ? x : a.z.CompareTo(b.z);
            });

            var lower = new List<Vector3>();
            for (int i = 0; i < points.Count; i++)
            {
                while (lower.Count >= 2 && Cross(lower[lower.Count - 1] - lower[lower.Count - 2],
                    points[i] - lower[lower.Count - 1]) <= 0f)
                    lower.RemoveAt(lower.Count - 1);
                lower.Add(points[i]);
            }

            var upper = new List<Vector3>();
            for (int i = points.Count - 1; i >= 0; i--)
            {
                while (upper.Count >= 2 && Cross(upper[upper.Count - 1] - upper[upper.Count - 2],
                    points[i] - upper[upper.Count - 1]) <= 0f)
                    upper.RemoveAt(upper.Count - 1);
                upper.Add(points[i]);
            }

            lower.RemoveAt(lower.Count - 1);
            upper.RemoveAt(upper.Count - 1);
            lower.AddRange(upper);
            return lower;
        }

        private static float Cross(Vector3 a, Vector3 b) => a.x * b.z - a.z * b.x;

        private void OnValidate()
        {
            if (approaches == null) approaches = Array.Empty<RoadJunctionApproach>();
            for (int i = 0; i < approaches.Length; i++)
            {
                if (approaches[i] == null) approaches[i] = new RoadJunctionApproach();
                approaches[i].widthMetres = Mathf.Max(2f, approaches[i].widthMetres);
            }
            centerBlendHeight = Mathf.Max(0.1f, centerBlendHeight);
        }
    }
}
