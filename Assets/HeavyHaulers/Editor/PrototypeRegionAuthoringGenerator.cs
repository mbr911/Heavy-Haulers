#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using HeavyHaulers.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Builds a deterministic, explicitly non-production road/region prototype on top of the terrain prototype.
    /// Generated assets are isolated from source vehicle assets and can be regenerated as one unit.
    /// </summary>
    public static class PrototypeRegionAuthoringGenerator
    {
        private const string GeneratedRoot = "Assets/HeavyHaulers/GeneratedWorld/PrototypeRegion";
        private const string RoadPrefabFolder = GeneratedRoot + "/RoadPrefabs";
        private const string RoadMeshFolder = GeneratedRoot + "/RoadMeshes";
        private const string MaterialFolder = GeneratedRoot + "/Materials";
        private const string RegionCatalogPath = "Assets/HeavyHaulers/World/Regions/PrototypeRegionCatalog.asset";
        private const string RoadCatalogPath = "Assets/HeavyHaulers/World/Roads/RoadNetworkCatalog.asset";
        private const string RoadPrefabPath = RoadPrefabFolder + "/PrototypeMainRoad.prefab";
        private const string RoadMaterialPath = MaterialFolder + "/PrototypeRoadSurface.mat";
        private const string PreviewSceneFolder = "Assets/HeavyHaulers/Scenes/Prototype";
        private const string PreviewScenePath = PreviewSceneFolder + "/PrototypeRegionPreview.unity";
        private const string GeneratedSceneRootName = "__GENERATED_PROTOTYPE_REGION__";
        private const string PrototypeRegionId = "prototype-central";
        private const float ChunkSize = 256f;
        private const float TerrainHeight = 72f;
        private const int TerrainSeed = 481516;

        private sealed class RoadSpan
        {
            public string Name;
            public SurfaceGrip Profile;
            public Vector3 Start;
            public Vector3 End;
            public RoadDamageKind DamageKind;
            public float DamagePosition;
            public float DamageOffset;
            public float DamageLength;
            public float DamageWidth;
            public float DamageDepth;
        }

        [MenuItem("Heavy Haulers/World/Generate Integrated Prototype Region")]
        public static void Generate()
        {
            if (!EditorUtility.DisplayDialog(
                "Generate integrated prototype region?",
                "This updates only the generated prototype road, its mesh assets, prototype catalogs and its dedicated preview scene. It does not alter vehicle source models or create the final city.",
                "Generate", "Cancel"))
                return;

            GenerateInternal();
        }

        public static void GenerateForFirstOpen()
        {
            GenerateInternal();
        }

        private static void GenerateInternal()
        {
            EnsureFolder("Assets/HeavyHaulers/World");
            EnsureFolder("Assets/HeavyHaulers/World/Regions");
            EnsureFolder("Assets/HeavyHaulers/World/Roads");
            EnsureFolder(GeneratedRoot);
            EnsureFolder(RoadPrefabFolder);
            EnsureFolder(RoadMeshFolder);
            EnsureFolder(MaterialFolder);

            string terrainCatalogPath = "Assets/HeavyHaulers/GeneratedWorld/WorldChunkCatalog.asset";
            if (AssetDatabase.LoadAssetAtPath<WorldChunkCatalog>(terrainCatalogPath) == null)
                WorldTerrainPrototypeGenerator.GenerateForFirstOpen();

            WorldChunkCatalog terrainCatalog = AssetDatabase.LoadAssetAtPath<WorldChunkCatalog>(terrainCatalogPath);
            if (terrainCatalog == null)
                throw new InvalidOperationException("The terrain prototype must be generated before the region can be authored.");
            if (!terrainCatalog.Validate(out List<string> terrainIssues))
                throw new InvalidOperationException(
                    "The terrain prototype must be valid before the region can be authored: " +
                    string.Join("; ", terrainIssues));

            WorldRegionCatalog regionCatalog = LoadOrCreate<WorldRegionCatalog>(RegionCatalogPath);
            EnsurePrototypeRegionCatalog(regionCatalog);
            ConfigureRegionCatalog(regionCatalog);

            Material roadMaterial = LoadOrCreateRoadMaterial();
            SurfaceGrip asphalt = AssetDatabase.LoadAssetAtPath<SurfaceGrip>(
                "Assets/HeavyHaulers/GeneratedWorld/SurfaceProfiles/AsphaltPrototype.asset");
            SurfaceGrip dirt = AssetDatabase.LoadAssetAtPath<SurfaceGrip>(
                "Assets/HeavyHaulers/GeneratedWorld/SurfaceProfiles/CompactedDirtPrototype.asset");
            if (asphalt == null || dirt == null)
                throw new InvalidOperationException("The terrain generator did not produce the required prototype surface profiles.");

            RoadSurfaceSection[] sections = BuildRoadPrefab(roadMaterial, asphalt, dirt);
            RoadNetworkCatalog roadCatalog = LoadOrCreate<RoadNetworkCatalog>(RoadCatalogPath);
            EnsurePrototypeRoadCatalog(roadCatalog);
            ConfigureRoadCatalog(roadCatalog, sections);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            List<string> regionIssues = new List<string>();
            if (!regionCatalog.Validate(out regionIssues))
                throw new InvalidOperationException("Prototype region catalog is invalid: " + string.Join("; ", regionIssues));

            List<string> roadIssues = roadCatalog.Validate();
            if (roadIssues.Count > 0)
                throw new InvalidOperationException("Prototype road network is invalid: " + string.Join("; ", roadIssues));

            if (!GeneratePreviewScene(terrainCatalog, regionCatalog))
                return;
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Heavy Haulers] Integrated prototype region generated: 25 terrain chunks, one region, a three-surface road route and a non-playable preview scene. Road and surface tuning remains prototype-only.");
            EditorUtility.DisplayDialog(
                "Prototype region generated",
                "The 5x5 terrain catalog, one region catalog, a connected three-section road route and a terrain-streaming preview scene are authored. The preview has no truck or career bootstrap; it is not the final city or a playable scene.",
                "OK");
        }

        private static void EnsurePrototypeRegionCatalog(WorldRegionCatalog catalog)
        {
            foreach (WorldRegionEntry region in catalog.Regions)
            {
                if (region != null && !string.Equals(region.RegionId, PrototypeRegionId, StringComparison.Ordinal))
                    throw new InvalidOperationException(
                        "The prototype region catalog contains a non-prototype region. Refusing to overwrite authored region data.");
            }
        }

        private static void EnsurePrototypeRoadCatalog(RoadNetworkCatalog catalog)
        {
            foreach (RoadRouteDefinition route in catalog.Routes)
            {
                if (route != null && !string.Equals(route.RouteId, "prototype-main-route", StringComparison.Ordinal))
                    throw new InvalidOperationException(
                        "The road catalog contains a non-prototype route. Refusing to overwrite authored road data.");
            }

            if (catalog.Connections.Count > 0 || catalog.Junctions.Count > 0)
                throw new InvalidOperationException(
                    "The road catalog contains authored junctions or connections. Refusing to overwrite road-network data.");
        }

        private static bool GeneratePreviewScene(
            WorldChunkCatalog terrainCatalog, WorldRegionCatalog regionCatalog)
        {
            EnsureFolder("Assets/HeavyHaulers/Scenes");
            EnsureFolder(PreviewSceneFolder);

            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene previewScene = SceneManager.GetSceneByPath(PreviewScenePath);
            bool openedForGeneration = !previewScene.IsValid() || !previewScene.isLoaded;
            if (openedForGeneration)
            {
                // Unity cannot create an additive scene while the active scene is untitled.
                // Ask the user to save it first so no open scene content can be discarded.
                if (!File.Exists(PreviewScenePath) &&
                    previousActiveScene.IsValid() &&
                    string.IsNullOrEmpty(previousActiveScene.path) &&
                    !EditorSceneManager.SaveScene(previousActiveScene))
                {
                    Debug.LogWarning(
                        "[Heavy Haulers] Preview generation was cancelled because the current untitled scene was not saved.");
                    return false;
                }

                previewScene = File.Exists(PreviewScenePath)
                    ? EditorSceneManager.OpenScene(PreviewScenePath, OpenSceneMode.Additive)
                    : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            }

            try
            {
                GameObject existingGeneratedRoot = null;
                foreach (GameObject rootObject in previewScene.GetRootGameObjects())
                {
                    if (string.Equals(rootObject.name, GeneratedSceneRootName, StringComparison.Ordinal))
                    {
                        existingGeneratedRoot = rootObject;
                        break;
                    }
                }

                if (File.Exists(PreviewScenePath) && existingGeneratedRoot == null)
                    throw new InvalidOperationException(
                        "The preview scene path already contains a scene not created by this generator. Refusing to replace it.");

                if (existingGeneratedRoot != null)
                    UnityEngine.Object.DestroyImmediate(existingGeneratedRoot);

                EditorSceneManager.SetActiveScene(previewScene);
                GameObject generatedRoot = new GameObject(GeneratedSceneRootName);

                GameObject runtimeRoot = new GameObject("WorldRuntime");
                runtimeRoot.transform.SetParent(generatedRoot.transform, false);
                GameObject chunkParentObject = new GameObject("StreamedChunks");
                chunkParentObject.transform.SetParent(runtimeRoot.transform, false);
                GameObject focusObject = new GameObject("FutureTruckFocus");
                focusObject.transform.SetParent(generatedRoot.transform, false);
                focusObject.transform.position = new Vector3(
                    0f, SampleTerrainHeight(0f, -40f) + 0.5f, -40f);

                WorldChunkStreamer streamer = runtimeRoot.AddComponent<WorldChunkStreamer>();
                SerializedObject streamerSerialized = new SerializedObject(streamer);
                streamerSerialized.FindProperty("catalog").objectReferenceValue = terrainCatalog;
                streamerSerialized.FindProperty("regionCatalog").objectReferenceValue = regionCatalog;
                streamerSerialized.FindProperty("focus").objectReferenceValue = focusObject.transform;
                streamerSerialized.FindProperty("chunkParent").objectReferenceValue = chunkParentObject.transform;
                streamerSerialized.FindProperty("worldOrigin").vector3Value = Vector3.zero;
                streamerSerialized.FindProperty("loadRadiusChunks").intValue = 2;
                streamerSerialized.FindProperty("unloadRadiusChunks").intValue = 3;
                streamerSerialized.FindProperty("maximumChunkOperationsPerFrame").intValue = 1;
                streamerSerialized.FindProperty("maximumRouteCorridorChunks").intValue = 128;
                streamerSerialized.ApplyModifiedPropertiesWithoutUndo();

                GameObject roadPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RoadPrefabPath);
                if (roadPrefab == null)
                    throw new InvalidOperationException("The prototype road prefab is missing while creating the preview scene.");
                GameObject roadContainer = new GameObject("AuthoredRoadNetwork");
                roadContainer.transform.SetParent(generatedRoot.transform, false);
                GameObject roadInstance = PrefabUtility.InstantiatePrefab(
                    roadPrefab, roadContainer.transform) as GameObject;
                if (roadInstance == null)
                    throw new InvalidOperationException("Could not place the prototype road prefab in the preview scene.");

                GameObject spawnMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                spawnMarker.name = "FutureTruckSpawnMarker_NotAVehicle";
                spawnMarker.transform.SetParent(generatedRoot.transform, false);
                spawnMarker.transform.position = new Vector3(
                    0f, SampleTerrainHeight(0f, -40f) + 0.5f, -40f);
                spawnMarker.transform.localScale = new Vector3(0.45f, 0.5f, 0.45f);
                Collider markerCollider = spawnMarker.GetComponent<Collider>();
                if (markerCollider != null)
                    UnityEngine.Object.DestroyImmediate(markerCollider);

                EditorSceneManager.MarkSceneDirty(previewScene);
                if (!EditorSceneManager.SaveScene(previewScene, PreviewScenePath))
                    throw new InvalidOperationException("Unity could not save the generated prototype preview scene.");
            }
            finally
            {
                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded &&
                    previousActiveScene != previewScene)
                    EditorSceneManager.SetActiveScene(previousActiveScene);

                if (openedForGeneration && previewScene.IsValid() && previewScene.isLoaded)
                    EditorSceneManager.CloseScene(previewScene, true);
            }

            return true;
        }

        private static void ConfigureRegionCatalog(WorldRegionCatalog catalog)
        {
            SerializedObject serialized = new SerializedObject(catalog);
            SerializedProperty regions = serialized.FindProperty("regions");
            regions.arraySize = 1;
            SerializedProperty region = regions.GetArrayElementAtIndex(0);
            region.FindPropertyRelative("regionId").stringValue = PrototypeRegionId;
            region.FindPropertyRelative("displayName").stringValue = "Prototype Central Region";
            region.FindPropertyRelative("category").enumValueIndex = (int)WorldRegionCategory.Rural;

            SerializedProperty coordinates = region.FindPropertyRelative("chunkCoordinates");
            coordinates.arraySize = 25;
            int index = 0;
            for (int x = -2; x <= 2; x++)
            for (int z = -2; z <= 2; z++)
                coordinates.GetArrayElementAtIndex(index++).vector2IntValue = new Vector2Int(x, z);

            region.FindPropertyRelative("connectedRegionIds").arraySize = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }

        private static RoadSurfaceSection[] BuildRoadPrefab(
            Material visualMaterial, SurfaceGrip asphalt, SurfaceGrip dirt)
        {
            Vector3 p0 = RoadPoint(-500f, -70f);
            Vector3 p1 = RoadPoint(-170f, -22f);
            Vector3 p2 = RoadPoint(170f, 18f);
            Vector3 p3 = RoadPoint(500f, 66f);

            RoadSpan[] spans =
            {
                new RoadSpan
                {
                    Name = "Asphalt_West",
                    Profile = asphalt,
                    Start = p0,
                    End = p1,
                    DamageKind = RoadDamageKind.Pothole,
                    DamagePosition = 0.63f,
                    DamageOffset = -0.22f,
                    DamageLength = 2.2f,
                    DamageWidth = 0.9f,
                    DamageDepth = 0.14f
                },
                new RoadSpan
                {
                    Name = "CompactedDirt_Centre",
                    Profile = dirt,
                    Start = p1,
                    End = p2,
                    DamageKind = RoadDamageKind.Washboard,
                    DamagePosition = 0.52f,
                    DamageOffset = 0.08f,
                    DamageLength = 10f,
                    DamageWidth = 3.1f,
                    DamageDepth = 0.045f
                },
                new RoadSpan
                {
                    Name = "Asphalt_East",
                    Profile = asphalt,
                    Start = p2,
                    End = p3,
                    DamageKind = RoadDamageKind.RaisedBump,
                    DamagePosition = 0.41f,
                    DamageOffset = 0.28f,
                    DamageLength = 2.8f,
                    DamageWidth = 1.1f,
                    DamageDepth = 0.09f
                }
            };

            GameObject root = new GameObject("PrototypeMainRoad");
            try
            {
                for (int i = 0; i < spans.Length; i++)
                {
                    RoadSpan span = spans[i];
                    GameObject sectionObject = new GameObject(span.Name);
                    sectionObject.transform.SetParent(root.transform, false);
                    RoadSurfaceSection section = sectionObject.AddComponent<RoadSurfaceSection>();
                    ConfigureRoadSection(section, span, visualMaterial);

                    Mesh generatedMesh = section.GenerateMesh();
                    string meshPath = RoadMeshFolder + "/" + span.Name + ".asset";
                    Mesh meshAsset = SaveOrUpdateMesh(meshPath, generatedMesh);
                    section.AssignGeneratedMesh(meshAsset);
                }

                PrefabUtility.SaveAsPrefabAsset(root, RoadPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }

            GameObject roadPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RoadPrefabPath);
            if (roadPrefab == null)
                throw new InvalidOperationException("Could not load the generated prototype road prefab.");

            RoadSurfaceSection[] prefabSections = roadPrefab.GetComponentsInChildren<RoadSurfaceSection>(true);
            if (prefabSections.Length != spans.Length)
                throw new InvalidOperationException("The generated road prefab does not contain all three road sections.");

            return prefabSections;
        }

        private static void ConfigureRoadSection(
            RoadSurfaceSection section, RoadSpan span, Material visualMaterial)
        {
            SerializedObject serialized = new SerializedObject(section);
            serialized.FindProperty("surfaceProfile").objectReferenceValue = span.Profile;
            serialized.FindProperty("visualMaterial").objectReferenceValue = visualMaterial;
            serialized.FindProperty("longitudinalSegmentsPerSpan").intValue = 32;
            serialized.FindProperty("lateralSegments").intValue = 10;
            serialized.FindProperty("generateAtRuntime").boolValue = false;

            SerializedProperty points = serialized.FindProperty("controlPoints");
            points.arraySize = 2;
            SetRoadPoint(points.GetArrayElementAtIndex(0), span.Start);
            SetRoadPoint(points.GetArrayElementAtIndex(1), span.End);

            SerializedProperty damage = serialized.FindProperty("damage");
            damage.arraySize = 1;
            SerializedProperty item = damage.GetArrayElementAtIndex(0);
            item.FindPropertyRelative("kind").enumValueIndex = (int)span.DamageKind;
            item.FindPropertyRelative("normalizedDistance").floatValue = span.DamagePosition;
            item.FindPropertyRelative("lateralOffset").floatValue = span.DamageOffset;
            item.FindPropertyRelative("longitudinalRadiusMetres").floatValue = span.DamageLength;
            item.FindPropertyRelative("lateralRadiusMetres").floatValue = span.DamageWidth;
            item.FindPropertyRelative("depthMetres").floatValue = span.DamageDepth;

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(section);
        }

        private static void SetRoadPoint(SerializedProperty point, Vector3 position)
        {
            point.FindPropertyRelative("localPosition").vector3Value = position;
            point.FindPropertyRelative("widthMetres").floatValue = 7f;
            point.FindPropertyRelative("crossfallDegrees").floatValue = 1.2f;
        }

        private static void ConfigureRoadCatalog(
            RoadNetworkCatalog catalog, RoadSurfaceSection[] sections)
        {
            SerializedObject serialized = new SerializedObject(catalog);
            SerializedProperty routes = serialized.FindProperty("routes");
            routes.arraySize = 1;
            SerializedProperty route = routes.GetArrayElementAtIndex(0);
            route.FindPropertyRelative("routeId").stringValue = "prototype-main-route";
            route.FindPropertyRelative("startRegionId").stringValue = PrototypeRegionId;
            route.FindPropertyRelative("endRegionId").stringValue = PrototypeRegionId;
            route.FindPropertyRelative("isTwoWay").boolValue = true;
            SerializedProperty routeSections = route.FindPropertyRelative("sections");
            routeSections.arraySize = sections.Length;
            for (int i = 0; i < sections.Length; i++)
                routeSections.GetArrayElementAtIndex(i).objectReferenceValue = sections[i];

            serialized.FindProperty("connections").arraySize = 0;
            serialized.FindProperty("junctions").arraySize = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }

        private static Vector3 RoadPoint(float x, float z)
        {
            return new Vector3(x, SampleTerrainHeight(x, z) + 0.22f, z);
        }

        private static float SampleTerrainHeight(float worldX, float worldZ)
        {
            int chunkX = Mathf.FloorToInt(worldX / ChunkSize);
            int chunkZ = Mathf.FloorToInt(worldZ / ChunkSize);
            string terrainPath = "Assets/HeavyHaulers/GeneratedWorld/TerrainData/TerrainData_" +
                chunkX + "_" + chunkZ + ".asset";
            TerrainData terrainData = AssetDatabase.LoadAssetAtPath<TerrainData>(terrainPath);
            if (terrainData != null)
            {
                float normalizedX = Mathf.Clamp01((worldX - chunkX * ChunkSize) / ChunkSize);
                float normalizedZ = Mathf.Clamp01((worldZ - chunkZ * ChunkSize) / ChunkSize);
                return terrainData.GetInterpolatedHeight(normalizedX, normalizedZ);
            }

            // Keep a deterministic fallback for a partially generated editor workspace.
            float broad = Mathf.PerlinNoise(
                (worldX + TerrainSeed * 0.17f) * 0.0018f,
                (worldZ - TerrainSeed * 0.11f) * 0.0018f);
            float medium = Mathf.PerlinNoise(
                (worldX - TerrainSeed * 0.07f) * 0.0065f,
                (worldZ + TerrainSeed * 0.13f) * 0.0065f);
            float detail = Mathf.PerlinNoise(
                (worldX + TerrainSeed * 0.19f) * 0.021f,
                (worldZ + TerrainSeed * 0.23f) * 0.021f);
            float normalizedHeight = Mathf.Clamp01(0.12f + broad * 0.38f + medium * 0.075f + detail * 0.018f);
            return normalizedHeight * TerrainHeight;
        }

        private static Material LoadOrCreateRoadMaterial()
        {
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(RoadMaterialPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null)
                throw new InvalidOperationException("No supported Unity surface shader was found for the prototype road material.");

            if (existing == null)
            {
                existing = new Material(shader);
                AssetDatabase.CreateAsset(existing, RoadMaterialPath);
            }
            else if (existing.shader != shader)
            {
                existing.shader = shader;
            }

            existing.name = "PrototypeRoadSurface";
            existing.color = new Color(0.24f, 0.23f, 0.21f, 1f);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static Mesh SaveOrUpdateMesh(string path, Mesh generated)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                generated.name = System.IO.Path.GetFileNameWithoutExtension(path);
                AssetDatabase.CreateAsset(generated, path);
                return generated;
            }

            EditorUtility.CopySerialized(generated, existing);
            existing.name = System.IO.Path.GetFileNameWithoutExtension(path);
            UnityEngine.Object.DestroyImmediate(generated);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int separator = path.LastIndexOf('/');
            if (separator <= 0) return;
            string parent = path.Substring(0, separator);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            if (AssetDatabase.IsValidFolder(parent))
                AssetDatabase.CreateFolder(parent, path.Substring(separator + 1));
        }
    }
}
#endif
