using System.Collections.Generic;

namespace HeavyHaulers.UI
{
    /// <summary>
    /// Turns logical Arabic text into the visual glyph order that legacy Unity UI Text can
    /// draw. Legacy Text draws characters strictly left to right with no shaping and no
    /// bidirectional reordering, so Arabic arrives as isolated letters in reverse order.
    /// This class maps each letter to its Arabic Presentation Forms-B glyph (isolated, final,
    /// initial, medial), replaces the lam-alef ligatures, then orders the runs right to left
    /// while keeping Latin letters and digits in their own left-to-right order.
    /// It is only a fallback for legacy Text; TextMeshPro with a shaping solution would
    /// replace it later.
    /// </summary>
    public static class ArabicTextShaper
    {
        // Presentation Forms-B. Value order: isolated, final, initial, medial.
        // '\0' means the letter has no such form.
        private static readonly Dictionary<char, string> Forms = new Dictionary<char, string>
        {
            { '\u0621', "\uFE80\0\0\0" }, // hamza
            { '\u0622', "\uFE81\uFE82\0\0" }, // alef madda
            { '\u0623', "\uFE83\uFE84\0\0" }, // alef hamza above
            { '\u0624', "\uFE85\uFE86\0\0" }, // waw hamza
            { '\u0625', "\uFE87\uFE88\0\0" }, // alef hamza below
            { '\u0626', "\uFE89\uFE8A\uFE8B\uFE8C" }, // yeh hamza
            { '\u0627', "\uFE8D\uFE8E\0\0" }, // alef
            { '\u0628', "\uFE8F\uFE90\uFE91\uFE92" }, // beh
            { '\u0629', "\uFE93\uFE94\0\0" }, // teh marbuta
            { '\u062A', "\uFE95\uFE96\uFE97\uFE98" }, // teh
            { '\u062B', "\uFE99\uFE9A\uFE9B\uFE9C" }, // theh
            { '\u062C', "\uFE9D\uFE9E\uFE9F\uFEA0" }, // jeem
            { '\u062D', "\uFEA1\uFEA2\uFEA3\uFEA4" }, // hah
            { '\u062E', "\uFEA5\uFEA6\uFEA7\uFEA8" }, // khah
            { '\u062F', "\uFEA9\uFEAA\0\0" }, // dal
            { '\u0630', "\uFEAB\uFEAC\0\0" }, // thal
            { '\u0631', "\uFEAD\uFEAE\0\0" }, // reh
            { '\u0632', "\uFEAF\uFEB0\0\0" }, // zain
            { '\u0633', "\uFEB1\uFEB2\uFEB3\uFEB4" }, // seen
            { '\u0634', "\uFEB5\uFEB6\uFEB7\uFEB8" }, // sheen
            { '\u0635', "\uFEB9\uFEBA\uFEBB\uFEBC" }, // sad
            { '\u0636', "\uFEBD\uFEBE\uFEBF\uFEC0" }, // dad
            { '\u0637', "\uFEC1\uFEC2\uFEC3\uFEC4" }, // tah
            { '\u0638', "\uFEC5\uFEC6\uFEC7\uFEC8" }, // zah
            { '\u0639', "\uFEC9\uFECA\uFECB\uFECC" }, // ain
            { '\u063A', "\uFECD\uFECE\uFECF\uFED0" }, // ghain
            { '\u0641', "\uFED1\uFED2\uFED3\uFED4" }, // feh
            { '\u0642', "\uFED5\uFED6\uFED7\uFED8" }, // qaf
            { '\u0643', "\uFED9\uFEDA\uFEDB\uFEDC" }, // kaf
            { '\u0644', "\uFEDD\uFEDE\uFEDF\uFEE0" }, // lam
            { '\u0645', "\uFEE1\uFEE2\uFEE3\uFEE4" }, // meem
            { '\u0646', "\uFEE5\uFEE6\uFEE7\uFEE8" }, // noon
            { '\u0647', "\uFEE9\uFEEA\uFEEB\uFEEC" }, // heh
            { '\u0648', "\uFEED\uFEEE\0\0" }, // waw
            { '\u0649', "\uFEEF\uFEF0\0\0" }, // alef maksura
            { '\u064A', "\uFEF1\uFEF2\uFEF3\uFEF4" }, // yeh
            { '\u06CC', "\uFBFC\uFBFD\uFBFE\uFBFF" } // farsi yeh
        };

        // Lam followed by one of these alefs becomes one ligature glyph.
        private static readonly Dictionary<char, string> LamAlef = new Dictionary<char, string>
        {
            { '\u0622', "\uFEF5\uFEF6" }, // lam + alef madda
            { '\u0623', "\uFEF7\uFEF8" }, // lam + alef hamza above
            { '\u0625', "\uFEF9\uFEFA" }, // lam + alef hamza below
            { '\u0627', "\uFEFB\uFEFC" } // lam + alef
        };

        public static bool ContainsArabic(string text)
        {
            if (string.IsNullOrEmpty(text))
                return false;
            foreach (char c in text)
                if (IsArabicLetter(c) || (c >= '\u0600' && c <= '\u06FF'))
                    return true;
            return false;
        }

        public static string ToVisual(string text)
        {
            if (!ContainsArabic(text))
                return text;

            List<char> shaped = Shape(text);
            return Reorder(shaped);
        }

