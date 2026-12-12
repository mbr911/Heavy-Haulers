using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.World
{
    [CreateAssetMenu(menuName = "Heavy Haulers/World/Map Catalog", fileName = "WorldMapCatalog")]
    public sealed class WorldMapCatalog : ScriptableObject
    {
        [SerializeField] private WorldMapDefinition[] maps = Array.Empty<WorldMapDefinition>();

        public IReadOnlyList<WorldMapDefinition> Maps => maps ?? Array.Empty<WorldMapDefinition>();

        public WorldMapDefinition FindMap(string mapId)
        {
            if (string.IsNullOrWhiteSpace(mapId) || maps == null)
                return null;
            for (int i = 0; i < maps.Length; i++)
                if (maps[i] != null && string.Equals(maps[i].MapId, mapId, StringComparison.Ordinal))
                    return maps[i];
            return null;
        }

        public WorldMapDefinition FindLaunchMap()
        {
            if (maps == null)
                return null;
            for (int i = 0; i < maps.Length; i++)
                if (maps[i] != null && maps[i].IsLaunchMap)
                    return maps[i];
            return null;
        }

        public List<string> Validate()
        {
            var issues = new List<string>();
            if (maps == null || maps.Length == 0)
            {
                issues.Add("The map catalog is empty.");
                return issues;
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            int launchMapCount = 0;
            for (int i = 0; i < maps.Length; i++)
            {
                WorldMapDefinition map = maps[i];
                if (map == null)
                {
                    issues.Add("Map entry at index " + i + " is null.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(map.MapId))
                    issues.Add("Map entry at index " + i + " has no ID.");
                else if (!ids.Add(map.MapId))
                    issues.Add("Duplicate map ID: " + map.MapId + ".");

                if (map.IsLaunchMap)
                    launchMapCount++;

                List<string> mapIssues = map.Validate();
                for (int issueIndex = 0; issueIndex < mapIssues.Count; issueIndex++)
                    issues.Add("Map '" + map.MapId + "': " + mapIssues[issueIndex]);
            }

            if (launchMapCount != 1)
                issues.Add("Exactly one launch map is required; found " + launchMapCount + ".");
            return issues;
        }
    }
}
