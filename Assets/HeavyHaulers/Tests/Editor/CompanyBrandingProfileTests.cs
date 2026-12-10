using System;
using System.IO;
using HeavyHaulers.Vehicle;
using NUnit.Framework;

namespace HeavyHaulers.Tests
{
    public sealed class CompanyBrandingProfileTests
    {
        private string directory;
        private string path;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "HeavyHaulersBranding_" + Guid.NewGuid().ToString("N"));
            path = Path.Combine(directory, "branding.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }

        [Test]
        public void DefaultProfileHasSafeEditableBrandingValues()
        {
            CompanyBrandingProfile profile = CompanyBrandingProfileFile.CreateDefault();
            Assert.That(CompanyBrandingProfileFile.Validate(profile, out string error), Is.True, error);
            Assert.That(profile.companyName, Is.Not.Empty);
            Assert.That(profile.logoId, Is.Not.Empty);
            Assert.That(profile.primaryColorHex, Does.Match("^#[0-9A-Fa-f]{6}$"));
            Assert.That(profile.secondaryColorHex, Does.Match("^#[0-9A-Fa-f]{6}$"));
        }

        [Test]
        public void BrandingRoundTripsNameLogoAndColors()
        {
            CompanyBrandingProfile profile = new CompanyBrandingProfile
            {
                companyName = "Northern Haulage",
                logoId = "badge_03",
                primaryColorHex = "#123ABC",
                secondaryColorHex = "#101820"
            };

            Assert.That(CompanyBrandingProfileFile.TrySave(path, profile, out string saveError), Is.True, saveError);
            Assert.That(CompanyBrandingProfileFile.TryLoad(path, out CompanyBrandingProfile loaded,
                out string loadError), Is.True, loadError);
            Assert.That(loaded.companyName, Is.EqualTo(profile.companyName));
            Assert.That(loaded.logoId, Is.EqualTo(profile.logoId));
            Assert.That(loaded.primaryColorHex, Is.EqualTo(profile.primaryColorHex));
            Assert.That(loaded.secondaryColorHex, Is.EqualTo(profile.secondaryColorHex));
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("This company name is much too long to fit")]
        public void InvalidCompanyNamesAreRejected(string name)
        {
            CompanyBrandingProfile profile = CompanyBrandingProfileFile.CreateDefault();
            profile.companyName = name;
            Assert.That(CompanyBrandingProfileFile.Validate(profile, out _), Is.False);
        }

        [Test]
        public void InvalidLogoKeyAndColorAreRejected()
        {
            CompanyBrandingProfile profile = CompanyBrandingProfileFile.CreateDefault();
            profile.logoId = "../external-image";
            Assert.That(CompanyBrandingProfileFile.Validate(profile, out _), Is.False);

            profile = CompanyBrandingProfileFile.CreateDefault();
            profile.primaryColorHex = "orange";
            Assert.That(CompanyBrandingProfileFile.Validate(profile, out _), Is.False);
        }

        [Test]
        public void CorruptPrimarySaveRecoversPreviousBrandingBackup()
        {
            CompanyBrandingProfile first = CompanyBrandingProfileFile.CreateDefault();
            first.companyName = "First Company";
            Assert.That(CompanyBrandingProfileFile.TrySave(path, first, out string firstError), Is.True, firstError);

            CompanyBrandingProfile second = CompanyBrandingProfileFile.CreateDefault();
            second.companyName = "Second Company";
            Assert.That(CompanyBrandingProfileFile.TrySave(path, second, out string secondError), Is.True, secondError);
            File.WriteAllText(path, "{ broken");

            Assert.That(CompanyBrandingProfileFile.TryLoad(path, out CompanyBrandingProfile recovered,
                out string loadError), Is.True, loadError);
            Assert.That(recovered.companyName, Is.EqualTo("First Company"));
            Assert.That(loadError, Does.Contain("recovered"));
        }
    }
}
