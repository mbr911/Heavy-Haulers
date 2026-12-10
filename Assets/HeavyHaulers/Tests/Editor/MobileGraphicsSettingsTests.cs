using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class MobileGraphicsSettingsTests
    {
        private GameObject settingsObject;
        private MobileGraphicsSettings settings;
        private int originalFrameRate;
        private int originalVSync;
        private float originalShadowDistance;
        private float originalLodBias;
        private int originalAntiAliasing;
        private int originalTextureLimit;
        private AnisotropicFiltering originalAnisotropic;
        private bool originalSoftParticles;
        private bool originalReflectionProbes;

        [SetUp]
        public void SetUp()
        {
            originalFrameRate = Application.targetFrameRate;
            originalVSync = QualitySettings.vSyncCount;
            originalShadowDistance = QualitySettings.shadowDistance;
            originalLodBias = QualitySettings.lodBias;
            originalAntiAliasing = QualitySettings.antiAliasing;
            originalTextureLimit = QualitySettings.globalTextureMipmapLimit;
            originalAnisotropic = QualitySettings.anisotropicFiltering;
            originalSoftParticles = QualitySettings.softParticles;
            originalReflectionProbes = QualitySettings.realtimeReflectionProbes;

            PlayerPrefs.DeleteKey("HeavyHaulers.MobileGraphics.v1");
            settingsObject = new GameObject("MobileGraphicsSettingsTest");
            settingsObject.SetActive(false);
            settings = settingsObject.AddComponent<MobileGraphicsSettings>();
            settingsObject.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey("HeavyHaulers.MobileGraphics.v1");
            PlayerPrefs.Save();

            if (settingsObject != null)
                Object.DestroyImmediate(settingsObject);

            Application.targetFrameRate = originalFrameRate;
            QualitySettings.vSyncCount = originalVSync;
            QualitySettings.shadowDistance = originalShadowDistance;
            QualitySettings.lodBias = originalLodBias;
            QualitySettings.antiAliasing = originalAntiAliasing;
            QualitySettings.globalTextureMipmapLimit = originalTextureLimit;
            QualitySettings.anisotropicFiltering = originalAnisotropic;
            QualitySettings.softParticles = originalSoftParticles;
            QualitySettings.realtimeReflectionProbes = originalReflectionProbes;
        }

        [Test]
        public void PresetsApplyExpectedMobilePerformanceBudgets()
        {
            settings.ApplyPreset(MobileGraphicsPreset.Low);
            Assert.AreEqual(30, settings.TargetFrameRate);
            Assert.AreEqual(0f, QualitySettings.shadowDistance);
            Assert.AreEqual(0, QualitySettings.antiAliasing);
            Assert.AreEqual(2, QualitySettings.globalTextureMipmapLimit);

            settings.ApplyPreset(MobileGraphicsPreset.High);
            Assert.AreEqual(60, settings.TargetFrameRate);
            Assert.AreEqual(55f, QualitySettings.shadowDistance);
            Assert.AreEqual(2, QualitySettings.antiAliasing);
            Assert.AreEqual(0, QualitySettings.globalTextureMipmapLimit);
            Assert.IsTrue(QualitySettings.softParticles);
        }

        [Test]
        public void ManualSettingsRejectUnsafeValuesAndPersistSupportedValues()
        {
            Assert.IsFalse(settings.SetTargetFrameRate(75));
            Assert.IsFalse(settings.SetShadowDistance(float.NaN));
            Assert.IsFalse(settings.SetLodBias(float.PositiveInfinity));
            Assert.IsFalse(settings.SetAntiAliasing(3));
            Assert.IsFalse(settings.SetTextureLimit(4));

            Assert.IsTrue(settings.SetTargetFrameRate(90));
            Assert.IsTrue(settings.SetShadowDistance(40f));
            Assert.IsTrue(settings.SetLodBias(1.25f));
            Assert.IsTrue(settings.SetAntiAliasing(4));
            Assert.IsTrue(settings.SetTextureLimit(1));
            settings.SetSoftParticles(true);
            settings.SetRealtimeReflectionProbes(false);

            Assert.AreEqual(MobileGraphicsPreset.Custom, settings.ActivePreset);
            Assert.AreEqual(90, Application.targetFrameRate);
            Assert.AreEqual(40f, QualitySettings.shadowDistance);
            Assert.AreEqual(1.25f, QualitySettings.lodBias);
            Assert.AreEqual(4, QualitySettings.antiAliasing);
            Assert.AreEqual(1, QualitySettings.globalTextureMipmapLimit);

            QualitySettings.shadowDistance = 10f;
            Assert.IsTrue(settings.TryLoad());
            Assert.AreEqual(90, Application.targetFrameRate);
            Assert.AreEqual(40f, QualitySettings.shadowDistance);
            Assert.AreEqual(1.25f, QualitySettings.lodBias);
            Assert.AreEqual(4, QualitySettings.antiAliasing);
            Assert.AreEqual(1, QualitySettings.globalTextureMipmapLimit);
            Assert.IsTrue(QualitySettings.softParticles);
            Assert.IsFalse(QualitySettings.realtimeReflectionProbes);
        }

        [Test]
        public void PresetChangePersistsAndCustomValuesRemainIndependent()
        {
            settings.ApplyPreset(MobileGraphicsPreset.Ultra);
            Assert.AreEqual(MobileGraphicsPreset.Ultra, settings.ActivePreset);
            Assert.AreEqual(60, Application.targetFrameRate);
            Assert.AreEqual(90f, QualitySettings.shadowDistance);
            Assert.AreEqual(4, QualitySettings.antiAliasing);
            Assert.AreEqual(AnisotropicFiltering.ForceEnable, QualitySettings.anisotropicFiltering);

            settings.ApplyPreset(MobileGraphicsPreset.Medium);
            Assert.AreEqual(MobileGraphicsPreset.Medium, settings.ActivePreset);
            Assert.AreEqual(45, Application.targetFrameRate);
            Assert.AreEqual(25f, QualitySettings.shadowDistance);
        }
    }
}