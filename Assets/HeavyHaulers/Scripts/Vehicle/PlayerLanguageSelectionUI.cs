using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>Connects existing language-selection buttons without changing Canvas layout.</summary>
    public sealed class PlayerLanguageSelectionUI : MonoBehaviour
    {
        [SerializeField] private Button arabicButton;
        [SerializeField] private Button englishButton;

        private void OnEnable()
        {
            if (arabicButton != null) arabicButton.onClick.AddListener(SelectArabic);
            if (englishButton != null) englishButton.onClick.AddListener(SelectEnglish);
            Text arabicLabel = arabicButton == null ? null : arabicButton.GetComponentInChildren<Text>();
            Text englishLabel = englishButton == null ? null : englishButton.GetComponentInChildren<Text>();
            PlayerTextLocalization.Set(arabicLabel, "language.arabic");
            PlayerTextLocalization.Set(englishLabel, "language.english");
        }

        private void OnDisable()
        {
            if (arabicButton != null) arabicButton.onClick.RemoveListener(SelectArabic);
            if (englishButton != null) englishButton.onClick.RemoveListener(SelectEnglish);
        }

        public void SelectArabic()
        {
            PlayerTextLocalization.SetLanguage(PlayerInterfaceLanguage.Arabic, out _);
        }

        public void SelectEnglish()
        {
            PlayerTextLocalization.SetLanguage(PlayerInterfaceLanguage.English, out _);
        }
    }
}
