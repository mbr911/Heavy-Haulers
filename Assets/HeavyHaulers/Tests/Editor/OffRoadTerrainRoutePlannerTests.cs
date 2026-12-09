using HeavyHaulers.World;
using UnityEditor;
using NUnit.Framework;
using System.Reflection;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class OffRoadTerrainRoutePlannerTests
    {
        [TestCase(true, true, true)]
        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, false)]
        public void DiagonalMoveRequiresBothAdjacentCardinalCells(bool xSide, bool zSide, bool expected)
        {
            Assert.That(OffRoadTerrainRoutePlanner.CanTraverseDiagonal(xSide, zSide), Is.EqualTo(expected));
        }

        [Test]
        public void RouteRefreshMovementThresholdsUseConfiguredMetres()
        {
            Assert.That(OffRoadTerrainRoutePlanner.HasMeaningfulRouteMovement(
                Vector3.zero, new Vector3(11.9f, 0f, 0f), 12f), Is.False);
            Assert.That(OffRoadTerrainRoutePlanner.HasMeaningfulRouteMovement(
                Vector3.zero, new Vector3(12f, 0f, 0f), 12f), Is.True);
            Assert.That(OffRoadTerrainRoutePlanner.HasMeaningfulRouteMovement(
                Vector3.zero, new Vector3(0f, 0f, 4f), 4f), Is.True);
        }

        [Test]
        public void SmoothingRejectsSegmentCrossingUnwalkableSample()
        {
            Assert.That(OffRoadTerrainRoutePlanner.CanSmoothSegment(
                new[] { true, true, false, true }, new[] { 0f, 0f, 0f, 0f }, 1f), Is.False);
        }

        [Test]
        public void SmoothingRejectsSegmentWithExcessiveHeightStep()
        {
            Assert.That(OffRoadTerrainRoutePlanner.CanSmoothSegment(
                new[] { true, true, true }, new[] { 0f, 0.2f, 2f }, 1f), Is.False);
        }

        [Test]
        public void SmoothingAcceptsClearWalkableSegment()
        {
            Assert.That(OffRoadTerrainRoutePlanner.CanSmoothSegment(
                new[] { true, true, true }, new[] { 0f, 0.2f, 0.4f }, 1f), Is.True);
        }

        [Test]
        public void SmoothingPhysicsSamplesRespectConfiguredBudget()
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = new Vector3(10f, 1f, 10f);
            GameObject plannerObject = new GameObject("OffRoadPlanner");
            OffRoadTerrainRoutePlanner planner = plannerObject.AddComponent<OffRoadTerrainRoutePlanner>();

            SerializedObject serializedPlanner = new SerializedObject(planner);
            serializedPlanner.FindProperty("smoothingSampleSpacingFactor").floatValue = 0.1f;
            serializedPlanner.FindProperty("maximumSmoothingPhysicsSamples").intValue = 32;
            serializedPlanner.ApplyModifiedPropertiesWithoutUndo();

            OffRoadRouteResult result = planner.FindRoute(new Vector3(-40f, 0f, 0f),
                new Vector3(40f, 0f, 0f));

            Assert.That(result.IsSuccessful, Is.True);
            Assert.That(planner.LastSmoothingPhysicsSampleCount, Is.LessThanOrEqualTo(32));
            Assert.That(result.Points[0].x, Is.EqualTo(-40f).Within(0.01f));
            Assert.That(result.Points[result.Points.Count - 1].x, Is.EqualTo(40f).Within(0.01f));

            Object.DestroyImmediate(plannerObject);
            Object.DestroyImmediate(ground);
        }

        [Test]
        public void AStarTerrainSamplesRespectConfiguredBudget()
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = new Vector3(100f, 1f, 100f);
            GameObject plannerObject = new GameObject("OffRoadPlanner");
            OffRoadTerrainRoutePlanner planner = plannerObject.AddComponent<OffRoadTerrainRoutePlanner>();

            SerializedObject serializedPlanner = new SerializedObject(planner);
            serializedPlanner.FindProperty("maximumTerrainPhysicsSamples").intValue = 128;
            serializedPlanner.ApplyModifiedPropertiesWithoutUndo();

            OffRoadRouteResult result = planner.FindRoute(new Vector3(-200f, 0f, 0f),
                new Vector3(200f, 0f, 0f));

            Assert.That(result.Status, Is.EqualTo(OffRoadPlanStatus.SearchLimitReached));
            Assert.That(planner.LastTerrainSampleBudgetReached, Is.True);
            Assert.That(planner.LastTerrainPhysicsSampleCount, Is.LessThanOrEqualTo(128));

            Object.DestroyImmediate(plannerObject);
            Object.DestroyImmediate(ground);
        }

        [Test]
        public void StreamingPendingAndCorridorLimitAreDistinctFromTerrainFailure()
        {
            Assert.That(System.Enum.IsDefined(typeof(OffRoadPlanStatus), OffRoadPlanStatus.WorldStreamingPending), Is.True);
            Assert.That(System.Enum.IsDefined(typeof(OffRoadPlanStatus), OffRoadPlanStatus.RouteCorridorLimitReached), Is.True);
            Assert.That(OffRoadPlanStatus.WorldStreamingPending, Is.Not.EqualTo(OffRoadPlanStatus.NoTraversablePath));
            Assert.That(OffRoadPlanStatus.RouteCorridorLimitReached, Is.Not.EqualTo(OffRoadPlanStatus.SearchLimitReached));
        }

        [Test]
        public void MissingStreamedChunkCoverageIsNotReportedAsImpassableTerrain()
        {
            GameObject streamerObject = new GameObject("RouteCoverageStreamer");
            GameObject plannerObject = new GameObject("RouteCoveragePlanner");
            try
            {
                WorldChunkStreamer streamer = streamerObject.AddComponent<WorldChunkStreamer>();
                OffRoadTerrainRoutePlanner planner = plannerObject.AddComponent<OffRoadTerrainRoutePlanner>();
                FieldInfo field = typeof(OffRoadTerrainRoutePlanner).GetField(
                    "chunkStreamer", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(field, Is.Not.Null);
                field.SetValue(planner, streamer);

                OffRoadRouteResult result = planner.FindRoute(Vector3.zero, new Vector3(16f, 0f, 0f));
                Assert.That(result.Status, Is.EqualTo(OffRoadPlanStatus.RouteCorridorLimitReached));
            }
            finally
            {
                Object.DestroyImmediate(plannerObject);
                Object.DestroyImmediate(streamerObject);
            }
        }

        [Test]
        public void RejectsRouteWhenDestinationHasNoGroundCollider()
        {
            GameObject plannerObject = new GameObject("OffRoadPlanner");
            OffRoadTerrainRoutePlanner planner = plannerObject.AddComponent<OffRoadTerrainRoutePlanner>();
            OffRoadRouteResult result = planner.FindRoute(Vector3.zero, new Vector3(24f, 0f, 0f));

            Assert.That(result.Status, Is.EqualTo(OffRoadPlanStatus.NoTraversablePath));
            Assert.That(result.IsSuccessful, Is.False);

            Object.DestroyImmediate(plannerObject);
        }

        [Test]
        public void FindsRouteAcrossFlatGround()
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(10f, 1f, 10f);
            GameObject plannerObject = new GameObject("OffRoadPlanner");
            OffRoadTerrainRoutePlanner planner = plannerObject.AddComponent<OffRoadTerrainRoutePlanner>();

            OffRoadRouteResult result = planner.FindRoute(new Vector3(-8f, 0f, 0f),
                new Vector3(8f, 0f, 0f));

            Assert.That(result.IsSuccessful, Is.True);
            Assert.That(result.Points.Count, Is.GreaterThan(1));
            Assert.That(result.Points[0].x, Is.EqualTo(-8f).Within(0.01f));
            Assert.That(result.Points[result.Points.Count - 1].x, Is.EqualTo(8f).Within(0.01f));
            Assert.That(result.EstimatedCost, Is.GreaterThan(0f));
            Assert.That(result.ExpandedNodes, Is.GreaterThan(0));

            Object.DestroyImmediate(plannerObject);
            Object.DestroyImmediate(ground);
        }
    }
}
