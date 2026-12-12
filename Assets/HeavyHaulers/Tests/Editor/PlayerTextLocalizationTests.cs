using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using HeavyHaulers.Vehicle;

namespace HeavyHaulers.Tests
{
    public sealed class PlayerTextLocalizationTests
    {
        private string settingsPath;
        private bool hadSettings;
        private string originalSettings;
        private object originalSavedLanguage;
        private object originalInitialLanguage;

        [SetUp]
        public void SetUp()
        {
            Type type = typeof(PlayerTextLocalization);
            MethodInfo getPath = type.GetMethod("GetSettingsPath", BindingFlags.Static | BindingFlags.NonPublic);
            settingsPath = (string)getPath.Invoke(null, null);
            hadSettings = File.Exists(settingsPath);
            originalSettings = hadSettings ? File.ReadAllText(settingsPath) : null;

            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            originalSavedLanguage = type.GetField("savedLanguage", flags).GetValue(null);
            originalInitialLanguage = type.GetField("initialLanguage", flags).GetValue(null);
        }

        [TearDown]
        public void TearDown()
        {
            Type type = typeof(PlayerTextLocalization);
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            type.GetField("savedLanguage", flags).SetValue(null, originalSavedLanguage);
            type.GetField("initialLanguage", flags).SetValue(null, originalInitialLanguage);

            if (hadSettings)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(settingsPath));
                File.WriteAllText(settingsPath, originalSettings);
            }
            else if (File.Exists(settingsPath))
            {
                File.Delete(settingsPath);
            }

            FieldInfo entriesField = type.GetField("Entries", flags);
            var entries = entriesField.GetValue(null) as System.Collections.IDictionary;
            entries.Remove("test.missing.arabic");
        }

        [Test]
        public void EveryPlayerTextRowHasArabicAndEnglishValues()
        {
            TextAsset table = Resources.Load<TextAsset>("HeavyHaulers/PlayerText");
            Assert.IsNotNull(table, "The bilingual player text resource must load.");

            string[] lines = table.text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            Assert.Greater(lines.Length, 1);

            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i]))
                    continue;

                List<string> columns = ParseCsvLine(lines[i]);
                Assert.AreEqual(3, columns.Count, "CSV row " + (i + 1) + " must have Key, Arabic and English columns.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(columns[0]), "CSV row " + (i + 1) + " has no key.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(columns[1]), "CSV row " + (i + 1) + " has no Arabic text.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(columns[2]), "CSV row " + (i + 1) + " has no English text.");
            }
        }

        [Test]
        public void ArabicAndEnglishValuesSwitchThroughTheSharedDisplayLayer()
        {
            Assert.IsTrue(PlayerTextLocalization.SetLanguage(PlayerInterfaceLanguage.Arabic, out string arabicError), arabicError);
            Assert.AreEqual("أوتوماتيك", PlayerTextLocalization.Resolve("AUTO"));

            Assert.IsTrue(PlayerTextLocalization.SetLanguage(PlayerInterfaceLanguage.English, out string englishError), englishError);
            Assert.AreEqual("AUTO", PlayerTextLocalization.Resolve("AUTO"));
        }

        [Test]
        public void DynamicAndMultilinePlayerTextUsesTheSelectedLanguage()
        {
            Assert.IsTrue(PlayerTextLocalization.SetLanguage(PlayerInterfaceLanguage.Arabic, out string error), error);
            Assert.AreEqual("الوقود: 12 لتر", PlayerTextLocalization.Resolve("Fuel: 12 L"));
            Assert.AreEqual("يوم العمل: 2\\nرصيد الشركة: 120",
                PlayerTextLocalization.Resolve("Business day: 2\\nCompany funds: 120 SDG"));
        }

        [Test]
        public void FuelRequestAndCareerServiceErrorsHaveArabicTranslations()
        {
            Assert.IsTrue(PlayerTextLocalization.SetLanguage(PlayerInterfaceLanguage.Arabic, out string error), error);
            Assert.AreEqual("المطلوب: 18.5 لتر", PlayerTextLocalization.Resolve("Requested: {0} L", "18.5"));
            Assert.AreEqual("تعذر تحميل المسيرة: نظام حفظ المسيرة غير متاح.",
                PlayerTextLocalization.Resolve("Could not load career: {0}", "CompanySaveSystem is unavailable."));
        }

        [Test]
        public void GarageRowsTranslateStateLabelsWithoutTranslatingTruckNames()
        {
            Assert.IsTrue(PlayerTextLocalization.SetLanguage(PlayerInterfaceLanguage.Arabic, out string error), error);
            Assert.AreEqual("DAF 1600 F218 | مملوكة | نشط",
                PlayerTextLocalization.Resolve("garage.owned.row", "DAF 1600 F218", "ACTIVE"));
            Assert.AreEqual("DAF 1600 F218 | 125000 SDG | شراء",
                PlayerTextLocalization.Resolve("garage.offer.row", "DAF 1600 F218", "125000 SDG", "Purchase"));
        }

        [Test]
        public void MissingArabicValueFallsBackToEnglish()
        {
            Type type = typeof(PlayerTextLocalization);
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            Type entryType = type.GetNestedType("Entry", BindingFlags.NonPublic);
            object entry = Activator.CreateInstance(entryType, true);
            entryType.GetField("Arabic").SetValue(entry, string.Empty);
            entryType.GetField("English").SetValue(entry, "English fallback");
            var entries = type.GetField("Entries", flags).GetValue(null) as System.Collections.IDictionary;
            entries["test.missing.arabic"] = entry;

            Assert.IsTrue(PlayerTextLocalization.SetLanguage(PlayerInterfaceLanguage.Arabic, out string error), error);
            Assert.AreEqual("English fallback", PlayerTextLocalization.Resolve("test.missing.arabic"));
        }

        [Test]
        public void LanguagePreferenceUsesASeparateSettingsFile()
        {
            Assert.IsTrue(PlayerTextLocalization.SetLanguage(PlayerInterfaceLanguage.English, out string error), error);
            StringAssert.Contains("HeavyHaulersSettings", settingsPath);
            StringAssert.EndsWith("player-language.json", settingsPath);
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
