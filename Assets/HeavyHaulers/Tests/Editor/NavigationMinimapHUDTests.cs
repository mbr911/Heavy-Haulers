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
            Assert.That(point.y, Is.EqualTo(-0.5f).Within(0.001f));
        }

        [Test]
        public void EnforcesMinimumMapRange()
        {
            Vector2 point = NavigationMinimapHUD.WorldToMapCoordinates(
                new Vector3(5f, 0f, 0f), Vector3.zero, 0f, 0f);

            Assert.That(point.x, Is.EqualTo(0.5f).Within(0.001f));
        }
    }
}
