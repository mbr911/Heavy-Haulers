using System;
using UnityEngine;

namespace HeavyHaulers.World
{
    public enum RoadDamageKind
    {
        Pothole,
        LongitudinalRuts,
        RaisedBump,
        BrokenEdge,
        Washboard
    }

    [Serializable]
    public sealed class RoadControlPoint
    {
        public Vector3 localPosition;
        [Min(2f)] public float widthMetres = 7f;
        [Range(-15f, 15f)] public float crossfallDegrees;
    }

    [Serializable]
    public sealed class RoadSurfaceDamage
    {
        public RoadDamageKind kind;
        [Range(0f, 1f)] public float normalizedDistance = 0.5f;
        [Range(-1f, 1f)] public float lateralOffset;
        [Min(0.05f)] public float longitudinalRadiusMetres = 1f;
        [Min(0.03f)] public float lateralRadiusMetres = 0.6f;
        [Min(0f)] public float depthMetres = 0.12f;
    }

    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    [RequireComponent(typeof(SurfaceGripSurface))]
    public sealed class RoadSurfaceSection : MonoBehaviour
    {
        [SerializeField] private SurfaceGrip surfaceProfile;
        [SerializeField] private Material visualMaterial;
        [SerializeField] private RoadControlPoint[] controlPoints =
        {
            new RoadControlPoint { localPosition = Vector3.zero },
            new RoadControlPoint { localPosition = new Vector3(0f, 0f, 30f) }
        };
        [SerializeField] private RoadSurfaceDamage[] damage = Array.Empty<RoadSurfaceDamage>();
        [SerializeField, Min(2)] private int longitudinalSegmentsPerSpan = 16;
        [SerializeField, Range(2, 24)] private int lateralSegments = 8;
        [SerializeField] private bool generateAtRuntime = true;

        public SurfaceGrip Profile => surfaceProfile;
        public RoadControlPoint[] ControlPoints => controlPoints;
        public RoadSurfaceDamage[] Damage => damage;

        private void Awake()
        {
            if (generateAtRuntime && GetComponent<MeshFilter>().sharedMesh == null)
                AssignGeneratedMesh(GenerateMesh(), true);
        }

