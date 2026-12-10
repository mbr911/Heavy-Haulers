using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    /// <summary>
    /// Connects legacy Unity UI controls to the HUD layout customization profile.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HudLayoutEditorUI : MonoBehaviour
    {
        [SerializeField] private HudLayoutCustomizer layoutCustomizer;
        [SerializeField] private Dropdown controlSelector;
        [SerializeField] private Slider widthSlider;
        [SerializeField] private Slider heightSlider;
        [SerializeField] private Slider opacitySlider;
        [SerializeField] private Button editModeButton;
        [SerializeField] private Button moveLeftButton;
        [SerializeField] private Button moveRightButton;
        [SerializeField] private Button moveUpButton;
        [SerializeField] private Button moveDownButton;
        [SerializeField] private Button saveButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private Text editModeLabel;
        [SerializeField] private Text feedbackLabel;

        private readonly List<string> controlIds = new List<string>();
        private bool editMode;

        private void OnEnable()
        {
            BindEvents();
            PlayerTextLocalization.LanguageChanged += PopulateControlSelector;
            PopulateControlSelector();
            SetEditMode(false);
        }

        private void OnDisable()
        {
            UnbindEvents();
            PlayerTextLocalization.LanguageChanged -= PopulateControlSelector;
            if (layoutCustomizer != null)
                layoutCustomizer.SetCustomizationEnabled(false);
        }

        public void ToggleEditMode()
        {
            SetEditMode(!editMode);
        }

        public void SetEditMode(bool enabled)
        {
            editMode = enabled && layoutCustomizer != null;
            if (layoutCustomizer != null)
                layoutCustomizer.SetCustomizationEnabled(editMode);

            SetButtonState(moveLeftButton, editMode);
            SetButtonState(moveRightButton, editMode);
            SetButtonState(moveUpButton, editMode);
            SetButtonState(moveDownButton, editMode);
            SetButtonState(saveButton, editMode);
            SetButtonState(resetButton, editMode);
            SetButtonState(controlSelector, editMode);
            SetButtonState(widthSlider, editMode);
            SetButtonState(heightSlider, editMode);
            SetButtonState(opacitySlider, editMode);

            if (editMode && controlIds.Count > 0)
                SelectControl(controlSelector == null ? 0 : controlSelector.value);

            SetText(editModeLabel, editMode ? "Finish HUD layout" : "Customize HUD");
            SetText(feedbackLabel, editMode
                ? "Select a control, then adjust its size and opacity or move it."
                : string.Empty);
        }

        public void PopulateControlSelector()
        {
            controlIds.Clear();
            if (layoutCustomizer == null || controlSelector == null)
                return;

            string[] registered = layoutCustomizer.GetRegisteredControlIds();
            var options = new List<Dropdown.OptionData>();
            for (int i = 0; i < registered.Length; i++)
            {
                controlIds.Add(registered[i]);
                options.Add(new Dropdown.OptionData(PlayerTextLocalization.Resolve(registered[i])));
            }

            controlSelector.ClearOptions();
            controlSelector.AddOptions(options);
            controlSelector.SetValueWithoutNotify(0);
            controlSelector.interactable = editMode && controlIds.Count > 0;

            if (controlIds.Count > 0 && editMode)
                SelectControl(0);
            else
                SetSelectionControlsEnabled(false);
        }

        public void SelectControl(int index)
        {
            if (!editMode || layoutCustomizer == null ||
                index < 0 || index >= controlIds.Count)
            {
                SetSelectionControlsEnabled(false);
                return;
            }

            if (!layoutCustomizer.SelectControl(controlIds[index]) ||
                !layoutCustomizer.TryGetControlLayout(
                    controlIds[index], out Vector2 size, out float opacity))
            {
                SetText(feedbackLabel, "The selected HUD control is not configured.");
                SetSelectionControlsEnabled(false);
                return;
            }

            if (widthSlider != null)
                widthSlider.SetValueWithoutNotify(size.x);
            if (heightSlider != null)
                heightSlider.SetValueWithoutNotify(size.y);
            if (opacitySlider != null)
                opacitySlider.SetValueWithoutNotify(opacity);

            SetSelectionControlsEnabled(true);
        }

        public void SaveLayout()
        {
            if (!editMode || layoutCustomizer == null)
                return;

            layoutCustomizer.SaveLayout();
            SetText(feedbackLabel, "HUD layout saved.");
        }

        public void ResetLayout()
        {
            if (!editMode || layoutCustomizer == null)
                return;

            layoutCustomizer.ResetLayout();
            SelectControl(controlSelector == null ? 0 : controlSelector.value);
            SetText(feedbackLabel, "Saved HUD layout cleared. Default scene positions restored.");
        }

        private void BindEvents()
        {
            if (editModeButton != null)
                editModeButton.onClick.AddListener(ToggleEditMode);
            if (controlSelector != null)
                controlSelector.onValueChanged.AddListener(SelectControl);
            if (widthSlider != null)
                widthSlider.onValueChanged.AddListener(SetWidth);
            if (heightSlider != null)
                heightSlider.onValueChanged.AddListener(SetHeight);
            if (opacitySlider != null)
                opacitySlider.onValueChanged.AddListener(SetOpacity);
            if (moveLeftButton != null)
                moveLeftButton.onClick.AddListener(MoveLeft);
            if (moveRightButton != null)
                moveRightButton.onClick.AddListener(MoveRight);
            if (moveUpButton != null)
                moveUpButton.onClick.AddListener(MoveUp);
            if (moveDownButton != null)
                moveDownButton.onClick.AddListener(MoveDown);
            if (saveButton != null)
                saveButton.onClick.AddListener(SaveLayout);
            if (resetButton != null)
                resetButton.onClick.AddListener(ResetLayout);
        }

        private void UnbindEvents()
        {
            if (editModeButton != null)
                editModeButton.onClick.RemoveListener(ToggleEditMode);
            if (controlSelector != null)
                controlSelector.onValueChanged.RemoveListener(SelectControl);
            if (widthSlider != null)
                widthSlider.onValueChanged.RemoveListener(SetWidth);
            if (heightSlider != null)
                heightSlider.onValueChanged.RemoveListener(SetHeight);
            if (opacitySlider != null)
                opacitySlider.onValueChanged.RemoveListener(SetOpacity);
            if (moveLeftButton != null)
                moveLeftButton.onClick.RemoveListener(MoveLeft);
            if (moveRightButton != null)
                moveRightButton.onClick.RemoveListener(MoveRight);
            if (moveUpButton != null)
                moveUpButton.onClick.RemoveListener(MoveUp);
            if (moveDownButton != null)
                moveDownButton.onClick.RemoveListener(MoveDown);
            if (saveButton != null)
                saveButton.onClick.RemoveListener(SaveLayout);
            if (resetButton != null)
                resetButton.onClick.RemoveListener(ResetLayout);
        }

        private void SetWidth(float value)
        {
            if (editMode && layoutCustomizer != null)
                layoutCustomizer.SetSelectedWidth(value);
        }

        private void SetHeight(float value)
        {
            if (editMode && layoutCustomizer != null)
                layoutCustomizer.SetSelectedHeight(value);
        }

        private void SetOpacity(float value)
        {
            if (editMode && layoutCustomizer != null)
                layoutCustomizer.SetSelectedOpacity(value);
        }

        private void MoveLeft() => Move(Vector2.left);
        private void MoveRight() => Move(Vector2.right);
        private void MoveUp() => Move(Vector2.up);
        private void MoveDown() => Move(Vector2.down);

        private void Move(Vector2 direction)
        {
            if (editMode && layoutCustomizer != null)
                layoutCustomizer.NudgeSelected(direction);
        }

        private void SetSelectionControlsEnabled(bool enabled)
        {
            if (widthSlider != null) widthSlider.interactable = enabled && editMode;
            if (heightSlider != null) heightSlider.interactable = enabled && editMode;
            if (opacitySlider != null) opacitySlider.interactable = enabled && editMode;
            if (moveLeftButton != null) moveLeftButton.interactable = enabled && editMode;
            if (moveRightButton != null) moveRightButton.interactable = enabled && editMode;
            if (moveUpButton != null) moveUpButton.interactable = enabled && editMode;
            if (moveDownButton != null) moveDownButton.interactable = enabled && editMode;
        }

        private static void SetButtonState(Button button, bool enabled)
        {
            if (button != null)
                button.interactable = enabled;
        }

        private static void SetButtonState(Selectable selectable, bool enabled)
        {
            if (selectable != null)
                selectable.interactable = enabled;
        }

        private static void SetText(Text target, string value)
        {
            if (target != null)
                PlayerTextLocalization.Set(target, value);
        }
    }
}