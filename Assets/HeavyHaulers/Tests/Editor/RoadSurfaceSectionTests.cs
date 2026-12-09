using HeavyHaulers.World;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class RoadSurfaceSectionTests
    {
        [Test]
        public void GeneratedRoadMeshContainsElevationAndCrossfall()
        {
            GameObject go = new GameObject("RoadTest");
            RoadSurfaceSection road = go.AddComponent<RoadSurfaceSection>();
            road.ControlPoints[0].localPosition = Vector3.zero;
            road.ControlPoints[1].localPosition = new Vector3(0f, 2f, 20f);
            road.ControlPoints[0].crossfallDegrees = 5f;
            Mesh mesh = road.GenerateMesh();
            Assert.That(mesh.vertexCount, Is.GreaterThan(20));
            Assert.That(mesh.bounds.size.y, Is.GreaterThan(1f));
            Object.DestroyImmediate(mesh);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void PotholeDeformsRoadMeshBelowItsUndamagedSurface()
        {
            GameObject go = new GameObject("RoadDamageTest");
            RoadSurfaceSection road = go.AddComponent<RoadSurfaceSection>();
            SerializedRoadDamage.Clear(road);
            Mesh baseline = road.GenerateMesh();
            float baselineMin = float.MaxValue;
            foreach (Vector3 vertex in baseline.vertices) baselineMin = Mathf.Min(baselineMin, vertex.y);
            Object.DestroyImmediate(baseline);

            SerializedRoadDamage.SetPothole(road);
            Mesh damaged = road.GenerateMesh();
            float damagedMin = float.MaxValue;
            foreach (Vector3 vertex in damaged.vertices) damagedMin = Mathf.Min(damagedMin, vertex.y);
            Assert.That(damagedMin, Is.LessThan(baselineMin));
            Object.DestroyImmediate(damaged);
            Object.DestroyImmediate(go);
        }
    }

    internal static class SerializedRoadDamage
    {
        public static void Clear(RoadSurfaceSection road)
        {
            var serialized = new UnityEditor.SerializedObject(road);
            serialized.FindProperty("damage").arraySize = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetPothole(RoadSurfaceSection road)
        {
            var serialized = new UnityEditor.SerializedObject(road);
            serialized.FindProperty("damage").arraySize = 1;
            var item = serialized.FindProperty("damage").GetArrayElementAtIndex(0);
            item.FindPropertyRelative("kind").enumValueIndex = (int)RoadDamageKind.Pothole;
            item.FindPropertyRelative("normalizedDistance").floatValue = 0.5f;
            item.FindPropertyRelative("lateralOffset").floatValue = 0f;
            item.FindPropertyRelative("longitudinalRadiusMetres").floatValue = 2f;
            item.FindPropertyRelative("lateralRadiusMetres").floatValue = 1.2f;
            item.FindPropertyRelative("depthMetres").floatValue = 0.4f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
