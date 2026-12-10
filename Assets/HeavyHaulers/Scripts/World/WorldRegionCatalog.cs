using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.World
{
    public enum WorldRegionCategory
    {
        Wilderness,
        Rural,
        Urban,
        Industrial,
        RouteCorridor,
        LoadingArea
    }

    [Serializable]
    public sealed class WorldRegionEntry
    {
        [SerializeField] private string regionId;
        [SerializeField] private string displayName;
        [SerializeField] private WorldRegionCategory category;
        [SerializeField] private Vector2Int[] chunkCoordinates = Array.Empty<Vector2Int>();
        [SerializeField] private string[] connectedRegionIds = Array.Empty<string>();

        public string RegionId => regionId;
        public string DisplayName => displayName;
        public WorldRegionCategory Category => category;
        public IReadOnlyList<Vector2Int> ChunkCoordinates => chunkCoordinates;
        public IReadOnlyList<string> ConnectedRegionIds => connectedRegionIds;

        public bool ContainsChunk(Vector2Int coordinate)
        {
            if (chunkCoordinates == null)
                return false;

            for (int i = 0; i < chunkCoordinates.Length; i++)
            {
                if (chunkCoordinates[i] == coordinate)
                    return true;
            }

            return false;
        }
    }

    [CreateAssetMenu(menuName = "Heavy Haulers/World/Region Catalog", fileName = "WorldRegionCatalog")]
    public sealed class WorldRegionCatalog : ScriptableObject
    {
        [SerializeField] private WorldRegionEntry[] regions = Array.Empty<WorldRegionEntry>();

        public IReadOnlyList<WorldRegionEntry> Regions => regions;

        public WorldRegionEntry FindRegion(string regionId)
        {
            if (string.IsNullOrWhiteSpace(regionId) || regions == null)
                return null;

            for (int i = 0; i < regions.Length; i++)
            {
                WorldRegionEntry region = regions[i];
                if (region != null && string.Equals(region.RegionId, regionId, StringComparison.Ordinal))
                    return region;
            }

            return null;
        }

        public WorldRegionEntry FindRegionForChunk(Vector2Int coordinate)
        {
            if (regions == null)
                return null;

            for (int i = 0; i < regions.Length; i++)
            {
                WorldRegionEntry region = regions[i];
                if (region != null && region.ContainsChunk(coordinate))
                    return region;
            }

            return null;
        }

        public bool Validate(out List<string> errors)
        {
            errors = new List<string>();
            if (regions == null || regions.Length == 0)
            {
                errors.Add("The world region catalog contains no regions.");
                return false;
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var chunkOwners = new Dictionary<Vector2Int, string>();

            for (int i = 0; i < regions.Length; i++)
            {
                WorldRegionEntry region = regions[i];
                if (region == null)
                {
                    errors.Add("Region entry at index " + i + " is null.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(region.RegionId))
                    errors.Add("Region entry at index " + i + " has an empty ID.");
                else if (!ids.Add(region.RegionId))
                    errors.Add("Duplicate region ID: " + region.RegionId);

                if (region.ChunkCoordinates == null || region.ChunkCoordinates.Count == 0)
                    errors.Add("Region " + region.RegionId + " has no chunk membership.");

                if (region.ChunkCoordinates != null)
                {
                    for (int chunkIndex = 0; chunkIndex < region.ChunkCoordinates.Count; chunkIndex++)
                    {
                        Vector2Int coordinate = region.ChunkCoordinates[chunkIndex];
                        if (chunkOwners.TryGetValue(coordinate, out string existingOwner))
                            errors.Add("Chunk " + coordinate + " belongs to both " +
                                existingOwner + " and " + region.RegionId + ".");
                        else
                            chunkOwners.Add(coordinate, region.RegionId);
                    }
                }
            }

            for (int i = 0; i < regions.Length; i++)
            {
                WorldRegionEntry region = regions[i];
                if (region == null || region.ConnectedRegionIds == null)
                    continue;

                var uniqueConnections = new HashSet<string>(StringComparer.Ordinal);
                for (int connectionIndex = 0; connectionIndex < region.ConnectedRegionIds.Count; connectionIndex++)
                {
                    string connectedId = region.ConnectedRegionIds[connectionIndex];
                    if (string.IsNullOrWhiteSpace(connectedId))
                    {
                        errors.Add("Region " + region.RegionId + " has an empty connection ID.");
                        continue;
                    }

                    if (string.Equals(region.RegionId, connectedId, StringComparison.Ordinal))
                        errors.Add("Region " + region.RegionId + " cannot connect to itself.");
                    if (!uniqueConnections.Add(connectedId))
                        errors.Add("Region " + region.RegionId + " has duplicate connection " + connectedId + ".");
                    if (!ids.Contains(connectedId))
                        errors.Add("Region " + region.RegionId + " references missing region " + connectedId + ".");
                }
            }

            return errors.Count == 0;
        }

        private void OnValidate()
        {
            if (regions == null)
                regions = Array.Empty<WorldRegionEntry>();
        }
    }
}
