using HeavyHaulers.World;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class RoadNavigationRouteViewTests
    {
        [Test]
        public void SamplesCurvedRoadSectionInWorldSpace()
        {
            GameObject sectionObject = new GameObject("CurvedRoadSection");
            sectionObject.transform.position = new Vector3(10f, 2f, -4f);
            RoadSurfaceSection section = sectionObject.AddComponent<RoadSurfaceSection>();
            section.ControlPoints[0].localPosition = new Vector3(0f, 0f, 0f);
            section.ControlPoints[1].localPosition = new Vector3(0f, 0f, 10f);

            Vector3[] samples = RoadNavigationRouteView.SampleSection(section, 4);

            Assert.That(samples.Length, Is.EqualTo(5));
            Assert.That(Vector3.Distance(samples[0], new Vector3(10f, 2f, -4f)), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(samples[samples.Length - 1],
                new Vector3(10f, 2f, 6f)), Is.LessThan(0.001f));

            Object.DestroyImmediate(sectionObject);
        }

        [Test]
        public void ReturnsNoSamplesForSectionWithoutEnoughControlPoints()
        {
            Assert.That(RoadNavigationRouteView.SampleSection(null, 8), Is.Empty);
        }
    }
}