        private static List<char> Shape(string text)
        {
            int length = text.Length;
            bool[] transparent = new bool[length];
            for (int i = 0; i < length; i++)
                transparent[i] = IsTransparent(text[i]);

            List<char> output = new List<char>(length);
            for (int i = 0; i < length; i++)
            {
                char c = text[i];
                if (transparent[i])
                {
                    output.Add(c);
                    continue;
                }

                if (!Forms.TryGetValue(c, out string forms))
                {
                    // Tatweel keeps its shape but still joins on both sides.
                    output.Add(c);
                    continue;
                }

                char previous = PreviousLetter(text, transparent, i);
                char next = NextLetter(text, transparent, i);
                bool joinsPrevious = CanJoinPrevious(previous) && JoinsPrevious(c);
                bool joinsNext = CanJoinNext(next) && JoinsNext(c);

                if (c == '\u0644' && next != '\0' && LamAlef.TryGetValue(next, out string ligature))
                {
                    output.Add(joinsPrevious ? ligature[1] : ligature[0]);
                    // Drop the alef that the ligature replaced.
                    int skip = i + 1;
                    while (skip < length && transparent[skip])
                    {
                        output.Add(text[skip]);
                        skip++;
                    }
                    i = skip - 1;
                    continue;
                }

                char form;
                if (joinsPrevious && joinsNext)
                    form = forms[3] != '\0' ? forms[3] : forms[1];
                else if (joinsPrevious)
                    form = forms[1] != '\0' ? forms[1] : forms[0];
                else if (joinsNext)
                    form = forms[2] != '\0' ? forms[2] : forms[0];
                else
                    form = forms[0];
                output.Add(form);
            }
            return output;
        }

        private static char PreviousLetter(string text, bool[] transparent, int index)
        {
            for (int i = index - 1; i >= 0; i--)
                if (!transparent[i])
                    return text[i];
            return '\0';
        }

        private static char NextLetter(string text, bool[] transparent, int index)
        {
            for (int i = index + 1; i < text.Length; i++)
                if (!transparent[i])
                    return text[i];
            return '\0';
        }

        private static bool JoinsPrevious(char c) => Forms.TryGetValue(c, out string forms) && forms[1] != '\0';
        private static bool JoinsNext(char c) => Forms.TryGetValue(c, out string forms) && forms[2] != '\0';
        private static bool CanJoinPrevious(char c) => c == '\u0640' || JoinsNext(c);
        private static bool CanJoinNext(char c) => c == '\u0640' || JoinsPrevious(c);

        private static string Reorder(List<char> shaped)
        {
            List<bool> rtl = new List<bool>(shaped.Count);
            foreach (char c in shaped)
                rtl.Add(IsRightToLeft(c));

            List<int> starts = new List<int>();
            List<int> ends = new List<int>();
            List<bool> directions = new List<bool>();
            for (int i = 0; i < shaped.Count; i++)
            {
                bool direction = rtl[i];
                if (starts.Count == 0 || directions[directions.Count - 1] != direction)
                {
                    // A neutral character stays inside the run it was reached from.
                    if (starts.Count > 0 && IsNeutral(shaped[i]))
                    {
                        ends[ends.Count - 1] = i;
                        continue;
                    }
                    starts.Add(i);
                    ends.Add(i);
                    directions.Add(direction);
                }
                else
                {
                    ends[ends.Count - 1] = i;
                }
            }

            char[] result = new char[shaped.Count];
            int write = 0;
            for (int run = starts.Count - 1; run >= 0; run--)
            {
                int start = starts[run];
                int end = ends[run];
                if (directions[run])
                {
                    for (int i = end; i >= start; i--)
                        result[write++] = Mirror(shaped[i]);
                }
                else
                {
                    for (int i = start; i <= end; i++)
                        result[write++] = shaped[i];
                }
            }
            return new string(result);
        }

        private static bool IsArabicLetter(char c)
        {
            return (c >= '\u0621' && c <= '\u063A') || (c >= '\u0641' && c <= '\u064A') ||
                   (c >= '\u06CC' && c <= '\u06CC');
        }

        private static bool IsRightToLeft(char c)
        {
            if (c >= '\uFB50' && c <= '\uFDFF') return true;
            if (c >= '\uFE70' && c <= '\uFEFF') return true;
            if (c >= '\u0600' && c <= '\u06FF')
                return c < '\u0660' || c > '\u0669'; // Arabic-Indic digits stay left to right
            return false;
        }

        private static bool IsLeftToRight(char c)
        {
            if (c >= '0' && c <= '9') return true;
            if (c >= 'A' && c <= 'Z') return true;
            if (c >= 'a' && c <= 'z') return true;
            return false;
        }

        private static bool IsNeutral(char c)
        {
            return !IsRightToLeft(c) && !IsLeftToRight(c);
        }

        private static bool IsTransparent(char c)
        {
            return (c >= '\u064B' && c <= '\u065F') || c == '\u0670' || c == '\u06D6' ||
                   (c >= '\u06DF' && c <= '\u06E8') || (c >= '\u06EA' && c <= '\u06ED') ||
                   (c >= '\u0610' && c <= '\u061A');
        }

        private static char Mirror(char c)
        {
            switch (c)
            {
                case '(': return ')';
                case ')': return '(';
                case '[': return ']';
                case ']': return '[';
                case '{': return '}';
                case '}': return '{';
                case '<': return '>';
                case '>': return '<';
                case '\u00AB': return '\u00BB';
                case '\u00BB': return '\u00AB';
                default: return c;
            }
        }
    }
}
