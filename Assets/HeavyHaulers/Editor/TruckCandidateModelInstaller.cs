#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using UnityEditor;
using HeavyHaulers.Vehicle;
using UnityEngine;
using UnityEngine.Networking;

namespace HeavyHaulers.Editor
{
    public sealed class TruckCandidateModelInstaller : EditorWindow
    {
        private const string ReleaseBase =
            "https://github.com/mbr911/heavy-haulers-model-review/releases/download/truck-model-candidates-2026-12-12-v6/";
        private const string Root = "Assets/HeavyHaulers/Vehicles/ExternalCandidates";
        private static readonly DownloadItem[] Package =
        {
            new DownloadItem("dump-truck-v1-lod0.fbx", "Tevy/Models/dump-truck-v1-lod0.fbx"),
            new DownloadItem("dump-truck-v1-lod0_LOD1.fbx", "Tevy/Models/dump-truck-v1-lod0_LOD1.fbx"),
            new DownloadItem("dump-truck-v1-lod0_LOD2.fbx", "Tevy/Models/dump-truck-v1-lod0_LOD2.fbx"),
            new DownloadItem("tipper-truck.fbx", "Vinish/Models/tipper-truck.fbx"),
            new DownloadItem("tipper-truck_LOD1.fbx", "Vinish/Models/tipper-truck_LOD1.fbx"),
            new DownloadItem("tipper-truck_LOD2.fbx", "Vinish/Models/tipper-truck_LOD2.fbx"),
            new DownloadItem("conversion-report.json", "Shared/conversion-report.json"),
            new DownloadItem("model-manifest.json", "Shared/model-manifest.json"),
            new DownloadItem("SHA256SUMS.txt", "Shared/SHA256SUMS.txt")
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

        private static readonly string[] CandidateIds = { "tevy-offroad-candidate", "man-tgs-8x4-medium-height-tipper" };
        private static readonly string[] CandidateNames = { "Tevy — off-road/support candidate", "MAN TGS 8×4 — medium-height tipper" };
        private static readonly string[][] ModelPaths =
        {
            new[]
            {
                Root + "/Tevy/Models/dump-truck-v1-lod0.fbx",
                Root + "/Tevy/Models/dump-truck-v1-lod0_LOD1.fbx",
                Root + "/Tevy/Models/dump-truck-v1-lod0_LOD2.fbx"
            },
            new[]
            {
                Root + "/Vinish/Models/tipper-truck.fbx",
                Root + "/Vinish/Models/tipper-truck_LOD1.fbx",
                Root + "/Vinish/Models/tipper-truck_LOD2.fbx"
            }
        };
        private static readonly string[] PrefabPaths =
        {
            Root + "/Tevy/Prefabs/Tevy_Visual.prefab",
            Root + "/MAN_TGS_8x4/Prefabs/MAN_TGS_8x4.prefab"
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
                "Uses the checked-in package when available, or downloads the six FBX LOD files and geometry manifest from the permanent v6 release. It verifies SHA-256 before import. " +
                "It creates three-level LOD prefabs, disabled wheel anchors, Tevy articulated steering/hydraulic visuals, Vinish tailgate/procedural ram controls and shared moving-part pivots. Vinish is linked to a MAN TGS 8x4 research reference only; the generic mesh is not identified as a MAN and no MAN values are applied to runtime physics. Candidates remain outside the approved launch fleet.",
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
            bool packageAlreadyPresent = Package.All(item =>
                File.Exists(Path.GetFullPath(Root + "/" + item.RelativePath)));
            if (packageAlreadyPresent)
            {
                status = "Verifying checked-in candidate assets...";
                FinishInstall();
                return;
            }

            status = "Starting package download...";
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
                VerifyPackageChecksums();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                for (int i = 0; i < ModelPaths.Length; i++)
                {
                    for (int lod = 0; lod < ModelPaths[i].Length; lod++)
                        ConfigureModelImporter(ModelPaths[i][lod], true);
                    CreateVisualPrefab(i);
                }

                ConfigureCandidateTextures(Root + "/Tevy");
                ConfigureCandidateTextures(Root + "/Vinish");
                WriteInstallNotes();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                downloading = false;
                status = "Imported six FBX LOD files and created two three-level candidate rig prefabs with disabled wheel colliders. Unity calibration and runtime verification are still required.";
                Debug.Log("[Heavy Haulers] Candidate model package installed. Three-level LOD rig scaffolds are ready for Unity inspection; no drivetrain or factory specifications were assigned.");
                EditorUtility.DisplayDialog("Candidate models installed",
                    "All six LOD FBX files and the manifest were checksum-verified and imported. Candidate prefabs now contain model-specific steering, hydraulic, tailgate and dump-body rig scaffolds plus disabled wheel anchors. " +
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

        private static void VerifyPackageChecksums()
        {
            string checksumPath = Path.GetFullPath(Root + "/Shared/SHA256SUMS.txt");
            if (!File.Exists(checksumPath))
                throw new FileNotFoundException("The model package checksum manifest is missing.", checksumPath);

            string[] lines = File.ReadAllLines(checksumPath);
            HashSet<string> verifiedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] fields = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (fields.Length < 2)
                    throw new InvalidDataException("Invalid SHA256SUMS.txt entry: " + line);

                string fileName = Path.GetFileName(fields[fields.Length - 1].TrimStart('*'));
                DownloadItem item = Package.FirstOrDefault(entry => entry.FileName == fileName);
                if (item == null)
                    throw new InvalidDataException("Checksum manifest contains an unexpected file: " + fileName);

                string filePath = Path.GetFullPath(Root + "/" + item.RelativePath);
                if (!File.Exists(filePath))
                    throw new FileNotFoundException("A required model package file is missing.", filePath);

                byte[] actual;
                using (SHA256 sha = SHA256.Create())
                    actual = sha.ComputeHash(File.ReadAllBytes(filePath));
                string actualHex = BitConverter.ToString(actual).Replace("-", "").ToLowerInvariant();
                if (!string.Equals(actualHex, fields[0], StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("SHA-256 verification failed for " + fileName + ".");
                if (!verifiedFiles.Add(fileName))
                    throw new InvalidDataException("Duplicate checksum entry for " + fileName + ".");
            }

            if (verifiedFiles.Count != Package.Length - 1)
                throw new InvalidDataException("The checksum manifest did not verify every required model package file.");
        }

        private static void ConfigureModelImporter(string assetPath, bool importMaterials)
        {
            ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (importer == null)
                throw new InvalidOperationException("Unity did not recognize the downloaded FBX: " + assetPath);

            importer.globalScale = 1f;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importMaterials = importMaterials;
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
            string prefabFolder = Path.GetDirectoryName(PrefabPaths[index]).Replace("\\", "/");
            EnsureFolder(prefabFolder);
            GameObject root = new GameObject(index == 0 ? "Tevy_CandidateRig" : "MAN_TGS_8x4_Rig");
            GameObject[] modelInstances = new GameObject[3];

            try
            {
                for (int lod = 0; lod < modelInstances.Length; lod++)
                {
                    GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPaths[index][lod]);
                    if (modelAsset == null)
                        throw new InvalidOperationException("FBX root object could not be loaded: " + ModelPaths[index][lod]);

                    modelInstances[lod] = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                    if (modelInstances[lod] == null)
                        throw new InvalidOperationException("Could not instantiate model LOD: " + ModelPaths[index][lod]);
                    PrefabUtility.UnpackPrefabInstance(
                        modelInstances[lod], PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    modelInstances[lod].name = "Model_LOD" + lod;
                    modelInstances[lod].transform.SetParent(root.transform, false);
                }

                GameObject modelInstance = modelInstances[0];
                List<Transform> wheels = FindWheelRoots(modelInstance.transform);
                int expectedWheelCount = index == 0 ? 6 : 8;
                if (wheels.Count != expectedWheelCount)
                    throw new InvalidOperationException(CandidateNames[index] + " expected " +
                        expectedWheelCount + " named wheel roots, but the imported hierarchy contains " + wheels.Count + ".");

                Vector3 frontCenter = GetAxleCenter(wheels, index, true);
                Vector3 rearCenter = GetAxleCenter(wheels, index, false);
                Vector3 sourceForward = frontCenter - rearCenter;
                if (sourceForward.sqrMagnitude < 0.001f)
                    throw new InvalidOperationException("Could not determine the front-to-rear direction from named wheel groups.");

                Vector3 localForward = modelInstance.transform.InverseTransformDirection(sourceForward.normalized);
                Quaternion correction = Quaternion.FromToRotation(localForward, Vector3.forward);
                foreach (GameObject lodModel in modelInstances)
                    lodModel.transform.localRotation = correction * lodModel.transform.localRotation;

                // Cache renderers before moving each LOD bed under the shared dump-body pivot.
                Renderer[][] lodRenderers = modelInstances
                    .Select(lodModel => lodModel.GetComponentsInChildren<Renderer>(true))
                    .ToArray();
                if (lodRenderers.Any(renderers => renderers.Length == 0))
                    throw new InvalidOperationException("One or more LOD models have no renderers.");

                wheels = FindWheelRoots(modelInstance.transform);
                Vector3 frontAxleCenter = GetAxleCenter(wheels, index, true);
                Vector3 rearAxleCenter = GetAxleCenter(wheels, index, false);
                if (frontAxleCenter.z <= rearAxleCenter.z)
                    throw new InvalidOperationException("The normalized model does not place its front axle ahead of its rear axle on +Z.");

                // Cache all LOD wheel transforms before moving shared articulation/tailgate parts between LOD roots.
                Transform[][] wheelVisualRootsByLod = new Transform[wheels.Count][];
                for (int wheelIndex = 0; wheelIndex < wheels.Count; wheelIndex++)
                {
                    wheelVisualRootsByLod[wheelIndex] = new Transform[modelInstances.Length];
                    wheelVisualRootsByLod[wheelIndex][0] = wheels[wheelIndex];
                    for (int lod = 1; lod < modelInstances.Length; lod++)
                    {
                        Transform lodWheel = FindNamedTransform(modelInstances[lod].transform, wheels[wheelIndex].name);
                        if (lodWheel == null)
                            throw new InvalidOperationException(
                                "Wheel visual " + wheels[wheelIndex].name + " is missing from LOD" + lod + ".");
                        wheelVisualRootsByLod[wheelIndex][lod] = lodWheel;
                    }
                }

                string[] tevyActuatorPairs = index == 0
                    ? new[] { "hoist_ram_L", "hoist_ram_R", "steer_ram_L", "steer_ram_R" }
                    : Array.Empty<string>();
                Transform[][] tevyBarrelAnchorsByPair = index == 0
                    ? new Transform[tevyActuatorPairs.Length][]
                    : null;
                Transform[][] tevyRodAnchorsByPair = index == 0
                    ? new Transform[tevyActuatorPairs.Length][]
                    : null;
                if (index == 0)
                {
                    for (int pairIndex = 0; pairIndex < tevyActuatorPairs.Length; pairIndex++)
                    {
                        tevyBarrelAnchorsByPair[pairIndex] = new Transform[modelInstances.Length];
                        tevyRodAnchorsByPair[pairIndex] = new Transform[modelInstances.Length];
                        for (int lod = 0; lod < modelInstances.Length; lod++)
                        {
                            tevyBarrelAnchorsByPair[pairIndex][lod] =
                                FindNamedTransform(modelInstances[lod].transform, tevyActuatorPairs[pairIndex] + "_barrel");
                            tevyRodAnchorsByPair[pairIndex][lod] =
                                FindNamedTransform(modelInstances[lod].transform, tevyActuatorPairs[pairIndex] + "_rod");
                            if (tevyBarrelAnchorsByPair[pairIndex][lod] == null ||
                                tevyRodAnchorsByPair[pairIndex][lod] == null)
                                throw new InvalidOperationException(
                                    "Tevy hydraulic anchor pair " + tevyActuatorPairs[pairIndex] +
                                    " is incomplete in LOD" + lod + ".");
                        }
                    }
                }

                Transform dumpBody = FindDumpBodyRoot(modelInstance.transform);
                if (dumpBody == null)
                    throw new InvalidOperationException("No named dump-body root (Bed/bed/tipper) was found.");

                Bounds dumpBodyBounds = GetRendererBounds(dumpBody);
                Transform dumpPivot;
                if (index == 0 && dumpBody.name.Equals("bed", StringComparison.OrdinalIgnoreCase))
                {
                    // Tevy supplies the source-authored rear hinge transform; preserve it.
                    dumpPivot = dumpBody;
                }
                else
                {
                    // The Vinish bed must hinge over the rear axle, not at the rear-most mesh corner.
                    // Keep the pivot at the bed underside height and align its longitudinal position to the rear axle.
                    Vector3 hingePosition = new Vector3(
                        rearAxleCenter.x,
                        dumpBodyBounds.min.y,
                        rearAxleCenter.z);
                    if (rearAxleCenter.z < dumpBodyBounds.min.z - 0.25f ||
                        rearAxleCenter.z > dumpBodyBounds.max.z - 0.5f)
                        throw new InvalidOperationException(
                            "The rear axle does not align with the rear half of the dump body; refusing to create an unsafe hinge pivot.");

                    GameObject pivotObject = new GameObject("DumpBodyPivot_RearAxle");
                    pivotObject.transform.SetParent(root.transform, false);
                    pivotObject.transform.SetPositionAndRotation(hingePosition, Quaternion.identity);
                    dumpBody.SetParent(pivotObject.transform, true);
                    dumpPivot = pivotObject.transform;
                }

                // All LOD bed meshes must follow the same pivot or the box would snap when LOD changes.
                for (int lod = 1; lod < modelInstances.Length; lod++)
                {
                    Transform lodDumpBody = FindDumpBodyRoot(modelInstances[lod].transform);
                    if (lodDumpBody == null)
                        throw new InvalidOperationException("Dump-body root is missing from LOD" + lod + ".");
                    lodDumpBody.SetParent(dumpPivot, true);
                }

                Transform articulationPivot = index == 0
                    ? FindNamedTransform(modelInstance.transform, "front_frame")
                    : null;
                if (index == 0 && articulationPivot == null)
                    throw new InvalidOperationException("The Tevy articulated front-frame pivot was not found.");
                if (index == 0)
                {
                    for (int lod = 1; lod < modelInstances.Length; lod++)
                    {
                        Transform lodFrontFrame = FindNamedTransform(modelInstances[lod].transform, "front_frame");
                        if (lodFrontFrame == null)
                            throw new InvalidOperationException("The articulated front frame is missing from LOD" + lod + ".");
                        lodFrontFrame.SetParent(articulationPivot, true);
                    }
                }

                Transform tailgatePivot = index == 1
                    ? FindNamedTransform(modelInstance.transform, "Tailgate")
                    : null;
                if (index == 1 && tailgatePivot == null)
                    throw new InvalidOperationException("The Vinish top-hinged tailgate pivot was not found.");
                if (index == 1)
                {
                    for (int lod = 1; lod < modelInstances.Length; lod++)
                    {
                        Transform lodTailgate = FindNamedTransform(modelInstances[lod].transform, "Tailgate");
                        if (lodTailgate == null)
                            throw new InvalidOperationException("The tailgate is missing from LOD" + lod + ".");
                        lodTailgate.SetParent(tailgatePivot, true);
                    }
                }

                List<Transform> hydraulics = FindNamedParts(modelInstance.transform, false);
                List<Transform> steering = FindNamedParts(modelInstance.transform, true);
                if (index == 1)
                    CreateVinishProceduralHydraulicActuator(root, modelInstance.transform, dumpPivot, dumpBodyBounds, hydraulics);
                Dictionary<Transform, WheelCollider> collidersByWheel = new Dictionary<Transform, WheelCollider>();
                float radiusTotal = 0f;

                foreach (Transform wheel in wheels)
                {
                    Bounds wheelBounds = GetRendererBounds(wheel);
                    float radius = Mathf.Max(wheelBounds.extents.y, wheelBounds.extents.z);
                    if (radius < 0.2f || radius > 1.5f)
                        throw new InvalidOperationException("Wheel radius estimate is outside safe bounds for " + wheel.name + ": " + radius);

                    GameObject colliderObject = new GameObject("WheelCollider_" + wheel.name);
                    Transform colliderParent = articulationPivot != null && wheel.IsChildOf(articulationPivot)
                        ? articulationPivot
                        : root.transform;
                    colliderObject.transform.SetParent(colliderParent, true);
                    colliderObject.transform.SetPositionAndRotation(wheelBounds.center, Quaternion.identity);
                    WheelCollider wheelCollider = colliderObject.AddComponent<WheelCollider>();
                    wheelCollider.radius = radius;
                    wheelCollider.suspensionDistance = Mathf.Clamp(radius * 0.28f, 0.12f, 0.32f);
                    wheelCollider.mass = 60f;
                    wheelCollider.wheelDampingRate = 1.5f;
                    wheelCollider.forceAppPointDistance = radius * 0.2f;
                    wheelCollider.enabled = false;
                    collidersByWheel.Add(wheel, wheelCollider);
                    radiusTotal += radius;
                }

                WheelVisualSync wheelVisualSync = root.AddComponent<WheelVisualSync>();
                SerializedObject wheelSyncSerialized = new SerializedObject(wheelVisualSync);
                wheelSyncSerialized.FindProperty("visualRotationOffsetEuler").vector3Value = Vector3.zero;
                SerializedProperty wheelBindings = wheelSyncSerialized.FindProperty("wheelBindings");
                wheelBindings.arraySize = wheels.Count;
                for (int wheelIndex = 0; wheelIndex < wheels.Count; wheelIndex++)
                {
                    SerializedProperty binding = wheelBindings.GetArrayElementAtIndex(wheelIndex);
                    binding.FindPropertyRelative("wheelCollider").objectReferenceValue =
                        collidersByWheel[wheels[wheelIndex]];
                    SerializedProperty visualRoots = binding.FindPropertyRelative("visualRoots");
                    visualRoots.arraySize = modelInstances.Length;
                    for (int lod = 0; lod < modelInstances.Length; lod++)
                        visualRoots.GetArrayElementAtIndex(lod).objectReferenceValue =
                            wheelVisualRootsByLod[wheelIndex][lod];
                }
                wheelSyncSerialized.ApplyModifiedPropertiesWithoutUndo();

                ApplyLodMaterials(modelInstances, lodRenderers);

                LODGroup lodGroup = root.AddComponent<LODGroup>();
                lodGroup.fadeMode = LODFadeMode.None;
                lodGroup.animateCrossFading = false;
                lodGroup.SetLODs(new[]
                {
                    new LOD(0.58f, lodRenderers[0]),
                    new LOD(0.28f, lodRenderers[1]),
                    new LOD(0.08f, lodRenderers[2])
                });
                lodGroup.RecalculateBounds();

                List<AxleGroupData> axleGroups = BuildAxleGroups(wheels, index);
                TruckCandidateModelMarker marker = root.AddComponent<TruckCandidateModelMarker>();
                SerializedObject markerSerialized = new SerializedObject(marker);
                markerSerialized.FindProperty("candidateId").stringValue = CandidateIds[index];
                markerSerialized.FindProperty("displayName").stringValue = CandidateNames[index];
                markerSerialized.FindProperty("factoryReferenceId").stringValue = index == 1
                    ? "man-tgs-8x4-medium-height-tipper-uk-2022"
                    : string.Empty;
                markerSerialized.FindProperty("readinessNote").stringValue =
                    "Three-level mobile LOD candidate rig. WheelCollider anchors are present but disabled. " +
                    "Tevy articulation and source hydraulic anchors are mapped. MAN TGS 8×4 uses the generated front ram and geometry-derived bed pivot. " +
                    "MAN TGS 8×4 is linked to its selected 2022 UK factory reference build. The source model's Unity scale, wheel geometry and runtime calibration remain to be generated and verified. " +
                    "Axle drive roles, suspension, brakes, engine, gearbox, payload and hydraulic circuit still require compatibility checks and Unity calibration.";
                SetTransformArray(markerSerialized.FindProperty("wheelMeshes"), wheels);
                SetTransformArray(markerSerialized.FindProperty("dumpBodyMeshes"), new List<Transform> { dumpBody });
                SetTransformArray(markerSerialized.FindProperty("hydraulicMeshes"), hydraulics);
                SetTransformArray(markerSerialized.FindProperty("steeringMeshes"), steering);
                markerSerialized.ApplyModifiedPropertiesWithoutUndo();

                TruckDumpBodyController dumpController = root.AddComponent<TruckDumpBodyController>();
                SerializedObject dumpControllerSerialized = new SerializedObject(dumpController);
                dumpControllerSerialized.FindProperty("dumpBodyPivot").objectReferenceValue = dumpPivot;
                // Positive +Z is the truck front. Rotating around -X raises that front while the rear hinge stays fixed.
                Vector3 liftTestDirection = Quaternion.AngleAxis(5f, Vector3.left) * Vector3.forward;
                if (Vector3.Dot(liftTestDirection, Vector3.up) <= 0f)
                    throw new InvalidOperationException("Dump-body lift axis would lower the front instead of raising it.");
                dumpControllerSerialized.FindProperty("localRotationAxis").vector3Value = Vector3.left;
                dumpControllerSerialized.ApplyModifiedPropertiesWithoutUndo();

                if (index == 0)
                {
                    TruckArticulatedSteeringController articulatedController =
                        root.AddComponent<TruckArticulatedSteeringController>();
                    SerializedObject articulatedSerialized = new SerializedObject(articulatedController);
                    articulatedSerialized.FindProperty("articulationPivot").objectReferenceValue = articulationPivot;
                    articulatedSerialized.FindProperty("maximumArticulationAngleDegrees").floatValue = 30f;
                    articulatedSerialized.FindProperty("responseDegreesPerSecond").floatValue = 45f;
                    articulatedSerialized.ApplyModifiedPropertiesWithoutUndo();

                    for (int pairIndex = 0; pairIndex < tevyActuatorPairs.Length; pairIndex++)
                    {
                        for (int lod = 0; lod < modelInstances.Length; lod++)
                        {
                            AddHydraulicActuatorVisual(
                                root,
                                tevyBarrelAnchorsByPair[pairIndex][lod],
                                tevyRodAnchorsByPair[pairIndex][lod],
                                tevyActuatorPairs[pairIndex]);
                        }
                    }
                }
                else
                {
                    TruckTipperTailgateController tailgateController =
                        root.AddComponent<TruckTipperTailgateController>();
                    SerializedObject tailgateSerialized = new SerializedObject(tailgateController);
                    tailgateSerialized.FindProperty("dumpBody").objectReferenceValue = dumpController;
                    tailgateSerialized.FindProperty("tailgatePivot").objectReferenceValue = tailgatePivot;
                    tailgateSerialized.FindProperty("maximumOpenAngleDegrees").floatValue = 40f;
                    tailgateSerialized.ApplyModifiedPropertiesWithoutUndo();
                }

                TruckCandidateRigDescriptor rig = root.AddComponent<TruckCandidateRigDescriptor>();
                SerializedObject rigSerialized = new SerializedObject(rig);
                rigSerialized.FindProperty("candidateId").stringValue = CandidateIds[index];
                rigSerialized.FindProperty("geometryLayoutHint").stringValue = index == 0
                    ? "Six-wheel articulated dump truck across three axles. Steering is through the front-frame articulation joint, not front wheel steering. Drive hardware is unconfirmed."
                    : "Eight-wheel 8x4 road tipper across four axles. Source author notes the first two axles steer; rear tandem drive is expected for 8x4.";
                rigSerialized.FindProperty("isArticulated").boolValue = index == 0;
                rigSerialized.FindProperty("articulationPivot").objectReferenceValue = articulationPivot;
                rigSerialized.FindProperty("dumpBodyPivot").objectReferenceValue = dumpPivot;
                SetTransformArray(rigSerialized.FindProperty("hydraulicActuators"), hydraulics);
                SetTransformArray(rigSerialized.FindProperty("steeringActuators"), steering);
                rigSerialized.FindProperty("estimatedWheelRadiusMetres").floatValue = radiusTotal / Mathf.Max(1, wheels.Count);
                rigSerialized.FindProperty("estimatedAxleCount").intValue = axleGroups.Count;
                rigSerialized.FindProperty("calibrationStatus").stringValue =
                    "Three LOD render sets are grouped in an LODGroup. WheelCollider anchors are generated from LOD0 bounds and intentionally disabled. " +
                    "Confirm model scale, collider radius, suspension travel, steering and drive axle assignment in Unity before enabling. " +
                    "The MAN TGS 8×4 dump-body pivot and front hydraulic ram are geometry-derived and require Unity calibration. " +
                    "The Tevy model supplies a separate bed hinge and articulated front frame with separate steering/hoist ram parts.";
                SerializedProperty axleArray = rigSerialized.FindProperty("axleGroups");
                axleArray.arraySize = axleGroups.Count;
                for (int i = 0; i < axleGroups.Count; i++)
                {
                    SerializedProperty item = axleArray.GetArrayElementAtIndex(i);
                    item.FindPropertyRelative("axleId").stringValue = axleGroups[i].id;
                    item.FindPropertyRelative("roleHint").stringValue = axleGroups[i].roleHint;
                    item.FindPropertyRelative("steeringCandidate").boolValue = axleGroups[i].steeringCandidate;
                    item.FindPropertyRelative("driveCandidate").boolValue = axleGroups[i].driveCandidate;
                    SetTransformArray(item.FindPropertyRelative("wheelMeshes"), axleGroups[i].wheels);
                    SetWheelColliderArray(item.FindPropertyRelative("wheelColliders"), axleGroups[i].wheels, collidersByWheel);
                }
                rigSerialized.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPaths[index]);
                GameObject savedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPaths[index]);
                TruckCandidateModelMarker savedMarker = savedPrefab == null
                    ? null : savedPrefab.GetComponent<TruckCandidateModelMarker>();
                TruckCandidateRigDescriptor savedRig = savedPrefab == null
                    ? null : savedPrefab.GetComponent<TruckCandidateRigDescriptor>();
                LODGroup savedLodGroup = savedPrefab == null ? null : savedPrefab.GetComponent<LODGroup>();
                TruckDumpBodyController savedDumpController = savedPrefab == null
                    ? null : savedPrefab.GetComponent<TruckDumpBodyController>();
                WheelVisualSync savedWheelVisualSync = savedPrefab == null
                    ? null : savedPrefab.GetComponent<WheelVisualSync>();
                bool wheelVisualRigPresent = savedWheelVisualSync != null &&
                    savedWheelVisualSync.WheelBindings.Length == expectedWheelCount &&
                    savedWheelVisualSync.WheelBindings.All(binding =>
                        binding != null && binding.wheelCollider != null &&
                        binding.visualRoots != null && binding.visualRoots.Length == 3 &&
                        binding.visualRoots.All(visual => visual != null));
                bool steeringRigPresent = savedPrefab != null && (index == 0
                    ? savedPrefab.GetComponent<TruckArticulatedSteeringController>() != null &&
                      savedPrefab.GetComponents<TruckHydraulicActuatorVisual>().Length == 12
                    : savedPrefab.GetComponent<TruckTipperTailgateController>() != null &&
                      savedPrefab.GetComponent<TruckProceduralHydraulicActuator>() != null);
                if (savedMarker == null || savedRig == null || savedLodGroup == null ||
                    savedDumpController == null || !wheelVisualRigPresent || !steeringRigPresent ||
                    savedMarker.WheelMeshes.Length != expectedWheelCount ||
                    savedRig.AxleGroups.Length != (index == 0 ? 3 : 4) ||
                    savedLodGroup.GetLODs().Length != 3 ||
                    savedRig.IsArticulated != (index == 0) ||
                    (index == 0 && savedRig.ArticulationPivot == null))
                    throw new InvalidOperationException("The candidate prefab did not preserve its wheel, axle, LOD, steering and dump-body rig references.");
            }
            finally
            {
                DestroyImmediate(root);
            }
        }

        private static void ApplyLodMaterials(GameObject[] modelInstances, Renderer[][] lodRenderers)
        {
            Dictionary<string, Material[]> baseMaterialsByObject =
                new Dictionary<string, Material[]>(StringComparer.Ordinal);
            Dictionary<string, Material> baseMaterialsByName =
                new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);

            foreach (Renderer renderer in lodRenderers[0])
            {
                Material[] materials = renderer.sharedMaterials;
                baseMaterialsByObject[renderer.gameObject.name] = materials;
                foreach (Material material in materials)
                {
                    if (material != null && !baseMaterialsByName.ContainsKey(material.name))
                        baseMaterialsByName.Add(material.name, material);
                }
            }

            for (int lod = 1; lod < modelInstances.Length; lod++)
            {
                string suffix = "_LOD" + lod;
                foreach (Renderer renderer in lodRenderers[lod])
                {
                    string sourceName = renderer.gameObject.name;
                    if (sourceName.EndsWith(suffix, StringComparison.Ordinal))
                        sourceName = sourceName.Substring(0, sourceName.Length - suffix.Length);
                    if (!baseMaterialsByObject.TryGetValue(sourceName, out Material[] fallbackMaterials))
                        continue;

                    MeshFilter filter = renderer.GetComponent<MeshFilter>();
                    int subMeshCount = filter == null || filter.sharedMesh == null
                        ? renderer.sharedMaterials.Length : filter.sharedMesh.subMeshCount;
                    Material[] sourceMaterials = renderer.sharedMaterials;
                    if (sourceMaterials.Length != subMeshCount)
                    {
                        if (fallbackMaterials.Length == subMeshCount)
                        {
                            renderer.sharedMaterials = fallbackMaterials;
                            continue;
                        }

                        Debug.LogWarning("[Heavy Haulers] LOD" + lod + " material/submesh count mismatch for " +
                            renderer.name + ": " + sourceMaterials.Length + " materials, " + subMeshCount +
                            " submeshes. Keeping the imported LOD material assignment.");
                        continue;
                    }

                    Material[] remappedMaterials = new Material[subMeshCount];
                    for (int slot = 0; slot < subMeshCount; slot++)
                    {
                        Material sourceMaterial = sourceMaterials[slot];
                        if (sourceMaterial != null &&
                            baseMaterialsByName.TryGetValue(sourceMaterial.name, out Material baseMaterial))
                            remappedMaterials[slot] = baseMaterial;
                        else if (fallbackMaterials.Length == subMeshCount)
                            remappedMaterials[slot] = fallbackMaterials[slot];
                        else
                            remappedMaterials[slot] = sourceMaterial;
                    }

                    renderer.sharedMaterials = remappedMaterials;
                }
            }
        }

