#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace HeavyHaulers.Editor
{
    public sealed class TruckCandidateModelInstaller : EditorWindow
    {
        private const string ReleaseBase =
            "https://github.com/mbr911/heavy-haulers-model-review/releases/download/truck-model-candidates-2026-12-12-v1/";
        private const string Root = "Assets/HeavyHaulers/Vehicles/ExternalCandidates";
        private static readonly DownloadItem[] Package =
        {
            new DownloadItem("dump-truck-v1-lod0.fbx", "Tevy/Models/dump-truck-v1-lod0.fbx"),
            new DownloadItem("tipper-truck.fbx", "Vinish/Models/tipper-truck.fbx"),
            new DownloadItem("conversion-report.json", "Shared/conversion-report.json"),
            new DownloadItem("model-manifest.json", "Shared/model-manifest.json")
        };

        private sealed class DownloadItem
        {
            public readonly string FileName;
            public readonly string RelativePath;
            public DownloadItem(string fileName, string relativePath)
            {
                FileName = fileName;
                RelativePath = relativePath;
            }
        }

        private static readonly string[] CandidateIds = { "tevy-offroad-candidate", "vinish-8x4-candidate" };
        private static readonly string[] CandidateNames = { "Tevy — off-road/support candidate", "Vinish — road 8x4 candidate" };
        private static readonly string[] ModelPaths =
        {
            Root + "/Tevy/Models/dump-truck-v1-lod0.fbx",
            Root + "/Vinish/Models/tipper-truck.fbx"
        };
        private static readonly string[] PrefabPaths =
        {
            Root + "/Tevy/Prefabs/Tevy_Visual.prefab",
            Root + "/Vinish/Prefabs/Vinish_Visual.prefab"
        };

        private int downloadIndex;
        private UnityWebRequest activeRequest;
        private UnityWebRequestAsyncOperation activeOperation;
        private bool downloading;
        private string status = "Package not installed.";

        [MenuItem("Heavy Haulers/Assets/Install Tevy and Vinish Candidates")]
        private static void Open()
        {
            GetWindow<TruckCandidateModelInstaller>("Truck Candidates");
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("External truck candidate installer", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Downloads the reviewed FBX files and their geometry manifest from the permanent model-review release. " +
                "It creates visual-only prefabs and classifies named model parts. It does not invent engine, gearbox, brake, axle or payload specifications, and it does not add these candidates to the approved launch fleet.",
                MessageType.Info);
            EditorGUILayout.LabelField("Status", status);
            using (new EditorGUI.DisabledScope(downloading))
            {
                if (GUILayout.Button("Download, import and create visual prefabs", GUILayout.Height(34f)))
                    BeginInstall();
            }
            if (GUILayout.Button("Open installed candidate folder"))
            {
                string absolute = Path.GetFullPath(Root);
                if (Directory.Exists(absolute))
                    EditorUtility.RevealInFinder(absolute);
                else
                    EditorUtility.DisplayDialog("Not installed", "Install the candidate package first.", "OK");
            }
        }

        private void BeginInstall()
        {
            downloadIndex = 0;
            downloading = true;
            status = "Starting download...";
            Directory.CreateDirectory(Root);
            DownloadNext();
        }

        private void DownloadNext()
        {
            if (downloadIndex >= Package.Length)
            {
                FinishInstall();
                return;
            }

            DownloadItem item = Package[downloadIndex];
            string destination = Root + "/" + item.RelativePath;
            string absolute = Path.GetFullPath(destination);
            Directory.CreateDirectory(Path.GetDirectoryName(absolute));

            activeRequest?.Dispose();
            activeRequest = UnityWebRequest.Get(ReleaseBase + item.FileName);
            activeOperation = activeRequest.SendWebRequest();
            status = "Downloading " + item.FileName + " (" + (downloadIndex + 1) + "/" + Package.Length + ")";
            EditorApplication.update -= PollDownload;
            EditorApplication.update += PollDownload;
        }

        private void PollDownload()
        {
            if (activeOperation == null || !activeOperation.isDone)
                return;

            EditorApplication.update -= PollDownload;
            DownloadItem item = Package[downloadIndex];
            if (activeRequest.result != UnityWebRequest.Result.Success)
            {
                string error = activeRequest.error;
                activeRequest.Dispose();
                activeRequest = null;
                activeOperation = null;
                downloading = false;
                status = "Download failed: " + error;
                Debug.LogError("[Heavy Haulers] Candidate package download failed: " + item.FileName + " — " + error);
                EditorUtility.DisplayDialog("Candidate download failed",
                    "Could not download " + item.FileName + ". Check the connection and try again.\n\n" + error, "OK");
                return;
            }

            string destination = Path.GetFullPath(Root + "/" + item.RelativePath);
            File.WriteAllBytes(destination, activeRequest.downloadHandler.data);
            activeRequest.Dispose();
            activeRequest = null;
            activeOperation = null;
            downloadIndex++;
            DownloadNext();
        }

        private void FinishInstall()
        {
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                for (int i = 0; i < ModelPaths.Length; i++)
                {
                    ConfigureModelImporter(ModelPaths[i]);
                    CreateVisualPrefab(i);
                }

                ConfigureCandidateTextures(Root + "/Tevy");
                ConfigureCandidateTextures(Root + "/Vinish");
                WriteInstallNotes();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                downloading = false;
                status = "Imported FBX files and created two visual-only prefabs. Unity runtime verification is still required.";
                Debug.Log("[Heavy Haulers] Candidate model package installed. Visual prefabs are ready for Unity inspection; no drivetrain or factory specifications were assigned.");
                EditorUtility.DisplayDialog("Candidate models installed",
                    "Both FBX models and their manifest were imported. Visual prefabs were created. " +
                    "They are not yet drivable and are not registered in the launch fleet.", "OK");
            }
            catch (Exception exception)
            {
                downloading = false;
                status = "Import failed: " + exception.Message;
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Candidate import failed", exception.Message, "OK");
            }
        }

        private static void ConfigureModelImporter(string assetPath)
        {
            ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (importer == null)
                throw new InvalidOperationException("Unity did not recognize the downloaded FBX: " + assetPath);

            importer.globalScale = 1f;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importMaterials = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.External;
            importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.optimizeMesh = true;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.Import;
            importer.SaveAndReimport();
        }

        private static void ConfigureCandidateTextures(string folder)
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                    continue;

                importer.maxTextureSize = 2048;
                importer.mipmapEnabled = true;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
            }
        }

        private static void CreateVisualPrefab(int index)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPaths[index]);
            if (model == null)
                throw new InvalidOperationException("FBX root object could not be loaded: " + ModelPaths[index]);

            string prefabFolder = Path.GetDirectoryName(PrefabPaths[index]).Replace("\\", "/");
            EnsureFolder(prefabFolder);

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            try
            {
                instance.name = index == 0 ? "Tevy_Visual" : "Vinish_Visual";
                TruckCandidateModelMarker marker = instance.AddComponent<TruckCandidateModelMarker>();
                Transform[] descendants = instance.GetComponentsInChildren<Transform>(true);
                List<Transform> wheels = new List<Transform>();
                List<Transform> beds = new List<Transform>();
                List<Transform> hydraulics = new List<Transform>();
                List<Transform> steering = new List<Transform>();

                foreach (Transform item in descendants)
                {
                    string key = item.name.ToLowerInvariant();
                    bool isSteeringPart = ContainsAny(key, "steering", "steer");
                    bool isMeshLeaf = ContainsAny(key, "_mesh", "_fittings");
                    if (!isSteeringPart && !isMeshLeaf && ContainsAny(key, "wheel", "tyre", "tire", "reifen"))
                        wheels.Add(item);
                    if (key == "bed" || key == "tipper" || key == "dump_body" ||
                        key == "dumpbody" || key == "cargo_box")
                        beds.Add(item);
                    if (!isMeshLeaf && ContainsAny(key, "hydraulic", "hoist", "cylinder", "ram", "piston"))
                        hydraulics.Add(item);
                    if (isSteeringPart && !isMeshLeaf)
                        steering.Add(item);
                }

                SerializedObject serialized = new SerializedObject(marker);
                serialized.FindProperty("candidateId").stringValue = CandidateIds[index];
                serialized.FindProperty("displayName").stringValue = CandidateNames[index];
                serialized.FindProperty("readinessNote").stringValue =
                    "Visual import only. Wheel and body meshes are classified by source names. " +
                    "WheelCollider placement, dump-body hinge calibration, chassis physics and factory drivetrain/brake data remain pending review.";
                SetTransformArray(serialized.FindProperty("wheelMeshes"), wheels);
                SetTransformArray(serialized.FindProperty("dumpBodyMeshes"), beds);
                SetTransformArray(serialized.FindProperty("hydraulicMeshes"), hydraulics);
                SetTransformArray(serialized.FindProperty("steeringMeshes"), steering);
                serialized.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(instance, PrefabPaths[index]);
                GameObject savedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPaths[index]);
                TruckCandidateModelMarker savedMarker = savedPrefab == null
                    ? null : savedPrefab.GetComponent<TruckCandidateModelMarker>();
                int expectedWheelCount = index == 0 ? 6 : 8;
                if (savedMarker == null || savedMarker.WheelMeshes.Length != expectedWheelCount)
                    Debug.LogWarning("[Heavy Haulers] " + CandidateNames[index] +
                        " expected " + expectedWheelCount + " wheel root(s), found " +
                        (savedMarker == null ? 0 : savedMarker.WheelMeshes.Length) +
                        ". Review the model manifest before creating wheel physics.");
            }
            finally
            {
                DestroyImmediate(instance);
            }
        }

        private static void SetTransformArray(SerializedProperty property, List<Transform> values)
        {
            property.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static bool ContainsAny(string value, params string[] tokens)
        {
            return tokens.Any(value.Contains);
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static void WriteInstallNotes()
        {
            StringBuilder notes = new StringBuilder();
            notes.AppendLine("# External truck candidate import");
            notes.AppendLine();
            notes.AppendLine("Package release: truck-model-candidates-2026-12-12-v1");
            notes.AppendLine();
            notes.AppendLine("| Candidate | Visual prefab | Status |");
            notes.AppendLine("|---|---|---|");
            for (int i = 0; i < PrefabPaths.Length; i++)
                notes.AppendLine("| " + CandidateNames[i] + " | " + PrefabPaths[i] + " | Visual-only; not drivable |");
            notes.AppendLine();
            notes.AppendLine("## Remaining work");
            notes.AppendLine("- Confirm imported scale, orientation and texture appearance in Unity.");
            notes.AppendLine("- Calibrate wheel collider centres/radii and axle roles against the imported geometry.");
            notes.AppendLine("- Establish dump-body hinge pivots and hydraulic actuation geometry.");
            notes.AppendLine("- Confirm exact real-world truck identity and matching factory powertrain, axle, brake and payload specifications.");
            notes.AppendLine("- Build dedicated physics profiles and production prefabs only after those inputs are established.");
            notes.AppendLine("- Keep both candidates outside the approved launch fleet until their vehicle specifications and handling are approved.");
            notes.AppendLine();
            notes.AppendLine("This installer does not claim that Unity import, prefab generation, runtime, physics or device tests have passed.");
            File.WriteAllText(Root + "/IMPORT_STATUS.md", notes.ToString(), new UTF8Encoding(false));
        }
    }
}
#endif
