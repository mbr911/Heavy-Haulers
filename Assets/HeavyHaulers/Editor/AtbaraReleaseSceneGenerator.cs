#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using HeavyHaulers.World;
using HeavyHaulers.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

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
                    RelocateCareerObjects(cityOffset);
                    GameObject cityMarker = new GameObject("Atbara City Centre - OSM place node");
                    cityMarker.transform.position = cityOffset;
                    GenerateCareerScreens();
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

            foreach (KeyValuePair<string, RoadBucket> pair in buckets)
            {
                if (pair.Value.vertices.Count < 4) continue;
                string path = GeneratedRoot + "/RoadMeshes/Atbara_" + pair.Key + ".asset";
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null) { mesh = new Mesh { name = "Atbara " + pair.Key + " Roads" }; AssetDatabase.CreateAsset(mesh, path); }
                mesh.Clear();
                mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(pair.Value.vertices);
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
            }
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
            if (!type.Success || type.Groups[1].Value != "LineString") return;
            Match coordinates = Regex.Match(feature, "\"coordinates\"\\s*:\\s*\\[");
            if (!coordinates.Success) return;
            int open = coordinates.Index + coordinates.Length - 1;
            int close = FindMatchingBracket(feature, open);
            if (close <= open) return;
            string coordinateText = feature.Substring(open + 1, close - open - 1);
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
            for (int i = 0; i < projected.Count - 1; i++)
            {
                Vector3 direction = projected[i + 1] - projected[i];
                direction.y = 0f;
                if (direction.sqrMagnitude < 0.01f) continue;
                Vector3 side = Vector3.Cross(Vector3.up, direction.normalized) * (width * 0.5f);
                int v = bucket.vertices.Count;
                bucket.vertices.Add(projected[i] - side);
                bucket.vertices.Add(projected[i] + side);
                bucket.vertices.Add(projected[i + 1] - side);
                bucket.vertices.Add(projected[i + 1] + side);
                bucket.triangles.Add(v); bucket.triangles.Add(v + 2); bucket.triangles.Add(v + 1);
                bucket.triangles.Add(v + 1); bucket.triangles.Add(v + 2); bucket.triangles.Add(v + 3);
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

        private static void CreateBuildingMasses(Manifest manifest, Terrain terrain)
        {
            string json = File.ReadAllText(BuildingsPath);
            Dictionary<string, RoadBucket> buckets = new Dictionary<string, RoadBucket>();
            Match featureArray = Regex.Match(json, "\"features\"\\s*:\\s*\\[");
            if (!featureArray.Success) throw new InvalidDataException("The OSM building GeoJSON has no features array.");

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
                        AddBuildingFeature(json.Substring(start, i - start + 1), manifest, terrain, buckets);
                        start = -1;
                    }
                }
                else if (ch == ']' && depth == 0) break;
            }

            foreach (KeyValuePair<string, RoadBucket> pair in buckets)
            {
                if (pair.Value.vertices.Count < 3) continue;
                string path = GeneratedRoot + "/RoadMeshes/Atbara_Buildings_" + pair.Key + ".asset";
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null) { mesh = new Mesh { name = "Atbara " + pair.Key + " Building Masses" }; AssetDatabase.CreateAsset(mesh, path); }
                mesh.Clear();
                mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(pair.Value.vertices);
                mesh.SetTriangles(pair.Value.triangles, 0, true);
                mesh.RecalculateBounds();
                mesh.RecalculateNormals();

                GameObject buildings = new GameObject("OSM Building Footprints - " + pair.Key);
                buildings.AddComponent<MeshFilter>().sharedMesh = mesh;
                buildings.AddComponent<MeshRenderer>().sharedMaterial = BuildingMaterial(pair.Key);
                buildings.AddComponent<MeshCollider>().sharedMesh = mesh;
                buildings.isStatic = true;
            }
        }

        private static void AddBuildingFeature(string feature, Manifest manifest, Terrain terrain,
            Dictionary<string, RoadBucket> buckets)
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
            int ringOpen = feature.IndexOf('[', coordinateOpen + 1);
            if (multi && ringOpen >= 0) ringOpen = feature.IndexOf('[', ringOpen + 1);
            if (ringOpen < 0) return;
            int ringClose = FindMatchingBracket(feature, ringOpen);
            if (ringClose <= ringOpen) return;

            MatchCollection points = Regex.Matches(feature.Substring(ringOpen, ringClose - ringOpen + 1),
                "\\[\\s*(-?\\d+(?:\\.\\d+)?(?:[eE][+-]?\\d+)?)\\s*,\\s*(-?\\d+(?:\\.\\d+)?(?:[eE][+-]?\\d+)?)");
            if (points.Count < 4) return;

            if (!WorldGeographicProjection.TryProjectUtm(manifest.origin.latitude, manifest.origin.longitude,
                36, true, out double originE, out double originN)) return;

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
            float ground = terrain.SampleHeight(center) + terrain.transform.position.y;
            string kind = BuildingKind(buildingTag.Groups[1].Value);
            if (!buckets.TryGetValue(kind, out RoadBucket bucket))
            {
                bucket = new RoadBucket();
                buckets.Add(kind, bucket);
            }

            int count = footprint.Count;
            int first = bucket.vertices.Count;
            for (int i = 0; i < count; i++)
                bucket.vertices.Add(new Vector3(footprint[i].x, ground, footprint[i].z));
            for (int i = 0; i < count; i++)
                bucket.vertices.Add(new Vector3(footprint[i].x, ground + height, footprint[i].z));
            int topCenter = bucket.vertices.Count;
            bucket.vertices.Add(new Vector3(center.x, ground + height, center.z));

            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                int b0 = first + i, b1 = first + next;
                int t0 = first + count + i, t1 = first + count + next;
                bucket.triangles.Add(b0); bucket.triangles.Add(t0); bucket.triangles.Add(b1);
                bucket.triangles.Add(b1); bucket.triangles.Add(t0); bucket.triangles.Add(t1);
                bucket.triangles.Add(b1); bucket.triangles.Add(t0); bucket.triangles.Add(b0);
                bucket.triangles.Add(t1); bucket.triangles.Add(t0); bucket.triangles.Add(b1);
                bucket.triangles.Add(topCenter); bucket.triangles.Add(t0); bucket.triangles.Add(t1);
                bucket.triangles.Add(topCenter); bucket.triangles.Add(t1); bucket.triangles.Add(t0);
            }
        }

        private static string BuildingKind(string value)
        {
            if (value.Contains("industrial") || value.Contains("warehouse") || value.Contains("hangar")) return "Industrial";
            if (value.Contains("commercial") || value.Contains("retail") || value.Contains("office") || value.Contains("shop")) return "Commercial";
            if (value.Contains("house") || value.Contains("residential") || value.Contains("apartments") ||
                value.Contains("detached") || value.Contains("semidetached")) return "Residential";
            return "General";
        }

        private static Material BuildingMaterial(string kind)
        {
            string path = GeneratedRoot + "/Materials/Building_" + kind + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) throw new InvalidOperationException("No supported shader is available for building materials.");
            Color color = kind == "Industrial" ? new Color(0.47f, 0.45f, 0.40f) :
                kind == "Commercial" ? new Color(0.68f, 0.59f, 0.45f) :
                kind == "Residential" ? new Color(0.76f, 0.67f, 0.52f) :
                new Color(0.63f, 0.58f, 0.48f);
            mat = new Material(shader) { name = "Building_" + kind, color = color };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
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

        private static Material RoadMaterial(string kind)
        {
            string name = "Road_" + kind;
            string path = GeneratedRoot + "/Materials/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) throw new InvalidOperationException("No supported shader is available for road materials.");
            Color color = kind == "track" || kind == "construction" ? new Color(0.36f, 0.28f, 0.19f) :
                kind == "residential" || kind == "service" ? new Color(0.30f, 0.29f, 0.26f) :
                new Color(0.20f, 0.21f, 0.20f);
            mat = new Material(shader) { name = name, color = color };
            AssetDatabase.CreateAsset(mat, path);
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
            CompanyCareerScreenRouter router = UnityEngine.Object.FindAnyObjectByType<CompanyCareerScreenRouter>();
            if (router != null) { router.RefreshBindings(); router.ShowMainMenu(); }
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