        private sealed class AxleGroupData
        {
            public string id;
            public string roleHint;
            public bool steeringCandidate;
            public bool driveCandidate;
            public List<Transform> wheels = new List<Transform>();
        }

        private static List<Transform> FindWheelRoots(Transform root)
        {
            List<Transform> result = new List<Transform>();
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            {
                string key = item.name.ToLowerInvariant();
                if (ContainsAny(key, "steering", "steer", "_mesh", "_fittings"))
                    continue;
                if (ContainsAny(key, "wheel", "tyre", "tire", "reifen"))
                    result.Add(item);
            }
            return result;
        }

        private static Vector3 GetAxleCenter(List<Transform> wheels, int modelIndex, bool front)
        {
            List<Transform> axle = new List<Transform>();
            foreach (Transform wheel in wheels)
            {
                string key = wheel.name.ToLowerInvariant();
                bool match = modelIndex == 0
                    ? (front ? ContainsAny(key, "wheel_fl", "wheel_fr") : ContainsAny(key, "wheel_rl", "wheel_rr"))
                    : (front ? ContainsAny(key, "wheel_1_") : ContainsAny(key, "wheel_4_"));
                if (match) axle.Add(wheel);
            }
            if (axle.Count != 2)
                throw new InvalidOperationException("Could not resolve the named " + (front ? "front" : "rear") + " wheel pair.");
            return (axle[0].position + axle[1].position) * 0.5f;
        }

