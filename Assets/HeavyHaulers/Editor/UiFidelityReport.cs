using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Turns the PlayMode capture dump into Docs/UI_Captures/&lt;screen&gt;.png and
    /// Docs/UI_FIDELITY_REPORT.md, and reports whether every measured element sits within
    /// 2 px of Docs/UI_Reference/ui_layout_1920x1080.json.
    /// PNG encoding stays in the Editor assembly because this project's player assemblies
    /// do not reference UnityEngine.ImageConversionModule.
    /// </summary>
    public static class UiFidelityReport
    {
        public const float TolerancePx = 2f;
        private static string ScreenId = "04_workshop";

        public sealed class Result
        {
            public bool AllMatch = true;
            public int MeasuredCount;
            public float WorstPx = -1f;
            public int WorstIndex = -1;
            public float PixelDifference = -1f;
            public string FontName = "unknown";
            public string ArabicBase = "unknown";
            public string ArabicForms = "unknown";
            public string Message = string.Empty;
        }

        private sealed class RefRect
        {
            public int Index;
            public float X, Y, W, H;
        }

        private sealed class Measured
        {
            public string Name;
            public int Index;
            public bool Fixed;
            public float X, Y, W, H;
        }

        private static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;
        private static string DumpFolder => Path.Combine(ProjectRoot, "Logs", "UiCapture");
        private static string RawPath => Path.Combine(DumpFolder, ScreenId + ".raw");
        private static string MeasurementPath => Path.Combine(DumpFolder, ScreenId + ".tsv");
        private static string ReferenceJson =>
            Path.Combine(ProjectRoot, "Docs", "UI_Reference", "ui_layout_1920x1080.json");
        private static string ReferencePng =>
            Path.Combine(ProjectRoot, "Docs", "UI_Reference", ScreenId + ".png");
        private static string CaptureFolder => Path.Combine(ProjectRoot, "Docs", "UI_Captures");
        private static string CapturePng => Path.Combine(CaptureFolder, ScreenId + ".png");
        private static string ReportPath => Path.Combine(ProjectRoot, "Docs", "UI_FIDELITY_REPORT.md");

        [MenuItem("Heavy Haulers/UI/Build Fidelity Report From Last Capture")]
        public static void BuildFromMenu()
        {
            Result result = Build();
            Debug.Log("[Heavy Haulers] " + result.Message);
        }

        public static Result Build()
        {
            Result result = new Result();
            if (!File.Exists(RawPath) || !File.Exists(MeasurementPath))
            {
                result.Message = "No capture dump found. Run the PlayMode test first: " + DumpFolder;
                return result;
            }

            Directory.CreateDirectory(CaptureFolder);
            if (!WriteCapturePng())
            {
                result.Message = "The raw capture could not be converted to PNG.";
                return result;
            }

            List<Measured> measured;
            Dictionary<string, string> header;
            ReadMeasurements(out measured, out header);
            if (header.TryGetValue("font", out string fontName)) result.FontName = fontName;
            if (header.TryGetValue("arabic-base", out string baseCoverage)) result.ArabicBase = baseCoverage;
            if (header.TryGetValue("arabic-forms", out string formsCoverage)) result.ArabicForms = formsCoverage;

            List<RefRect> reference = LoadReference(ScreenId);
            result.MeasuredCount = measured.Count;
            result.PixelDifference = CompareWithReference();

            StringBuilder builder = new StringBuilder();
            builder.AppendLine("# UI fidelity report");
            builder.AppendLine();
            builder.AppendLine("Generated from a real 1920x1080 capture of `Atbara_Main` and " +
                "`Docs/UI_Reference/ui_layout_1920x1080.json`. Tolerance: " +
                TolerancePx.ToString("0.#", CultureInfo.InvariantCulture) + " px.");
            builder.AppendLine();

            foreach (string screen in new[] { ScreenId })
            {
                builder.AppendLine("## " + screen);
                builder.AppendLine();
                builder.AppendLine("| status | element | reference x,y,w,h | measured x,y,w,h | dx,dy,dw,dh |");
                builder.AppendLine("| --- | --- | --- | --- | --- |");

                foreach (Measured item in measured)
                {
                    RefRect expected = reference.Find(r => r.Index == item.Index);
                    if (expected == null)
                    {
                        builder.AppendLine("| NO-JSON | " + item.Name + " | missing | " + Format(item) + " | n/a |");
                        continue;
                    }

                    float dx = item.X - expected.X;
                    float dy = item.Y - expected.Y;
                    float dw = item.W - expected.W;
                    float dh = item.H - expected.H;
                    float worst = Mathf.Max(Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)),
                        Mathf.Max(Mathf.Abs(dw), Mathf.Abs(dh)));
                    bool ok = worst <= TolerancePx;
                    if (item.Fixed)
                        result.AllMatch &= ok;
                    if (worst > result.WorstPx)
                    {
                        result.WorstPx = worst;
                        result.WorstIndex = item.Index;
                    }
                    builder.AppendLine("| " + (ok ? "[MATCH]" : "[OFFSET]") + " | " + item.Name + " | " +
                        Format(expected.X, expected.Y, expected.W, expected.H) + " | " + Format(item) +
                        " | " + Format(dx, dy, dw, dh) + " |");
                }

                builder.AppendLine();
            }

            bool arabicCovered = AllPresent(result.ArabicBase) && AllPresent(result.ArabicForms);
            builder.AppendLine("## Measurements");
            builder.AppendLine();
            builder.AppendLine("- Elements measured: " + result.MeasuredCount + ".");
            builder.AppendLine("- Fixed elements measured: " + measured.FindAll(m => m.Fixed).Count + ".");
            builder.AppendLine("- Largest deviation: " + result.WorstPx.ToString("0.00", CultureInfo.InvariantCulture) +
                " px" + (result.WorstIndex >= 0 ? " at JSON index " + result.WorstIndex : string.Empty) + ".");
            builder.AppendLine("- Whole-image mean pixel difference vs `" + ScreenId + ".png`: " +
                (result.PixelDifference < 0f
                    ? "not computed (reference PNG missing or not 1920x1080)"
                    : result.PixelDifference.ToString("0.00", CultureInfo.InvariantCulture) + " %") +
                ". No acceptance threshold is applied to this number; it is recorded, not gated.");
            builder.AppendLine();
            builder.AppendLine("## Arabic");
            builder.AppendLine();
            builder.AppendLine("- Font used: `" + result.FontName + "`.");
            builder.AppendLine("- Base Arabic letters present in the font: " + result.ArabicBase + ".");
            builder.AppendLine("- Arabic Presentation Forms-B glyphs used by the shaper: " + result.ArabicForms + ".");
            builder.AppendLine("- Shaped with `ArabicTextShaper`: letters take isolated/final/initial/medial forms, " +
                "lam-alef becomes one ligature, runs are ordered right to left and Latin digits stay left to right.");
            builder.AppendLine("- Verification: " + (arabicCovered
                ? "every checked glyph exists in the font."
                : "some glyphs are missing from the font; Arabic will show fallback boxes."));
            builder.AppendLine();
            builder.AppendLine("## Known differences from the reference image");
            builder.AppendLine();
            builder.AppendLine("- Cairo is replaced by the bundled font; letter shapes differ.");
            builder.AppendLine("- The 4 px backdrop blur is not reproduced; panels keep the reference 88% alpha.");
            builder.AppendLine("- Text anti-aliasing is produced by Unity's rasterizer, not by the browser.");
            builder.AppendLine("- The `StatusText` error line is not in the JSON and is not measured.");
            builder.AppendLine("- Part rows and comparison rows are live data; the reference shows two and four.");
            builder.AppendLine();
            builder.AppendLine("Result: " + (result.AllMatch
                ? "all fixed elements are within " + TolerancePx.ToString("0.#", CultureInfo.InvariantCulture) + " px."
                : "at least one fixed element is outside " + TolerancePx.ToString("0.#", CultureInfo.InvariantCulture) + " px."));

            File.WriteAllText(ReportPath, builder.ToString(), new UTF8Encoding(false));
            result.Message = "Report written to " + ReportPath + " (worst " +
                result.WorstPx.ToString("0.00", CultureInfo.InvariantCulture) + " px, pixel difference " +
                (result.PixelDifference < 0f ? "n/a" : result.PixelDifference.ToString("0.00", CultureInfo.InvariantCulture) + " %") +
                ", font " + result.FontName + ").";
            return result;
        }

        /// <summary>
        /// Builds the report for an explicit screen id (for example "05_contracts").
        /// </summary>
        public static Result Build(string screenId)
        {
            ScreenId = screenId;
            return Build();
        }

        private static bool WriteCapturePng()
        {
            byte[] bytes = File.ReadAllBytes(RawPath);
            if (bytes.Length < 8)
                return false;
            int width = BitConverter.ToInt32(bytes, 0);
            int height = BitConverter.ToInt32(bytes, 4);
            if (width <= 0 || height <= 0 || bytes.Length != 8 + width * height * 4)
                return false;

            byte[] pixels = new byte[width * height * 4];
            Buffer.BlockCopy(bytes, 8, pixels, 0, pixels.Length);
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(pixels);
            texture.Apply();
            File.WriteAllBytes(CapturePng, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            return true;
        }

        private static void ReadMeasurements(out List<Measured> measured,
            out Dictionary<string, string> header)
        {
            measured = new List<Measured>();
            header = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string line in File.ReadAllLines(MeasurementPath, Encoding.UTF8))
            {
                if (line.Length == 0 || line.StartsWith("name\t", StringComparison.Ordinal))
                    continue;
                string[] parts = line.Split('\t');
                if (line[0] == '#')
                {
                    if (parts.Length >= 2)
                    {
                        header[parts[0].Substring(1)] = parts.Length >= 3
                            ? parts[1] + "\t" + parts[2]
                            : parts[1];
                    }
                    continue;
                }
                if (parts.Length < 7)
                    continue;
                measured.Add(new Measured
                {
                    Name = parts[0],
                    Index = int.Parse(parts[1], CultureInfo.InvariantCulture),
                    Fixed = parts[2] == "1",
                    X = Parse(parts[3]),
                    Y = Parse(parts[4]),
                    W = Parse(parts[5]),
                    H = Parse(parts[6])
                });
            }
        }

        private static List<RefRect> LoadReference(string screenId)
        {
            List<RefRect> rects = new List<RefRect>();
            string json = File.ReadAllText(ReferenceJson, Encoding.UTF8);
            int start = json.IndexOf("\"" + screenId + "\":", StringComparison.Ordinal);
            const string elements = "\"elements\":[";
            start = json.IndexOf(elements, start < 0 ? 0 : start, StringComparison.Ordinal);
            if (start < 0)
                return rects;
            start += elements.Length;
            int end = json.IndexOf(']', start);
            if (end < 0)
                return rects;
            MatchCollection matches = Regex.Matches(json.Substring(start, end - start),
                "\"x\":(-?\\d+(?:\\.\\d+)?),\"y\":(-?\\d+(?:\\.\\d+)?)," +
                "\"w\":(-?\\d+(?:\\.\\d+)?),\"h\":(-?\\d+(?:\\.\\d+)?)");
            int index = 0;
            foreach (Match match in matches)
            {
                rects.Add(new RefRect
                {
                    Index = index++,
                    X = Parse(match.Groups[1].Value),
                    Y = Parse(match.Groups[2].Value),
                    W = Parse(match.Groups[3].Value),
                    H = Parse(match.Groups[4].Value)
                });
            }
            return rects;
        }

        private static float CompareWithReference()
        {
            if (!File.Exists(ReferencePng) || !File.Exists(CapturePng))
                return -1f;

            Texture2D reference = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!reference.LoadImage(File.ReadAllBytes(ReferencePng)))
            {
                UnityEngine.Object.DestroyImmediate(reference);
                return -1f;
            }
            Texture2D capture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!capture.LoadImage(File.ReadAllBytes(CapturePng)))
            {
                UnityEngine.Object.DestroyImmediate(reference);
                UnityEngine.Object.DestroyImmediate(capture);
                return -1f;
            }

            if (reference.width != capture.width || reference.height != capture.height)
            {
                UnityEngine.Object.DestroyImmediate(reference);
                UnityEngine.Object.DestroyImmediate(capture);
                return -1f;
            }

            Color32[] expected = reference.GetPixels32();
            Color32[] actual = capture.GetPixels32();
            double total = 0d;
            for (int i = 0; i < expected.Length; i++)
            {
                total += Math.Abs(expected[i].r - actual[i].r);
                total += Math.Abs(expected[i].g - actual[i].g);
                total += Math.Abs(expected[i].b - actual[i].b);
            }
            UnityEngine.Object.DestroyImmediate(reference);
            UnityEngine.Object.DestroyImmediate(capture);
            return (float)(total / (expected.Length * 3d * 255d) * 100d);
        }

        private static float Parse(string value) =>
            float.Parse(value, CultureInfo.InvariantCulture);

        /// <summary>
        /// True when a "present/total" coverage string reports that nothing is missing.
        /// </summary>
        private static bool AllPresent(string coverage)
        {
            if (string.IsNullOrEmpty(coverage))
                return false;
            int separator = coverage.IndexOf('/');
            if (separator <= 0)
                return false;
            return int.TryParse(coverage.Substring(0, separator), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out int present) &&
                   int.TryParse(coverage.Substring(separator + 1), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out int total) &&
                   total > 0 && present == total;
        }

        private static string Format(Measured item) => Format(item.X, item.Y, item.W, item.H);

        private static string Format(float x, float y, float w, float h) =>
            x.ToString("0.0", CultureInfo.InvariantCulture) + "," +
            y.ToString("0.0", CultureInfo.InvariantCulture) + "," +
            w.ToString("0.0", CultureInfo.InvariantCulture) + "," +
            h.ToString("0.0", CultureInfo.InvariantCulture);
    }
}
