using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.CameraSystem
{
    /// <summary>
    /// Persistent gameplay preference for automatically moving the external camera
    /// to the front of the truck while reverse gear is selected.
    /// </summary>
    public static class CameraReverseViewSettings
    {
        private const string SaveKey = "HeavyHaulers.Camera.ReverseFrontView.v1";

        // Preserve the existing rear chase camera behaviour unless the player opts in.
        public static bool ReverseViewOnReverse
        {
            get => PlayerPrefs.GetInt(SaveKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(SaveKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }

    /// <summary>
    /// Bind this component to the reverse-camera Toggle in the in-game settings screen.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CameraReverseViewSettingsToggle : MonoBehaviour
    {
        [SerializeField] private Toggle reverseViewToggle;

        private void OnEnable()
        {
            if (reverseViewToggle == null)
                return;

            reverseViewToggle.SetIsOnWithoutNotify(CameraReverseViewSettings.ReverseViewOnReverse);
            reverseViewToggle.onValueChanged.AddListener(HandleToggleChanged);
        }

        private void OnDisable()
        {
            if (reverseViewToggle != null)
                reverseViewToggle.onValueChanged.RemoveListener(HandleToggleChanged);
        }

        private static void HandleToggleChanged(bool enabled)
        {
            CameraReverseViewSettings.ReverseViewOnReverse = enabled;
        }
    }
}