        private static Transform FindNamedTransform(Transform root, string sourceName)
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            {
                string key = item.name.ToLowerInvariant();
                key = key.Replace("_lod1", "").Replace("_lod2", "");
                if (string.Equals(key, sourceName.ToLowerInvariant(), StringComparison.Ordinal))
                    return item;
            }
            return null;
        }

        private static void CreateVinishProceduralHydraulicActuator(
            GameObject prefabRoot, Transform modelRoot, Transform dumpPivot, Bounds bedBounds, List<Transform> hydraulicParts)
        {
            Transform chassis = FindNamedTransform(modelRoot, "Body");
            if (chassis == null)
                throw new InvalidOperationException("MAN TGS 8×4 chassis/body mesh was not found for the front ram anchor.");

            Bounds chassisBounds = GetRendererBounds(chassis);
            GameObject baseAnchorObject = new GameObject("MAN_Hydraulic_Base_Anchor");
            baseAnchorObject.transform.position = new Vector3(
                chassisBounds.center.x,
                chassisBounds.min.y + Mathf.Clamp(chassisBounds.size.y * 0.28f, 0.75f, 1.0f),
                chassisBounds.center.z + 0.35f);
            baseAnchorObject.transform.SetParent(chassis, true);

            GameObject rodAnchorObject = new GameObject("MAN_Hydraulic_Rod_Anchor");
            rodAnchorObject.transform.position = new Vector3(
                bedBounds.center.x,
                bedBounds.min.y + 0.16f,
                bedBounds.max.z - 0.55f);
            rodAnchorObject.transform.SetParent(dumpPivot, true);

            Renderer chassisRenderer = chassis.GetComponent<Renderer>();
            Material hydraulicMaterial = FindMaterial(chassisRenderer, "Hydraulic");
            Material steelMaterial = FindMaterial(chassisRenderer, "Steel");
            if (hydraulicMaterial == null) hydraulicMaterial = steelMaterial;
            if (steelMaterial == null) steelMaterial = hydraulicMaterial;
            if (hydraulicMaterial == null)
                throw new InvalidOperationException("No Hydraulic or Steel material was found for the generated front ram.");

            GameObject barrelVisual = CreateHydraulicCylinder(prefabRoot.transform, "MAN_Hydraulic_Barrel", hydraulicMaterial);
            GameObject rodVisual = CreateHydraulicCylinder(prefabRoot.transform, "MAN_Hydraulic_Rod", steelMaterial);

            TruckProceduralHydraulicActuator actuator =
                prefabRoot.AddComponent<TruckProceduralHydraulicActuator>();
            SerializedObject serialized = new SerializedObject(actuator);
            serialized.FindProperty("baseAnchor").objectReferenceValue = baseAnchorObject.transform;
            serialized.FindProperty("rodAnchor").objectReferenceValue = rodAnchorObject.transform;
            serialized.FindProperty("barrelVisual").objectReferenceValue = barrelVisual.transform;
            serialized.FindProperty("rodVisual").objectReferenceValue = rodVisual.transform;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            hydraulicParts.Add(baseAnchorObject.transform);
            hydraulicParts.Add(rodAnchorObject.transform);
        }

