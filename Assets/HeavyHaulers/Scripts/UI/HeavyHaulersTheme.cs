using UnityEngine;

namespace HeavyHaulers.UI
{
    /// <summary>Approved Hub visual theme colours (owner-specified hex values).</summary>
    public static class HeavyHaulersTheme
    {
        public static readonly Color Background = new Color(13f / 255f, 20f / 255f, 27f / 255f, 1f);
        public static readonly Color Panel = new Color(24f / 255f, 35f / 255f, 46f / 255f, 1f);
        public static readonly Color PanelAlt = new Color(31f / 255f, 44f / 255f, 57f / 255f, 1f);
        public static readonly Color Line = new Color(43f / 255f, 59f / 255f, 74f / 255f, 1f);
        public static readonly Color Accent = new Color(52f / 255f, 209f / 255f, 176f / 255f, 1f);
        public static readonly Color Accent2 = new Color(1f, 138f / 255f, 61f / 255f, 1f);
        public static readonly Color Text = new Color(232f / 255f, 241f / 255f, 245f / 255f, 1f);
        public static readonly Color Muted = new Color(127f / 255f, 147f / 255f, 163f / 255f, 1f);
        public static readonly Color Danger = new Color(1f, 93f / 255f, 84f / 255f, 1f);

        /// <summary>Dark text colour placed on Accent-filled primary buttons.</summary>
        public static Color OnAccent => Background;

        public static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString(value, out Color color);
            return color;
        }
    }
}
