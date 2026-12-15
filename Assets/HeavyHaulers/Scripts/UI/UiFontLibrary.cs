using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.UI
{
    /// <summary>
    /// Supplies the font used for player facing text. The reference design uses Cairo, which
    /// is not available; the project bundles Tahoma instead because it contains the Arabic
    /// Presentation Forms-B block that ArabicTextShaper needs on legacy UI Text.
    /// If the bundled font is missing the first installed Arabic capable system font is used.
    /// </summary>
    public static class UiFontLibrary
    {
        private const string BundledFontPath = "HeavyHaulers/Fonts/Tahoma";

        private static bool searched;
        private static Font cached;
        private static string cachedName;

        public static string FontName
        {
            get
            {
                Font font = ArabicCapableFont;
                return font == null ? "none" : cachedName;
            }
        }

        public static Font ArabicCapableFont
        {
            get
            {
                if (searched)
                    return cached;

                searched = true;
                cached = Resources.Load<Font>(BundledFontPath);
                if (cached != null)
                {
                    cachedName = cached.name;
                    return cached;
                }

                string[] candidates =
                {
                    "Cairo",
                    "Noto Naskh Arabic",
                    "Noto Sans Arabic",
                    "Segoe UI",
                    "Tahoma",
                    "Arial"
                };

                string[] installed;
                try
                {
                    installed = Font.GetOSInstalledFontNames();
                }
                catch (System.Exception)
                {
                    return cached;
                }

                foreach (string candidate in candidates)
                {
                    foreach (string name in installed)
                    {
                        if (!string.Equals(name, candidate, System.StringComparison.OrdinalIgnoreCase))
                            continue;
                        cached = Font.CreateDynamicFontFromOSFont(candidate, 30);
                        cachedName = candidate;
                        return cached;
                    }
                }

                cachedName = "none";
                return cached;
            }
        }

        public static void Apply(Transform root)
        {
            if (root == null)
                return;
            Font font = ArabicCapableFont;
            if (font == null)
                return;
            foreach (Text text in root.GetComponentsInChildren<Text>(true))
            {
                text.font = font;
                text.fontSize = Mathf.RoundToInt(text.fontSize);
            }
        }
    }
}