        private static GameObject CreateHydraulicCylinder(Transform parent, string objectName, Material material)
        {
            GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylinder.name = objectName;
            Collider primitiveCollider = cylinder.GetComponent<Collider>();
            if (primitiveCollider != null)
                DestroyImmediate(primitiveCollider);
            cylinder.transform.SetParent(parent, false);
            Renderer renderer = cylinder.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = material;
            return cylinder;
        }

        private static Material FindMaterial(Renderer renderer, string materialName)
        {
            if (renderer == null) return null;
            foreach (Material material in renderer.sharedMaterials)
            {
                if (material != null && material.name.IndexOf(materialName, StringComparison.OrdinalIgnoreCase) >= 0)
                    return material;
            }
            return null;
        }

        private static void AddHydraulicActuatorVisual(
            GameObject prefabRoot, Transform barrel, Transform rod, string pairName)
        {
            if (barrel == null || rod == null)
                throw new InvalidOperationException("Hydraulic actuator pair is incomplete: " + pairName + ".");

            TruckHydraulicActuatorVisual visual = prefabRoot.AddComponent<TruckHydraulicActuatorVisual>();
            SerializedObject serialized = new SerializedObject(visual);
            serialized.FindProperty("barrelAnchor").objectReferenceValue = barrel;
            serialized.FindProperty("rodAnchor").objectReferenceValue = rod;
            serialized.FindProperty("localCylinderAxis").vector3Value = Vector3.up;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform FindDumpBodyRoot(Transform root)
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            {
                string key = item.name.ToLowerInvariant();
                key = key.Replace("_lod1", "").Replace("_lod2", "");
                if (key == "bed" || key == "tipper" || key == "dump_body" ||
                    key == "dumpbody" || key == "cargo_box")
                    return item;
            }
            return null;
        }

