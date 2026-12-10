using HeavyHaulers.Vehicle;
using NUnit.Framework;

namespace HeavyHaulers.Tests
{
    public sealed class CompanyBusinessCalendarTests
    {
        [TestCase(0f, 3600f, 3600f, 1, 0f)]
        [TestCase(900f, 2700f, 3600f, 1, 0f)]
        [TestCase(1200f, 8000f, 3600f, 2, 2000f)]
        [TestCase(0f, 1800f, 3600f, 0, 1800f)]
        public void ElapsedTimeProducesSequentialBusinessDayTransitions(
            float current, float delta, float duration, int expectedDays, float expectedRemainder)
        {
            Assert.That(CompanyBusinessCalendar.TryCalculateElapsed(
                current, delta, duration, out int days, out float remainder), Is.True);
            Assert.That(days, Is.EqualTo(expectedDays));
            Assert.That(remainder, Is.EqualTo(expectedRemainder).Within(0.001f));
        }

        [Test]
        public void ElapsedTimeRejectsInvalidDurationsAndNonFiniteValues()
        {
            Assert.That(CompanyBusinessCalendar.TryCalculateElapsed(
                0f, 60f, 30f, out _, out _), Is.False);
            Assert.That(CompanyBusinessCalendar.TryCalculateElapsed(
                -1f, 60f, 3600f, out _, out _), Is.False);
            Assert.That(CompanyBusinessCalendar.TryCalculateElapsed(
                0f, float.NaN, 3600f, out _, out _), Is.False);
        }

        [Test]
        public void LargeElapsedTimeIsRejectedBeforeDayCounterOverflow()
        {
            Assert.That(CompanyBusinessCalendar.TryCalculateElapsed(
                0f, float.MaxValue, 60f, out _, out _), Is.False);
        }
    }
}
