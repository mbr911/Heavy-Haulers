using HeavyHaulers.Editor;
using NUnit.Framework;

namespace HeavyHaulers.Tests
{
    /// <summary>
    /// Editor side of the UI reference check: converts the PlayMode capture dump to PNG,
    /// compares it with the reference image and fails when a fixed element is more than
    /// 2 px away from Docs/UI_Reference/ui_layout_1920x1080.json.
    /// </summary>
    public sealed class UiReferenceReportTests
    {
        [Test]
        public void WorkshopCaptureMatchesReferenceLayout()
        {
            UiFidelityReport.Result result = UiFidelityReport.Build();
            Assert.That(result.MeasuredCount, Is.GreaterThan(0), result.Message);
            Assert.That(result.AllMatch, Is.True,
                "At least one fixed element is outside 2 px. " + result.Message);
        }

        [Test]
        public void ContractsCaptureMatchesReferenceLayout()
        {
            UiFidelityReport.Result result = UiFidelityReport.Build("05_contracts");
            Assert.That(result.MeasuredCount, Is.GreaterThan(0), result.Message);
            Assert.That(result.AllMatch, Is.True,
                "At least one fixed element is outside 2 px. " + result.Message);
        }
    }
}
