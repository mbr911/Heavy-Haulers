using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace HeavyHaulers.Vehicle
{
    public enum PlayerInterfaceLanguage
    {
        Unselected = 0,
        Arabic = 1,
        English = 2
    }

    /// <summary>
    /// Single display gateway for player-facing legacy Unity UI Text.
    /// Text is loaded from a bilingual Resources table; language settings are stored separately from career saves.
    /// </summary>
    public static class PlayerTextLocalization
    {
        private const string ResourcePath = "HeavyHaulers/PlayerText";
        private const string SettingsFileName = "player-language.json";
        private static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private static readonly Dictionary<char, List<Entry>> TemplateEntriesByFirstCharacter = new Dictionary<char, List<Entry>>();
        private static readonly List<Entry> UnprefixedTemplateEntries = new List<Entry>();
        private static bool loaded;
        private static int setCount;
        private static PlayerInterfaceLanguage savedLanguage;
        private static PlayerInterfaceLanguage initialLanguage = PlayerInterfaceLanguage.Unselected;
        private static readonly Dictionary<Text, TextBinding> Bindings = new Dictionary<Text, TextBinding>();
        public static event Action LanguageChanged;

        private sealed class TextBinding
        {
            public string Key;
            public object[] Arguments;
        }

        [Serializable]
        private sealed class Entry
        {
            public string Arabic;
            public string English;
            public string Prefix;
            [NonSerialized] public Regex Pattern;
        }

        [Serializable]
        private sealed class LanguageSettings
        {
            public string language;
        }

        public static PlayerInterfaceLanguage CurrentLanguage
        {
            get
            {
                LoadSettings();
                return savedLanguage != PlayerInterfaceLanguage.Unselected ? savedLanguage : initialLanguage;
            }
        }

        /// <summary>Allows a scene bootstrap to supply the owner's still-configurable first-run language.</summary>
        public static void ConfigureInitialLanguage(PlayerInterfaceLanguage language)
        {
            initialLanguage = language;
        }

        public static bool SetLanguage(PlayerInterfaceLanguage language, out string error)
        {
            error = string.Empty;
            if (language != PlayerInterfaceLanguage.Arabic && language != PlayerInterfaceLanguage.English)
            {
                error = "A supported interface language must be selected.";
                return false;
            }

            try
            {
                string path = GetSettingsPath();
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);
                File.WriteAllText(path, JsonUtility.ToJson(new LanguageSettings
                {
                    language = language.ToString()
                }), System.Text.Encoding.UTF8);
                savedLanguage = language;
                RefreshBoundTexts();
                LanguageChanged?.Invoke();
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not save interface language settings: " + exception.Message;
                return false;
            }
        }

        public static string Resolve(string key, params object[] arguments)
        {
            if (string.IsNullOrEmpty(key))
                return string.Empty;

            LoadTable();
            string template = key;
            Entry entry;
            if (!Entries.TryGetValue(key, out entry))
            {
                entry = FindTemplateMatch(key, out arguments);
                if (entry == null && key.IndexOf('\n') >= 0)
                    return ResolveMultiline(key);
            }

            if (entry != null)
            {
                PlayerInterfaceLanguage language = CurrentLanguage;
                if (language == PlayerInterfaceLanguage.Arabic && !string.IsNullOrWhiteSpace(entry.Arabic))
                    template = entry.Arabic;
                else if (!string.IsNullOrWhiteSpace(entry.English))
                    template = entry.English;
                else if (!string.IsNullOrWhiteSpace(entry.Arabic))
                    template = entry.Arabic;
            }

            if (arguments == null || arguments.Length == 0)
                return template;

            object[] resolvedArguments = (object[])arguments.Clone();
            for (int i = 0; i < resolvedArguments.Length; i++)
            {
                string argumentText = resolvedArguments[i] as string;
                if (!string.IsNullOrEmpty(argumentText))
                    resolvedArguments[i] = Resolve(argumentText);
            }

            try
            {
                return string.Format(CultureInfo.InvariantCulture, template, resolvedArguments);
            }
            catch (FormatException)
            {
                return template;
            }
        }

        public static void Set(Text target, string key, params object[] arguments)
        {
            if (target == null)
                return;
            Bindings[target] = new TextBinding
            {
                Key = key,
                Arguments = arguments == null ? Array.Empty<object>() : (object[])arguments.Clone()
            };
            target.text = Resolve(key, arguments);
            setCount++;
            if ((setCount & 31) == 0)
                RemoveStaleBindings();
        }




        private static string ResolveMultiline(string source)
        {
            string[] lines = source.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (int i = 0; i < lines.Length; i++)
                lines[i] = Resolve(lines[i]);
            return string.Join("\n", lines);
        }

        private static Entry FindTemplateMatch(string source, out object[] arguments)
        {
            arguments = Array.Empty<object>();
            Entry bestEntry = null;
            Match bestMatch = null;
            int bestSpecificity = -1;

            if (string.IsNullOrEmpty(source))
                return null;

            if (TemplateEntriesByFirstCharacter.TryGetValue(source[0], out List<Entry> candidates))
            {
                foreach (Entry candidate in candidates)
                    ConsiderTemplateMatch(source, candidate, ref bestEntry, ref bestMatch, ref bestSpecificity);
            }

            foreach (Entry candidate in UnprefixedTemplateEntries)
                ConsiderTemplateMatch(source, candidate, ref bestEntry, ref bestMatch, ref bestSpecificity);

            if (bestEntry != null && bestMatch != null)
            {
                arguments = new object[bestMatch.Groups.Count - 1];
                for (int i = 1; i < bestMatch.Groups.Count; i++)
                    arguments[i - 1] = bestMatch.Groups[i].Value;
            }

            return bestEntry;
        }


        private static void ConsiderTemplateMatch(
            string source, Entry candidate, ref Entry bestEntry, ref Match bestMatch, ref int bestSpecificity)
        {
            if (candidate.Pattern == null ||
                (!string.IsNullOrEmpty(candidate.Prefix) &&
                 !source.StartsWith(candidate.Prefix, StringComparison.Ordinal)))
                return;

            Match match = candidate.Pattern.Match(source);
            if (!match.Success)
                return;

            int specificity = candidate.English.Length;
            if (specificity > bestSpecificity)
            {
                bestSpecificity = specificity;
                bestEntry = candidate;
                bestMatch = match;
            }
        }


        private static void RemoveStaleBindings()
        {
            List<Text> stale = null;
            foreach (KeyValuePair<Text, TextBinding> binding in Bindings)
            {
                if (binding.Key != null)
                    continue;
                if (stale == null) stale = new List<Text>();
                stale.Add(binding.Key);
            }

            if (stale != null)
                foreach (Text target in stale)
                    Bindings.Remove(target);
        }

        private static void RefreshBoundTexts()
        {
            List<Text> stale = null;
            foreach (KeyValuePair<Text, TextBinding> binding in Bindings)
            {
                if (binding.Key == null)
                {
                    if (stale == null) stale = new List<Text>();
                    stale.Add(binding.Key);
                    continue;
                }

                binding.Key.text = Resolve(binding.Value.Key, binding.Value.Arguments);
            }

            if (stale != null)
                foreach (Text target in stale)
                    Bindings.Remove(target);
        }

        private static void LoadSettings()
        {
            if (savedLanguage != PlayerInterfaceLanguage.Unselected)
                return;

            try
            {
                string path = GetSettingsPath();
                if (!File.Exists(path))
                    return;

                LanguageSettings settings = JsonUtility.FromJson<LanguageSettings>(
                    File.ReadAllText(path, System.Text.Encoding.UTF8));
                if (settings != null && Enum.TryParse(settings.language, true, out PlayerInterfaceLanguage parsed) &&
                    (parsed == PlayerInterfaceLanguage.Arabic || parsed == PlayerInterfaceLanguage.English))
                    savedLanguage = parsed;
            }
            catch (Exception)
            {
                // A damaged settings file leaves the owner-configurable initial language in effect.
            }
        }

        private static string GetSettingsPath()
        {
            return Path.Combine(Application.persistentDataPath, "HeavyHaulersSettings", SettingsFileName);
        }

        private static void LoadTable()
        {
            if (loaded)
                return;

            loaded = true;
            TemplateEntriesByFirstCharacter.Clear();
            UnprefixedTemplateEntries.Clear();
            TextAsset asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null)
                return;

            string[] lines = asset.text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i]))
                    continue;

                List<string> columns = ParseCsvLine(lines[i]);
                if (columns.Count < 3 || string.IsNullOrWhiteSpace(columns[0]))
                    continue;

                Entry entry = new Entry
                {
                    Arabic = columns[1],
                    English = columns[2]
                };
                Entries[columns[0]] = entry;

                int placeholderIndex = entry.English.IndexOf('{');
                if (placeholderIndex >= 0)
                {
                    entry.Prefix = entry.English.Substring(0, placeholderIndex);
                    string pattern = "^" + Regex.Replace(
                        Regex.Escape(entry.English),
                        @"\\\{\d+\\\}",
                        "(.+?)") + "$";
                    entry.Pattern = new Regex(pattern, RegexOptions.CultureInvariant |
                        RegexOptions.Singleline | RegexOptions.Compiled);
                    if (string.IsNullOrEmpty(entry.Prefix))
                    {
                        UnprefixedTemplateEntries.Add(entry);
                    }
                    else
                    {
                        char firstCharacter = entry.Prefix[0];
                        if (!TemplateEntriesByFirstCharacter.TryGetValue(firstCharacter, out List<Entry> candidates))
                        {
                            candidates = new List<Entry>();
                            TemplateEntriesByFirstCharacter.Add(firstCharacter, candidates);
                        }
                        candidates.Add(entry);
                    }
                }
            }
        }

        private static List<string> ParseCsvLine(string line)
        {
            List<string> values = new List<string>();
            System.Text.StringBuilder value = new System.Text.StringBuilder();
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char character = line[i];
                if (character == '"')
                {
                    if (quoted && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        value.Append('"');
                        i++;
                    }
                    else
                    {
                        quoted = !quoted;
                    }
                }
                else if (character == ',' && !quoted)
                {
                    values.Add(value.ToString().Replace("\\n", "\n"));
                    value.Length = 0;
                }
                else
                {
                    value.Append(character);
                }
            }

            values.Add(value.ToString().Replace("\\n", "\n"));
            return values;
        }
    }

}
