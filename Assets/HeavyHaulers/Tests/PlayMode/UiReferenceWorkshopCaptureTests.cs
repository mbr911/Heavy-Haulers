using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HeavyHaulers.UI;
using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace HeavyHaulers.PlayModeTests
{
    /// <summary>
    /// Drives the generated workshop screen in the real Atbara scene, measures every element
    /// that carries a UiReferenceLayoutMarker against the reference frame, and dumps the
    /// 1920x1080 pixels plus the measurements for the Editor side report.
    /// PNG encoding lives in the Editor assembly because player assemblies in this project
    /// do not reference UnityEngine.ImageConversionModule.
    /// </summary>
    public sealed class UiReferenceWorkshopCaptureTests
    {
        private const string ScreenId = "04_workshop";

        // JSON indices that exist in the generated screen for every game state.
        private static readonly int[] FixedIndices =
        {
            0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 20, 21, 30, 31, 32
        };

        private static readonly int[] PartRowIndices = { 15, 18 };
        private static readonly int[] PartDetailIndices = { 17, 19 };
        private const int InstalledTagIndex = 16;

        private static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;
        private static string DumpFolder => Path.Combine(ProjectRoot, "Logs", "UiCapture");
        private static string RawPath => Path.Combine(DumpFolder, ScreenId + ".raw");
        private static string MeasurementPath => Path.Combine(DumpFolder, ScreenId + ".tsv");

        private sealed class Measured
        {
            public string Name;
            public int Index;
            public bool Fixed;
            public float X, Y, W, H;
        }

        [UnityTest]
        public IEnumerator WorkshopScreenMatchesReferenceLayout()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("Atbara_Main", LoadSceneMode.Single);
            Assert.That(load, Is.Not.Null, "Atbara_Main is missing from Build Settings.");
            while (!load.isDone)
                yield return null;

            float settle = Time.realtimeSinceStartup + 8f;
            while (Time.realtimeSinceStartup < settle)
                yield return null;

            // The capture shows the Arabic interface, which is the state that needs verifying.
            string languageError;
            Assert.That(PlayerTextLocalization.SetLanguage(PlayerInterfaceLanguage.Arabic, out languageError),
                Is.True, "Could not select Arabic for the capture: " + languageError);

            TruckGarageSpawnService garage =
                UnityEngine.Object.FindAnyObjectByType<TruckGarageSpawnService>(FindObjectsInactive.Include);
            Assert.That(garage, Is.Not.Null, "The garage spawn service is missing.");
            Assert.That(garage.ActiveVehicle, Is.Not.Null, "The starter truck did not spawn.");

            TruckWorkshopSystem workshop = garage.ActiveVehicle.GetComponent<TruckWorkshopSystem>();
            Assert.That(workshop, Is.Not.Null, "The starter truck has no workshop system.");
            workshop.BeginWorkshopSession(true);

            WorkshopScreenController controller = null;
            foreach (WorkshopScreenController candidate in
                     UnityEngine.Object.FindObjectsByType<WorkshopScreenController>(FindObjectsInactive.Include))
            {
                if (candidate.gameObject.name.StartsWith("WorkshopScreen", StringComparison.Ordinal))
                {
                    controller = candidate;
                    break;
                }
            }
            Assert.That(controller, Is.Not.Null, "The generated WorkshopScreen is missing from the scene.");

            GameObject screen = controller.gameObject;
            screen.SetActive(true);
            yield return null;
            yield return null;

            Canvas canvas = screen.GetComponentInChildren<Canvas>(true);
            Assert.That(canvas, Is.Not.Null, "The workshop screen has no Canvas.");

            // Render through a camera so the canvas is exactly 1920x1080 canvas units,
            // independent of the Game View size the batch run happens to use.
            RenderTexture target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            target.antiAliasing = 1;
            GameObject cameraObject = new GameObject("UiReferenceCaptureCamera", typeof(Camera));
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(31f / 255f, 28f / 255f, 25f / 255f, 1f);
            camera.orthographic = true;
            camera.orthographicSize = 540f;
            camera.aspect = 1920f / 1080f;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.transform.rotation = Quaternion.identity;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 1000f;
            camera.targetTexture = target;

            RenderMode previousMode = canvas.renderMode;
            Camera previousCamera = canvas.worldCamera;
            float previousPlane = canvas.planeDistance;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10f;
            Canvas.ForceUpdateCanvases();
            UiFontLibrary.Apply(screen.transform);
            Canvas.ForceUpdateCanvases();
            yield return null;
            yield return null;

            RectTransform canvasRect = (RectTransform)canvas.transform;
            Assert.That(canvasRect.rect.width, Is.EqualTo(1920f).Within(0.5f),
                "Capture canvas must be exactly 1920 canvas units wide.");
            Assert.That(canvasRect.rect.height, Is.EqualTo(1080f).Within(0.5f),
                "Capture canvas must be exactly 1080 canvas units high.");

            // Workshop rows are data driven. If the opening category has no row for this truck,
            // walk the category buttons until one lists parts, then select a row with metrics.
            Transform content = FindDeep(screen.transform, "PartsContent");
            Assert.That(content, Is.Not.Null, "The generated parts list has no PartsContent root.");
            if (content.childCount == 0)
            {
                for (int c = 0; c < 4 && content.childCount == 0; c++)
                {
                    Transform categoryButton = FindDeep(screen.transform, "Category_" + c);
                    if (categoryButton == null)
                        continue;
                    Button button = categoryButton.GetComponent<Button>();
                    if (button == null)
                        continue;
                    button.onClick.Invoke();
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                }
            }
            int rowCount = content.childCount;

            Transform metrics = FindDeep(screen.transform, "MetricsRoot");
            Assert.That(metrics, Is.Not.Null, "The comparison panel has no MetricsRoot.");
            for (int i = 0; i < rowCount && metrics.childCount == 0; i++)
            {
                Button row = content.GetChild(i).GetComponent<Button>();
                if (row == null)
                    continue;
                row.onClick.Invoke();
                yield return null;
                Canvas.ForceUpdateCanvases();
                Debug.Log("[UiCapture] Tried part row " + i + " (interactable=" + row.interactable +
                    "), metric rows now " + metrics.childCount + ".");
            }

            Assert.That(metrics.childCount, Is.GreaterThan(0),
                "No part row produced a metric preview (rows=" + rowCount + ").");

            List<Measured> measured = Measure(canvasRect, screen.transform);
            Assert.That(measured.Count, Is.GreaterThan(0), "No reference markers were found on the screen.");

            foreach (int index in FixedIndices)
                Assert.That(measured.Exists(m => m.Index == index && m.Fixed), Is.True,
                    "Fixed reference element " + index + " is missing from the generated screen.");

            Directory.CreateDirectory(DumpFolder);
            Texture2D capture = Render(camera, target);
            int titleInk = CountVisible(capture, 1535, 67, 317, 48);
            Debug.Log("[UiCapture] Workshop title visible pixels: " + titleInk);
            Assert.That(titleInk, Is.GreaterThan(40),
                "The Arabic workshop title drew almost no visible pixels; the font did not render.");
            WriteRaw(capture);
            WriteMeasurements(canvasRect, measured, rowCount, content.childCount);
            UnityEngine.Object.DestroyImmediate(capture);

            canvas.renderMode = previousMode;
            canvas.worldCamera = previousCamera;
            canvas.planeDistance = previousPlane;
            camera.targetTexture = null;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(cameraObject);

            Debug.Log("[UiCapture] " + ScreenId + " captured to " + DumpFolder +
                " (rows=" + rowCount + ", measured=" + measured.Count + ")");
        }

        private static List<Measured> Measure(RectTransform canvasRect, Transform root)
        {
            List<Measured> result = new List<Measured>();
            foreach (UiReferenceLayoutMarker marker in root.GetComponentsInChildren<UiReferenceLayoutMarker>(true))
            {
                if (marker.ScreenId != ScreenId)
                    continue;
                AddMeasured(result, (RectTransform)marker.transform, canvasRect,
                    marker.gameObject.name, marker.ElementIndex, true);
            }

            Transform content = FindDeep(root, "PartsContent");
            if (content != null)
            {
                for (int i = 0; i < content.childCount && i < PartRowIndices.Length; i++)
                {
                    RectTransform row = (RectTransform)content.GetChild(i);
                    AddMeasured(result, row, canvasRect, "PartsRow_" + i, PartRowIndices[i], true);

                    Transform detail = FindDeep(row, "Detail");
                    if (detail != null)
                        AddMeasured(result, (RectTransform)detail, canvasRect, "PartDetail_" + i,
                            PartDetailIndices[i], true);

                    Transform tag = FindDeep(row, "InstalledTag");
                    if (i == 0 && tag != null && tag.gameObject.activeSelf)
                        AddMeasured(result, (RectTransform)tag, canvasRect, "InstalledTag",
                            InstalledTagIndex, true);
                }
            }

            Transform metrics = FindDeep(root, "MetricsRoot");
            if (metrics != null)
            {
                for (int i = 0; i < metrics.childCount && i < 4; i++)
                {
                    Transform row = metrics.GetChild(i);
                    Transform label = FindDeep(row, "MetricLabel");
                    Transform bar = FindDeep(row, "MetricBar");
                    if (label != null)
                        AddMeasured(result, (RectTransform)label, canvasRect, "MetricLabel_" + i,
                            22 + 2 * i, false);
                    if (bar != null)
                        AddMeasured(result, (RectTransform)bar, canvasRect, "MetricBar_" + i,
                            23 + 2 * i, false);
                }
            }

            return result;
        }

        private static void AddMeasured(List<Measured> list, RectTransform rect, RectTransform canvasRect,
            string name, int index, bool isFixed)
        {
            Vector3 topLeftWorld = rect.TransformPoint(new Vector3(rect.rect.xMin, rect.rect.yMax, 0f));
            Vector3 topLeftLocal = canvasRect.InverseTransformPoint(topLeftWorld);
            // The capture canvas is already 1920x1080; these factors only guard against drift.
            float scaleX = 1920f / canvasRect.rect.width;
            float scaleY = 1080f / canvasRect.rect.height;
            list.Add(new Measured
            {
                Name = name,
                Index = index,
                Fixed = isFixed,
                X = (topLeftLocal.x + canvasRect.rect.width * 0.5f) * scaleX,
                Y = (canvasRect.rect.height * 0.5f - topLeftLocal.y) * scaleY,
                W = rect.rect.width * scaleX,
                H = rect.rect.height * scaleY
            });
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name)
                    return child;
            return null;
        }

        /// <summary>
        /// Counts pixels brighter than the panel fill inside a top-left-origin rectangle of the
        /// capture, so a label that failed to draw can be detected without looking at the image.
        /// </summary>
        private static int CountVisible(Texture2D texture, int x, int yTop, int width, int height)
        {
            Color32[] pixels = texture.GetPixels32();
            int count = 0;
            for (int row = 0; row < height; row++)
            {
                int y = texture.height - yTop - height + row;
                if (y < 0 || y >= texture.height)
                    continue;
                for (int column = 0; column < width; column++)
                {
                    int pixelX = x + column;
                    if (pixelX < 0 || pixelX >= texture.width)
                        continue;
                    Color32 colour = pixels[y * texture.width + pixelX];
                    if ((colour.r * 3 + colour.g * 6 + colour.b) / 10 > 110)
                        count++;
                }
            }
            return count;
        }

        private static Texture2D Render(Camera camera, RenderTexture target)
        {
            Canvas.ForceUpdateCanvases();
            camera.Render();

            int width = target.width;
            int height = target.height;
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            return texture;
        }

        private static void WriteRaw(Texture2D capture)
        {
            Color32[] pixels = capture.GetPixels32();
            byte[] bytes = new byte[8 + pixels.Length * 4];
            Buffer.BlockCopy(BitConverter.GetBytes(capture.width), 0, bytes, 0, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(capture.height), 0, bytes, 4, 4);
            int offset = 8;
            for (int i = 0; i < pixels.Length; i++)
            {
                bytes[offset++] = pixels[i].r;
                bytes[offset++] = pixels[i].g;
                bytes[offset++] = pixels[i].b;
                bytes[offset++] = pixels[i].a;
            }
            File.WriteAllBytes(RawPath, bytes);
        }

        private static void WriteMeasurements(RectTransform canvasRect, List<Measured> measured,
            int rowCount, int contentChildren)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("#screen\t" + ScreenId);
            builder.AppendLine("#canvas\t" + Format(canvasRect.rect.width) + "\t" + Format(canvasRect.rect.height));
            builder.AppendLine("#rows\t" + rowCount);
            builder.AppendLine("#content\t" + contentChildren);

            Font font = UiFontLibrary.ArabicCapableFont;
            builder.AppendLine("#font\t" + UiFontLibrary.FontName);
            builder.AppendLine("#arabic-base\t" + Coverage(font, "\u0627\u0628\u062A\u062B\u062C\u062D\u062E\u062F\u0630\u0631\u0632\u0633\u0634\u0635\u0636\u0637\u0638\u0639\u063A\u0641\u0642\u0643\u0644\u0645\u0646\u0647\u0648\u064A\u0649\u0629\u0621\u0623\u0625\u0622\u0624\u0626"));
            builder.AppendLine("#arabic-forms\t" + Coverage(font, "\uFE8D\uFE8E\uFE8F\uFE90\uFE91\uFE92\uFEDF\uFEE0\uFEFB\uFEFC\uFE93\uFE94\uFEE9\uFEEA"));

            const string sample = "\u0627\u0644\u0648\u0631\u0634\u0629";
            string shaped = PlayerTextLocalization.Display(sample);
            builder.AppendLine("#sample-logical\t" + sample);
            builder.AppendLine("#sample-shaped\t" + shaped);
            builder.AppendLine("#sample-shaped-coverage\t" + Coverage(font, shaped));
            builder.AppendLine("name\tindex\tfixed\tx\ty\tw\th");
            foreach (Measured item in measured)
            {
                builder.AppendLine(item.Name + "\t" + item.Index + "\t" + (item.Fixed ? "1" : "0") + "\t" +
                    Format(item.X) + "\t" + Format(item.Y) + "\t" +
                    Format(item.W) + "\t" + Format(item.H));
            }
            File.WriteAllText(MeasurementPath, builder.ToString(), new UTF8Encoding(false));
        }

        private static string Coverage(Font font, string characters)
        {
            int total = 0;
            int present = 0;
            foreach (char c in characters)
            {
                total++;
                if (font != null && font.HasCharacter(c))
                    present++;
            }
            return present + "/" + total;
        }

        private static string Format(float value) => value.ToString("0.0", CultureInfo.InvariantCulture);
    }
}
