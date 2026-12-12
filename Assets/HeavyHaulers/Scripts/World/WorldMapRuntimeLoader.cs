using System.Collections.Generic;
using UnityEngine;

namespace HeavyHaulers.World
{
    [DefaultExecutionOrder(-2000)]
    [DisallowMultipleComponent]
    public sealed class WorldMapRuntimeLoader : MonoBehaviour
    {
        [SerializeField] private WorldMapCatalog mapCatalog;
        [SerializeField] private WorldMapDefinition map;
        [SerializeField] private string selectedMapId;
        [SerializeField] private WorldChunkStreamer chunkStreamer;
        [SerializeField] private Transform playerFocus;
        [SerializeField] private Transform chunkParent;

        public WorldMapDefinition ActiveMap { get; private set; }
        public bool IsConfigured { get; private set; }

        private void Awake()
        {
            WorldMapDefinition startupMap = map;
            if (startupMap == null && mapCatalog != null)
                startupMap = string.IsNullOrWhiteSpace(selectedMapId)
                    ? mapCatalog.FindLaunchMap()
                    : mapCatalog.FindMap(selectedMapId);

            if (!ConfigureMap(startupMap, out string error))
                Debug.LogError("[WorldMapRuntimeLoader] " + error, this);
        }

        public bool ConfigureMap(string mapId, out string error)
        {
            if (mapCatalog == null)
            {
                error = "A WorldMapCatalog is required to select a map by ID.";
                return false;
            }
            return ConfigureMap(mapCatalog.FindMap(mapId), out error);
        }

        public bool ConfigureLaunchMap(out string error)
        {
            if (mapCatalog == null)
            {
                error = "A WorldMapCatalog is required to select the launch map.";
                return false;
            }
            return ConfigureMap(mapCatalog.FindLaunchMap(), out error);
        }

        public bool ConfigureMap(WorldMapDefinition definition, out string error)
        {
            error = string.Empty;
            IsConfigured = false;
            ActiveMap = null;

            if (definition == null)
            {
                error = "No world map definition is assigned.";
                return false;
            }
            List<string> mapIssues = definition.Validate();
            if (mapIssues.Count > 0)
            {
                error = "Map '" + definition.MapId + "' is not ready: " + string.Join(" | ", mapIssues);
                return false;
            }
            if (playerFocus == null)
            {
                error = "A player focus transform is required before world streaming can start.";
                return false;
            }

            if (chunkStreamer == null)
            {
                WorldChunkStreamer[] streamers = FindObjectsByType<WorldChunkStreamer>(
                    FindObjectsInactive.Include);
                if (streamers.Length != 1)
                {
                    error = streamers.Length == 0
                        ? "No WorldChunkStreamer exists in the scene."
                        : "Multiple WorldChunkStreamer instances exist; select one explicitly.";
                    return false;
                }
                chunkStreamer = streamers[0];
            }

            if (!chunkStreamer.Configure(definition.ContentProfile, playerFocus,
                chunkParent, definition.ChunkWorldOrigin, out error))
                return false;

            ActiveMap = definition;
            IsConfigured = true;
            return true;
        }
    }
}
