using HeavyHaulers.World;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Vehicle.Tests
{
    public sealed class SurfaceGripPhysicsTests
    {
        [Test]
        public void SoftGroundIncreasesRollingResistanceBySinkFactor()
        {
            SurfaceGrip profile = ScriptableObject.CreateInstance<SurfaceGrip>();
            profile.rollingResistance = 0.1f;
            profile.sinkFactor = 0.5f;

            Assert.That(SurfaceGripPhysics.GetRollingResistance(profile), Is.EqualTo(0.2f).Within(0.0001f));

            Object.DestroyImmediate(profile);
        }

        [Test]
        public void HighWheelSlipReducesTractionOnSoftGround()
        {
            SurfaceGrip profile = ScriptableObject.CreateInstance<SurfaceGrip>();
            profile.sinkFactor = 1f;

            float lowSlipGrip = SurfaceGripPhysics.GetSlipGripMultiplier(profile, 0.1f, 0.1f);
            float highSlipGrip = SurfaceGripPhysics.GetSlipGripMultiplier(profile, 1.5f, 0.2f);

            Assert.That(lowSlipGrip, Is.LessThan(1f));
            Assert.That(highSlipGrip, Is.LessThan(lowSlipGrip));
            Assert.That(highSlipGrip, Is.EqualTo(0.55f).Within(0.0001f));

            Object.DestroyImmediate(profile);
        }

        [Test]
        public void HardGroundDoesNotApplySoftGroundSlipPenalty()
        {
            SurfaceGrip profile = ScriptableObject.CreateInstance<SurfaceGrip>();
            profile.sinkFactor = 0f;

            Assert.That(SurfaceGripPhysics.GetSlipGripMultiplier(profile, 2f, 2f), Is.EqualTo(1f));
            Assert.That(SurfaceGripPhysics.GetRollingResistance(profile), Is.EqualTo(0f));

            Object.DestroyImmediate(profile);
        }

        [Test]
        public void MissingSurfaceProfileKeepsDefaultGripAndNoAddedResistance()
        {
            Assert.That(SurfaceGripPhysics.GetSlipGripMultiplier(null, 2f, 2f), Is.EqualTo(1f));
            Assert.That(SurfaceGripPhysics.GetRollingResistance(null), Is.EqualTo(0f));
        }

        [Test]
        public void InvalidSurfaceValuesAreHandledWithoutProducingNan()
        {
            SurfaceGrip profile = ScriptableObject.CreateInstance<SurfaceGrip>();
            profile.rollingResistance = float.NaN;
            profile.sinkFactor = float.PositiveInfinity;

            Assert.That(float.IsNaN(SurfaceGripPhysics.GetRollingResistance(profile)), Is.False);
            Assert.That(float.IsNaN(SurfaceGripPhysics.GetSlipGripMultiplier(profile, float.NaN, float.PositiveInfinity)), Is.False);

            Object.DestroyImmediate(profile);
        }
    }
}