        private static List<Transform> FindNamedParts(Transform root, bool steeringOnly)
        {
            List<Transform> result = new List<Transform>();
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
            {
                string key = item.name.ToLowerInvariant();
                if (ContainsAny(key, "_mesh", "_fittings")) continue;
                bool steeringActuator = ContainsAny(key, "steer_ram", "steering_linkage",
                    "steering_cylinder", "tie_rod");
                bool hydraulic = ContainsAny(key, "hydraulic", "hoist", "cylinder", "ram", "piston");
                if (steeringOnly ? steeringActuator : hydraulic)
                    result.Add(item);
            }
            return result;
        }

        private static List<AxleGroupData> BuildAxleGroups(List<Transform> wheels, int modelIndex)
        {
            List<AxleGroupData> result = new List<AxleGroupData>();
            string[] ids = modelIndex == 0
                ? new[] { "front", "middle", "rear" }
                : new[] { "axle-1", "axle-2", "axle-3", "axle-4" };

            foreach (string id in ids)
            {
                bool frontSteerAxle = modelIndex == 1 && (id == "axle-1" || id == "axle-2");
                bool rearDriveAxle = modelIndex == 1 && (id == "axle-3" || id == "axle-4");
                AxleGroupData group = new AxleGroupData
                {
                    id = id,
                    steeringCandidate = frontSteerAxle,
                    driveCandidate = rearDriveAxle,
                    roleHint = modelIndex == 0
                        ? (id == "front"
                            ? "Articulated front-frame axle; steering is by frame articulation, not wheel steer. Drive role unconfirmed."
                            : "Rear chassis axle on articulated dumper; drive role unconfirmed.")
                        : (frontSteerAxle
                            ? "Front steering axle per model-author notes; confirm exact hardware."
                            : "Rear driven tandem expected for an 8x4 layout; confirm exact hardware.")
                };

                foreach (Transform wheel in wheels)
                {
                    string key = wheel.name.ToLowerInvariant();
                    bool match = modelIndex == 0
                        ? (id == "front" ? ContainsAny(key, "wheel_fl", "wheel_fr")
                            : id == "middle" ? ContainsAny(key, "wheel_ml", "wheel_mr")
                            : ContainsAny(key, "wheel_rl", "wheel_rr"))
                        : key.Contains(id.Replace("axle-", "wheel_") + "_");
                    if (match) group.wheels.Add(wheel);
                }

                if (group.wheels.Count != 2)
                    throw new InvalidOperationException("Axle group " + id + " does not contain exactly two wheel ends.");
                result.Add(group);
            }
            return result;
        }

