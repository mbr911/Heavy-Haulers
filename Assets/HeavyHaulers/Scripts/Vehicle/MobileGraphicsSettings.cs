using System;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    public enum MobileGraphicsPreset
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Ultra = 3,
        Custom = 4
    }

    [Serializable]
    internal sealed class MobileGraphicsSaveData
    {
        public int version = 1;
        public int preset;
        public int targetFrameRate;
        public float shadowDistance;
        public float lodBias;
        public int antiAliasing;
        public int textureLimit;
        public int anisotropicMode;
        public bool softParticles;
        public bool realtimeReflectionProbes;
    }

    /// <summary>
    /// Device-friendly graphics controls using Unity's built-in quality settings.
    /// Render-pipeline-specific render scale is intentionally not assumed here.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MobileGraphicsSettings : MonoBehaviour
    {
        private const string SaveKey = "HeavyHaulers.MobileGraphics.v1";
        private const int SaveVersion = 1;

        [SerializeField] private MobileGraphicsPreset startupPreset = MobileGraphicsPreset.Medium;
        [SerializeField, Range(30, 120)] private int defaultFrameRate = 60;
        [SerializeField, Min(0f)] private float minimumShadowDistance = 0f;
        [SerializeField, Min(0f)] private float maximumShadowDistance = 120f;
        [SerializeField, Min(0.1f)] private float minimumLodBias = 0.5f;
        [SerializeField, Min(0.1f)] private float maximumLodBias = 3f;

        public MobileGraphicsPreset ActivePreset { get; private set; }
        public int TargetFrameRate { get; private set; }
        public float ShadowDistance => QualitySettings.shadowDistance;
        public float LodBias => QualitySettings.lodBias;
        public int AntiAliasing => QualitySettings.antiAliasing;
        public int TextureLimit => QualitySettings.globalTextureMipmapLimit;
        public bool SoftParticles => QualitySettings.softParticles;
        public bool RealtimeReflectionProbes => QualitySettings.realtimeReflectionProbes;

        private void Awake()
        {
            if (!TryLoad())
                ApplyPreset(startupPreset, false);
        }

        public void ApplyPreset(MobileGraphicsPreset preset) => ApplyPreset(preset, true);

        private void ApplyPreset(MobileGraphicsPreset preset, bool save)
        {
            switch (preset)
            {
                case MobileGraphicsPreset.Low:
                    ApplyValues(30, 0f, 0.75f, 0, 2, AnisotropicFiltering.Disable, false, false);
                    break;
                case MobileGraphicsPreset.Medium:
                    ApplyValues(45, 25f, 1f, 2, 1, AnisotropicFiltering.Enable, false, false);
                    break;
                case MobileGraphicsPreset.High:
                    ApplyValues(60, 55f, 1.5f, 2, 0, AnisotropicFiltering.Enable, true, false);
                    break;
                case MobileGraphicsPreset.Ultra:
                    ApplyValues(60, 90f, 2f, 4, 0, AnisotropicFiltering.ForceEnable, true, true);
                    break;
                default:
                    return;
            }

            ActivePreset = preset;
            if (save)
                Save();
        }

        private void ApplyValues(
            int frameRate, float shadowDistance, float lodBias, int antiAliasing,
            int textureLimit, AnisotropicFiltering anisotropic, bool softParticles,
            bool reflectionProbes)
        {
            TargetFrameRate = Mathf.Clamp(frameRate, 30, 120);
            Application.targetFrameRate = TargetFrameRate;
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadowDistance = Mathf.Clamp(
                shadowDistance, minimumShadowDistance, maximumShadowDistance);
            QualitySettings.lodBias = Mathf.Clamp(lodBias, minimumLodBias, maximumLodBias);
            QualitySettings.antiAliasing = antiAliasing;
            QualitySettings.globalTextureMipmapLimit = Mathf.Clamp(textureLimit, 0, 3);
            QualitySettings.anisotropicFiltering = anisotropic;
            QualitySettings.softParticles = softParticles;
            QualitySettings.realtimeReflectionProbes = reflectionProbes;
            QualitySettings.shadows = shadowDistance <= 0f
                ? ShadowQuality.Disable
                : ShadowQuality.All;
        }

        public bool SetTargetFrameRate(int value)
        {
            if (value != 30 && value != 45 && value != 60 && value != 90 && value != 120)
                return false;

            TargetFrameRate = value;
            Application.targetFrameRate = value;
            MarkCustomAndSave();
            return true;
        }

        public bool SetShadowDistance(float value)
        {
            if (!IsFinite(value) || value < minimumShadowDistance || value > maximumShadowDistance)
                return false;

            QualitySettings.shadowDistance = value;
            QualitySettings.shadows = value <= 0f ? ShadowQuality.Disable : ShadowQuality.All;
            MarkCustomAndSave();
            return true;
        }

        public bool SetLodBias(float value)
        {
            if (!IsFinite(value) || value < minimumLodBias || value > maximumLodBias)
                return false;

            QualitySettings.lodBias = value;
            MarkCustomAndSave();
            return true;
        }

        public bool SetAntiAliasing(int value)
        {
            if (value != 0 && value != 2 && value != 4 && value != 8)
                return false;

            QualitySettings.antiAliasing = value;
            MarkCustomAndSave();
            return true;
        }

        public bool SetTextureLimit(int value)
        {
            if (value < 0 || value > 3)
                return false;

            QualitySettings.globalTextureMipmapLimit = value;
            MarkCustomAndSave();
            return true;
        }

        public void SetAnisotropicFiltering(AnisotropicFiltering value)
        {
            QualitySettings.anisotropicFiltering = value;
            MarkCustomAndSave();
        }

        public void SetSoftParticles(bool enabled)
        {
            QualitySettings.softParticles = enabled;
            MarkCustomAndSave();
        }

        public void SetRealtimeReflectionProbes(bool enabled)
        {
            QualitySettings.realtimeReflectionProbes = enabled;
            MarkCustomAndSave();
        }

        public void ResetToStartupPreset()
        {
            ApplyPreset(startupPreset);
        }

        public void Save()
        {
            var data = new MobileGraphicsSaveData
            {
                version = SaveVersion,
                preset = (int)ActivePreset,
                targetFrameRate = TargetFrameRate,
                shadowDistance = QualitySettings.shadowDistance,
                lodBias = QualitySettings.lodBias,
                antiAliasing = QualitySettings.antiAliasing,
                textureLimit = QualitySettings.globalTextureMipmapLimit,
                anisotropicMode = (int)QualitySettings.anisotropicFiltering,
                softParticles = QualitySettings.softParticles,
                realtimeReflectionProbes = QualitySettings.realtimeReflectionProbes
            };

            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public bool TryLoad()
        {
            if (!PlayerPrefs.HasKey(SaveKey))
                return false;

            MobileGraphicsSaveData data;
            try
            {
                data = JsonUtility.FromJson<MobileGraphicsSaveData>(PlayerPrefs.GetString(SaveKey));
            }
            catch
            {
                return false;
            }

            if (data == null || data.version != SaveVersion ||
                !Enum.IsDefined(typeof(MobileGraphicsPreset), data.preset) ||
                data.preset == (int)MobileGraphicsPreset.Custom ||
                !IsSupportedFrameRate(data.targetFrameRate) ||
                !IsFinite(data.shadowDistance) ||
                data.shadowDistance < minimumShadowDistance ||
                data.shadowDistance > maximumShadowDistance ||
                !IsFinite(data.lodBias) || data.lodBias < minimumLodBias ||
                data.lodBias > maximumLodBias ||
                (data.antiAliasing != 0 && data.antiAliasing != 2 &&
                 data.antiAliasing != 4 && data.antiAliasing != 8) ||
                data.textureLimit < 0 || data.textureLimit > 3 ||
                !Enum.IsDefined(typeof(AnisotropicFiltering), data.anisotropicMode))
                return false;

            TargetFrameRate = data.targetFrameRate;
            Application.targetFrameRate = TargetFrameRate;
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadowDistance = data.shadowDistance;
            QualitySettings.shadows = data.shadowDistance <= 0f
                ? ShadowQuality.Disable
                : ShadowQuality.All;
            QualitySettings.lodBias = data.lodBias;
            QualitySettings.antiAliasing = data.antiAliasing;
            QualitySettings.globalTextureMipmapLimit = data.textureLimit;
            QualitySettings.anisotropicFiltering = (AnisotropicFiltering)data.anisotropicMode;
            QualitySettings.softParticles = data.softParticles;
            QualitySettings.realtimeReflectionProbes = data.realtimeReflectionProbes;
            ActivePreset = (MobileGraphicsPreset)data.preset;
            return true;
        }

        private void MarkCustomAndSave()
        {
            ActivePreset = MobileGraphicsPreset.Custom;
            Save();
        }

        private static bool IsSupportedFrameRate(int value) =>
            value == 30 || value == 45 || value == 60 || value == 90 || value == 120;

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}