using HeavyHaulers.World;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class NavigationMinimapHUDTests
    {
        [Test]
        public void ProjectsTruckForwardToTopOfMap()
        {
            Vector2 point = NavigationMinimapHUD.WorldToMapCoordinates(
                new Vector3(0f, 0f, 50f), Vector3.zero, 0f, 100f);

            Assert.That(point.x, Is.EqualTo(0f).Within(0.001f));
            Assert.That(point.y, Is.EqualTo(0.5f).Within(0.001f));
        }

        [Test]
        public void RotatesMapCoordinatesWithTruckHeading()
        {
            Vector2 point = NavigationMinimapHUD.WorldToMapCoordinates(
                new Vector3(50f, 0f, 0f), Vector3.zero, 90f, 100f);

            Assert.That(point.x, Is.EqualTo(0f).Within(0.001f));
            Assert.That(point.y, Is.EqualTo(0.5f).Within(0.001f));
        }

        [Test]
        public void EnforcesMinimumMapRange()
        {
            Vector2 point = NavigationMinimapHUD.WorldToMapCoordinates(
                new Vector3(5f, 0f, 0f), Vector3.zero, 0f, 0f);

            Assert.That(point.x, Is.EqualTo(0.5f).Within(0.001f));
        }

        [Test]
        public void ClipsSegmentCrossingMapEdge()
        {
            bool visible = NavigationMinimapHUD.TryClipSegmentToMap(
                new Vector2(-2f, 0.25f), new Vector2(2f, 0.25f),
                out Vector2 start, out Vector2 end);

            Assert.That(visible, Is.True);
            Assert.That(start.x, Is.EqualTo(-1f).Within(0.001f));
            Assert.That(end.x, Is.EqualTo(1f).Within(0.001f));
            Assert.That(start.y, Is.EqualTo(0.25f).Within(0.001f));
            Assert.That(end.y, Is.EqualTo(0.25f).Within(0.001f));
        }

        [Test]
        public void RejectsSegmentOutsideMapWithoutIntersection()
        {
            bool visible = NavigationMinimapHUD.TryClipSegmentToMap(
                new Vector2(-3f, 2f), new Vector2(3f, 2f), out _, out _);

            Assert.That(visible, Is.False);
        }

        [Test]
        public void KeepsSegmentAlreadyInsideMapUnchanged()
        {
            Vector2 originalStart = new Vector2(-0.4f, -0.2f);
            Vector2 originalEnd = new Vector2(0.7f, 0.8f);
            bool visible = NavigationMinimapHUD.TryClipSegmentToMap(
                originalStart, originalEnd, out Vector2 start, out Vector2 end);

            Assert.That(visible, Is.True);
            Assert.That(start, Is.EqualTo(originalStart));
            Assert.That(end, Is.EqualTo(originalEnd));
        }
    }
}
