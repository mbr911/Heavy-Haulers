using UnityEngine;

namespace HeavyHaulers.World
{
    [DefaultExecutionOrder(-2000)]
    [DisallowMultipleComponent]
    public sealed class WorldMapRuntimeLoader : MonoBehaviour
    {
        [SerializeField] private WorldMapDefinition map;
        [SerializeField] private WorldChunkStreamer chunkStreamer;
        [SerializeField] private Transform playerFocus;
        [SerializeField] private Transform chunkParent;

        public WorldMapDefinition ActiveMap { get; private set; }
        public bool IsConfigured { get; private set; }

        private void Awake()
        {
            if (!ConfigureMap(map, out string error))
                Debug.LogError("[WorldMapRuntimeLoader] " + error, this);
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
            if (definition.ContentProfile == null)
            {
                error = "Map '" + definition.MapId + "' has no content profile.";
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
