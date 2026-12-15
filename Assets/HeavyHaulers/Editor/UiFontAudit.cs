using System.Text;
using UnityEditor;
using UnityEngine;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Prints which Arabic code points the bundled font actually contains, so the shaping
    /// path can be verified instead of assumed. Batch entry:
    /// -executeMethod HeavyHaulers.Editor.UiFontAudit.Run
    /// </summary>
    public static class UiFontAudit
    {
        [MenuItem("Heavy Haulers/UI/Audit Arabic Font Coverage")]
        public static void Run()
        {
            Font font = Resources.Load<Font>("HeavyHaulers/Fonts/Tahoma");
            if (font == null)
            {
                Debug.LogError("[FontAudit] Bundled font HeavyHaulers/Fonts/Tahoma.ttf was not imported as a Font.");
                return;
            }

            StringBuilder builder = new StringBuilder();
            builder.AppendLine("[FontAudit] font=" + font.name + " dynamic=" + font.dynamic);

            string arabic = "ابتثجحخدذرزسشصضطظعغفقكلمنهويىةءأإآؤئ";
            int missingBase = 0;
            foreach (char c in arabic)
                if (!font.HasCharacter(c)) missingBase++;
            builder.AppendLine("[FontAudit] base Arabic letters missing: " + missingBase + " of " + arabic.Length);

            // Presentation forms the shaper emits (sample of each class).
            string forms = "\uFE8D\uFE8E\uFE8F\uFE90\uFE91\uFE92\uFEDF\uFEE0\uFEFB\uFEFC\uFE93\uFE94\uFEE9\uFEEA";
            int missingForms = 0;
            foreach (char c in forms)
            {
                bool has = font.HasCharacter(c);
                if (!has) missingForms++;
                builder.AppendLine("[FontAudit] U+" + ((int)c).ToString("X4") + " present=" + has);
            }
            builder.AppendLine("[FontAudit] presentation forms missing: " + missingForms + " of " + forms.Length +
                " (0 means the shaping table can be used with this font)");
            Debug.Log(builder.ToString());
        }
    }
}
