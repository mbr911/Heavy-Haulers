using UnityEngine;
using UnityEngine.UI;
using HeavyHaulers.Audio;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Binds the Settings screen to the existing language, graphics and HUD layout systems.
    /// Master volume uses Unity's global AudioListener and is stored separately from career data.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SettingsScreenUI : MonoBehaviour
    {
        private const string SoundPreferenceKey = "HeavyHaulers.Settings.MasterVolume.v1";

        [Header("Language")]
        [SerializeField] private Button arabicButton;
        [SerializeField] private Button englishButton;
        [SerializeField] private PlayerLanguageSelectionUI languageSelection;

        [Header("Graphics")]
        [SerializeField] private MobileGraphicsSettings graphicsSettings;
        [SerializeField] private Button lowGraphicsButton;
        [SerializeField] private Button mediumGraphicsButton;
        [SerializeField] private Button highGraphicsButton;
        [SerializeField] private Button ultraGraphicsButton;
        [Header("Frame pacing")]
        [SerializeField] private Button fps30Button;
        [SerializeField] private Button fps45Button;
        [SerializeField] private Button fps60Button;
        [SerializeField] private Button fps90Button;
        [SerializeField] private Button fps120Button;

        [Header("Sound")]
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Slider engineVolumeSlider;
        [SerializeField] private Slider effectsVolumeSlider;
        [SerializeField] private Slider ambienceVolumeSlider;

        [Header("Driving controls")]
        [SerializeField] private HudLayoutEditorUI hudLayoutEditor;
        [SerializeField] private GameObject hudLayoutEditorPanel;
        [SerializeField] private Button editLayoutButton;
        [SerializeField] private Button closeLayoutButton;
        [SerializeField] private Button resetLayoutButton;

        [SerializeField] private Text feedbackLabel;
        [SerializeField] private CompanyCareerScreenRouter screenRouter;

        private void Awake()
        {
            if (graphicsSettings == null)
                graphicsSettings = FindAnyObjectByType<MobileGraphicsSettings>();
            if (languageSelection == null)
                languageSelection = FindAnyObjectByType<PlayerLanguageSelectionUI>();
            if (hudLayoutEditor == null)
                hudLayoutEditor = FindAnyObjectByType<HudLayoutEditorUI>();

            if (hudLayoutEditorPanel != null)
                hudLayoutEditorPanel.SetActive(false);
        }

        private void OnEnable()
        {
            BindEvents();
            RefreshGraphicsSelection();
            RefreshFrameRateSelection();
            RefreshLanguageSelection();

            float volume = PlayerPrefs.HasKey(SoundPreferenceKey)
                ? Mathf.Clamp01(PlayerPrefs.GetFloat(SoundPreferenceKey, 1f))
                : 1f;
            AudioListener.volume = volume;
            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.SetValueWithoutNotify(volume);
                masterVolumeSlider.minValue = 0f;
                masterVolumeSlider.maxValue = 1f;
            }

            if (engineVolumeSlider != null) engineVolumeSlider.SetValueWithoutNotify(AudioCategoryPreferences.GetVolume(AudioCategory.Engine));
            if (effectsVolumeSlider != null) effectsVolumeSlider.SetValueWithoutNotify(AudioCategoryPreferences.GetVolume(AudioCategory.Effects));
            if (ambienceVolumeSlider != null) ambienceVolumeSlider.SetValueWithoutNotify(AudioCategoryPreferences.GetVolume(AudioCategory.Ambience));

            LocalizeControls();
        }

        private void OnDisable()
        {
            UnbindEvents();
            if (hudLayoutEditor != null)
                hudLayoutEditor.SetEditMode(false);
        }

        public void ReturnToPreviousScreen()
        {
            if (screenRouter != null)
                screenRouter.ReturnToPreviousPanel();
        }

        public void SelectArabic()
        {
            bool saved = languageSelection != null
                ? SaveLanguage(PlayerInterfaceLanguage.Arabic)
                : PlayerTextLocalization.SetLanguage(PlayerInterfaceLanguage.Arabic, out _);
            if (saved)
            {
                RefreshLanguageSelection();
                SetFeedback("settings.feedback.language_saved");
            }
        }

        public void SelectEnglish()
        {
            bool saved = languageSelection != null
                ? SaveLanguage(PlayerInterfaceLanguage.English)
                : PlayerTextLocalization.SetLanguage(PlayerInterfaceLanguage.English, out _);
            if (saved)
            {
                RefreshLanguageSelection();
                SetFeedback("settings.feedback.language_saved");
            }
        }

        public void SelectLowGraphics() => ApplyGraphicsPreset(MobileGraphicsPreset.Low);
        public void SelectMediumGraphics() => ApplyGraphicsPreset(MobileGraphicsPreset.Medium);
        public void SelectHighGraphics() => ApplyGraphicsPreset(MobileGraphicsPreset.High);
        public void SelectUltraGraphics() => ApplyGraphicsPreset(MobileGraphicsPreset.Ultra);
        public void SelectFrameRate30() => ApplyFrameRate(30);
        public void SelectFrameRate45() => ApplyFrameRate(45);
        public void SelectFrameRate60() => ApplyFrameRate(60);
        public void SelectFrameRate90() => ApplyFrameRate(90);
        public void SelectFrameRate120() => ApplyFrameRate(120);

        private void ApplyFrameRate(int frameRate)
        {
            if (graphicsSettings == null)
                graphicsSettings = FindAnyObjectByType<MobileGraphicsSettings>();
            if (graphicsSettings == null || !graphicsSettings.SetTargetFrameRate(frameRate))
            {
                SetFeedback("settings.feedback.frame_rate_unavailable");
                return;
            }

            RefreshFrameRateSelection();
            SetFeedback("settings.feedback.frame_rate_saved");
        }

        private void RefreshFrameRateSelection()
        {
            if (graphicsSettings == null)
                return;

            int activeRate = graphicsSettings.TargetFrameRate;
            SetSelected(fps30Button, activeRate == 30);
            SetSelected(fps45Button, activeRate == 45);
            SetSelected(fps60Button, activeRate == 60);
            SetSelected(fps90Button, activeRate == 90);
            SetSelected(fps120Button, activeRate == 120);
        }

        public void SetMasterVolume(float value)
        {
            value = Mathf.Clamp01(value);
            AudioListener.volume = value;
            PlayerPrefs.SetFloat(SoundPreferenceKey, value);
            PlayerPrefs.Save();
            SetFeedback("settings.feedback.sound_saved");
        }

        public void SetEngineVolume(float value) => AudioCategoryPreferences.SetVolume(AudioCategory.Engine, value);
        public void SetEffectsVolume(float value) => AudioCategoryPreferences.SetVolume(AudioCategory.Effects, value);
        public void SetAmbienceVolume(float value) => AudioCategoryPreferences.SetVolume(AudioCategory.Ambience, value);

        public void OpenHudLayoutEditor()
        {
            if (hudLayoutEditor == null || hudLayoutEditorPanel == null)
            {
                SetFeedback("settings.feedback.layout_unavailable");
                return;
            }

            hudLayoutEditorPanel.SetActive(true);
            hudLayoutEditor.SetEditMode(true);
            SetFeedback("settings.feedback.layout_open");
        }

        public void CloseHudLayoutEditor()
        {
            if (hudLayoutEditor != null)
                hudLayoutEditor.SetEditMode(false);
            if (hudLayoutEditorPanel != null)
                hudLayoutEditorPanel.SetActive(false);
            SetFeedback("settings.feedback.layout_closed");
        }

        public void ResetHudLayout()
        {
            if (hudLayoutEditor == null)
            {
                SetFeedback("settings.feedback.layout_unavailable");
                return;
            }

            if (!hudLayoutEditor.enabled)
                return;

            if (hudLayoutEditorPanel != null && !hudLayoutEditorPanel.activeInHierarchy)
                OpenHudLayoutEditor();

            hudLayoutEditor.ResetLayout();
        }

        private bool SaveLanguage(PlayerInterfaceLanguage language)
        {
            if (language == PlayerInterfaceLanguage.Arabic)
                languageSelection.SelectArabic();
            else
                languageSelection.SelectEnglish();
            return PlayerTextLocalization.CurrentLanguage == language;
        }

        private void ApplyGraphicsPreset(MobileGraphicsPreset preset)
        {
            if (graphicsSettings == null)
                graphicsSettings = FindAnyObjectByType<MobileGraphicsSettings>();
            if (graphicsSettings == null)
                return;

            graphicsSettings.ApplyPreset(preset);
            RefreshGraphicsSelection();
            RefreshFrameRateSelection();
            SetFeedback("settings.feedback.graphics_saved");
        }

        private void RefreshGraphicsSelection()
        {
            if (graphicsSettings == null)
                return;

            SetSelected(lowGraphicsButton, graphicsSettings.ActivePreset == MobileGraphicsPreset.Low);
            SetSelected(mediumGraphicsButton, graphicsSettings.ActivePreset == MobileGraphicsPreset.Medium);
            SetSelected(highGraphicsButton, graphicsSettings.ActivePreset == MobileGraphicsPreset.High);
            SetSelected(ultraGraphicsButton, graphicsSettings.ActivePreset == MobileGraphicsPreset.Ultra);
        }

        private void RefreshLanguageSelection()
        {
            PlayerInterfaceLanguage current = PlayerTextLocalization.CurrentLanguage;
            SetSelected(arabicButton, current == PlayerInterfaceLanguage.Arabic);
            SetSelected(englishButton, current == PlayerInterfaceLanguage.English);
        }

        private void LocalizeControls()
        {
            SetButtonLabel(arabicButton, "language.arabic");
            SetButtonLabel(englishButton, "language.english");
            SetButtonLabel(lowGraphicsButton, "Low");
            SetButtonLabel(mediumGraphicsButton, "Medium");
            SetButtonLabel(highGraphicsButton, "High");
            SetButtonLabel(ultraGraphicsButton, "Ultra");
            SetButtonLabel(editLayoutButton, "Edit button layout");
            SetButtonLabel(closeLayoutButton, "Back");
            SetButtonLabel(resetLayoutButton, "Reset layout");
        }

        private void BindEvents()
        {
            if (arabicButton != null) arabicButton.onClick.AddListener(SelectArabic);
            if (englishButton != null) englishButton.onClick.AddListener(SelectEnglish);
            if (lowGraphicsButton != null) lowGraphicsButton.onClick.AddListener(SelectLowGraphics);
            if (mediumGraphicsButton != null) mediumGraphicsButton.onClick.AddListener(SelectMediumGraphics);
            if (highGraphicsButton != null) highGraphicsButton.onClick.AddListener(SelectHighGraphics);
            if (ultraGraphicsButton != null) ultraGraphicsButton.onClick.AddListener(SelectUltraGraphics);
            if (fps30Button != null) fps30Button.onClick.AddListener(SelectFrameRate30);
            if (fps45Button != null) fps45Button.onClick.AddListener(SelectFrameRate45);
            if (fps60Button != null) fps60Button.onClick.AddListener(SelectFrameRate60);
            if (fps90Button != null) fps90Button.onClick.AddListener(SelectFrameRate90);
            if (fps120Button != null) fps120Button.onClick.AddListener(SelectFrameRate120);
            if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
            if (engineVolumeSlider != null) engineVolumeSlider.onValueChanged.AddListener(SetEngineVolume);
            if (effectsVolumeSlider != null) effectsVolumeSlider.onValueChanged.AddListener(SetEffectsVolume);
            if (ambienceVolumeSlider != null) ambienceVolumeSlider.onValueChanged.AddListener(SetAmbienceVolume);
            if (editLayoutButton != null) editLayoutButton.onClick.AddListener(OpenHudLayoutEditor);
            if (closeLayoutButton != null) closeLayoutButton.onClick.AddListener(CloseHudLayoutEditor);
            if (resetLayoutButton != null) resetLayoutButton.onClick.AddListener(ResetHudLayout);
        }

        private void UnbindEvents()
        {
            if (arabicButton != null) arabicButton.onClick.RemoveListener(SelectArabic);
            if (englishButton != null) englishButton.onClick.RemoveListener(SelectEnglish);
            if (lowGraphicsButton != null) lowGraphicsButton.onClick.RemoveListener(SelectLowGraphics);
            if (mediumGraphicsButton != null) mediumGraphicsButton.onClick.RemoveListener(SelectMediumGraphics);
            if (highGraphicsButton != null) highGraphicsButton.onClick.RemoveListener(SelectHighGraphics);
            if (ultraGraphicsButton != null) ultraGraphicsButton.onClick.RemoveListener(SelectUltraGraphics);
            if (fps30Button != null) fps30Button.onClick.RemoveListener(SelectFrameRate30);
            if (fps45Button != null) fps45Button.onClick.RemoveListener(SelectFrameRate45);
            if (fps60Button != null) fps60Button.onClick.RemoveListener(SelectFrameRate60);
            if (fps90Button != null) fps90Button.onClick.RemoveListener(SelectFrameRate90);
            if (fps120Button != null) fps120Button.onClick.RemoveListener(SelectFrameRate120);
            if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.RemoveListener(SetMasterVolume);
            if (engineVolumeSlider != null) engineVolumeSlider.onValueChanged.RemoveListener(SetEngineVolume);
            if (effectsVolumeSlider != null) effectsVolumeSlider.onValueChanged.RemoveListener(SetEffectsVolume);
            if (ambienceVolumeSlider != null) ambienceVolumeSlider.onValueChanged.RemoveListener(SetAmbienceVolume);
            if (editLayoutButton != null) editLayoutButton.onClick.RemoveListener(OpenHudLayoutEditor);
            if (closeLayoutButton != null) closeLayoutButton.onClick.RemoveListener(CloseHudLayoutEditor);
            if (resetLayoutButton != null) resetLayoutButton.onClick.RemoveListener(ResetHudLayout);
        }

        private static void SetSelected(Button button, bool selected)
        {
            if (button != null)
                button.interactable = !selected;
        }

        private static void SetButtonLabel(Button button, string key)
        {
            if (button != null)
                PlayerTextLocalization.Set(button.GetComponentInChildren<Text>(), key);
        }

        private void SetFeedback(string key)
        {
            if (feedbackLabel != null)
                PlayerTextLocalization.Set(feedbackLabel, key);
        }
    }
}
