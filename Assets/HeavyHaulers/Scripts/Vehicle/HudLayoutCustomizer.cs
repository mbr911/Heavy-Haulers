using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    [Serializable]
    public sealed class HudLayoutControl
    {
        public string id;
        public RectTransform target;
        public CanvasGroup canvasGroup;
        public Graphic graphic;
        public Vector2 minimumSize = new Vector2(48f, 48f);
        public Vector2 maximumSize = new Vector2(320f, 320f);
    }

    [Serializable]
    internal sealed class HudLayoutEntry
    {
        public string id;
        public Vector2 anchoredPosition;
        public Vector2 sizeDelta;
        [Range(0f, 1f)] public float opacity = 1f;
    }

    [Serializable]
    internal sealed class HudLayoutProfile
    {
        public int version = 1;
        public List<HudLayoutEntry> controls = new List<HudLayoutEntry>();
    }

    /// <summary>
    /// Runtime layout customization and persistence for touch HUD controls.
    /// Safety and availability remain owned by the vehicle control systems.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HudLayoutCustomizer : MonoBehaviour
    {
        [SerializeField] private string profileId = "default";
        [SerializeField] private List<HudLayoutControl> controls = new List<HudLayoutControl>();
        [SerializeField] private bool applySavedLayoutOnEnable = true;
        [SerializeField, Min(0f)] private float nudgeStep = 12f;

        private const int CurrentVersion = 1;
        private const string PreferencePrefix = "HeavyHaulers.HudLayout.";
        private string SelectedControlId { get; set; }
        private readonly List<HudLayoutEntry> defaultLayout = new List<HudLayoutEntry>();

        public bool IsCustomizationEnabled { get; private set; }
        public string SelectedId => SelectedControlId;

        private void Awake()
        {
            CaptureDefaultLayout();
        }

        private void OnEnable()
        {
            if (applySavedLayoutOnEnable)
                LoadLayout();
        }

        public void CaptureDefaultLayout()
        {
            defaultLayout.Clear();
            for (int i = 0; i < controls.Count; i++)
            {
                HudLayoutControl control = controls[i];
                if (!IsUsable(control))
                    continue;

                defaultLayout.Add(new HudLayoutEntry
                {
                    id = control.id,
                    anchoredPosition = control.target.anchoredPosition,
                    sizeDelta = control.target.sizeDelta,
                    opacity = GetOpacity(control)
                });
            }
        }

        public void SetCustomizationEnabled(bool enabled)
        {
            IsCustomizationEnabled = enabled;
            if (!enabled)
                SelectedControlId = null;
        }

        public bool SelectControl(string controlId)
        {
            if (!IsCustomizationEnabled || FindControl(controlId) == null)
                return false;

            SelectedControlId = controlId;
            return true;
        }

        public string[] GetRegisteredControlIds()
        {
            var ids = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < controls.Count; i++)
            {
                HudLayoutControl control = controls[i];
                if (IsUsable(control) && seen.Add(control.id))
                    ids.Add(control.id);
            }

            return ids.ToArray();
        }

        public bool TryGetControlLayout(string controlId, out Vector2 size, out float opacity)
        {
            size = Vector2.zero;
            opacity = 1f;
            HudLayoutControl control = FindControl(controlId);
            if (!IsUsable(control))
                return false;

            size = control.target.sizeDelta;
            opacity = GetOpacity(control);
            return true;
        }

        // Void wrappers are provided for standard Unity Button and UnityEvent bindings.
        public void SetCustomizationMode(bool enabled) => SetCustomizationEnabled(enabled);
        public void SelectControlFromUI(string controlId) => SelectControl(controlId);
        public void SaveLayoutFromUI() => SaveLayout();
        public void ResetLayoutFromUI() => ResetLayout();
        public void MoveSelectedLeft() => NudgeSelected(Vector2.left);
        public void MoveSelectedRight() => NudgeSelected(Vector2.right);
        public void MoveSelectedUp() => NudgeSelected(Vector2.up);
        public void MoveSelectedDown() => NudgeSelected(Vector2.down);

        public void SetSelectedWidth(float width)
        {
            HudLayoutControl control = GetSelectedControl();
            if (control != null)
                SetSelectedSize(new Vector2(width, control.target.sizeDelta.y));
        }

        public void SetSelectedHeight(float height)
        {
            HudLayoutControl control = GetSelectedControl();
            if (control != null)
                SetSelectedSize(new Vector2(control.target.sizeDelta.x, height));
        }

        public bool NudgeSelected(Vector2 direction)
        {
            HudLayoutControl control = GetSelectedControl();
            if (control == null || !IsCustomizationEnabled)
                return false;

            control.target.anchoredPosition += direction * Mathf.Max(0f, nudgeStep);
            return true;
        }

        public bool SetSelectedPosition(Vector2 anchoredPosition)
        {
            HudLayoutControl control = GetSelectedControl();
            if (control == null || !IsCustomizationEnabled || !IsFinite(anchoredPosition))
                return false;

            control.target.anchoredPosition = anchoredPosition;
            return true;
        }

        public bool SetSelectedSize(Vector2 size)
        {
            HudLayoutControl control = GetSelectedControl();
            if (control == null || !IsCustomizationEnabled || !IsFinite(size))
                return false;

            Vector2 min = Vector2.Max(Vector2.one, control.minimumSize);
            Vector2 max = Vector2.Max(min, control.maximumSize);
            control.target.sizeDelta = new Vector2(
                Mathf.Clamp(size.x, min.x, max.x),
                Mathf.Clamp(size.y, min.y, max.y));
            return true;
        }

        public bool SetSelectedOpacity(float opacity)
        {
            HudLayoutControl control = GetSelectedControl();
            if (control == null || !IsCustomizationEnabled || float.IsNaN(opacity) || float.IsInfinity(opacity))
                return false;

            opacity = Mathf.Clamp01(opacity);
            if (control.canvasGroup != null)
                control.canvasGroup.alpha = opacity;
            else if (control.graphic != null)
            {
                Color color = control.graphic.color;
                color.a = opacity;
                control.graphic.color = color;
            }
            else
                return false;

            return true;
        }

        public void SaveLayout()
        {
            HudLayoutProfile profile = new HudLayoutProfile { version = CurrentVersion };
            for (int i = 0; i < controls.Count; i++)
            {
                HudLayoutControl control = controls[i];
                if (!IsUsable(control))
                    continue;

                profile.controls.Add(new HudLayoutEntry
                {
                    id = control.id,
                    anchoredPosition = control.target.anchoredPosition,
                    sizeDelta = control.target.sizeDelta,
                    opacity = GetOpacity(control)
                });
            }

            PlayerPrefs.SetString(GetPreferenceKey(), JsonUtility.ToJson(profile));
            PlayerPrefs.Save();
        }

        public bool LoadLayout()
        {
            string key = GetPreferenceKey();
            if (!PlayerPrefs.HasKey(key))
                return false;

            HudLayoutProfile profile;
            try
            {
                profile = JsonUtility.FromJson<HudLayoutProfile>(PlayerPrefs.GetString(key));
            }
            catch
            {
                return false;
            }

            if (profile == null || profile.version != CurrentVersion || profile.controls == null)
                return false;

            bool appliedAny = false;
            for (int i = 0; i < profile.controls.Count; i++)
            {
                HudLayoutEntry entry = profile.controls[i];
                HudLayoutControl control = FindControl(entry.id);
                if (control == null || !IsUsable(control) ||
                    !IsFinite(entry.anchoredPosition) || !IsFinite(entry.sizeDelta))
                    continue;

                control.target.anchoredPosition = entry.anchoredPosition;
                Vector2 min = Vector2.Max(Vector2.one, control.minimumSize);
                Vector2 max = Vector2.Max(min, control.maximumSize);
                control.target.sizeDelta = new Vector2(
                    Mathf.Clamp(entry.sizeDelta.x, min.x, max.x),
                    Mathf.Clamp(entry.sizeDelta.y, min.y, max.y));
                ApplyOpacity(control, Mathf.Clamp01(entry.opacity));
                appliedAny = true;
            }

            return appliedAny;
        }

        public void ResetLayout()
        {
            PlayerPrefs.DeleteKey(GetPreferenceKey());
            PlayerPrefs.Save();

            for (int i = 0; i < defaultLayout.Count; i++)
            {
                HudLayoutEntry entry = defaultLayout[i];
                HudLayoutControl control = FindControl(entry.id);
                if (control == null || !IsUsable(control))
                    continue;

                control.target.anchoredPosition = entry.anchoredPosition;
                control.target.sizeDelta = entry.sizeDelta;
                ApplyOpacity(control, entry.opacity);
            }

            SelectedControlId = null;
        }

        private HudLayoutControl GetSelectedControl()
        {
            return FindControl(SelectedControlId);
        }

        private HudLayoutControl FindControl(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return null;

            for (int i = 0; i < controls.Count; i++)
            {
                HudLayoutControl control = controls[i];
                if (control != null && string.Equals(control.id, id, StringComparison.Ordinal))
                    return control;
            }

            return null;
        }

        private static bool IsUsable(HudLayoutControl control)
        {
            return control != null && !string.IsNullOrWhiteSpace(control.id) && control.target != null;
        }

        private static float GetOpacity(HudLayoutControl control)
        {
            if (control.canvasGroup != null)
                return control.canvasGroup.alpha;
            return control.graphic != null ? control.graphic.color.a : 1f;
        }

        private static void ApplyOpacity(HudLayoutControl control, float opacity)
        {
            if (control.canvasGroup != null)
                control.canvasGroup.alpha = opacity;
            else if (control.graphic != null)
            {
                Color color = control.graphic.color;
                color.a = opacity;
                control.graphic.color = color;
            }
        }

        private string GetPreferenceKey()
        {
            string safeId = string.IsNullOrWhiteSpace(profileId) ? "default" : profileId.Trim();
            return PreferencePrefix + safeId;
        }

        private static bool IsFinite(Vector2 value)
        {
            return !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
                   !float.IsNaN(value.y) && !float.IsInfinity(value.y);
        }
    }
}