        public Mesh GenerateMesh()
        {
            if (controlPoints == null || controlPoints.Length < 2)
                throw new InvalidOperationException("A road section needs at least two control points.");

            int longitudinal = Mathf.Max(2, longitudinalSegmentsPerSpan) * (controlPoints.Length - 1);
            int lateral = Mathf.Clamp(lateralSegments, 2, 24);
            int columns = lateral + 1;
            Vector3[] vertices = new Vector3[(longitudinal + 1) * columns];
            Vector2[] uvs = new Vector2[vertices.Length];
            int[] triangles = new int[longitudinal * lateral * 6];

            for (int row = 0; row <= longitudinal; row++)
            {
                float pathT = row / (float)longitudinal;
                EvaluatePath(pathT, out Vector3 center, out Vector3 tangent, out float width, out float crossfall);
                Vector3 right = Vector3.Cross(Vector3.up, tangent).normalized;
                if (right.sqrMagnitude < 0.001f) right = Vector3.right;
                float slope = Mathf.Tan(crossfall * Mathf.Deg2Rad);

                for (int column = 0; column <= lateral; column++)
                {
                    float side = column / (float)lateral - 0.5f;
                    float lateralMetres = side * width;
                    Vector3 vertex = center + right * lateralMetres;
                    vertex.y -= lateralMetres * slope;
                    vertex.y += EvaluateDamage(pathT, side, width);
                    int index = row * columns + column;
                    vertices[index] = vertex;
                    uvs[index] = new Vector2(column / (float)lateral, pathT * EstimatePathLength());
                }
            }

            int triangle = 0;
            for (int row = 0; row < longitudinal; row++)
            for (int column = 0; column < lateral; column++)
            {
                int a = row * columns + column;
                int b = (row + 1) * columns + column;
                int c = a + 1;
                int d = b + 1;
                triangles[triangle++] = a;
                triangles[triangle++] = b;
                triangles[triangle++] = c;
                triangles[triangle++] = c;
                triangles[triangle++] = b;
                triangles[triangle++] = d;
            }

            Mesh mesh = new Mesh { name = name + "_RoadSurface" };
            if (vertices.Length > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public void AssignGeneratedMesh(Mesh mesh, bool runtimeOwned = false)
        {
            MeshFilter filter = GetComponent<MeshFilter>();
            MeshCollider collider = GetComponent<MeshCollider>();
            filter.sharedMesh = mesh;
            collider.sharedMesh = null;
            collider.sharedMesh = mesh;
            MeshRenderer renderer = GetComponent<MeshRenderer>();
            if (visualMaterial != null) renderer.sharedMaterial = visualMaterial;
            GetComponent<SurfaceGripSurface>().SetProfile(surfaceProfile);
            if (runtimeOwned && mesh != null) mesh.hideFlags = HideFlags.DontSave;
        }

        public bool TryFindClosestPoint(
            Vector3 worldPosition, out Vector3 closestPoint, out float distanceMetres, out float roadWidthMetres)
        {
            closestPoint = Vector3.zero;
            distanceMetres = float.PositiveInfinity;
            roadWidthMetres = 0f;
            if (!IsFinite(worldPosition) || controlPoints == null || controlPoints.Length < 2)
                return false;

            const int samplesPerSpan = 12;
            int sampleCount = (controlPoints.Length - 1) * samplesPerSpan;
            EvaluatePath(0f, out Vector3 previousLocal, out _, out float previousWidth, out _);
            Vector3 previousWorld = transform.TransformPoint(previousLocal);
            bool found = false;

            for (int sample = 1; sample <= sampleCount; sample++)
            {
                float normalized = sample / (float)sampleCount;
                EvaluatePath(normalized, out Vector3 currentLocal, out _, out float currentWidth, out _);
                Vector3 currentWorld = transform.TransformPoint(currentLocal);
                Vector3 segment = currentWorld - previousWorld;
                float segmentLengthSquared = segment.sqrMagnitude;
                float projection = segmentLengthSquared <= 0.000001f
                    ? 0f
                    : Mathf.Clamp01(Vector3.Dot(worldPosition - previousWorld, segment) / segmentLengthSquared);
                Vector3 candidate = previousWorld + segment * projection;
                float candidateDistance = Vector3.Distance(worldPosition, candidate);

                if (candidateDistance < distanceMetres)
                {
                    found = true;
                    distanceMetres = candidateDistance;
                    closestPoint = candidate;
                    roadWidthMetres = Mathf.Lerp(previousWidth, currentWidth, projection);
                }

                previousWorld = currentWorld;
                previousWidth = currentWidth;
            }

            return found;
        }

        private static bool IsFinite(Vector3 value) =>
            !float.IsNaN(value.x) && !float.IsNaN(value.y) && !float.IsNaN(value.z) &&
            !float.IsInfinity(value.x) && !float.IsInfinity(value.y) && !float.IsInfinity(value.z);

        private void EvaluatePath(float normalized, out Vector3 position, out Vector3 tangent, out float width, out float crossfall)
        {
            float scaled = Mathf.Clamp01(normalized) * (controlPoints.Length - 1);
            int span = Mathf.Min(Mathf.FloorToInt(scaled), controlPoints.Length - 2);
            float t = scaled - span;
            RoadControlPoint p0 = controlPoints[Mathf.Max(0, span - 1)];
            RoadControlPoint p1 = controlPoints[span];
            RoadControlPoint p2 = controlPoints[span + 1];
            RoadControlPoint p3 = controlPoints[Mathf.Min(controlPoints.Length - 1, span + 2)];

            position = CatmullRom(p0.localPosition, p1.localPosition, p2.localPosition, p3.localPosition, t);
            float beforeT = Mathf.Max(0f, t - 0.001f);
            float afterT = Mathf.Min(1f, t + 0.001f);
            Vector3 before = CatmullRom(p0.localPosition, p1.localPosition, p2.localPosition, p3.localPosition, beforeT);
            Vector3 after = CatmullRom(p0.localPosition, p1.localPosition, p2.localPosition, p3.localPosition, afterT);
            tangent = (after - before).normalized;
            if (tangent.sqrMagnitude < 0.001f) tangent = Vector3.forward;
            width = Mathf.Lerp(p1.widthMetres, p2.widthMetres, t);
            crossfall = Mathf.Lerp(p1.crossfallDegrees, p2.crossfallDegrees, t);
        }

        private float EvaluateDamage(float pathT, float side, float width)
        {
            if (damage == null) return 0f;
            float result = 0f;
            for (int i = 0; i < damage.Length; i++)
            {
                RoadSurfaceDamage item = damage[i];
                if (item == null) continue;
                float longitudinalDistance = (pathT - item.normalizedDistance) * EstimatePathLength();
                float lateralDistance = (side - item.lateralOffset) * width;
                float x = longitudinalDistance / Mathf.Max(0.05f, item.longitudinalRadiusMetres);
                float z = lateralDistance / Mathf.Max(0.03f, item.lateralRadiusMetres);
                float radius = Mathf.Sqrt(x * x + z * z);
                if (radius >= 1f) continue;
                float falloff = 1f - Mathf.SmoothStep(0f, 1f, radius);
                float depth = Mathf.Max(0f, item.depthMetres);
                switch (item.kind)
                {
                    case RoadDamageKind.RaisedBump:
                        result += depth * falloff;
                        break;
                    case RoadDamageKind.Washboard:
                        result += Mathf.Sin(longitudinalDistance * 18f) * depth * 0.35f * falloff;
                        break;
                    default:
                        result -= depth * falloff;
                        break;
                }
            }
            return result;
        }

        private float EstimatePathLength()
        {
            float length = 0f;
            for (int i = 1; i < controlPoints.Length; i++)
                length += Vector3.Distance(controlPoints[i - 1].localPosition, controlPoints[i].localPosition);
            return Mathf.Max(1f, length);
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private void OnValidate()
        {
            longitudinalSegmentsPerSpan = Mathf.Clamp(longitudinalSegmentsPerSpan, 2, 128);
            lateralSegments = Mathf.Clamp(lateralSegments, 2, 24);
            if (controlPoints == null) controlPoints = Array.Empty<RoadControlPoint>();
            for (int i = 0; i < controlPoints.Length; i++)
            {
                if (controlPoints[i] == null) controlPoints[i] = new RoadControlPoint();
                controlPoints[i].widthMetres = Mathf.Max(2f, controlPoints[i].widthMetres);
            }
            if (damage == null) damage = Array.Empty<RoadSurfaceDamage>();
        }
    }
}