        private static Bounds GetRendererBounds(Transform root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                throw new InvalidOperationException("No renderer bounds found under " + root.name + ".");
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static void SetWheelColliderArray(
            SerializedProperty property, List<Transform> wheels, Dictionary<Transform, WheelCollider> collidersByWheel)
        {
            property.arraySize = wheels.Count;
            for (int i = 0; i < wheels.Count; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = collidersByWheel[wheels[i]];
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
            notes.AppendLine("Package release: truck-model-candidates-2026-12-12-v6");
            notes.AppendLine();
            notes.AppendLine("| Candidate | Candidate prefab | Rig scaffold | Status |");
            notes.AppendLine("|---|---|---|---|");
            for (int i = 0; i < PrefabPaths.Length; i++)
                notes.AppendLine("| " + CandidateNames[i] + " | " + PrefabPaths[i] + " | 3 LODs + disabled WheelColliders + axle groups | Not drivable; factory data pending |");
            notes.AppendLine();
            notes.AppendLine("## Remaining work");
            notes.AppendLine("- Confirm imported scale, orientation, LOD transitions and texture appearance in Unity.");
            notes.AppendLine("- Confirm wheel collider centres/radii and the generated axle groups against the imported geometry.");
            notes.AppendLine("- Confirm the Tevy source bed pivot and calibrate the estimated Vinish rear-bottom dump-body pivot; connect hydraulic actuation geometry.");
            notes.AppendLine("- Vinish has a research-only MAN TGS 8x4 reference link; compare actual Unity axle-centre geometry against the Medium Height and Normal Height factory builds without reshaping the mesh.");
            notes.AppendLine("- Do not treat the generic Vinish mesh as a MAN identity or copy MAN engine, gearbox, mass, payload or axle ratings into runtime physics.");
            notes.AppendLine("- Select a game-approved reference configuration and build dedicated physics profiles only after geometry, mass, payload, brake, suspension and PTO/hydraulic inputs are established.");
            notes.AppendLine("- Keep both candidates outside the approved launch fleet until their vehicle specifications and handling are approved.");
            notes.AppendLine();
            notes.AppendLine("This installer does not claim that Unity import, prefab generation, runtime, physics or device tests have passed.");
            File.WriteAllText(Root + "/IMPORT_STATUS.md", notes.ToString(), new UTF8Encoding(false));
        }
    }
}
#endif
