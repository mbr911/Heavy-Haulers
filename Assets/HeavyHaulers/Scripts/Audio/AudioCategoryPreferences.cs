using UnityEngine;

namespace HeavyHaulers.Audio
{
    public enum AudioCategory
    {
        Engine,
        Effects,
        Ambience,
        Ui
    }

    public static class AudioCategoryPreferences
    {
        private const string KeyPrefix = "HeavyHaulers.AudioCategory.v1.";

        public static float GetVolume(AudioCategory category)
        {
            return Mathf.Clamp01(PlayerPrefs.GetFloat(KeyPrefix + category, 1f));
        }

        public static void SetVolume(AudioCategory category, float value)
        {
            PlayerPrefs.SetFloat(KeyPrefix + category, Mathf.Clamp01(value));
            PlayerPrefs.Save();
        }
    }
}
