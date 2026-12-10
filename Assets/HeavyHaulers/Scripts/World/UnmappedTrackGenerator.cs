using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HeavyHaulers.World
{
    [Serializable]
    public sealed class UnmappedTrackDefinition
    {
        public string trackId;
        public Transform startAnchor;
        public Transform endAnchor;
        [Min(2)] public int sampleCount = 24;
        [Min(1f)] public float widthMetres = 3.2f;
        [Min(0f)] public float lateralWanderMetres = 5f;
        [Min(0f)] public float surfaceRoughnessMetres = 0.12f;
        [Min(0f)] public float tyreRutDepthMetres = 0.045f;
        public int randomSeed = 1;
    }

    [DisallowMultipleComponent]
    public sealed class UnmappedTrackGenerator : MonoBehaviour
    {
        [SerializeField] private UnmappedTrackDefinition[] tracks = Array.Empty<UnmappedTrackDefinition>();
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField] private Material trackMaterial;
        [SerializeField] private bool generateOnStart = true;
        [SerializeField, Min(1f)] private float raycastHeight = 80f;
        [SerializeField, Min(1f)] private float raycastDepth = 180f;
        [SerializeField] private bool addMeshColliders = true;
        private readonly List<GameObject> generatedObjects = new List<GameObject>();
        private readonly List<Mesh> generatedMeshes = new List<Mesh>();

        private void Start() { if (generateOnStart) GenerateTracks(); }
        public void GenerateTracks()
        {
            ClearGeneratedTracks();
            if (tracks == null) return;
            for (int i = 0; i < tracks.Length; i++) {
                UnmappedTrackDefinition d = tracks[i];
                if (d == null || d.startAnchor == null || d.endAnchor == null ||
                    Vector3.Distance(d.startAnchor.position, d.endAnchor.position) < 8f) continue;
                GenerateTrack(d, i);
            }
        }
        public void ClearGeneratedTracks()
        {
            for (int i = 0; i < generatedObjects.Count; i++)
                if (generatedObjects[i] != null) Destroy(generatedObjects[i]);
            generatedObjects.Clear();
            for (int i = 0; i < generatedMeshes.Count; i++)
                if (generatedMeshes[i] != null) Destroy(generatedMeshes[i]);
            generatedMeshes.Clear();
        }
        private void GenerateTrack(UnmappedTrackDefinition d, int index)
        {
            int count = Mathf.Clamp(d.sampleCount, 2, 128);
            float width = Mathf.Clamp(d.widthMetres, 1f, 12f);
            var random = new System.Random(d.randomSeed ^ (index * 7919));
            Vector3 start = d.startAnchor.position, end = d.endAnchor.position;
            Vector3 direction = end - start; direction.y = 0f;
            Vector3 side = direction.sqrMagnitude > 0.001f ? Vector3.Cross(Vector3.up, direction.normalized) : Vector3.right;
            Vector3 a = Vector3.Lerp(start, end, 0.33f) + side * Signed(random) * d.lateralWanderMetres;
            Vector3 b = Vector3.Lerp(start, end, 0.67f) + side * Signed(random) * d.lateralWanderMetres;
            const int crossSectionSamples = 9;
            var vertices = new Vector3[(count + 1) * crossSectionSamples];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[count * (crossSectionSamples - 1) * 6];
            for (int step = 0; step <= count; step++) {
                float t = step / (float)count;
                Vector3 centre = EvaluateCurve(start, a, b, end, t);
                Vector3 tangent = EvaluateCurveTangent(start, a, b, end, t); tangent.y = 0f;
                if (tangent.sqrMagnitude < 0.001f) tangent = direction;
                Vector3 lateral = Vector3.Cross(Vector3.up, tangent.normalized);
                float rut = Mathf.Sin(t * Mathf.PI * 17f + d.randomSeed) * d.surfaceRoughnessMetres * 0.22f;
                if (Physics.Raycast(centre + Vector3.up * raycastHeight, Vector3.down, out RaycastHit hit,
                    raycastDepth, groundMask, QueryTriggerInteraction.Ignore)) centre.y = hit.point.y + 0.035f + rut;
                else centre.y += 0.035f + rut;
                for (int cross = 0; cross < crossSectionSamples; cross++)
                {
                    float u = cross / (float)(crossSectionSamples - 1);
                    float rutDepth = CalculateTyreRutDepth(u, d.tyreRutDepthMetres);
                    float crossNoise = Mathf.Sin(t * 31f + cross * 13f + d.randomSeed) *
                        Mathf.Max(0f, d.surfaceRoughnessMetres) * 0.15f;
                    Vector3 surfacePoint = centre + lateral * ((u - 0.5f) * width);
                    surfacePoint.y -= rutDepth;
                    surfacePoint.y += crossNoise;
                    int vertex = step * crossSectionSamples + cross;
                    vertices[vertex] = transform.InverseTransformPoint(surfacePoint);
                    uv[vertex] = new Vector2(u, t * 8f);
                    if (step < count && cross < crossSectionSamples - 1)
                    {
                        int triangle = (step * (crossSectionSamples - 1) + cross) * 6;
                        int nextRow = vertex + crossSectionSamples;
                        triangles[triangle] = vertex;
                        triangles[triangle + 1] = nextRow;
                        triangles[triangle + 2] = vertex + 1;
                        triangles[triangle + 3] = vertex + 1;
                        triangles[triangle + 4] = nextRow;
                        triangles[triangle + 5] = nextRow + 1;
                    }
                }
            }
            var mesh = new Mesh { name = "Unmapped Track - " + d.trackId };
            mesh.indexFormat = vertices.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            generatedMeshes.Add(mesh);
            var go = new GameObject("Unmapped Track - " + d.trackId);
            go.transform.SetParent(transform, false); go.layer = gameObject.layer;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = trackMaterial;
            if (addMeshColliders) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            generatedObjects.Add(go);
        }
        public static float CalculateTyreRutDepth(float normalizedAcross, float maximumDepth)
        {
            if (float.IsNaN(normalizedAcross) || float.IsInfinity(normalizedAcross) ||
                float.IsNaN(maximumDepth) || float.IsInfinity(maximumDepth))
                return 0f;
            float u = Mathf.Clamp01(normalizedAcross);
            float leftRut = Mathf.Max(0f, 1f - Mathf.Abs(u - 0.28f) / 0.11f);
            float rightRut = Mathf.Max(0f, 1f - Mathf.Abs(u - 0.72f) / 0.11f);
            return (leftRut + rightRut) * Mathf.Max(0f, maximumDepth);
        }

        private static float Signed(System.Random random) => (float)(random.NextDouble() * 2d - 1d);
        public static Vector3 EvaluateCurve(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float u = 1f - t;
            return u*u*u*p0 + 3f*u*u*t*p1 + 3f*u*t*t*p2 + t*t*t*p3;
        }
        public static Vector3 EvaluateCurveTangent(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float u = 1f - t;
            return 3f*u*u*(p1-p0) + 6f*u*t*(p2-p1) + 3f*t*t*(p3-p2);
        }
        private void OnDestroy() { ClearGeneratedTracks(); }
    }
}
