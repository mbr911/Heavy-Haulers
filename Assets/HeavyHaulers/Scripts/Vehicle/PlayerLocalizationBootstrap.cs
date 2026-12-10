using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    /// <summary>Configures the owner-selectable first-launch interface language.</summary>
    public sealed class PlayerLocalizationBootstrap : MonoBehaviour
    {
        [SerializeField] private PlayerInterfaceLanguage initialLanguage = PlayerInterfaceLanguage.Unselected;

        private void Awake()
        {
            PlayerTextLocalization.ConfigureInitialLanguage(initialLanguage);
        }
    }
}
