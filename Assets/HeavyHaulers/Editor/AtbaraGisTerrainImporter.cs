#if UNITY_EDITOR
using System;
using System.IO;
using HeavyHaulers.World;
using UnityEditor;
using UnityEngine;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Imports the converted Atbara DEM as an isolated Terrain prefab.
    /// It deliberately does not register a playable chunk or enable the launch map.
    /// </summary>
    public static class AtbaraGisTerrainImporter
    {
        private const string SourceRoot = "Assets/HeavyHaulers/World/Atbara/GISData/unity_import";
        private const string OutputRoot = "Assets/HeavyHaulers/World/Atbara/Generated";
        private const string TerrainDataPath = OutputRoot + "/Atbara_TerrainData.asset";
        private const string TerrainPrefabPath = OutputRoot + "/Atbara_Terrain_Unplaced.prefab";

        [Serializable]
        private sealed class GisManifest
        {
            public UnityHeightmap unity_heightmap;
            public Origin origin;
        }

        [Serializable]
        private sealed class UnityHeightmap
        {
            public string file;
            public int width;
            public int height;
            public double[] geotransform;
            public string coordinate_reference;
            public double minimum_elevation_metres;
            public double maximum_elevation_metres;
            public double no_data_value;
            public string sample_format;
        }

        [Serializable]
        private sealed class Origin
        {
            public double latitude;
            public double longitude;
            public double elevation_metres;
        }

        [MenuItem("Heavy Haulers/World/Import Atbara GIS Terrain (Unplaced)")]
        public static void ImportTerrain()
        {
            string manifestPath = SourceRoot + "/unity_gis_manifest.json";
            if (!File.Exists(manifestPath))
            {
                EditorUtility.DisplayDialog("Atbara GIS import unavailable",
                    "The Unity GIS manifest was not found. Publish the completed local unity_import folder first.",
                    "OK");
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainDataPath) != null ||
                AssetDatabase.LoadAssetAtPath<GameObject>(TerrainPrefabPath) != null)
            {
                EditorUtility.DisplayDialog("Atbara terrain already exists",
                    "An Atbara terrain data asset or prefab already exists. Nothing was overwritten.",
                    "OK");
                return;
            }

            if (!EditorUtility.DisplayDialog("Create unplaced Atbara terrain",
                "This creates a TerrainData asset and a separate prefab from the projected FABDEM heightmap. " +
                "It does not place the terrain in a scene, create roads, define a playable boundary, " +
                "or activate the launch map. The 370.470 m origin sample remains unconfirmed.",
                "Create terrain assets", "Cancel"))
                return;

            try
            {
                string json = File.ReadAllText(manifestPath);
                GisManifest manifest = JsonUtility.FromJson<GisManifest>(json);
                ValidateManifest(manifest);

                string manifestFile = manifest.unity_heightmap.file.Replace('\\', '/');
                const string importMarker = "unity_import/";
                int markerIndex = manifestFile.IndexOf(importMarker, StringComparison.OrdinalIgnoreCase);
                if (markerIndex < 0)
                    throw new InvalidDataException("The manifest heightmap path is not inside unity_import.");

                string relativeHeightmapPath = manifestFile.Substring(markerIndex + importMarker.Length);
                if (Path.IsPathRooted(relativeHeightmapPath) || relativeHeightmapPath.Contains(".."))
                    throw new InvalidDataException("The manifest heightmap path is invalid.");

                string rawPath = Path.Combine(SourceRoot, relativeHeightmapPath.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(rawPath))
                    throw new FileNotFoundException("The Float32 heightmap file is missing.", rawPath);

                int sampleCount = checked(manifest.unity_heightmap.width * manifest.unity_heightmap.height);
                byte[] bytes = File.ReadAllBytes(rawPath);
                if (bytes.Length != checked(sampleCount * sizeof(float)))
                    throw new InvalidDataException("The heightmap byte length does not match its declared dimensions.");

                float[] samples = new float[sampleCount];
                Buffer.BlockCopy(bytes, 0, samples, 0, bytes.Length);
                if (!BitConverter.IsLittleEndian)
                {
                    for (int i = 0; i < bytes.Length; i += sizeof(float))
                        Array.Reverse(bytes, i, sizeof(float));
                    Buffer.BlockCopy(bytes, 0, samples, 0, bytes.Length);
                }

                UnityHeightmap source = manifest.unity_heightmap;
                double minElevation = source.minimum_elevation_metres;
                double maxElevation = source.maximum_elevation_metres;
                double elevationRange = maxElevation - minElevation;
                float[,] heights = new float[source.height, source.width];
                int noDataCount = 0;

                // GDAL raster rows run north-to-south; Unity height arrays are authored south-to-north.
                for (int row = 0; row < source.height; row++)
                {
                    int unityRow = source.height - 1 - row;
                    int sourceOffset = row * source.width;
                    for (int column = 0; column < source.width; column++)
                    {
                        float elevation = samples[sourceOffset + column];
                        if (float.IsNaN(elevation) || float.IsInfinity(elevation) ||
                            Math.Abs(elevation - source.no_data_value) < 0.001d)
                        {
                            noDataCount++;
                            heights[unityRow, column] = 0f;
                            continue;
                        }

                        heights[unityRow, column] = Mathf.Clamp01(
                            (float)((elevation - minElevation) / elevationRange));
                    }
                }

                EnsureFolder(OutputRoot);
                TerrainData terrainData = new TerrainData
                {
                    name = "Atbara_TerrainData",
                    heightmapResolution = source.width,
                    size = new Vector3(
                        (float)((source.width - 1) * source.geotransform[1]),
                        (float)elevationRange,
                        (float)((source.height - 1) * Math.Abs(source.geotransform[5])))
                };
                terrainData.SetHeights(0, 0, heights);
                AssetDatabase.CreateAsset(terrainData, TerrainDataPath);

                GameObject terrainObject = Terrain.CreateTerrainGameObject(terrainData);
                terrainObject.name = "Atbara GIS Terrain - Unplaced";
                if (!WorldGeographicProjection.TryProjectUtm(
                    manifest.origin.latitude, manifest.origin.longitude, 36, true,
                    out double originEasting, out double originNorthing))
                    throw new InvalidOperationException("The geographic origin recorded in the GIS manifest could not be projected into UTM zone 36N.");

                // Height samples are pixel-centred, while the GDAL geotransform starts at the outer raster corner.
                double terrainMinEasting = source.geotransform[0] + source.geotransform[1] * 0.5d;
                double terrainMaxNorthing = source.geotransform[3];
                double terrainMinNorthing = terrainMaxNorthing +
                    (source.height - 0.5d) * source.geotransform[5];
                terrainObject.transform.position = new Vector3(
                    (float)(terrainMinEasting - originEasting),
                    (float)(minElevation - manifest.origin.elevation_metres),
                    (float)(terrainMinNorthing - originNorthing));

                PrefabUtility.SaveAsPrefabAsset(terrainObject, TerrainPrefabPath);
                UnityEngine.Object.DestroyImmediate(terrainObject);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                string detail = noDataCount == 0
                    ? "No NoData samples were found."
                    : noDataCount + " NoData samples were set to the minimum terrain elevation.";
                EditorUtility.DisplayDialog("Atbara terrain assets created",
                    "Created TerrainData and an unplaced Terrain prefab. " + detail +
                    " The prefab is intentionally not registered as a playable world chunk. " +
                    "Confirm the origin elevation and approve the connected playable boundary before scene placement.",
                    "OK");
            }
            catch (Exception exception)
            {
                Debug.LogError("[Heavy Haulers] Atbara GIS terrain import failed: " + exception);
                EditorUtility.DisplayDialog("Atbara GIS import failed",
                    exception.Message, "OK");
            }
        }

        private static void ValidateManifest(GisManifest manifest)
        {
            if (manifest == null || manifest.unity_heightmap == null || manifest.origin == null)
                throw new InvalidDataException("The GIS manifest is missing heightmap or origin metadata.");

            UnityHeightmap heightmap = manifest.unity_heightmap;
            if (heightmap.width < 33 || heightmap.height < 33 ||
                heightmap.width != heightmap.height ||
                (heightmap.width - 1 & (heightmap.width - 2)) != 0)
                throw new InvalidDataException("The heightmap dimensions are not a supported square Unity resolution.");

            if (heightmap.geotransform == null || heightmap.geotransform.Length != 6 ||
                Math.Abs(heightmap.geotransform[2]) > 1e-9 ||
                Math.Abs(heightmap.geotransform[4]) > 1e-9 ||
                heightmap.geotransform[1] <= 0d || heightmap.geotransform[5] >= 0d)
                throw new InvalidDataException("The heightmap must have an unrotated north-up metric geotransform.");

            if (!string.Equals(heightmap.coordinate_reference, "EPSG:32636", StringComparison.Ordinal))
                throw new InvalidDataException("The heightmap is not projected in EPSG:32636.");

            if (!string.Equals(heightmap.sample_format, "IEEE Float32 little-endian ENVI", StringComparison.Ordinal))
                throw new InvalidDataException("The heightmap sample format is not the expected Float32 ENVI format.");

            if (string.IsNullOrWhiteSpace(heightmap.file) ||
                Path.IsPathRooted(heightmap.file) ||
                heightmap.file.Contains(".."))
                throw new InvalidDataException("The heightmap path is invalid.");

            if (double.IsNaN(heightmap.minimum_elevation_metres) ||
                double.IsInfinity(heightmap.minimum_elevation_metres) ||
                double.IsNaN(heightmap.maximum_elevation_metres) ||
                double.IsInfinity(heightmap.maximum_elevation_metres) ||
                heightmap.maximum_elevation_metres <= heightmap.minimum_elevation_metres)
                throw new InvalidDataException("The heightmap elevation range is invalid.");

            if (double.IsNaN(manifest.origin.latitude) || double.IsInfinity(manifest.origin.latitude) ||
                manifest.origin.latitude < -80d || manifest.origin.latitude > 84d ||
                double.IsNaN(manifest.origin.longitude) || double.IsInfinity(manifest.origin.longitude) ||
                manifest.origin.longitude < -180d || manifest.origin.longitude > 180d)
                throw new InvalidDataException("The geographic origin coordinates are invalid for UTM projection.");

            if (double.IsNaN(manifest.origin.elevation_metres) ||
                double.IsInfinity(manifest.origin.elevation_metres))
                throw new InvalidDataException("The sampled origin elevation is not finite.");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            int separator = path.LastIndexOf('/');
            string parent = path.Substring(0, separator);
            string folderName = path.Substring(separator + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
#endif
