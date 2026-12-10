using System.Collections.Generic;
using HeavyHaulers.World;
using UnityEditor;
using UnityEngine;

namespace HeavyHaulers.Editor
{
    public static class WorldTerrainPrototypeGenerator
    {
        private const string Root = "Assets/HeavyHaulers/GeneratedWorld";
        private const string DataFolder = Root + "/TerrainData";
        private const string PrefabFolder = Root + "/ChunkPrefabs";
        private const string ProfileFolder = Root + "/SurfaceProfiles";
        private const string CatalogPath = Root + "/WorldChunkCatalog.asset";
        private const int Seed = 481516;
        private const int Side = 5;
        private const int Resolution = 129;
        private const float ChunkSize = 256f;
        private const float Height = 72f;

        [MenuItem("Heavy Haulers/World/Generate Prototype Terrain (5x5)")]
        public static void Generate()
        {
            if (!EditorUtility.DisplayDialog("Generate prototype terrain?",
                "Regenerate the 5x5 terrain, prefabs, surface profiles and catalog inside GeneratedWorld?", "Generate", "Cancel"))
                return;
            GenerateInternal();
        }

        public static void GenerateForFirstOpen()
        {
            GenerateInternal();
        }

        private static void GenerateInternal()
        {
            EnsureFolder(Root);
            EnsureFolder(DataFolder);
            EnsureFolder(PrefabFolder);
            EnsureFolder(ProfileFolder);
            Dictionary<GroundMaterial, SurfaceGrip> profiles = CreateProfiles();
            List<WorldChunkEntry> entries = new List<WorldChunkEntry>();
            int half = Side / 2;

            for (int x = -half; x <= half; x++)
            for (int z = -half; z <= half; z++)
            {
                Vector2Int coordinate = new Vector2Int(x, z);
                GroundMaterial material = ChooseMaterial(coordinate);
                Terrain terrain = CreateChunk(coordinate, material, profiles[material]);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(
                    terrain.gameObject, $"{PrefabFolder}/Terrain_{x}_{z}.prefab");
                entries.Add(new WorldChunkEntry { coordinate = coordinate, prefab = prefab });
                Object.DestroyImmediate(terrain.gameObject);
            }

            WorldChunkCatalog catalog = AssetDatabase.LoadAssetAtPath<WorldChunkCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<WorldChunkCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.chunkSizeMetres = ChunkSize;
            catalog.chunks = entries.ToArray();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = catalog;
            Debug.Log($"Generated {entries.Count} deterministic terrain chunks (seed {Seed}). Surface values are provisional prototype tuning.");
        }

        private static Terrain CreateChunk(Vector2Int coordinate, GroundMaterial material, SurfaceGrip profile)
        {
            string path = $"{DataFolder}/TerrainData_{coordinate.x}_{coordinate.y}.asset";
            TerrainData data = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
            if (data == null)
            {
                data = new TerrainData();
                AssetDatabase.CreateAsset(data, path);
            }
            data.heightmapResolution = Resolution;
            data.size = new Vector3(ChunkSize, Height, ChunkSize);
            data.SetHeights(0, 0, BuildHeights(coordinate));

            GameObject root = Terrain.CreateTerrainGameObject(data);
            root.name = $"Terrain_{coordinate.x}_{coordinate.y}_{material}";
            root.transform.position = new Vector3(coordinate.x * ChunkSize, 0f, coordinate.y * ChunkSize);
            Terrain terrain = root.GetComponent<Terrain>();
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 8f;
            SurfaceGripSurface surface = root.AddComponent<SurfaceGripSurface>();
            SerializedObject serialized = new SerializedObject(surface);
            serialized.FindProperty("surfaceProfile").objectReferenceValue = profile;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return terrain;
        }

        private static float[,] BuildHeights(Vector2Int coordinate)
        {
            float[,] result = new float[Resolution, Resolution];
            float originX = coordinate.x * ChunkSize;
            float originZ = coordinate.y * ChunkSize;
            for (int z = 0; z < Resolution; z++)
            for (int x = 0; x < Resolution; x++)
            {
                float wx = originX + ChunkSize * x / (Resolution - 1f);
                float wz = originZ + ChunkSize * z / (Resolution - 1f);
                float broad = Mathf.PerlinNoise((wx + Seed * 0.17f) * 0.0018f, (wz - Seed * 0.11f) * 0.0018f);
                float medium = Mathf.PerlinNoise((wx - Seed * 0.07f) * 0.0065f, (wz + Seed * 0.13f) * 0.0065f);
                float detail = Mathf.PerlinNoise((wx + Seed * 0.19f) * 0.021f, (wz + Seed * 0.23f) * 0.021f);
                result[z, x] = Mathf.Clamp01(0.12f + broad * 0.38f + medium * 0.075f + detail * 0.018f);
            }
            return result;
        }

        private static Dictionary<GroundMaterial, SurfaceGrip> CreateProfiles()
        {
            return new Dictionary<GroundMaterial, SurfaceGrip>
            {
                { GroundMaterial.Asphalt, Profile(GroundMaterial.Asphalt, 1f, 1f, 0.012f, 0f) },
                { GroundMaterial.CompactedDirt, Profile(GroundMaterial.CompactedDirt, 0.88f, 0.84f, 0.035f, 0.08f) },
                { GroundMaterial.LooseSand, Profile(GroundMaterial.LooseSand, 0.62f, 0.58f, 0.11f, 0.72f) },
                { GroundMaterial.Gravel, Profile(GroundMaterial.Gravel, 0.78f, 0.72f, 0.065f, 0.24f) },
                { GroundMaterial.Mud, Profile(GroundMaterial.Mud, 0.48f, 0.44f, 0.16f, 0.90f) }
            };
        }

        private static SurfaceGrip Profile(GroundMaterial material, float forward, float sideways, float resistance, float sink)
        {
            string path = $"{ProfileFolder}/{material}Prototype.asset";
            SurfaceGrip asset = AssetDatabase.LoadAssetAtPath<SurfaceGrip>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<SurfaceGrip>();
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.material = material;
            asset.forwardGrip = forward;
            asset.sidewaysGrip = sideways;
            asset.rollingResistance = resistance;
            asset.sinkFactor = sink;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static GroundMaterial ChooseMaterial(Vector2Int coordinate)
        {
            int hash = unchecked(coordinate.x * 73856093 ^ coordinate.y * 19349663 ^ Seed);
            int value = Mathf.Abs(hash % 100);
            if (value < 12) return GroundMaterial.LooseSand;
            if (value < 22) return GroundMaterial.Mud;
            if (value < 40) return GroundMaterial.Gravel;
            if (value < 76) return GroundMaterial.CompactedDirt;
            return GroundMaterial.Asphalt;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int split = path.LastIndexOf('/');
            string parent = path.Substring(0, split);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(split + 1));
        }
    }
}