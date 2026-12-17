#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using HeavyHaulers.World;
using HeavyHaulers.Vehicle;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Builds the real GIS-backed Atbara opening scene, runtime services and all career screens.
    /// The DEM and road network are imported from the checked-in GIS payload; no blockout geometry is used.
    /// </summary>
    public static class AtbaraReleaseSceneGenerator
    {
        private const string GisRoot = "Assets/HeavyHaulers/World/Atbara/GISData/unity_import";
        private const string GeneratedRoot = "Assets/HeavyHaulers/World/Atbara/Generated";
        private const string SceneFolder = "Assets/HeavyHaulers/Scenes";
        private const string ScenePath = SceneFolder + "/Atbara_Main.unity";
        private const string ManifestPath = GisRoot + "/unity_gis_manifest.json";
        private const string HeightmapPath = GisRoot + "/terrain/atbara_heightmap_float32.raw";
        private const string RoadsPath = GisRoot + "/vectors/01_lines.geojson";
        private const string BuildingsPath = GisRoot + "/vectors/03_multipolygons.geojson";
        private const float BuildingChunkMetres = 16384f;
        private const float BuildingDetailRadiusMetres = 6000f;
        private const string ManTruckId = "man-tgs-8x4-medium-height-tipper";
        private const string ManPrefabPath =
            "Assets/HeavyHaulers/Vehicles/ExternalCandidates/MAN_TGS_8x4/Prefabs/MAN_TGS_8x4.prefab";

        [Serializable] private sealed class Manifest { public Origin origin; public Heightmap unity_heightmap; }
        [Serializable] private sealed class Origin { public double latitude; public double longitude; public double elevation_metres; }
        [Serializable] private sealed class Heightmap
        {
            public int width; public int height; public double[] geotransform;
            public double minimum_elevation_metres; public double maximum_elevation_metres;
            public double no_data_value; public string coordinate_reference; public string sample_format;
        }

        private sealed class RoadBucket
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<int> triangles = new List<int>();
            public readonly List<Vector2> uvs = new List<Vector2>();
        }

        private sealed class BuildingBucket
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<int> triangles = new List<int>();
            public readonly List<Vector2> uvs = new List<Vector2>();
            public bool HasGeometry => vertices.Count > 0;
        }

        [MenuItem("Heavy Haulers/Release/Generate Complete Atbara Game Scene")]
        public static void Generate()
        {
            if (!File.Exists(ManifestPath) || !File.Exists(HeightmapPath) || !File.Exists(RoadsPath) || !File.Exists(BuildingsPath))
            {
                EditorUtility.DisplayDialog("Atbara GIS data missing",
                    "The published Atbara GIS manifest, Float32 heightmap, road vectors and building polygons must exist in the project before generation.",
                    "OK");
                return;
            }

            Scene active = SceneManager.GetActiveScene();
            if (active.IsValid() && active.isDirty &&
                !EditorUtility.DisplayDialog("Unsaved scene changes",
                    "The active scene has unsaved changes. The Atbara release scene will be generated in a new scene.",
                    "Continue", "Cancel")) return;

            try
            {
                EnsureFolder("Assets/HeavyHaulers/Generated");
                EnsureFolder(GeneratedRoot);
                EnsureFolder(GeneratedRoot + "/RoadMeshes");
                EnsureFolder(GeneratedRoot + "/BuildingMeshes");
                EnsureFolder(GeneratedRoot + "/Materials");
                EnsureFolder(SceneFolder);

                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                scene.name = "Atbara_Main";

                Manifest manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
                Validate(manifest);
                Terrain terrain = CreateTerrain(manifest);
                CreateRoadNetwork(manifest, terrain);
                CreateBuildingMasses(manifest, terrain);
                CreateEnvironment();
                Vector3 cityOffset = AtbaraCityOffset(manifest);
                cityOffset.y = terrain.SampleHeight(cityOffset) + terrain.transform.position.y;
                CreateReleaseCamera(cityOffset);

                // Persist the GIS world first so the generated scene survives a later MAN package download interruption.
                RegisterScene();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.SaveAssets();

                AtbaraMvpRuntimeAuthoring.BuildCurrentScene(() =>
                {
                    GameObject runtimeServices = GameObject.Find("Atbara MVP Career Services");
                    if (runtimeServices == null) throw new InvalidOperationException("MAN career services were not authored in the Atbara scene.");
                    runtimeServices.transform.position = cityOffset;
                    EnsureRealManPrefabRegistered();
                    RelocateCareerObjects(cityOffset);
                    GameObject cityMarker = new GameObject("Atbara City Centre - OSM place node");
                    cityMarker.transform.position = cityOffset;
                    GenerateCareerScreens();
                    WireGeneratedSceneScreens();
                    RegisterScene();
                    EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                    EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                    Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
                    Debug.Log("[Heavy Haulers] Atbara_Main generated from the published FABDEM terrain and OSM road vectors. MAN TGS 8x4 runtime and career screens are included. Scene registered in Build Settings.");
                    EditorUtility.DisplayDialog("Atbara game scene generated",
                        "Atbara_Main.unity has been saved and registered in Build Settings. It contains the GIS terrain, imported OSM road network, MAN TGS 8x4 runtime services and the complete career screen set.",
                        "Open Atbara Scene");
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                });
            }
            catch (Exception ex)
            {
                Debug.LogError("[Heavy Haulers] Atbara release scene generation failed: " + ex);
                EditorUtility.DisplayDialog("Atbara generation failed", ex.Message, "OK");
            }
        }

        private static void Validate(Manifest m)
        {
            if (m == null || m.origin == null || m.unity_heightmap == null)
                throw new InvalidDataException("The Atbara GIS manifest is missing origin or heightmap metadata.");
            Heightmap h = m.unity_heightmap;
            if (h.width != 2049 || h.height != 2049 || h.geotransform == null || h.geotransform.Length != 6)
                throw new InvalidDataException("The GIS heightmap must be the published 2049 x 2049 Float32 raster.");
            if (h.coordinate_reference != "EPSG:32636" || h.sample_format != "IEEE Float32 little-endian ENVI")
                throw new InvalidDataException("The GIS heightmap CRS or sample format is not supported.");
            if (Math.Abs(h.geotransform[2]) > 1e-9 || Math.Abs(h.geotransform[4]) > 1e-9 ||
                h.geotransform[1] <= 0 || h.geotransform[5] >= 0)
                throw new InvalidDataException("The GIS heightmap geotransform is not north-up metric data.");
        }

        private static Terrain CreateTerrain(Manifest manifest)
        {
            string assetPath = GeneratedRoot + "/Atbara_TerrainData.asset";
            TerrainData data = AssetDatabase.LoadAssetAtPath<TerrainData>(assetPath);
            Heightmap h = manifest.unity_heightmap;
            if (data == null)
            {
                byte[] bytes = File.ReadAllBytes(HeightmapPath);
                int count = checked(h.width * h.height);
                if (bytes.Length != checked(count * sizeof(float)))
                    throw new InvalidDataException("The GIS heightmap byte count does not match its manifest dimensions.");
                float[] samples = new float[count];
                Buffer.BlockCopy(bytes, 0, samples, 0, bytes.Length);
                if (!BitConverter.IsLittleEndian)
                {
                    for (int i = 0; i < bytes.Length; i += 4) Array.Reverse(bytes, i, 4);
                    Buffer.BlockCopy(bytes, 0, samples, 0, bytes.Length);
                }

                float[,] heights = new float[h.height, h.width];
                double range = h.maximum_elevation_metres - h.minimum_elevation_metres;
                for (int row = 0; row < h.height; row++)
                {
                    int targetRow = h.height - 1 - row;
                    int offset = row * h.width;
                    for (int col = 0; col < h.width; col++)
                    {
                        float value = samples[offset + col];
                        heights[targetRow, col] = float.IsNaN(value) || float.IsInfinity(value) ||
                            Math.Abs(value - h.no_data_value) < 0.001d ? 0f :
                            Mathf.Clamp01((float)((value - h.minimum_elevation_metres) / range));
                    }
                }

                data = new TerrainData
                {
                    name = "Atbara_TerrainData",
                    heightmapResolution = h.width,
                    size = new Vector3(
                        (float)((h.width - 1) * h.geotransform[1]),
                        (float)range,
                        (float)((h.height - 1) * Math.Abs(h.geotransform[5])))
                };
                data.SetHeights(0, 0, heights);
                AssetDatabase.CreateAsset(data, assetPath);
            }

            ConfigureDesertTerrainLayer(data);

            if (!WorldGeographicProjection.TryProjectUtm(manifest.origin.latitude, manifest.origin.longitude,
                36, true, out double originEasting, out double originNorthing))
                throw new InvalidOperationException("The Atbara origin could not be projected to UTM zone 36N.");

            double minE = h.geotransform[0] + h.geotransform[1] * 0.5d;
            double maxN = h.geotransform[3];
            double minN = maxN + (h.height - 0.5d) * h.geotransform[5];
            Vector3 position = new Vector3((float)(minE - originEasting),
                (float)(h.minimum_elevation_metres - manifest.origin.elevation_metres),
                (float)(minN - originNorthing));

            GameObject terrainObject = Terrain.CreateTerrainGameObject(data);
            terrainObject.name = "Atbara - FABDEM GIS Terrain";
            terrainObject.transform.position = position;
            terrainObject.GetComponent<Terrain>().heightmapPixelError = 8f;
            terrainObject.GetComponent<Terrain>().drawInstanced = true;
            return terrainObject.GetComponent<Terrain>();
        }

        private static void ConfigureDesertTerrainLayer(TerrainData data)
        {
            const string texturePath = GeneratedRoot + "/Materials/Atbara_Desert_Surface.asset";
            const string layerPath = GeneratedRoot + "/Materials/Atbara_Desert_TerrainLayer.terrainlayer";

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null)
            {
                const int resolution = 256;
                texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, true, false)
                {
                    name = "Atbara_Desert_Surface",
                    wrapMode = TextureWrapMode.Repeat,
                    filterMode = FilterMode.Bilinear,
                    anisoLevel = 2
                };

                Color[] pixels = new Color[resolution * resolution];
                for (int y = 0; y < resolution; y++)
                {
                    for (int x = 0; x < resolution; x++)
                    {
                        float broad = Mathf.PerlinNoise(x * 0.018f, y * 0.018f);
                        float fine = Mathf.PerlinNoise(x * 0.075f + 17.3f, y * 0.075f + 8.1f);
                        float shade = Mathf.Clamp(0.88f + (broad - 0.5f) * 0.13f + (fine - 0.5f) * 0.045f, 0.78f, 0.98f);
                        pixels[y * resolution + x] = new Color(0.72f * shade, 0.61f * shade, 0.43f * shade, 1f);
                    }
                }

                texture.SetPixels(pixels);
                texture.Apply(true, false);
                AssetDatabase.CreateAsset(texture, texturePath);
            }

            TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
            if (layer == null)
            {
                layer = new TerrainLayer { name = "Atbara Desert Sand" };
                AssetDatabase.CreateAsset(layer, layerPath);
            }

            layer.diffuseTexture = texture;
            layer.tileSize = new Vector2(48f, 48f);
            layer.tileOffset = Vector2.zero;
            layer.metallic = 0f;
            layer.smoothness = 0.04f;
            EditorUtility.SetDirty(layer);

            data.terrainLayers = new[] { layer };
            data.baseMapResolution = 1024;
            data.SetBaseMapDirty();
            EditorUtility.SetDirty(data);
        }

        private static void CreateRoadNetwork(Manifest manifest, Terrain terrain)
        {
            string json = File.ReadAllText(RoadsPath);
            Dictionary<string, RoadBucket> buckets = new Dictionary<string, RoadBucket>();
            Match featureArray = Regex.Match(json, "\"features\"\\s*:\\s*\\[");
            if (!featureArray.Success) throw new InvalidDataException("The OSM road GeoJSON has no features array.");

            int index = featureArray.Index + featureArray.Length;
            int depth = 0;
            bool inString = false, escaped = false;
            int start = -1;
            for (int i = index; i < json.Length; i++)
            {
                char ch = json[i];
                if (inString)
                {
                    if (escaped) escaped = false;
                    else if (ch == '\\') escaped = true;
                    else if (ch == '"') inString = false;
                    continue;
                }
                if (ch == '"') { inString = true; continue; }
                if (ch == '{')
                {
                    if (depth == 0) start = i;
                    depth++;
                }
                else if (ch == '}' && depth > 0)
                {
                    depth--;
                    if (depth == 0 && start >= 0)
                    {
                        AddRoadFeature(json.Substring(start, i - start + 1), manifest, terrain, buckets);
                        start = -1;
                    }
                }
                else if (ch == ']' && depth == 0) break;
            }

            int createdRoadMeshes = 0;
            foreach (KeyValuePair<string, RoadBucket> pair in buckets)
            {
                if (pair.Value.vertices.Count < 4) continue;
                string path = GeneratedRoot + "/RoadMeshes/Atbara_" + pair.Key + ".asset";
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null) { mesh = new Mesh { name = "Atbara " + pair.Key + " Roads" }; AssetDatabase.CreateAsset(mesh, path); }
                mesh.Clear();
                mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(pair.Value.vertices);
                mesh.SetUVs(0, pair.Value.uvs);
                mesh.SetTriangles(pair.Value.triangles, 0, true);
                mesh.RecalculateBounds();
                mesh.RecalculateNormals();

                GameObject roadObject = new GameObject("OSM Roads - " + pair.Key);
                MeshFilter filter = roadObject.AddComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                MeshRenderer renderer = roadObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = RoadMaterial(pair.Key);
                MeshCollider collider = roadObject.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                roadObject.isStatic = true;
                createdRoadMeshes++;
            }

            if (createdRoadMeshes == 0)
                throw new InvalidDataException("The OSM road GeoJSON produced no road meshes.");
        }

        private static void AddRoadFeature(string feature, Manifest manifest, Terrain terrain,
            Dictionary<string, RoadBucket> buckets)
        {
            Match highway = Regex.Match(feature, "\"highway\"\\s*:\\s*\"([^\"]+)\"");
            if (!highway.Success) return;
            string kind = highway.Groups[1].Value;
            if (kind == "footway" || kind == "path" || kind == "steps" || kind == "cycleway" ||
                kind == "bridleway" || kind == "corridor" || kind == "elevator") return;
            if (kind != "motorway" && kind != "motorway_link" && kind != "trunk" &&
                kind != "trunk_link" && kind != "primary" && kind != "primary_link" &&
                kind != "secondary" && kind != "secondary_link" && kind != "tertiary" &&
                kind != "tertiary_link" && kind != "unclassified" && kind != "residential" &&
                kind != "living_street" && kind != "service" && kind != "track" &&
                kind != "construction" && kind != "road") return;

            Match type = Regex.Match(feature, "\"geometry\"\\s*:\\s*\\{\\s*\"type\"\\s*:\\s*\"([^\"]+)\"");
            if (!type.Success) return;
            string geometryType = type.Groups[1].Value;
            if (geometryType != "LineString" && geometryType != "MultiLineString") return;

            Match coordinates = Regex.Match(feature, "\"coordinates\"\\s*:\\s*\\[");
            if (!coordinates.Success) return;
            int open = coordinates.Index + coordinates.Length - 1;
            int close = FindMatchingBracket(feature, open);
            if (close <= open) return;
            string coordinateText = feature.Substring(open + 1, close - open - 1);

            if (geometryType == "LineString")
            {
                AddRoadLine(coordinateText, kind, manifest, terrain, buckets);
                return;
            }

            // The published OSM export stores almost every highway as MultiLineString.
            // Keep each nested line separate; flattening them would bridge unrelated roads.
            for (int i = 0; i < coordinateText.Length; i++)
            {
                if (coordinateText[i] != '[') continue;
                int lineClose = FindMatchingBracket(coordinateText, i);
                if (lineClose <= i) break;
                AddRoadLine(coordinateText.Substring(i + 1, lineClose - i - 1), kind, manifest, terrain, buckets);
                i = lineClose;
            }
        }

        private static void AddRoadLine(string coordinateText, string kind, Manifest manifest, Terrain terrain,
            Dictionary<string, RoadBucket> buckets)
        {
            MatchCollection points = Regex.Matches(coordinateText,
                "\\[\\s*(-?\\d+(?:\\.\\d+)?(?:[eE][+-]?\\d+)?)\\s*,\\s*(-?\\d+(?:\\.\\d+)?(?:[eE][+-]?\\d+)?)");
            if (points.Count < 2) return;

            if (!WorldGeographicProjection.TryProjectUtm(manifest.origin.latitude, manifest.origin.longitude,
                36, true, out double originE, out double originN)) return;

            List<Vector3> projected = new List<Vector3>(points.Count);
            for (int i = 0; i < points.Count; i++)
            {
                double lon = double.Parse(points[i].Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                double lat = double.Parse(points[i].Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
                if (!WorldGeographicProjection.TryProjectUtm(lat, lon, 36, true, out double e, out double n)) continue;
                Vector3 p = new Vector3((float)(e - originE), 0f, (float)(n - originN));
                p.y = terrain.SampleHeight(p) + terrain.transform.position.y + 0.18f;
                projected.Add(p);
            }
            if (projected.Count < 2) return;

            if (!buckets.TryGetValue(kind, out RoadBucket bucket))
            {
                bucket = new RoadBucket();
                buckets.Add(kind, bucket);
            }

            float width = RoadWidth(kind);
            AddRoadRibbon(bucket, projected, width, 0f, terrain, true);

            if (kind == "trunk" || kind == "trunk_link" || kind == "primary" ||
                kind == "primary_link" || kind == "secondary" || kind == "secondary_link")
            {
                string shoulderKey = kind + "_shoulder";
                if (!buckets.TryGetValue(shoulderKey, out RoadBucket shoulderBucket))
                {
                    shoulderBucket = new RoadBucket();
                    buckets.Add(shoulderKey, shoulderBucket);
                }
                AddRoadRibbon(shoulderBucket, projected, width + 1.6f, -0.06f, terrain, false);
            }
        }

        private static void AddRoadRibbon(RoadBucket bucket, List<Vector3> points, float width,
            float yOffset, Terrain terrain, bool junctionFans)
        {
            int startVertex = bucket.vertices.Count;

            float totalLength = 0f;
            for (int i = 1; i < points.Count; i++)
            {
                float dx = points[i].x - points[i - 1].x;
                float dz = points[i].z - points[i - 1].z;
                totalLength += Mathf.Sqrt(dx * dx + dz * dz);
            }
            float[] uPerPoint = new float[points.Count];
            if (totalLength > 0.0001f)
            {
                float cumulative = 0f;
                for (int i = 0; i < points.Count; i++)
                {
                    uPerPoint[i] = cumulative / totalLength;
                    if (i < points.Count - 1)
                    {
                        float dx = points[i + 1].x - points[i].x;
                        float dz = points[i + 1].z - points[i].z;
                        cumulative += Mathf.Sqrt(dx * dx + dz * dz);
                    }
                }
            }
            else
            {
                for (int i = 0; i < points.Count; i++)
                {
                    uPerPoint[i] = 0f;
                }
            }

            for (int i = 0; i < points.Count; i++)
            {
                Vector3 direction;
                float miterScale = 1f;
                if (points.Count == 2 || i == 0)
                {
                    direction = points[1] - points[0];
                }
                else if (i == points.Count - 1)
                {
                    direction = points[i] - points[i - 1];
                }
                else
                {
                    Vector3 before = points[i] - points[i - 1];
                    Vector3 after = points[i + 1] - points[i];
                    before.y = 0f;
                    after.y = 0f;
                    if (before.sqrMagnitude < 0.0001f || after.sqrMagnitude < 0.0001f)
                    {
                        direction = after;
                    }
                    else
                    {
                        Vector3 beforeDir = before.normalized;
                        Vector3 afterDir = after.normalized;
                        direction = beforeDir + afterDir;
                        if (direction.sqrMagnitude < 0.0001f)
                        {
                            direction = after;
                        }
                        else
                        {
                            direction.Normalize();
                            float cosHalf = Mathf.Max(0.4f, Vector3.Dot(direction, afterDir));
                            miterScale = Mathf.Clamp(1f / cosHalf, 1f, 2.5f);
                        }
                    }
                }

                direction.y = 0f;
                if (direction.sqrMagnitude < 0.0001f)
                    direction = Vector3.forward;
                Vector3 side = Vector3.Cross(Vector3.up, direction.normalized) *
                    (width * 0.5f * miterScale);
                Vector3 point = points[i];
                bucket.vertices.Add(new Vector3(
                    point.x - side.x, point.y + yOffset, point.z - side.z));
                bucket.vertices.Add(new Vector3(
                    point.x + side.x, point.y + yOffset, point.z + side.z));
                bucket.uvs.Add(new Vector2(uPerPoint[i], 0f));
                bucket.uvs.Add(new Vector2(uPerPoint[i], 1f));

                if (i > 0)
                {
                    int v = startVertex + (i - 1) * 2;
                    bucket.triangles.Add(v);
                    bucket.triangles.Add(v + 2);
                    bucket.triangles.Add(v + 1);
                    bucket.triangles.Add(v + 1);
                    bucket.triangles.Add(v + 2);
                    bucket.triangles.Add(v + 3);
                }
            }

            if (!junctionFans || points.Count < 3)
                return;

            for (int i = 1; i < points.Count - 1; i++)
            {
                Vector3 before = points[i] - points[i - 1];
                Vector3 after = points[i + 1] - points[i];
                before.y = 0f;
                after.y = 0f;
                if (before.sqrMagnitude < 0.0001f || after.sqrMagnitude < 0.0001f)
                    continue;
                if (Vector3.Dot(before.normalized, after.normalized) > 0.9f)
                    continue;

                AddJunctionFan(bucket, points[i], width * 0.5f, terrain);
            }
        }

        private static void AddJunctionFan(RoadBucket bucket, Vector3 center, float radius, Terrain terrain)
        {
            int centerIndex = bucket.vertices.Count;
            bucket.vertices.Add(new Vector3(center.x, center.y + 0.02f, center.z));
            bucket.uvs.Add(new Vector2(0.5f, 0.5f));
            const int segments = 8;
            int ringStart = bucket.vertices.Count;
            for (int k = 0; k < segments; k++)
            {
                float angle = k * Mathf.PI * 2f / segments;
                Vector3 ring = new Vector3(
                    center.x + Mathf.Cos(angle) * radius, 0f,
                    center.z + Mathf.Sin(angle) * radius);
                ring.y = terrain.SampleHeight(ring) + terrain.transform.position.y + 0.20f;
                bucket.vertices.Add(ring);
                bucket.uvs.Add(new Vector2(0.5f, (k + 0.5f) / segments));
            }

            for (int k = 0; k < segments; k++)
            {
                bucket.triangles.Add(centerIndex);
                bucket.triangles.Add(ringStart + (k + 1) % segments);
                bucket.triangles.Add(ringStart + k);
            }
        }

        private static int FindMatchingBracket(string text, int open)
        {
            int depth = 0; bool inString = false, escaped = false;
            for (int i = open; i < text.Length; i++)
            {
                char ch = text[i];
                if (inString)
                {
                    if (escaped) escaped = false;
                    else if (ch == '\\') escaped = true;
                    else if (ch == '"') inString = false;
                    continue;
                }
                if (ch == '"') inString = true;
                else if (ch == '[') depth++;
                else if (ch == ']' && --depth == 0) return i;
            }
            return -1;
        }

        private sealed class BuildingStyle
        {
            public string kind;
            public int variant;
            public string layer;
        }

        private static void CreateBuildingMasses(Manifest manifest, Terrain terrain)
        {
            string json = File.ReadAllText(BuildingsPath);
            Vector3 cityOffset = AtbaraCityOffset(manifest);
            ClearGeneratedBuildingMeshes();
            Dictionary<string, BuildingBucket> upper = new Dictionary<string, BuildingBucket>();
            Dictionary<string, BuildingBucket> ground = new Dictionary<string, BuildingBucket>();
            Dictionary<string, BuildingBucket> trim = new Dictionary<string, BuildingBucket>();
            Dictionary<string, BuildingStyle> styles = new Dictionary<string, BuildingStyle>();

            Match featureArray = Regex.Match(json, "\"features\"\\s*:\\s*\\[");
            if (!featureArray.Success) throw new InvalidDataException("The OSM building GeoJSON has no features array.");

            int index = featureArray.Index + featureArray.Length;
            int depth = 0;
            bool inString = false, escaped = false;
            int start = -1;
            int buildingCount = 0;
            for (int i = index; i < json.Length; i++)
            {
                char ch = json[i];
                if (inString)
                {
                    if (escaped) escaped = false;
                    else if (ch == '\\') escaped = true;
                    else if (ch == '"') inString = false;
                    continue;
                }
                if (ch == '"') { inString = true; continue; }
                if (ch == '{')
                {
                    if (depth == 0) start = i;
                    depth++;
                }
                else if (ch == '}' && depth > 0)
                {
                    depth--;
                    if (depth == 0 && start >= 0)
                    {
                        AddBuildingFeature(json.Substring(start, i - start + 1), manifest, terrain, cityOffset,
                            upper, ground, trim, styles, ref buildingCount);
                        start = -1;
                    }
                }
                else if (ch == ']' && depth == 0) break;
            }

            CreateBuildingMeshes(upper, styles, true);
            CreateBuildingMeshes(ground, styles, true);
            CreateBuildingMeshes(trim, styles, false);

            if (buildingCount == 0)
                throw new InvalidDataException("The OSM building GeoJSON produced no building geometry.");
            Debug.Log("[Heavy Haulers] Generated " + buildingCount +
                " map-derived Atbara buildings with facades, ground floors and roof edges.");
        }

        private static void ClearGeneratedBuildingMeshes()
        {
            string folder = GeneratedRoot + "/BuildingMeshes";
            if (!Directory.Exists(folder)) return;
            foreach (string path in Directory.GetFiles(folder, "Atbara_*.asset"))
                AssetDatabase.DeleteAsset(path.Replace('\\', '/'));
        }

        private static void CreateBuildingMeshes(Dictionary<string, BuildingBucket> buckets,
            Dictionary<string, BuildingStyle> styles, bool collider)
        {
            foreach (KeyValuePair<string, BuildingBucket> pair in buckets)
            {
                if (!pair.Value.HasGeometry || !styles.TryGetValue(pair.Key, out BuildingStyle style)) continue;
                string path = GeneratedRoot + "/BuildingMeshes/Atbara_" + pair.Key + ".asset";
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null)
                {
                    mesh = new Mesh { name = "Atbara " + pair.Key };
                    AssetDatabase.CreateAsset(mesh, path);
                }
                mesh.Clear();
                mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(pair.Value.vertices);
                mesh.SetTriangles(pair.Value.triangles, 0, true);
                mesh.SetUVs(0, pair.Value.uvs);
                mesh.RecalculateBounds();
                mesh.RecalculateNormals();
                EditorUtility.SetDirty(mesh);

                GameObject buildings = new GameObject("OSM Buildings - " + pair.Key);
                buildings.AddComponent<MeshFilter>().sharedMesh = mesh;
                buildings.AddComponent<MeshRenderer>().sharedMaterial = BuildingMaterial(style);
                if (collider) buildings.AddComponent<MeshCollider>().sharedMesh = mesh;
                buildings.isStatic = true;
            }
        }

        private static void AddBuildingFeature(string feature, Manifest manifest, Terrain terrain, Vector3 cityOffset,
            Dictionary<string, BuildingBucket> upper, Dictionary<string, BuildingBucket> ground,
            Dictionary<string, BuildingBucket> trim, Dictionary<string, BuildingStyle> styles, ref int buildingCount)
        {
            Match buildingTag = Regex.Match(feature, "\"building\"\\s*:\\s*\"([^\"]+)\"");
            if (!buildingTag.Success || buildingTag.Groups[1].Value == "no") return;

            Match geometryType = Regex.Match(feature,
                "\"geometry\"\\s*:\\s*\\{\\s*\"type\"\\s*:\\s*\"([^\"]+)\"");
            if (!geometryType.Success) return;
            bool multi = geometryType.Groups[1].Value == "MultiPolygon";
            if (!multi && geometryType.Groups[1].Value != "Polygon") return;

            Match coordinates = Regex.Match(feature, "\"coordinates\"\\s*:\\s*\\[");
            if (!coordinates.Success) return;
            int coordinateOpen = coordinates.Index + coordinates.Length - 1;
            int coordinateClose = FindMatchingBracket(feature, coordinateOpen);
            if (coordinateClose <= coordinateOpen) return;
            string coordinateText = feature.Substring(coordinateOpen + 1, coordinateClose - coordinateOpen - 1);

            if (!WorldGeographicProjection.TryProjectUtm(manifest.origin.latitude, manifest.origin.longitude,
                36, true, out double originE, out double originN)) return;

            List<string> polygons = multi ? TopLevelArrays(coordinateText)
                : new List<string> { coordinateText };
            foreach (string polygon in polygons)
            {
                List<string> rings = TopLevelArrays(polygon);
                if (rings.Count == 0) continue;
                AddBuildingRing(rings[0], feature, buildingTag.Groups[1].Value, originE, originN, terrain, cityOffset,
                    upper, ground, trim, styles, ref buildingCount);
            }
        }

        private static void AddBuildingRing(string ring, string feature, string osmBuildingType,
            double originE, double originN, Terrain terrain, Vector3 cityOffset,
            Dictionary<string, BuildingBucket> upper, Dictionary<string, BuildingBucket> ground,
            Dictionary<string, BuildingBucket> trim, Dictionary<string, BuildingStyle> styles, ref int buildingCount)
        {
            MatchCollection points = Regex.Matches(ring,
                "\\[\\s*(-?\\d+(?:\\.\\d+)?(?:[eE][+-]?\\d+)?)\\s*,\\s*(-?\\d+(?:\\.\\d+)?(?:[eE][+-]?\\d+)?)");
            if (points.Count < 4) return;

            List<Vector3> footprint = new List<Vector3>(points.Count);
            for (int i = 0; i < points.Count; i++)
            {
                double lon = double.Parse(points[i].Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                double lat = double.Parse(points[i].Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
                if (!WorldGeographicProjection.TryProjectUtm(lat, lon, 36, true, out double e, out double n)) continue;
                Vector3 point = new Vector3((float)(e - originE), 0f, (float)(n - originN));
                if (footprint.Count == 0 || (point - footprint[footprint.Count - 1]).sqrMagnitude > 0.01f)
                    footprint.Add(point);
            }
            if (footprint.Count > 3 && (footprint[0] - footprint[footprint.Count - 1]).sqrMagnitude < 0.01f)
                footprint.RemoveAt(footprint.Count - 1);
            if (footprint.Count < 3) return;
            if (SignedAreaXZ(footprint) < 0f) footprint.Reverse();

            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            Vector3 center = Vector3.zero;
            foreach (Vector3 p in footprint)
            {
                minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                minZ = Mathf.Min(minZ, p.z); maxZ = Mathf.Max(maxZ, p.z);
                center += p;
            }
            center /= footprint.Count;
            if (maxX - minX < 2f || maxZ - minZ < 2f || maxX - minX > 220f || maxZ - minZ > 220f)
                return;

            float height = 4f;
            Match heightTag = Regex.Match(feature, "\"height\"\\s*:\\s*\"?([0-9]+(?:\\.[0-9]+)?)");
            if (heightTag.Success)
                float.TryParse(heightTag.Groups[1].Value, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out height);
            else
            {
                Match levels = Regex.Match(feature, "\"building:levels\"\\s*:\\s*\"?([0-9]+)");
                if (levels.Success && int.TryParse(levels.Groups[1].Value, out int floorCount))
                    height = Mathf.Clamp(floorCount * 3.2f, 3f, 45f);
            }
            height = Mathf.Clamp(height, 2.5f, 60f);

            string kind = BuildingKind(osmBuildingType);
            int variant = Mathf.Abs(Mathf.FloorToInt(center.x * 0.13f + center.z * 0.17f)) % 3;
            int chunkX = Mathf.FloorToInt(center.x / BuildingChunkMetres);
            int chunkZ = Mathf.FloorToInt(center.z / BuildingChunkMetres);
            string key = kind + "_" + variant + "_C" + chunkX + "_" + chunkZ;
            bool detailed = (new Vector2(center.x - cityOffset.x, center.z - cityOffset.z)).sqrMagnitude <=
                            BuildingDetailRadiusMetres * BuildingDetailRadiusMetres;

            RegisterBuildingStyle(upper, key + "_Upper", styles, kind, variant, "Upper");
            BuildingBucket upperBucket = upper[key + "_Upper"];
            BuildingBucket groundBucket = null;
            BuildingBucket trimBucket = null;
            if (detailed)
            {
                RegisterBuildingStyle(ground, key + "_Ground", styles, kind, variant, "Ground");
                RegisterBuildingStyle(trim, key + "_Trim", styles, kind, variant, "Trim");
                groundBucket = ground[key + "_Ground"];
                trimBucket = trim[key + "_Trim"];
            }

            float groundY = terrain.SampleHeight(center) + terrain.transform.position.y;
            float groundBandTop = detailed ? Mathf.Min(height, 3.2f) : height;
            float perimeter = 0f;
            const float tileMetres = 3.2f;
            const float parapetHeight = 0.45f;
            const float corniceDepth = 0.12f;

            for (int i = 0; i < footprint.Count; i++)
            {
                Vector3 p0 = footprint[i];
                Vector3 p1 = footprint[(i + 1) % footprint.Count];
                Vector3 direction = p1 - p0;
                direction.y = 0f;
                float length = direction.magnitude;
                if (length < 0.05f) continue;
                float u0 = perimeter / tileMetres;
                perimeter += length;
                float u1 = perimeter / tileMetres;

                if (detailed)
                {
                    AddQuad(groundBucket,
                        new Vector3(p0.x, groundY, p0.z), new Vector3(p0.x, groundY + groundBandTop, p0.z),
                        new Vector3(p1.x, groundY + groundBandTop, p1.z), new Vector3(p1.x, groundY, p1.z),
                        new Vector2(u0, 0f), new Vector2(u0, 1f), new Vector2(u1, 1f), new Vector2(u1, 0f));

                    if (height > groundBandTop)
                        AddQuad(upperBucket,
                            new Vector3(p0.x, groundY + groundBandTop, p0.z),
                            new Vector3(p0.x, groundY + height, p0.z),
                            new Vector3(p1.x, groundY + height, p1.z),
                            new Vector3(p1.x, groundY + groundBandTop, p1.z),
                            new Vector2(u0, groundBandTop / tileMetres), new Vector2(u0, height / tileMetres),
                            new Vector2(u1, height / tileMetres), new Vector2(u1, groundBandTop / tileMetres));
                }
                else
                {
                    AddQuad(upperBucket,
                        new Vector3(p0.x, groundY, p0.z), new Vector3(p0.x, groundY + height, p0.z),
                        new Vector3(p1.x, groundY + height, p1.z), new Vector3(p1.x, groundY, p1.z),
                        new Vector2(u0, 0f), new Vector2(u0, height / tileMetres),
                        new Vector2(u1, height / tileMetres), new Vector2(u1, 0f));
                }

                if (!detailed) continue;
                Vector3 outward = Vector3.Cross(Vector3.up, direction / length);
                Vector3 c0 = p0 + outward * corniceDepth;
                Vector3 c1 = p1 + outward * corniceDepth;
                AddQuad(trimBucket,
                    new Vector3(c0.x, groundY + height - 0.25f, c0.z),
                    new Vector3(c0.x, groundY + height + 0.05f, c0.z),
                    new Vector3(c1.x, groundY + height + 0.05f, c1.z),
                    new Vector3(c1.x, groundY + height - 0.25f, c1.z),
                    Vector2.zero, new Vector2(0f, 0.25f), new Vector2(1f, 0.25f), new Vector2(1f, 0f));

                AddQuad(trimBucket,
                    new Vector3(p0.x, groundY + height, p0.z),
                    new Vector3(p0.x, groundY + height + parapetHeight, p0.z),
                    new Vector3(p1.x, groundY + height + parapetHeight, p1.z),
                    new Vector3(p1.x, groundY + height, p1.z),
                    Vector2.zero, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            }

            if (detailed)
            {
                Vector3 roofCentre = new Vector3(center.x, groundY + height, center.z);
                for (int i = 0; i < footprint.Count; i++)
                {
                    Vector3 t0 = new Vector3(footprint[i].x, groundY + height, footprint[i].z);
                    Vector3 t1 = new Vector3(footprint[(i + 1) % footprint.Count].x, groundY + height,
                        footprint[(i + 1) % footprint.Count].z);
                    AddTriangle(trimBucket, roofCentre, t1, t0);
                }
            }
            buildingCount++;
        }

        private static void RegisterBuildingStyle(Dictionary<string, BuildingBucket> buckets, string key,
            Dictionary<string, BuildingStyle> styles, string kind, int variant, string layer)
        {
            if (!buckets.ContainsKey(key)) buckets.Add(key, new BuildingBucket());
            if (!styles.ContainsKey(key))
                styles.Add(key, new BuildingStyle { kind = kind, variant = variant, layer = layer });
        }

        private static void AddQuad(BuildingBucket bucket, Vector3 a, Vector3 b, Vector3 c, Vector3 d,
            Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD)
        {
            int v = bucket.vertices.Count;
            bucket.vertices.Add(a); bucket.vertices.Add(b); bucket.vertices.Add(c); bucket.vertices.Add(d);
            bucket.uvs.Add(uvA); bucket.uvs.Add(uvB); bucket.uvs.Add(uvC); bucket.uvs.Add(uvD);
            bucket.triangles.Add(v); bucket.triangles.Add(v + 1); bucket.triangles.Add(v + 2);
            bucket.triangles.Add(v); bucket.triangles.Add(v + 2); bucket.triangles.Add(v + 3);
        }

        private static void AddTriangle(BuildingBucket bucket, Vector3 a, Vector3 b, Vector3 c)
        {
            int v = bucket.vertices.Count;
            bucket.vertices.Add(a); bucket.vertices.Add(b); bucket.vertices.Add(c);
            bucket.uvs.Add(new Vector2(0.5f, 0.5f)); bucket.uvs.Add(new Vector2(1f, 1f)); bucket.uvs.Add(new Vector2(0f, 1f));
            bucket.triangles.Add(v); bucket.triangles.Add(v + 1); bucket.triangles.Add(v + 2);
        }

        private static float SignedAreaXZ(List<Vector3> footprint)
        {
            float area = 0f;
            for (int i = 0; i < footprint.Count; i++)
            {
                Vector3 a = footprint[i];
                Vector3 b = footprint[(i + 1) % footprint.Count];
                area += a.x * b.z - b.x * a.z;
            }
            return area;
        }

        private static List<string> TopLevelArrays(string text)
        {
            List<string> arrays = new List<string>();
            int depth = 0;
            int start = -1;
            bool inString = false, escaped = false;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (inString)
                {
                    if (escaped) escaped = false;
                    else if (ch == '\\') escaped = true;
                    else if (ch == '"') inString = false;
                    continue;
                }
                if (ch == '"') { inString = true; continue; }
                if (ch == '[')
                {
                    if (depth == 0) start = i + 1;
                    depth++;
                }
                else if (ch == ']')
                {
                    depth--;
                    if (depth == 0 && start >= 0)
                    {
                        arrays.Add(text.Substring(start, i - start));
                        start = -1;
                    }
                }
            }
            return arrays;
        }

        private static string BuildingKind(string value)
        {
            if (value.Contains("industrial") || value.Contains("warehouse") || value.Contains("hangar")) return "Industrial";
            if (value.Contains("commercial") || value.Contains("retail") || value.Contains("office") || value.Contains("shop")) return "Commercial";
            if (value.Contains("house") || value.Contains("residential") || value.Contains("apartments") ||
                value.Contains("detached") || value.Contains("semidetached")) return "Residential";
            return "General";
        }

        private static Material BuildingMaterial(BuildingStyle style)
        {
            string path = GeneratedRoot + "/Materials/Building_" + style.kind + "_" + style.variant + "_" + style.layer + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) throw new InvalidOperationException("No supported shader is available for building materials.");
            if (mat == null)
            {
                mat = new Material(shader) { name = "Building_" + style.kind + "_" + style.variant + "_" + style.layer };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;

            Color tint = BuildingTint(style.kind, style.variant, style.layer);
            mat.color = tint;
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", 0.12f);

            if (style.layer == "Trim")
            {
                mat.SetTexture("_BaseMap", null);
                mat.SetTexture("_MainTex", null);
            }
            else
            {
                Texture2D texture = style.layer == "Ground"
                    ? BuildingGroundTexture(style.kind)
                    : BuildingFacadeTexture(style.kind);
                mat.mainTexture = texture;
                mat.SetTexture("_BaseMap", texture);
                mat.SetTexture("_MainTex", texture);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Color BuildingTint(string kind, int variant, string layer)
        {
            Color baseColor = kind == "Industrial" ? new Color(0.58f, 0.55f, 0.49f) :
                kind == "Commercial" ? new Color(0.92f, 0.78f, 0.57f) :
                kind == "Residential" ? new Color(0.94f, 0.83f, 0.66f) :
                new Color(0.86f, 0.77f, 0.62f);
            float shift = (variant - 1) * 0.055f;
            if (layer == "Trim") shift -= 0.16f;
            return new Color(Mathf.Clamp01(baseColor.r + shift), Mathf.Clamp01(baseColor.g + shift),
                Mathf.Clamp01(baseColor.b + shift), 1f);
        }

        private static Texture2D BuildingFacadeTexture(string kind)
        {
            return EnsureBuildingTexture(GeneratedRoot + "/Materials/Facade_" + kind + ".asset",
                "Facade_" + kind, (pixels, size) =>
                {
                    for (int y = 0; y < size; y++)
                        for (int x = 0; x < size; x++)
                            pixels[y * size + x] = new Color(0.95f, 0.93f, 0.89f, 1f);

                    if (kind == "Industrial")
                    {
                        FillRect(pixels, size, 14, 48, 50, 96, DarkGlass());
                        FillRect(pixels, size, 78, 48, 114, 96, DarkGlass());
                    }
                    else if (kind == "Commercial")
                    {
                        FillRect(pixels, size, 10, 36, 52, 104, DarkGlass());
                        FillRect(pixels, size, 76, 36, 118, 104, DarkGlass());
                    }
                    else
                    {
                        FillRect(pixels, size, 18, 44, 52, 96, DarkGlass());
                        FillRect(pixels, size, 76, 44, 110, 96, DarkGlass());
                    }

                    FillRect(pixels, size, 14, 40, 56, 100, WindowFrame());
                    FillRect(pixels, size, 72, 40, 114, 100, WindowFrame());
                    FillRect(pixels, size, 18, 44, 52, 96, DarkGlass());
                    FillRect(pixels, size, 76, 44, 110, 96, DarkGlass());
                    FillRect(pixels, size, 14, 36, 56, 40, WindowSill());
                    FillRect(pixels, size, 72, 36, 114, 40, WindowSill());
                    FillRect(pixels, size, 33, 44, 37, 96, WindowFrame());
                    FillRect(pixels, size, 91, 44, 95, 96, WindowFrame());
                });
        }

        private static Texture2D BuildingGroundTexture(string kind)
        {
            return EnsureBuildingTexture(GeneratedRoot + "/Materials/GroundFloor_" + kind + ".asset",
                "GroundFloor_" + kind, (pixels, size) =>
                {
                    for (int y = 0; y < size; y++)
                        for (int x = 0; x < size; x++)
                            pixels[y * size + x] = new Color(0.90f, 0.87f, 0.81f, 1f);

                    if (kind == "Commercial")
                    {
                        FillRect(pixels, size, 8, 20, 120, 104, WindowFrame());
                        FillRect(pixels, size, 12, 24, 116, 100, DarkGlass());
                        for (int x = 12; x < 116; x += 26)
                            FillRect(pixels, size, x, 24, x + 4, 100, WindowFrame());
                        FillRect(pixels, size, 4, 104, 124, 116, AwningStripe());
                    }
                    else if (kind == "Industrial")
                    {
                        FillRect(pixels, size, 18, 12, 110, 106, WindowFrame());
                        FillRect(pixels, size, 22, 16, 106, 102, new Color(0.52f, 0.53f, 0.51f, 1f));
                        for (int y = 24; y < 102; y += 12)
                            FillRect(pixels, size, 22, y, 106, y + 2, WindowFrame());
                    }
                    else
                    {
                        FillRect(pixels, size, 52, 0, 78, 82, WindowFrame());
                        FillRect(pixels, size, 56, 4, 74, 78, new Color(0.30f, 0.22f, 0.15f, 1f));
                        FillRect(pixels, size, 12, 38, 44, 86, WindowFrame());
                        FillRect(pixels, size, 16, 42, 40, 82, DarkGlass());
                        FillRect(pixels, size, 84, 38, 116, 86, WindowFrame());
                        FillRect(pixels, size, 88, 42, 112, 82, DarkGlass());
                        FillRect(pixels, size, 48, 82, 82, 86, WindowSill());
                    }
                });
        }

        private static Texture2D EnsureBuildingTexture(string path, string name, Action<Color[], int> paint)
        {
            const int size = 128;
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                texture = new Texture2D(size, size, TextureFormat.RGBA32, true, false) { name = name };
                AssetDatabase.CreateAsset(texture, path);
            }
            Color[] pixels = new Color[size * size];
            paint(pixels, size);
            texture.SetPixels(pixels);
            texture.Apply(true, false);
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Bilinear;
            texture.anisoLevel = 2;
            EditorUtility.SetDirty(texture);
            return texture;
        }

        private static void FillRect(Color[] pixels, int size, int x0, int y0, int x1, int y1, Color color)
        {
            int left = Mathf.Clamp(x0, 0, size - 1);
            int right = Mathf.Clamp(x1, 0, size - 1);
            int bottom = Mathf.Clamp(y0, 0, size - 1);
            int top = Mathf.Clamp(y1, 0, size - 1);
            for (int y = bottom; y <= top; y++)
                for (int x = left; x <= right; x++)
                    pixels[y * size + x] = color;
        }

        private static Color DarkGlass()
        {
            return new Color(0.13f, 0.19f, 0.22f, 1f);
        }

        private static Color WindowFrame()
        {
            return new Color(0.31f, 0.34f, 0.33f, 1f);
        }

        private static Color WindowSill()
        {
            return new Color(0.74f, 0.69f, 0.60f, 1f);
        }

        private static Color AwningStripe()
        {
            return new Color(0.36f, 0.46f, 0.55f, 1f);
        }

        private static float RoadWidth(string kind)
        {
            if (kind == "motorway" || kind == "trunk") return 8.5f;
            if (kind == "primary" || kind == "primary_link" || kind == "trunk_link") return 7f;
            if (kind == "secondary" || kind == "secondary_link") return 6f;
            if (kind == "tertiary" || kind == "tertiary_link") return 5f;
            if (kind == "residential" || kind == "unclassified" || kind == "living_street") return 4f;
            if (kind == "track") return 3.2f;
            if (kind == "construction") return 5f;
            return 3.5f;
        }

        private static bool IsDirtRoadKind(string kind)
        {
            return kind.EndsWith("_shoulder") || kind == "track" || kind == "construction";
        }

        private static Texture2D LoadRoadTexture(string relativePath)
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(relativePath);
            if (texture == null)
            {
                AssetDatabase.ImportAsset(relativePath);
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(relativePath);
            }
            return texture;
        }

        private static Material RoadMaterial(string kind)
        {
            string name = "Road_" + kind;
            string path = GeneratedRoot + "/Materials/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) throw new InvalidOperationException("No supported shader is available for road materials.");
            Color color;
            if (IsDirtRoadKind(kind))
            {
                color = kind == "track" || kind == "construction" ? new Color(0.36f, 0.28f, 0.19f) : new Color(0.30f, 0.29f, 0.26f);
            }
            else
            {
                color = Color.white;
            }
            mat = new Material(shader) { name = name, color = color };
            AssetDatabase.CreateAsset(mat, path);
            mat.shader = shader;
            if (IsDirtRoadKind(kind))
            {
                Texture2D dirt = LoadRoadTexture("Assets/HeavyHaulers/World/Atbara/Textures/Dirt_CC0_Diffuse_2k.jpg");
                if (dirt != null)
                {
                    mat.mainTexture = dirt;
                    mat.SetTexture("_BaseMap", dirt);
                    mat.SetTexture("_MainTex", dirt);
                }
            }
            else
            {
                Texture2D asphalt = LoadRoadTexture("Assets/HeavyHaulers/World/Atbara/Textures/Asphalt03_CC0_Diffuse_2k.jpg");
                if (asphalt != null)
                {
                    mat.mainTexture = asphalt;
                    mat.SetTexture("_BaseMap", asphalt);
                    mat.SetTexture("_MainTex", asphalt);
                }
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateEnvironment()
        {
            GameObject lightObject = new GameObject("Atbara Sun");
            Light sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            lightObject.transform.rotation = Quaternion.Euler(48f, -28f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.58f, 0.50f);
        }

        private static void RelocateCareerObjects(Vector3 cityOffset)
        {
            string[] names =
            {
                "Atbara Sand Supplier",
                "Atbara Physical Workshop Yard",
                "Atbara East Construction Delivery Site",
                "Atbara construction access road",
                "Atbara east delivery access spur",
                "Atbara workshop access spur"
            };
            foreach (string name in names)
            {
                GameObject item = GameObject.Find(name);
                if (item != null) item.transform.position += cityOffset;
            }

            string[] routePrefabs =
            {
                "Assets/HeavyHaulers/Generated/MVP/Routes/AtbaraLoadingTarget.prefab",
                "Assets/HeavyHaulers/Generated/MVP/Routes/AtbaraDeliveryTarget.prefab"
            };
            foreach (string path in routePrefabs)
            {
                GameObject prefab = PrefabUtility.LoadPrefabContents(path);
                if (prefab == null) continue;
                prefab.transform.position = cityOffset;
                PrefabUtility.SaveAsPrefabAsset(prefab, path);
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }

        private static Vector3 AtbaraCityOffset(Manifest manifest)
        {
            const double atbaraLatitude = 17.690719d;
            const double atbaraLongitude = 33.98073d;
            if (!WorldGeographicProjection.TryProjectUtm(manifest.origin.latitude, manifest.origin.longitude, 36, true,
                out double originE, out double originN) ||
                !WorldGeographicProjection.TryProjectUtm(atbaraLatitude, atbaraLongitude, 36, true,
                out double cityE, out double cityN))
                throw new InvalidOperationException("The OSM Atbara city-centre point could not be projected.");
            return new Vector3((float)(cityE - originE), 0f, (float)(cityN - originN));
        }

        private static void CreateReleaseCamera(Vector3 cityOffset)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 58f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 80000f;
            cameraObject.transform.position = cityOffset + new Vector3(0f, 220f, -360f);
            cameraObject.transform.rotation = Quaternion.Euler(31f, 0f, 0f);
            cameraObject.AddComponent<AudioListener>();
        }

        private static void GenerateCareerScreens()
        {
            CompanyMainMenuScreenGenerator.Generate();
            CompanyHubScreenGenerator.Generate();
            CompanyGarageScreenGenerator.Generate();
            WorkshopScreenGenerator.Generate();
            CompanyContractScreenGenerator.Generate();
            CompanyLoadingScreenGenerator.Generate();
            CompanyDrivingHudScreenGenerator.Generate();
            SettingsScreenGenerator.Generate();
        }

        /// <summary>
        /// Keeps the runtime garage pointed at the imported MAN TGS 8x4 prefab, not a candidate or placeholder.
        /// </summary>
        private static void EnsureRealManPrefabRegistered()
        {
            GameObject manPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ManPrefabPath);
            if (manPrefab == null)
                throw new InvalidOperationException("The imported MAN TGS 8x4 visual prefab is missing at " + ManPrefabPath + ".");

            TruckGarageSpawnService garage = UnityEngine.Object.FindAnyObjectByType<TruckGarageSpawnService>(
                FindObjectsInactive.Include);
            if (garage == null)
                throw new InvalidOperationException("The generated garage spawn service was not found.");

            SerializedObject garageData = new SerializedObject(garage);
            TruckPrefabCatalog catalog = garageData.FindProperty("prefabCatalog").objectReferenceValue as TruckPrefabCatalog;
            if (catalog == null)
                throw new InvalidOperationException("The garage spawn service has no truck prefab catalog.");

            SerializedObject catalogData = new SerializedObject(catalog);
            SerializedProperty entries = catalogData.FindProperty("entries");
            bool found = false;
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                if (!string.Equals(entry.FindPropertyRelative("truckId").stringValue, ManTruckId,
                        StringComparison.OrdinalIgnoreCase)) continue;
                entry.FindPropertyRelative("prefab").objectReferenceValue = manPrefab;
                found = true;
                break;
            }

            if (!found)
            {
                entries.InsertArrayElementAtIndex(entries.arraySize);
                SerializedProperty entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
                entry.FindPropertyRelative("truckId").stringValue = ManTruckId;
                entry.FindPropertyRelative("prefab").objectReferenceValue = manPrefab;
            }

            catalogData.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }

        /// <summary>
        /// Connects screens that open from world objects or have no generator of their own:
        /// the physical workshop bay, garage customization and loading screen.
        /// </summary>
        private static void WireGeneratedSceneScreens()
        {
            CompanyCareerScreenRouter router = UnityEngine.Object.FindAnyObjectByType<CompanyCareerScreenRouter>(
                FindObjectsInactive.Include);
            if (router == null)
                throw new InvalidOperationException("The generated Atbara career screen router was not found.");

            GameObject workshopRoot = FindSceneObject("WorkshopScreen");
            GameObject loadingRoot = FindSceneObject("CompanyLoadingScreen");
            GameObject garageRoot = FindSceneObject("CompanyGarageScreen");
            if (workshopRoot == null)
                throw new InvalidOperationException("The generated workshop screen is not in the Atbara scene.");
            if (loadingRoot == null)
                throw new InvalidOperationException("The generated loading screen is not in the Atbara scene.");
            if (garageRoot == null)
                throw new InvalidOperationException("The generated garage screen is not in the Atbara scene.");

            TruckWorkshopZone workshopZone =
                UnityEngine.Object.FindAnyObjectByType<TruckWorkshopZone>(FindObjectsInactive.Include);
            if (workshopZone == null)
                throw new InvalidOperationException("The Atbara workshop yard has no TruckWorkshopZone.");

            SettingsScreenUI settings = UnityEngine.Object.FindAnyObjectByType<SettingsScreenUI>(
                FindObjectsInactive.Include);
            if (settings == null)
                throw new InvalidOperationException("The generated settings screen is not in the Atbara scene.");

            Button settingsBack = null;
            foreach (Button button in settings.GetComponentsInChildren<Button>(true))
                if (button.name == "Back") { settingsBack = button; break; }

            bool routerWasEnabled = router.enabled;
            router.enabled = false;
            SerializedObject routerData = new SerializedObject(router);
            SerializedProperty backProperty = routerData.FindProperty("settingsBackButton");
            if (backProperty != null && settingsBack != null)
                backProperty.objectReferenceValue = settingsBack;
            SetRouterPanel(routerData, "workshopPanel", workshopRoot);
            SetRouterPanel(routerData, "truckCustomizationPanel", garageRoot);
            SetRouterPanel(routerData, "loadingPanel", loadingRoot);
            AddManagedPanel(routerData.FindProperty("managedPanels"), workshopRoot);
            AddManagedPanel(routerData.FindProperty("managedPanels"), loadingRoot);
            routerData.ApplyModifiedPropertiesWithoutUndo();
            router.enabled = routerWasEnabled;

            SerializedObject zoneData = new SerializedObject(workshopZone);
            SerializedProperty workshopScreen = zoneData.FindProperty("workshopScreen");
            if (workshopScreen == null)
                throw new InvalidOperationException("TruckWorkshopZone has no workshopScreen field.");
            workshopScreen.objectReferenceValue = workshopRoot;
            zoneData.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject settingsData = new SerializedObject(settings);
            SerializedProperty screenRouter = settingsData.FindProperty("screenRouter");
            if (screenRouter != null)
                screenRouter.objectReferenceValue = router;
            settingsData.ApplyModifiedPropertiesWithoutUndo();

            // The workshop screen is a physical-bay overlay; keep it hidden until the truck parks inside.
            workshopRoot.SetActive(false);
            router.RefreshBindings();
        }

        private static GameObject FindSceneObject(string name)
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name == name) return root;
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    if (child.name == name) return child.gameObject;
            }
            return null;
        }

        private static void SetRouterPanel(SerializedObject router, string propertyName, GameObject panel)
        {
            SerializedProperty property = router.FindProperty(propertyName);
            if (property == null)
                throw new InvalidOperationException("The career router has no " + propertyName + " field.");
            property.objectReferenceValue = panel;
        }

        private static void AddManagedPanel(SerializedProperty panels, GameObject panel)
        {
            if (panels == null || panel == null) return;
            for (int i = 0; i < panels.arraySize; i++)
                if (panels.GetArrayElementAtIndex(i).objectReferenceValue == panel) return;
            panels.InsertArrayElementAtIndex(panels.arraySize);
            panels.GetArrayElementAtIndex(panels.arraySize - 1).objectReferenceValue = panel;
        }

        [MenuItem("Heavy Haulers/Release/Build Android Development APK")]
        public static void BuildAndroidDevelopment()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                throw new InvalidOperationException("Unity could not switch to the Android build target.");

            string outputFolder = "Builds/Android";
            Directory.CreateDirectory(outputFolder);
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            EditorUserBuildSettings.development = true;
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/HeavyHaulers/Scenes/Atbara_Main.unity" },
                locationPathName = outputFolder + "/HeavyHaulers.apk",
                target = BuildTarget.Android,
                options = BuildOptions.Development
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Android build failed: " + report.summary.result +
                    " (" + report.summary.totalErrors + " errors).");
            Debug.Log("[Heavy Haulers] Android development build: " + options.locationPathName);
        }

        private static void RegisterScene()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == ScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
#endif
