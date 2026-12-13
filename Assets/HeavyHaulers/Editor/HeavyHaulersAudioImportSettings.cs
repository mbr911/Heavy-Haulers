#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Applies mobile-friendly compression only to curated runtime audio.
    /// Original source recordings are kept untouched in the Source folder.
    /// </summary>
    public sealed class HeavyHaulersAudioImportSettings : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (assetPath == null ||
                !assetPath.Replace('\\', '/').Contains("/HeavyHaulers/Audio/Runtime/"))
                return;

            AudioImporter importer = (AudioImporter)assetImporter;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.68f;
            settings.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
            settings.sampleRateOverride = 32000;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = true;

            string normalizedPath = assetPath.Replace('\\', '/');
            if (normalizedPath.Contains("/Spatial/") || normalizedPath.Contains("/OneShots/") ||
                normalizedPath.Contains("/Engine/") || normalizedPath.Contains("/Road/") ||
                normalizedPath.Contains("/Effects/") || normalizedPath.Contains("/Mechanical/") ||
                normalizedPath.Contains("/Materials/") || normalizedPath.Contains("/UI/"))
                importer.forceToMono = true;
        }
    }
}
#endif
