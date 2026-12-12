using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.World
{
    [CreateAssetMenu(menuName = "Heavy Haulers/World/Content Validation Profile", fileName = "WorldContentValidationProfile")]
    public sealed class WorldContentValidationProfile : ScriptableObject
    {
        [SerializeField] private WorldGeographicReference geographicReference;
        [SerializeField] private WorldChunkCatalog chunkCatalog;
        [SerializeField] private WorldRegionCatalog regionCatalog;
        [SerializeField] private WorldMapFeatureCatalog featureCatalog;
        [SerializeField] private RoadNetworkCatalog roadNetworkCatalog;

        public WorldGeographicReference GeographicReference => geographicReference;
        public WorldChunkCatalog ChunkCatalog => chunkCatalog;
        public WorldRegionCatalog RegionCatalog => regionCatalog;
        public WorldMapFeatureCatalog FeatureCatalog => featureCatalog;
        public RoadNetworkCatalog RoadNetworkCatalog => roadNetworkCatalog;

        public List<string> Validate()
        {
            var issues = new List<string>();
            if (geographicReference == null)
                issues.Add("Geographic reference is not assigned.");
            else if (!geographicReference.Validate(out string geoError))
                issues.Add("Geographic reference: " + geoError);

            if (chunkCatalog == null)
                issues.Add("World chunk catalog is not assigned.");
            else if (!chunkCatalog.Validate(out List<string> chunkErrors))
                for (int i = 0; i < chunkErrors.Count; i++)
                    issues.Add("Chunk catalog: " + chunkErrors[i]);

            if (regionCatalog == null)
                issues.Add("World region catalog is not assigned.");
            else if (!regionCatalog.Validate(out List<string> regionErrors))
                for (int i = 0; i < regionErrors.Count; i++)
                    issues.Add("Region catalog: " + regionErrors[i]);

            if (featureCatalog == null)
                issues.Add("Map feature catalog is not assigned.");
            else
            {
                if (!featureCatalog.Validate(out List<string> featureErrors))
                    for (int i = 0; i < featureErrors.Count; i++)
                        issues.Add("Feature catalog: " + featureErrors[i]);

                if (geographicReference != null)
                {
                    for (int i = 0; i < featureCatalog.FeatureCount; i++)
                        if (!featureCatalog.TryGetWorldPosition(i, geographicReference, out _))
                            issues.Add("Map feature at index " + i + " cannot be converted using the geographic reference.");
                }
            }

            if (roadNetworkCatalog == null)
                issues.Add("Road network catalog is not assigned.");
            else if (regionCatalog == null)
                issues.Add("Road network cannot be cross-checked without a region catalog.");
            else
            {
                List<string> roadErrors = roadNetworkCatalog.Validate(regionCatalog);
                for (int i = 0; i < roadErrors.Count; i++)
                    issues.Add("Road network: " + roadErrors[i]);
            }

            if (chunkCatalog != null && regionCatalog != null)
            {
                for (int regionIndex = 0; regionIndex < regionCatalog.Regions.Count; regionIndex++)
                {
                    WorldRegionEntry region = regionCatalog.Regions[regionIndex];
                    if (region == null || region.ChunkCoordinates == null)
                        continue;
                    for (int chunkIndex = 0; chunkIndex < region.ChunkCoordinates.Count; chunkIndex++)
                    {
                        Vector2Int coordinate = region.ChunkCoordinates[chunkIndex];
                        if (!chunkCatalog.TryGetPrefab(coordinate, out _))
                            issues.Add("Region '" + region.RegionId + "' references missing chunk " + coordinate + ".");
                    }
                }
            }

            return issues;
        }
    }
}
